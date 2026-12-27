using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using Forms = System.Windows.Forms;
using Rect = System.Windows.Rect;

namespace SnowDesk
{
    internal sealed class FactoryScene : DesktopScene
    {
        private const int ArtWidth = 420, ArtHeight = 174;
        private static readonly Rectangle[] Controls = { new Rectangle(23, 80, 119, 73),
            new Rectangle(150, 103, 130, 52), new Rectangle(286, 83, 122, 72) };
        private readonly Rectangle[] targets = new Rectangle[Controls.Length];
        private readonly Rectangle[] allowed = new Rectangle[Controls.Length];
        private readonly Region mask = new Region(Rectangle.Empty);
        private readonly ArtCache shell = new ArtCache(1);
        private readonly float size, left, top;
        private readonly bool preview, motion;
        private readonly Action<Graphics> draw;
        private FactoryMonitor monitor;
        private FactorySample current;
        private bool masked, covered;
        private double clock, fanSpeed, beltSpeed, railSpeed, fanAngle, beltOffset, railOffset, readingTime, quietLevel;
        private int selected = -1, hovered = -1;
        internal Rectangle Extent { get; private set; }
        internal bool Covered { get { return covered; } }

        internal FactoryScene(Forms.Screen display) : this(display.WorkingArea, false) { }

        internal FactoryScene(Rectangle area, bool preview)
        {
            this.preview = preview;
            motion = preview || Desktop.DecorativeMotionEnabled();
            size = (float)Math.Min(Math.Min(area.Width / 448.0, area.Height / 196.0),
                preview ? 1.12 : Math.Max(0.78, Math.Min(1.32, area.Height / 980.0)));
            int width = (int)Math.Ceiling(ArtWidth * size), height = (int)Math.Ceiling(ArtHeight * size);
            int margin = (int)Math.Round(14 * size);
            Extent = preview ? area : new Rectangle(area.Right - width - margin, area.Bottom - height, width, height);
            left = preview ? (area.Width - width) * 0.5f : 0;
            top = preview ? area.Height - height : 0;
            for (int i = 0; i < targets.Length; i++)
            {
                Rectangle item = Controls[i];
                targets[i] = Rectangle.FromLTRB(
                    Extent.X + (int)Math.Floor(left + item.Left * size), Extent.Y + (int)Math.Floor(top + item.Top * size),
                    Extent.X + (int)Math.Ceiling(left + item.Right * size), Extent.Y + (int)Math.Ceiling(top + item.Bottom * size));
                allowed[i] = targets[i];
            }
            draw = Paint;
        }

        public bool UsesWindowGeometry(Settings settings) { return !preview; }

        public void UpdateLedges(List<Desktop.WindowBounds> windows)
        {
            mask.MakeEmpty();
            masked = covered = false;
            Array.Copy(targets, allowed, targets.Length);
            var viewport = new Rect(Extent.X, Extent.Y, Extent.Width, Extent.Height);
            foreach (Desktop.WindowBounds window in windows)
            {
                if (!viewport.IntersectsWith(window.Bounds)) continue;
                Rect area = Rect.Intersect(viewport, window.Bounds);
                if (area.Width <= 0 || area.Height <= 0) continue;
                var cover = Rectangle.FromLTRB((int)Math.Floor(area.Left), (int)Math.Floor(area.Top),
                    (int)Math.Ceiling(area.Right), (int)Math.Ceiling(area.Bottom));
                for (int i = 0; i < targets.Length; i++)
                    if (cover.IntersectsWith(targets[i])) allowed[i] = Rectangle.Empty;
                cover.Offset(-Extent.X, -Extent.Y);
                mask.Union(cover);
                masked = true;
            }
            covered = masked && Canvas.CoversViewport(mask, Extent.Size);
        }

        internal Rectangle Target(int i) { return allowed[i]; }

        internal void ReadMachine(int index)
        {
            if (index < 0 || index >= targets.Length || allowed[index].IsEmpty) return;
            if (selected == index && readingTime > 0) { readingTime = 0; return; }
            selected = index;
            readingTime = 7;
        }

        public void ResetPointer()
        {
            readingTime = 0;
            hovered = -1;
            current = null;
            if (monitor == null) return;
            monitor.Release();
            monitor = null;
        }

        public void Advance(double seconds, Settings settings, Desktop.Point pointer)
        {
            if (seconds <= 0) return;
            hovered = -1;
            if (!preview)
                for (int i = 0; i < allowed.Length; i++)
                    if (allowed[i].Contains(pointer.X, pointer.Y)) { hovered = i; break; }
            if (covered)
            {
                ResetPointer();
                AdvanceMechanisms(seconds, null, settings.QuietScene);
                return;
            }
            clock += seconds;
            if (preview)
            {
                current = new FactorySample(52 + 26 * Math.Sin(clock * 0.82),
                    900000 + 2800000 * (0.5 + 0.5 * Math.Sin(clock * 0.66 + 1)),
                    120000 + 340000 * (0.5 + 0.5 * Math.Sin(clock * 0.41)), 0);
            }
            else
            {
                if (monitor == null) monitor = FactoryMonitor.Acquire();
                current = monitor.Latest;
            }
            AdvanceMechanisms(seconds, current, settings.QuietScene);
        }

        internal void AdvanceMechanisms(double seconds, FactorySample sample, bool quiet)
        {
            readingTime = Math.Max(0, readingTime - seconds);
            double idle = sample == null ? 0 : Math.Max(0, Math.Min(1, (sample.IdleSeconds - 25) / 25));
            quietLevel = idle * idle * (3 - 2 * idle);
            double pace = motion ? (quiet ? 0.28 : 1) * (1 - quietLevel * 0.89) : 0;
            double cpu = sample == null ? 0 : sample.CpuPercent.GetValueOrDefault() / 100;
            double disk = sample == null ? 0 : sample.DiskRate.GetValueOrDefault();
            double network = sample == null ? 0 : sample.NetworkRate.GetValueOrDefault();
            double ease = 1 - Math.Exp(-seconds * 4);
            fanSpeed += (pace * 460 * cpu - fanSpeed) * ease;
            beltSpeed += (pace * 96 * Activity(disk, 1000000) - beltSpeed) * ease;
            railSpeed += (pace * 65 * Activity(network, 14000) - railSpeed) * ease;
            fanAngle = (fanAngle + fanSpeed * seconds) % 360;
            beltOffset = (beltOffset + beltSpeed * seconds) % 110;
            railOffset = (railOffset + railSpeed * seconds) % 224;
        }

        private static double Activity(double bytes, double halfSpeed)
        {
            if (bytes <= 0) return 0;
            return Math.Sqrt(bytes / (bytes + halfSpeed));
        }

        public void Draw(Canvas canvas)
        {
            if (covered) return;
            if (masked) canvas.Exclude(mask, 0, 0);
            shell.Draw(canvas, 0, left, top, new RectangleF(0, 0, ArtWidth, ArtHeight), size, false, FactoryArt.Structure);
            canvas.DrawArt(left, top, size, false, draw);
        }

        private void Paint(Graphics graphics)
        {
            FactoryArt.Machines(graphics, (float)fanAngle, (float)beltOffset, (float)railOffset,
                fanSpeed > 7, beltSpeed > 5, railSpeed > 4, quietLevel > 0.84, readingTime > 0 ? selected : hovered);
            if (readingTime > 0 && selected >= 0 && !allowed[selected].IsEmpty)
                FactoryArt.Readout(graphics, selected, Describe(selected, current));
        }

        internal static string Describe(int index, FactorySample sample)
        {
            if (sample == null) return UiText.Get("Ölçüm bekleniyor…");
            var culture = CultureInfo.GetCultureInfo(UiText.UseEnglish ? "en-US" : "tr-TR");
            double? value = index == 0 ? sample.CpuPercent : index == 1 ? sample.DiskRate : sample.NetworkRate;
            if (!value.HasValue) return UiText.Get("Sayaç kullanılamıyor");
            if (index == 0) return value.Value.ToString("0.0", culture) + " %";
            if (value.Value < 1024) return value.Value.ToString("0", culture) + UiText.Get(" B/sn");
            if (value.Value < 1048576) return (value.Value / 1024).ToString("0.0", culture) + UiText.Get(" KiB/sn");
            return (value.Value / 1048576).ToString("0.0", culture) + UiText.Get(" MiB/sn");
        }

        public void Dispose()
        {
            ResetPointer();
            mask.Dispose();
            shell.Dispose();
        }
    }
}
