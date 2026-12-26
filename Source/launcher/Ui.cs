// Sizes and fonts at the scaling of the screen that the launcher is on. All places are written in units of 1/96 inch, as
// they are at 100 %, and turned into pixels here. License: GPL-2.0-only (see LICENSE).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PlayroomNative
{
    // A list in the launcher's colours. Windows draws its own in white, with an arrow that stays tiny on a scaled screen.
    sealed class DropBox : ComboBox
    {
        bool over;

        public DropBox(bool editable)
        {
            DropDownStyle = editable ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = Ui.Px(20);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);   // gives the window its font, only as long as it is not painted here
            if (DropDownStyle == ComboBoxStyle.DropDownList)
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        // Windows puts the text that can be typed over at the top of a box of this height: it belongs in the middle.
        Rectangle typed;
        void PlaceText()
        {
            var text = FindWindowEx(Handle, IntPtr.Zero, "Edit", null);
            Ui.Rect now;
            if (text == IntPtr.Zero || !GetWindowRect(text, out now)) return;
            typed = new Rectangle(Ui.Px(7), (Height - Font.Height) / 2, Width - Ui.Px(24 + 9), Font.Height);
            if (RectangleToClient(Rectangle.FromLTRB(now.left, now.top, now.right, now.bottom)) != typed) MoveWindow(text, typed.X, typed.Y, typed.Width, typed.Height, true);
        }

        // The box around such a text is drawn over what Windows drew.
        protected override void WndProc(ref Message m)
        {
            const int Paint = 0x000F, PrintClient = 0x0318;
            bool drawn = (m.Msg == Paint || m.Msg == PrintClient) && DropDownStyle == ComboBoxStyle.DropDown;
            if (drawn) PlaceText();   // Windows moves it back at several moments
            base.WndProc(ref m);
            if (!drawn) return;
            using (var g = m.Msg == Paint ? Graphics.FromHwnd(Handle) : Graphics.FromHdc(m.WParam))
            {
                g.ExcludeClip(typed);
                Draw(g);
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string kind, string title);
        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr window, out Ui.Rect place);
        [DllImport("user32.dll")]
        static extern bool MoveWindow(IntPtr window, int x, int y, int width, int height, bool repaint);

        protected override void OnPaint(PaintEventArgs e) { Draw(e.Graphics); }

        void Draw(Graphics g)
        {
            g.Clear(BackColor);
            var line = Focused || DroppedDown ? Color.FromArgb(90, 160, 255) : over && Enabled ? Color.FromArgb(110, 130, 175) : Color.FromArgb(66, 82, 122);
            int thick = Math.Max(1, (int)Ui.Scale);
            using (var brush = new SolidBrush(line))
                foreach (var edge in new[] { new Rectangle(0, 0, Width, thick), new Rectangle(0, Height - thick, Width, thick), new Rectangle(0, 0, thick, Height), new Rectangle(Width - thick, 0, thick, Height) })
                    g.FillRectangle(brush, edge);
            var ink = Enabled ? ForeColor : Color.FromArgb(110, 124, 156);
            int arrow = Ui.Px(24);
            if (DropDownStyle == ComboBoxStyle.DropDownList)
                TextRenderer.DrawText(g, Text, Font, new Rectangle(Ui.Px(5), 0, Width - arrow - Ui.Px(5), Height), ink,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            Ui.Chevron(g, new Rectangle(Width - arrow, 0, arrow, Height), ink);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var brush = new SolidBrush(selected ? Color.FromArgb(0, 84, 190) : BackColor)) e.Graphics.FillRectangle(brush, e.Bounds);
            var place = e.Bounds;
            place.X += Ui.Px(5);
            place.Width -= Ui.Px(5);
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, place, ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); over = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); over = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnDropDownClosed(EventArgs e) { base.OnDropDownClosed(e); Invalidate(); }
        protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    }

    static class Ui
    {
        public static float Scale = 1;   // 1.5 at 150 %

        public static int Px(double units) { return (int)Math.Round(units * Scale); }
        public static int Units(int pixels) { return (int)Math.Ceiling(pixels / Scale - 0.001); }
        public static Point At(int x, int y) { return new Point(Px(x), Px(y)); }
        public static Size Size(int width, int height) { return new Size(Px(width), Px(height)); }
        // Both edges are rounded, so that neighbours neither overlap nor leave a gap.
        public static Rectangle Box(int x, int y, int width, int height)
        {
            return Rectangle.FromLTRB(Px(x), Px(y), Px(x + width), Px(y + height));
        }
        public static void Place(Control control, int x, int y, int width, int height) { control.Bounds = Box(x, y, width, height); }
        // In pixels: a font in points would follow the main screen instead of the one that the window is on.
        public static Font Font(string family, float points) { return new Font(family, points * 96f / 72f * Scale, GraphicsUnit.Pixel); }

        public static float ScaleOf(Point place)
        {
            try
            {
                uint x, y;
                if (GetDpiForMonitor(MonitorFromPoint(place, 2), 0, out x, out y) == 0 && x != 0) return x / 96f;
            }
            catch (EntryPointNotFoundException) { }
            catch (DllNotFoundException) { }
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f;
        }

        // Where Windows wants the window after its scaling changed (WM_DPICHANGED).
        public static Rectangle SuggestedPlace(IntPtr pointer)
        {
            var place = (Rect)Marshal.PtrToStructure(pointer, typeof(Rect));
            return Rectangle.FromLTRB(place.left, place.top, place.right, place.bottom);
        }

        public const int SetIcon = 0x0080;   // WM_SETICON

        // The program's own icon in the size that the title bar (kind 0) or the taskbar (1) shows at this scaling: an
        // enlarged one is blurry. Windows Forms sets its own at several moments, so the window swaps it in the message.
        public static IntPtr Icon(IntPtr kind)
        {
            const int ImageIcon = 1, Shared = 0x8000;
            int size = Px(kind == IntPtr.Zero ? 16 : 32);
            return LoadImage(GetModuleHandle(null), new IntPtr(32512), ImageIcon, size, size, Shared);
        }

        public static void RenewIcons(Form form)
        {
            for (int kind = 0; kind < 2; ++kind) SendMessage(form.Handle, SetIcon, new IntPtr(kind), IntPtr.Zero);
        }

        // The arrow of a list or a number box, sharp at every scaling.
        public static void Chevron(Graphics g, Rectangle place, Color color)
        {
            float half = 4.5f * Scale, middle = place.Left + place.Width / 2f, top = place.Top + place.Height / 2f - half / 2;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(color, 1.6f * Scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(middle - half, top), new PointF(middle, top + half), new PointF(middle + half, top) });
            g.SmoothingMode = SmoothingMode.Default;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Rect { public int left, top, right, bottom; }

        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromPoint(Point place, uint flags);
        [DllImport("shcore.dll")]
        static extern int GetDpiForMonitor(IntPtr monitor, int kind, out uint x, out uint y);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr LoadImage(IntPtr module, IntPtr name, int kind, int width, int height, int flags);
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr GetModuleHandle(string name);
    }
}
