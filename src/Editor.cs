using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Papelitos
{
    internal sealed class Editor : RichTextBox
    {
        // A one-effect mask preserves all other formatting in mixed selections.
        [StructLayout(LayoutKind.Sequential, Size=116, CharSet=CharSet.Unicode)]
        private struct CharFormat {
            public int size, mask, effects, height, offset, color;
            public byte charset, pitch;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst=32)] public string face;
        }
        private const int FaceMask=0x20000000, SizeMask=unchecked((int)0x80000000);
        [DllImport("user32.dll", EntryPoint="SendMessageW")]
        private static extern IntPtr FormatMessage(IntPtr hwnd, int msg, IntPtr wp, ref CharFormat cf);
        // Check PFM_ALIGNMENT so a mixed selection does not show a false checkmark.
        [StructLayout(LayoutKind.Explicit, Size=156)]
        private struct ParagraphFormat {
            [FieldOffset(0)] public int size;
            [FieldOffset(4)] public int mask;
            [FieldOffset(24)] public short alignment;
        }
        [DllImport("user32.dll", EntryPoint="SendMessageW")]
        private static extern IntPtr ParagraphMessage(IntPtr hwnd,int msg,IntPtr wp,ref ParagraphFormat format);
        internal HorizontalAlignment? ParagraphAlignment
        {
            get {
                var p=new ParagraphFormat { size=156 };
                ParagraphMessage(Handle,0x043D,IntPtr.Zero,ref p); // EM_GETPARAFORMAT
                if ((p.mask & 8)==0) return null;
                switch(p.alignment) {
                    case 1: return HorizontalAlignment.Left;
                    case 2: return HorizontalAlignment.Right;
                    case 3: return HorizontalAlignment.Center;
                    default: return null;
                }
            }
        }
        internal void AlignParagraphs(HorizontalAlignment alignment)
        {
            if(ReadOnly) return;
            SelectionAlignment=alignment;
            FormatChanged();
        }
        internal const int Bold = 1, Italic = 2, Underline = 4;
        internal Action NewNote, ShowInk, ChooseType, ToggleLock, ClosePalette, SaveNow, VisualChange;
        internal Action<Point> OpenEditMenu;
        internal Editor(float scale)
        {
            BorderStyle = BorderStyle.None;
            DetectUrls = false;
            AutoWordSelection = false;
            HideSelection = false;
            WordWrap = true;
            Multiline = true;
            ScrollBars = RichTextBoxScrollBars.Vertical;
            ShortcutsEnabled = true;
            EnableAutoDragDrop = false;
            AcceptsTab = false;
            Font = new Font("Segoe UI",12.5f,FontStyle.Regular,GraphicsUnit.Point);
            ForeColor = Art.Ink;
            BackColor = Art.Papers[0];
            BulletIndent = (int)Math.Round(22*scale);
            AccessibleName = "Texto de la pegatina";
            SelectionChanged += (_,__) => VisualChange?.Invoke();
        }
        private CharFormat Current
        {
            get {
                var cf = new CharFormat { size=116 };
                FormatMessage(Handle,0x043A,(IntPtr)1,ref cf); // EM_GETCHARFORMAT, SCF_SELECTION
                return cf;
            }
        }
        internal int Effects {
            get { var cf=Current; return cf.mask & cf.effects; }
        }
        internal void GetTypeStyle(out string family,out float? points)
        {
            var cf=Current;
            family=(cf.mask & FaceMask)!=0 ? cf.face : null;
            points=(cf.mask & SizeMask)!=0 && cf.height>0 ? cf.height/20f : (float?)null;
        }
        internal void SetTypeStyle(string family,float? points)
        {
            if (ReadOnly) return;
            var cf=new CharFormat { size=116 };
            if (!string.IsNullOrWhiteSpace(family)) {
                cf.mask|=FaceMask;
                cf.face=family;
            }
            if (points.HasValue) {
                cf.mask|=SizeMask;
                cf.height=(int)Math.Round(points.Value*20);
            }
            if (cf.mask==0) return;
            FormatMessage(Handle,0x0444,(IntPtr)1,ref cf);
            FormatChanged();
        }
        internal void Toggle(int flag)
        {
            if (ReadOnly) return;
            int state = Effects;
            var cf = new CharFormat { size=116, mask=flag, effects=(state & flag)==0 ? flag : 0 };
            FormatMessage(Handle,0x0444,(IntPtr)1,ref cf); // EM_SETCHARFORMAT
            FormatChanged();
        }
        internal void ToggleList()
        {
            if (ReadOnly) return;
            SelectionBullet = !SelectionBullet;
            FormatChanged();
        }
        internal void SetInk(Color color)
        {
            if (ReadOnly) return;
            SelectionColor = color;
            FormatChanged();
        }
        private void FormatChanged()
        {
            VisualChange?.Invoke();
            SaveNow?.Invoke();
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keys)
        {
            switch(keys) {
                case Keys.Control | Keys.L:
                    if ((msg.LParam.ToInt64() & (1L<<30))==0) ToggleLock?.Invoke();
                    return true;
                case Keys.Control | Keys.A: SelectAll(); return true;
                case Keys.Control | Keys.D1: AlignParagraphs(HorizontalAlignment.Left); return true;
                case Keys.Control | Keys.D2: AlignParagraphs(HorizontalAlignment.Center); return true;
                case Keys.Control | Keys.D3: AlignParagraphs(HorizontalAlignment.Right); return true;
                case Keys.Control | Keys.N: NewNote?.Invoke(); return true;
                case Keys.Escape: ClosePalette?.Invoke(); return true;
            }
            if (ReadOnly) {
                switch(keys) {
                    case Keys.Control | Keys.B: case Keys.Control | Keys.I: case Keys.Control | Keys.U:
                    case Keys.Control | Keys.T: case Keys.Control | Keys.Shift | Keys.L:
                    case Keys.Control | Keys.Shift | Keys.C: case Keys.Control | Keys.S:
                    case Keys.Control | Keys.V: case Keys.Control | Keys.X:
                    case Keys.Control | Keys.Z: case Keys.Control | Keys.Y:
                    case Keys.Control | Keys.Shift | Keys.Z:
                    case Keys.Shift | Keys.Insert: case Keys.Shift | Keys.Delete:
                    case Keys.Delete: case Keys.Back: case Keys.Enter: return true;
                }
                return base.ProcessCmdKey(ref msg,keys);
            }
            switch(keys) {
                case Keys.Control | Keys.B: Toggle(Bold); return true;
                case Keys.Control | Keys.I: Toggle(Italic); return true;
                case Keys.Control | Keys.U: Toggle(Underline); return true;
                case Keys.Control | Keys.T: ChooseType?.Invoke(); return true;
                case Keys.Control | Keys.Shift | Keys.L: ToggleList(); return true;
                case Keys.Control | Keys.Shift | Keys.C: ShowInk?.Invoke(); return true;
                case Keys.Control | Keys.S: SaveNow?.Invoke(); return true;
                case Keys.Enter:
                    if (SelectionLength==0 && SelectionBullet)
                    {
                        string text = Text;
                        int i = Math.Min(SelectionStart, text.Length);
                        if ((i==0 || text[i-1]=='\n') && (i==text.Length || text[i]=='\n')) {
                            ToggleList();
                            return true;
                        }
                    }
                    break;
            }
            return base.ProcessCmdKey(ref msg,keys);
        }
        protected override void WndProc(ref Message m)
        {
            if (ReadOnly) {
                switch(m.Msg) {
                    case 0x0300: case 0x0302: case 0x0303: // WM_CUT, WM_PASTE, WM_CLEAR
                    case 0x0304: case 0x00C7: case 0x0454: // WM_UNDO, EM_UNDO, EM_REDO
                        m.Result=IntPtr.Zero;
                        return;
                }
            }
            if (m.Msg == 0x007B && OpenEditMenu != null) // WM_CONTEXTMENU
            {
                int raw = (int)m.LParam.ToInt64();
                Point p = raw == -1 ? PointToScreen(GetPositionFromCharIndex(SelectionStart))
                    : new Point((short)raw,(short)(raw>>16));
                OpenEditMenu(p);
                return;
            }
            base.WndProc(ref m);
        }
    }
}
