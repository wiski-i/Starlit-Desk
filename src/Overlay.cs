using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace SnowDesk
{
    internal sealed class Overlay
    {
        private const int Layered = 0x00080000, ClickThrough = 0x20, ToolWindow = 0x80;
        private const int NoActivate = 0x08000000, Topmost = 0x08;
        private readonly Forms.Screen screen;
        private IntPtr window;
        private IntPtr raisedPopup;
        private bool wasOnDesktop;
        private TreeTarget treeTarget;
        private FactoryInput factoryInput;
        private DesktopTheme nextTheme;
        private double transition;
        internal DesktopTheme Theme { get; private set; }
        internal Settings Options { get; set; }
        internal bool Active { get; set; }
        internal DesktopScene Routed { get; set; }
        internal readonly IconDust Dust = new IconDust();

        internal DesktopScene Scene { get; private set; }
        internal SnowField Snow { get { return Scene as SnowField; } }
        internal FactoryScene Factory { get { return Scene as FactoryScene; } }
        internal string DisplayName { get { return screen.DeviceName; } }
        internal bool IsVisible { get; private set; }
        internal bool Covered
        {
            get
            {
                if (nextTheme != null) return false;
                var sky = Scene as SpaceScene;
                return sky != null ? sky.Covered : Factory != null && Factory.Covered;
            }
        }
        internal Rectangle Bounds { get { return screen.Bounds; } }
        internal Rectangle RenderBounds { get { return Factory == null ? Bounds : Factory.Extent; } }
        internal bool SupportsIconDust { get { return Theme != DesktopTheme.Space && Factory == null; } }

        internal Overlay(Forms.Screen display, DesktopTheme theme)
        {
            screen = display;
            Theme = theme;
            Scene = theme.CreateScene(display);
        }

        internal void RequestTheme(DesktopTheme theme)
        {
            if (theme == (nextTheme ?? Theme)) return;
            if (theme == Theme) { nextTheme = null; return; }
            nextTheme = theme;
            if (IsVisible) return;
            SwapTheme();
            transition = 0;
        }

        private void SwapTheme()
        {
            var winter = Snow;
            var incoming = nextTheme.CreateScene(screen);
            var spring = incoming as SeasonScene;
            if (winter != null && spring != null && nextTheme == DesktopTheme.Spring) spring.BeginThaw(winter.ThawPatches());
            if (treeTarget != null) { treeTarget.Dispose(); treeTarget = null; }
            if (factoryInput != null) { factoryInput.Dispose(); factoryInput = null; }
            Scene.Dispose();
            Scene = incoming;
            Theme = nextTheme;
            nextTheme = null;
        }

        internal bool AdvanceTransition(double seconds)
        {
            transition = Math.Max(0, Math.Min(1, transition + seconds * (nextTheme == null ? -0.95 : 1.9)));
            if (nextTheme == null || transition < 1) return false;
            SwapTheme();
            return true;
        }

        internal void Reveal(FrameSurface frame, Region dashboard)
        {
            if (IsVisible) return;
            if (window == IntPtr.Zero) Open(frame, dashboard);
            ShowWindow(window, 4); // SW_SHOWNOACTIVATE.
            IsVisible = true;
        }

        private void Open(FrameSurface frame, Region dashboard)
        {
            Rectangle bounds = RenderBounds;
            try
            {
                const uint Popup = 0x80000000;
                window = CreateWindowEx(Layered | ClickThrough | ToolWindow | NoActivate | Topmost,
                    "Static", "Starlit Desk Overlay", Popup, bounds.X, bounds.Y, bounds.Width, bounds.Height,
                    IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                if (window == IntPtr.Zero) throw new Win32Exception();
                RenderFrame(frame, dashboard);
            }
            catch
            {
                Close();
                throw;
            }
        }

        private void Hide()
        {
            if (!IsVisible) return;
            ShowWindow(window, 0);
            IsVisible = false;
            if (nextTheme != null) { SwapTheme(); transition = 0; }
        }

        internal void Close()
        {
            Hide();
            if (window == IntPtr.Zero) return;
            if (treeTarget != null)
            {
                treeTarget.Dispose();
                treeTarget = null;
            }
            if (factoryInput != null) { factoryInput.Dispose(); factoryInput = null; }
            DestroyWindow(window);
            window = IntPtr.Zero;
            raisedPopup = IntPtr.Zero;
            wasOnDesktop = false;
        }

        internal bool Contains(Desktop.Point point) { return screen.Bounds.Contains(point.X, point.Y); }

        internal void AlignWithShell(bool onDesktop, IntPtr popup)
        {
            if (window != IntPtr.Zero && ((onDesktop && !wasOnDesktop) || (popup != IntPtr.Zero && raisedPopup != popup)))
                TreeTarget.SetWindowPos(window, new IntPtr(-1), 0, 0, 0, 0, 0x0013);
            raisedPopup = popup;
            wasOnDesktop = onDesktop;
        }

        internal void UpdateInputTargets(Rectangle dashboard)
        {
            var factory = Factory;
            if (factory != null)
            {
                if (factoryInput == null) factoryInput = new FactoryInput(window, factory);
                factoryInput.Place(dashboard, transition < 0.50);
                return;
            }
            UpdateTreeTarget(dashboard);
        }

        private void UpdateTreeTarget(Rectangle dashboard)
        {
            System.Windows.Rect grip;
            double visibleBottom;
            if (Snow == null || !Snow.TryTreeBounds(out grip, out visibleBottom))
            {
                if (treeTarget != null) treeTarget.Place(Rectangle.Empty);
                return;
            }
            var bounds = new Rectangle((int)Math.Round(grip.X), (int)Math.Round(grip.Y),
                (int)Math.Round(grip.Width), (int)Math.Round(grip.Height));
            if (bounds.IntersectsWith(dashboard))
            {
                if (treeTarget != null) treeTarget.Place(Rectangle.Empty);
                return;
            }
            if (treeTarget == null)
                treeTarget = new TreeTarget(window, Snow.GrabTree);
            treeTarget.Place(bounds, (int)Math.Ceiling(visibleBottom) - bounds.Top);
        }

        /// <summary>Draws the scene, leaving out the visible part of the control panel (<paramref name="dashboard"/>, screen coordinates, may be null).</summary>
        internal void RenderFrame(FrameSurface frame, Region dashboard)
        {
            Rectangle bounds = RenderBounds;
            frame.Canvas.BeginFrame(bounds.Width, bounds.Height);
            if (dashboard != null && dashboard.IsVisible(bounds)) frame.Canvas.Exclude(dashboard, -bounds.X, -bounds.Y);
            Scene.Draw(frame.Canvas);
            if (Options != null && SupportsIconDust && Options.IconDust && Options.Accumulation != 0)
                Dust.Draw(frame.Canvas, bounds, Theme);
            frame.Canvas.Flush();
            var destination = new Desktop.Point { X = bounds.X, Y = bounds.Y };
            var extent = new Desktop.Point { X = bounds.Width, Y = bounds.Height };
            var source = new Desktop.Point();
            var blend = new Blend { Opacity = (byte)Math.Round(255 * (1 - transition)), AlphaFormat = 1 };
            if (!UpdateLayeredWindow(window, IntPtr.Zero, ref destination, ref extent, frame.DeviceContext, ref source,
                0, ref blend, 2))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Blend
        {
            internal byte Operation, Flags, Opacity, AlphaFormat;
        }

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hwnd, int command);
        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr hwnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateWindowEx(int exStyle, string className, string title, uint style,
            int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr parameter);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr screen, ref Desktop.Point destination,
            ref Desktop.Point size, IntPtr source, ref Desktop.Point sourcePoint, int colorKey, ref Blend blend, int flags);
    }
}
