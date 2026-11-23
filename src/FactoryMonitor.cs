using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;

namespace SnowDesk
{
    internal sealed class FactorySample
    {
        internal readonly double? CpuPercent, DiskRate, NetworkRate;
        internal readonly double IdleSeconds;
        internal readonly long CapturedAt = Stopwatch.GetTimestamp();

        internal FactorySample(double? cpu, double? disk, double? network, double idle)
        {
            CpuPercent = cpu;
            DiskRate = disk;
            NetworkRate = network;
            IdleSeconds = idle;
        }
    }

    /// <summary>One local counter query for all visible factories. Native polling and disposal stay off the UI thread.</summary>
    internal sealed class FactoryMonitor
    {
        private static readonly object Lifetime = new object();
        private static FactoryMonitor shared;
        private int subscribers;
        private readonly object work = new object();
        private readonly Timer timer;
        private readonly FactoryCounters counters = new FactoryCounters();
        private volatile FactorySample result;
        private volatile bool stopped;

        private FactoryMonitor()
        {
            timer = new Timer(Sample, null, 0, 1000);
        }

        internal static FactoryMonitor Acquire()
        {
            lock (Lifetime)
            {
                if (shared == null) shared = new FactoryMonitor();
                shared.subscribers++;
                return shared;
            }
        }

        internal void Release()
        {
            lock (Lifetime)
            {
                if (--subscribers != 0) return;
                shared = null;
                stopped = true;
                timer.Dispose();
            }
            ThreadPool.QueueUserWorkItem(delegate { lock (work) counters.Dispose(); });
        }

        internal FactorySample Latest
        {
            get
            {
                FactorySample current = result;
                return current != null && Stopwatch.GetTimestamp() - current.CapturedAt <= 5 * Stopwatch.Frequency ?
                    current : null;
            }
        }

        private void Sample(object unused)
        {
            if (!Monitor.TryEnter(work)) return;
            try
            {
                if (!stopped) result = counters.Read();
            }
            finally { Monitor.Exit(work); }
        }
    }

    internal sealed class FactoryCounters : IDisposable
    {
        private IntPtr query, cpuCounter, diskCounter;
        private bool initialized, cpuPrimed;
        private ulong previousTotal, previousIdle;
        private NetworkInterface[] adapters;
        private long lastNetwork, nextAdapterScan;
        private Dictionary<string, double> previousBytes = new Dictionary<string, double>();
        private Dictionary<string, double> nextBytes = new Dictionary<string, double>();

        internal FactorySample Read()
        {
            if (!initialized)
            {
                initialized = true;
                OpenQuery();
            }
            double? cpu = CpuFromSystemTimes();
            double? disk = null;
            if (query != IntPtr.Zero && PdhCollectQueryData(query) == 0)
            {
                cpu = Counter(cpuCounter) ?? cpu;
                if (cpu.HasValue) cpu = Math.Min(100, cpu.Value);
                disk = Counter(diskCounter);
            }
            return new FactorySample(cpu, disk, NetworkRate(), IdleTime());
        }

        private void OpenQuery()
        {
            IntPtr handle;
            if (PdhOpenQuery(null, IntPtr.Zero, out handle) != 0) return;
            query = handle;
            if (PdhAddEnglishCounter(query, @"\Processor Information(_Total)\% Processor Time", IntPtr.Zero, out cpuCounter) != 0)
                cpuCounter = IntPtr.Zero;
            if (PdhAddEnglishCounter(query, @"\PhysicalDisk(_Total)\Disk Bytes/sec", IntPtr.Zero, out diskCounter) != 0)
                diskCounter = IntPtr.Zero;
        }

        private static double? Counter(IntPtr counter)
        {
            const uint FormatDouble = 0x200, NoCap100 = 0x8000;
            CounterValue value;
            if (counter != IntPtr.Zero && PdhGetFormattedCounterValue(counter, FormatDouble | NoCap100, IntPtr.Zero, out value) == 0 &&
                value.Status <= 1 && value.Number >= 0 && !double.IsInfinity(value.Number)) return value.Number;
            return null;
        }

        private double? CpuFromSystemTimes()
        {
            FileTime idle, kernel, user;
            if (!GetSystemTimes(out idle, out kernel, out user)) return null;
            ulong idleTicks = idle.Ticks, total = kernel.Ticks + user.Ticks;
            double? value = null;
            if (cpuPrimed && total > previousTotal && idleTicks >= previousIdle)
                value = 100 * Math.Max(0, 1 - (double)(idleTicks - previousIdle) / (total - previousTotal));
            cpuPrimed = true;
            previousIdle = idleTicks;
            previousTotal = total;
            return value;
        }

        private double? NetworkRate()
        {
            long now = Stopwatch.GetTimestamp();
            try
            {
                if (adapters == null || now >= nextAdapterScan)
                {
                    adapters = NetworkInterface.GetAllNetworkInterfaces();
                    nextAdapterScan = now + 12 * Stopwatch.Frequency;
                }
                double bytes = 0;
                nextBytes.Clear();
                bool available = false, anyCandidate = false;
                foreach (NetworkInterface adapter in adapters)
                {
                    if (adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        adapter.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    anyCandidate = true;
                    try
                    {
                        IPInterfaceStatistics statistics = adapter.GetIPStatistics();
                        double total = (double)statistics.BytesReceived + statistics.BytesSent;
                        if (total < 0) continue;
                        nextBytes[adapter.Id] = total;
                        double previous;
                        if (previousBytes.TryGetValue(adapter.Id, out previous)) bytes += Math.Max(0, total - previous);
                        available = true;
                    }
                    catch (NetworkInformationException) { }
                    catch (NotSupportedException) { }
                }
                var old = previousBytes;
                previousBytes = nextBytes;
                nextBytes = old;
                double? rate = (available || !anyCandidate) && lastNetwork != 0 && now > lastNetwork
                    ? bytes * Stopwatch.Frequency / (now - lastNetwork) : (double?)null;
                lastNetwork = now;
                return rate;
            }
            catch (NetworkInformationException) { return null; }
            catch (System.Security.SecurityException) { return null; }
        }

        private static double IdleTime()
        {
            var input = new LastInput { Size = 8 };
            return GetLastInputInfo(ref input) ? unchecked((uint)Environment.TickCount - input.Tick) * 0.001 : 0;
        }

        public void Dispose()
        {
            if (query != IntPtr.Zero) { PdhCloseQuery(query); query = IntPtr.Zero; }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FileTime
        {
            internal uint Low, High;
            internal ulong Ticks { get { return ((ulong)High << 32) | Low; } }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LastInput { internal uint Size, Tick; }

        [StructLayout(LayoutKind.Explicit)]
        private struct CounterValue
        {
            [FieldOffset(0)] internal uint Status;
            [FieldOffset(8)] internal double Number;
        }

        [DllImport("kernel32.dll")]
        private static extern bool GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user);
        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LastInput input);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode, EntryPoint = "PdhOpenQueryW")]
        private static extern int PdhOpenQuery(string source, IntPtr user, out IntPtr query);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode, EntryPoint = "PdhAddEnglishCounterW")]
        private static extern int PdhAddEnglishCounter(IntPtr query, string path, IntPtr user, out IntPtr counter);
        [DllImport("pdh.dll")]
        private static extern int PdhCollectQueryData(IntPtr query);
        [DllImport("pdh.dll")]
        private static extern int PdhGetFormattedCounterValue(IntPtr counter, uint format, IntPtr type, out CounterValue value);
        [DllImport("pdh.dll")]
        private static extern int PdhCloseQuery(IntPtr query);
    }
}
