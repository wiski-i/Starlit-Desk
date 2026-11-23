using System;
using System.Drawing;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace SnowDesk
{
    internal sealed class FactoryInput : Forms.NativeWindow, IDisposable
    {
        private readonly FactoryScene scene;
        private readonly Rectangle[] local = new Rectangle[3];
        private Rectangle bounds;
        private int visible;
        private bool shown;

        internal FactoryInput(IntPtr owner, FactoryScene scene)
        {
            this.scene = scene;
            CreateHandle(new Forms.CreateParams
            {
                Caption = "Starlit Desk Factory Input",
                Parent = owner,
                Style = unchecked((int)0x80000000),
                ExStyle = 0x08080088
            });
            SetLayeredWindowAttributes(Handle, 0, 1, 2);
        }

        internal void Place(Rectangle dashboard, bool enabled)
        {
            int mask = 0;
            Rectangle extent = scene.Extent;
            for (int i = 0; enabled && i < local.Length; i++)
            {
                Rectangle target = scene.Target(i);
                if (target.IsEmpty || target.IntersectsWith(dashboard)) continue;
                mask |= 1 << i;
            }
            if (mask == 0) { Hide(); return; }
            if (shown && mask == visible && extent == bounds) return;
            IntPtr region = CreateRectRgn(0, 0, 0, 0);
            if (region == IntPtr.Zero) { Hide(); return; }
            bool valid = true;
            for (int i = 0; i < local.Length && valid; i++)
            {
                if ((mask & (1 << i)) == 0) { local[i] = Rectangle.Empty; continue; }
                Rectangle part = scene.Target(i);
                part.Offset(-extent.X, -extent.Y);
                local[i] = part;
                IntPtr item = CreateRectRgn(part.Left, part.Top, part.Right, part.Bottom);
                valid = item != IntPtr.Zero && CombineRgn(region, region, item, 2) != 0; // RGN_OR.
                if (item != IntPtr.Zero) DeleteObject(item);
            }
            if (!valid || SetWindowRgn(Handle, region, true) == 0) { DeleteObject(region); Hide(); return; }
            bounds = extent;
            visible = mask;
            shown = TreeTarget.SetWindowPos(Handle, new IntPtr(-1), bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x0050);
        }

        private void Hide()
        {
            if (!shown) return;
            ShowWindow(Handle, 0);
            shown = false;
        }

        protected override void WndProc(ref Forms.Message message)
        {
            if (message.Msg == 0x0021) { message.Result = new IntPtr(3); return; } // MA_NOACTIVATE.
            if (message.Msg == 0x0020)
            {
                SetCursor(Forms.Cursors.Hand.Handle);
                message.Result = new IntPtr(1);
                return;
            }
            if (message.Msg == 0x0201)
            {
                long location = message.LParam.ToInt64();
                int x = unchecked((short)location), y = unchecked((short)(location >> 16));
                for (int i = 0; i < local.Length; i++)
                    if (local[i].Contains(x, y)) { scene.ReadMachine(i); break; }
                return;
            }
            base.WndProc(ref message);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero) DestroyHandle();
        }

        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(IntPtr window, uint key, byte alpha, uint flags);
        [DllImport("user32.dll")] private static extern int SetWindowRgn(IntPtr window, IntPtr region, bool redraw);
        [DllImport("user32.dll")] private static extern IntPtr SetCursor(IntPtr cursor);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
        [DllImport("gdi32.dll")] private static extern int CombineRgn(IntPtr result, IntPtr first, IntPtr second, int mode);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr handle);
    }
}
