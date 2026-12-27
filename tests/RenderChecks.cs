using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;

namespace SnowDesk
{
    // Exercises real production scenes without opening the dashboard or showing an overlay.
    internal static class RenderChecks
    {
        private static void Check(bool pass, string message)
        {
            if (!pass) throw new InvalidOperationException(message);
        }

        private static Desktop.WindowBounds Cover(int x, int y, int width, int height)
        {
            return new Desktop.WindowBounds { Bounds = new System.Windows.Rect(x, y, width, height) };
        }

        private static void CheckOcclusion()
        {
            var screen = new Rectangle(-1280, 0, 1280, 720);
            var windows = new List<Desktop.WindowBounds> { Cover(-1280, 0, 1280, 672), Cover(-1280, 672, 1280, 48) };
            using (var space = new SpaceScene(screen, false))
            using (var factory = new FactoryScene(screen, false))
            {
                space.UpdateLedges(windows);
                factory.UpdateLedges(windows);
                Check(space.Covered && factory.Covered, "Two windows cover the display");
                windows[1] = Cover(-1280, 673, 1280, 47);
                space.UpdateLedges(windows);
                factory.UpdateLedges(windows);
                Check(!space.Covered && !factory.Covered, "A one-pixel gap must be rendered");
                windows.Clear();
                space.UpdateLedges(windows);
                factory.UpdateLedges(windows);
                Check(!space.Covered && !factory.Covered && !factory.Target(0).IsEmpty, "Restore input on reveal");
            }
        }

        private static void CheckClock()
        {
            using (var frames = new BlockingCollection<Action>())
            {
                int rendered = 0;
                using (var clock = new FrameClock(frames.Add, () => rendered++, 60))
                {
                    clock.Start();
                    Action frame;
                    Check(frames.TryTake(out frame, 2000), "Initial frame");
                    Thread.Sleep(90);
                    Check(frames.Count == 0, "No backlog while UI is busy");
                    clock.Stop();
                    frame();
                    Check(rendered == 0, "Paused callbacks must not render");
                    foreach (int rate in new[] { 20, 30, 60 })
                    {
                        clock.SetRate(rate);
                        clock.Start();
                        Check(frames.TryTake(out frame, 2000), "Resumed frame");
                        Stopwatch timer = Stopwatch.StartNew();
                        for (int i = 0; i < rate; i++)
                        {
                            frame();
                            Check(frames.TryTake(out frame, 2000), "Missing frame");
                        }
                        clock.Stop();
                        frame();
                        Console.WriteLine("{0} FPS requested, {1:F1} callbacks/s", rate, rate / timer.Elapsed.TotalSeconds);
                        Check(timer.Elapsed.TotalMilliseconds > 900, "Frame rate cap");
                    }
                    clock.Start();
                    Check(frames.TryTake(out frame, 2000), "Dispose with pending callback");
                }
            }
        }

        private static void CheckCache()
        {
            using (var image = new Bitmap(80, 80))
            using (var canvas = new Canvas(image))
            using (var cache = new ArtCache(2))
            {
                int paints = 0;
                foreach (int key in new[] { 1, 2, 3, 2, 1 })
                    cache.Draw(canvas, key, 10, 10, new RectangleF(0, 0, 10, 10), 1, false,
                        g => { paints++; g.FillRectangle(Brushes.Red, 0, 0, 10, 10); });
                Check(paints == 4, "Evict only one entry at capacity");
            }
        }

        [STAThread]
        private static void Main()
        {
            CheckOcclusion();
            CheckCache();
            CheckClock();
            var settings = Settings.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".ini"));
            foreach (DesktopTheme theme in DesktopTheme.All)
            {
                settings.Theme = theme;
                if (theme.CreatePreview == null) continue;
                using (ThemePreview preview = theme.CreatePreview())
                {
                    for (int i = 0; i < 90; i++)
                    {
                        settings.QuietScene = i >= 45 && i < 65;
                        settings.SpaceLook = i < 30 ? 0 : 1;
                        settings.WindowLedges = settings.SpaceOcclusion = i < 70;
                        preview.Advance(0.04, settings);
                    }
                    Check(preview.Frame.Width > 0, theme.Id);
                }
            }
            Console.WriteLine("Render checks passed.");
        }
    }
}
