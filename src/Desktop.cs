using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Papelitos
{
    // Host the note in the same desktop view that contains Explorer's icon list.
    // All window style, focus and position changes target our own HWNDs.
    internal static class Desktop
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] internal static extern IntPtr GetParent(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] internal static extern bool IsChild(IntPtr parent, IntPtr child);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr hwnd, int cmd);
        [DllImport("user32.dll")] internal static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] internal static extern IntPtr GetWindowDpiAwarenessContext(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
        [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
        [DllImport("user32.dll")] internal static extern bool ScreenToClient(IntPtr hwnd, ref Point point);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")] internal static extern IntPtr SetFocus(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern IntPtr GetFocus();
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        internal static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wp, IntPtr lp);
        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect { public int X, Y, Right, Bottom; }
        internal static Rectangle BoundsOf(IntPtr hwnd)
        {
            GetWindowRect(hwnd, out Rect r);
            return Rectangle.FromLTRB(r.X, r.Y, r.Right, r.Bottom);
        }
        internal static IntPtr View()
        {
            foreach (string cls in new[] { "Progman", "WorkerW" })
            {
                IntPtr host = IntPtr.Zero;
                while ((host = FindWindowEx(IntPtr.Zero, host, cls, null)) != IntPtr.Zero)
                {
                    IntPtr v = FindWindowEx(host, IntPtr.Zero, "SHELLDLL_DefView", null);
                    if (v != IntPtr.Zero && IsWindowVisible(v)) return v;
                }
            }
            return IntPtr.Zero;
        }
        internal static void MatchDpi(IntPtr view)
        {
            if (view == IntPtr.Zero) return;
            try { SetThreadDpiAwarenessContext(GetWindowDpiAwarenessContext(view)); }
            catch (EntryPointNotFoundException) { }
        }
        internal static float Scale(IntPtr view)
        {
            try { return Math.Max(1f, GetDpiForWindow(view) / 96f); }
            catch (EntryPointNotFoundException) { return 1f; }
        }
        internal static Rectangle Fit(Rectangle r, Size min, Screen target = null)
        {
            Rectangle a = (target ?? Screen.FromRectangle(r)).WorkingArea;
            r.Width = Math.Min(a.Width, Math.Max(min.Width, r.Width));
            r.Height = Math.Min(a.Height, Math.Max(min.Height, r.Height));
            r.X = Math.Max(a.Left, Math.Min(a.Right - r.Width, r.X));
            r.Y = Math.Max(a.Top, Math.Min(a.Bottom - r.Height, r.Y));
            return r;
        }
        internal static bool Position(IntPtr child, IntPtr host, Rectangle bounds, bool raise)
        {
            var p = bounds.Location;
            ScreenToClient(host, ref p);
            return SetWindowPos(child, IntPtr.Zero, p.X, p.Y, bounds.Width, bounds.Height,
                0x0010u | 0x0040u | (raise ? 0u : 0x0004u)); // NOACTIVATE | SHOWWINDOW
        }
        internal static void Raise(IntPtr child)
        {
            SetWindowPos(child, IntPtr.Zero, 0, 0, 0, 0, 0x0013);
        }
    }
}
