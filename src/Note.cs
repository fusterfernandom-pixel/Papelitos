using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Papelitos
{
    internal sealed class Note : Control
    {
        internal readonly NoteData Data;
        internal readonly IntPtr Host;
        internal readonly Editor Edit;
        internal readonly Dictionary<Tool,Glyph> Buttons = new();
        internal readonly Glyph LockButton=new(Tool.Lock,"Bloquear pegatina") { Visible=false };
        internal Action<Note> AddNote, RemoveNote;
        internal Action Changed, Flush;
        internal Action<ContextMenuStrip> CommonMenu;
        private readonly ToolTip tips = new() { ShowAlways=true, InitialDelay=450, ReshowDelay=90 };
        private readonly Label hint;
        private readonly float scale;
        private ContextMenuStrip popup;
        private bool loading=true, moving, resizing;
        private Rectangle initial;
        private Point origin;
        private int U(float n) => (int)Math.Round(n*scale);
        private Size MinBox => new(U(264),U(174));
        private bool EditorReady => !loading && !IsDisposed && !Disposing && Edit != null &&
            Edit.IsHandleCreated && Desktop.IsWindow(Edit.Handle);

        protected override CreateParams CreateParams
        {
            get {
                var p=base.CreateParams;
                p.Parent=Host;
                p.Style=(p.Style & ~unchecked((int)0x80000000)) | 0x40000000 | 0x04000000 | 0x02000000;
                p.ExStyle |= 4; // WS_EX_NOPARENTNOTIFY
                return p;
            }
        }
        internal Note(IntPtr host, NoteData data)
        {
            Host=host;
            Data=data;
            scale=Desktop.Scale(host);
            AccessibleName="Pegatina de escritorio";
            SetStyle(ControlStyles.Selectable,false);
            DoubleBuffered=true;
            ResizeRedraw=true;
            TabStop=false;
            BackColor=Art.Papers[Data.Paper];
            Data.Bounds=Desktop.Fit(Data.Bounds,MinBox);
            Size=Data.Bounds.Size;

            Edit = new Editor(scale) { BackColor=BackColor };
            hint = new Label {
                AutoSize=false, Text="Escribí acá…", BackColor=BackColor, ForeColor=Color.FromArgb(105,100,89),
                Cursor=Cursors.IBeam, Font=Edit.Font, TextAlign=ContentAlignment.TopLeft, TabStop=false
            };
            hint.MouseDown += (_,e)=> { Raise(); FocusText(); };
            Controls.Add(Edit);
            Controls.Add(hint);
            hint.BringToFront();
            Make(Tool.New,"Nueva pegatina  (Ctrl+N)",()=>AddNote?.Invoke(this));
            Make(Tool.More,"Más opciones",Options);
            Make(Tool.TypeStyle,"Fuente y tamaño  (Ctrl+T)",ChooseType);
            Make(Tool.Bold,"Negrita  (Ctrl+B)",()=>Edit.Toggle(Editor.Bold));
            Make(Tool.Italic,"Cursiva  (Ctrl+I)",()=>Edit.Toggle(Editor.Italic));
            Make(Tool.Underline,"Subrayado  (Ctrl+U)",()=>Edit.Toggle(Editor.Underline));
            Make(Tool.Bullets,"Viñetas  (Ctrl+Mayús+L)",Edit.ToggleList);
            Make(Tool.Align,"Alineación del texto",AlignmentMenu);
            Make(Tool.Ink,"Color del texto  (Ctrl+Mayús+C)",()=>Palette(false));
            Make(Tool.Paper,"Color del papel",()=>Palette(true));
            Controls.Add(LockButton);
            LockButton.BringToFront();
            LockButton.MouseDown+=(_,__)=>Raise();
            LockButton.MouseClick+=(_,e)=> {
                if(e.Button!=MouseButtons.Left) return;
                ToggleLock();
                if(!Data.Locked) FocusText();
            };
            TrackPointer(this);
            foreach(Control part in Controls) TrackPointer(part);
            Edit.VisualChange=RefreshTools;
            Edit.NewNote=()=>AddNote?.Invoke(this);
            Edit.SaveNow=()=> { CaptureText(); Flush?.Invoke(); };
            Edit.ShowInk=()=>Palette(false);
            Edit.ChooseType=ChooseType;
            Edit.ToggleLock=ToggleLock;
            Edit.ClosePalette=()=>popup?.Close();
            Edit.OpenEditMenu=EditMenu;
            Edit.TextChanged += (_,__)=> { if(EditorReady) { CaptureText(); RefreshTools(); } };
            Edit.GotFocus += (_,__)=> { if (EditorReady) { Raise(); RefreshTools(); } };
            Edit.LostFocus += (_,__)=> { if(EditorReady) { RefreshTools(); Flush?.Invoke(); } };
            Edit.MouseDown += (_,__)=>Raise();
            Edit.KeyUp += (_,__)=>RefreshTools();
            Edit.MouseUp += (_,__)=>RefreshTools();
            Edit.ContentsResized += (_,__)=> { if(EditorReady) RefreshTools(); };
            Arrange();
        }
        private void TrackPointer(Control part)
        {
            part.MouseEnter+=(_,__)=>RefreshHover();
            part.MouseLeave+=(_,__)=>RefreshHover();
            part.MouseMove+=(_,__)=> { if(!LockButton.Visible) RefreshHover(); };
        }
        internal void RefreshHover()
        {
            if (!EditorReady) return;
            var p=Cursor.Position;
            bool inside=ClientRectangle.Contains(PointToClient(p));
            if (inside) {
                IntPtr hit=Desktop.WindowFromPoint(p);
                inside=hit==Handle || Desktop.IsChild(Handle,hit);
            }
            if (LockButton.Visible!=inside) {
                LockButton.Visible=inside;
                if(inside) LockButton.BringToFront();
                else Edit.Invalidate();
            }
        }
        internal void Attach()
        {
            CreateControl();
            if (Desktop.GetParent(Handle)!=Host) throw new InvalidOperationException("No se pudo anclar la pegatina al escritorio.");
            if (!string.IsNullOrEmpty(Data.Rtf)) Edit.Rtf=Data.Rtf;
            Edit.ClearUndo();
            Edit.Select(0,0);
            Edit.ScrollToCaret();
            ApplyLock();
            loading=false;
            Place(Data.Bounds,true);
            RefreshTools();
            RefreshHover();
        }
        internal void CaptureText()
        {
            if (!EditorReady || Data.Locked) return;
            string rtf=Edit.Rtf;
            if (Data.Rtf!=rtf) { Data.Rtf=rtf; Changed?.Invoke(); }
        }
        private void RefreshTools()
        {
            if (!EditorReady) return;
            int state=Edit.Effects;
            Buttons[Tool.Bold].Active=(state & Editor.Bold)!=0;
            Buttons[Tool.Italic].Active=(state & Editor.Italic)!=0;
            Buttons[Tool.Underline].Active=(state & Editor.Underline)!=0;
            Buttons[Tool.Bullets].Active=Edit.SelectionBullet;
            Buttons[Tool.Align].Alignment=Edit.ParagraphAlignment;
            Buttons[Tool.Ink].Sample=Edit.SelectionColor;
            hint.Visible=!Data.Locked && Edit.TextLength==0 && !Edit.Focused && !Edit.SelectionBullet;
        }
        private void Make(Tool key,string tip,Action click)
        {
            var button = new Glyph(key,tip);
            Buttons.Add(key,button);
            Controls.Add(button);
            button.MouseDown+=(_,__)=>Raise();
            button.MouseClick+=(_,e)=> {
                if(Data.Locked || e.Button!=MouseButtons.Left) return;
                if (key!=Tool.More && key!=Tool.New) FocusText();
                click();
            };
            tips.SetToolTip(button,tip);
        }
        internal void FocusText()
        {
            if (EditorReady) Desktop.SetFocus(Edit.Handle);
        }
        internal void Raise()
        {
            if (!IsDisposed && IsHandleCreated) Desktop.Raise(Handle);
        }
        internal void Place(Rectangle r, bool raise)
        {
            var fitted=Desktop.Fit(r,MinBox);
            if (Desktop.Position(Handle,Host,fitted,raise) && Data.Bounds!=fitted) {
                Data.Bounds=fitted;
                Changed?.Invoke();
            }
        }
        private int ButtonStep => Math.Min(U(36),(Width-U(56))/8);
        private int Divider => U(14)+ButtonStep*4;
        private void Arrange()
        {
            if(Edit==null || !Buttons.ContainsKey(Tool.Paper)) return;
            int w=Width,h=Height;
            foreach(var button in Buttons.Values) button.Visible=!Data.Locked;
            Edit.SetBounds(U(16),Data.Locked?U(14):U(52),Math.Max(1,w-U(30)),
                Math.Max(1,h-U(Data.Locked?28:108)));
            hint.SetBounds(U(13),U(52),Math.Max(1,w-U(32)),U(32));
            Buttons[Tool.New].SetBounds(U(6),U(4),U(34),U(32));
            Buttons[Tool.More].SetBounds(w-U(74),U(4),U(34),U(32));
            LockButton.SetBounds(w-U(37),U(4),U(32),U(32));
            int row=h-U(38), step=ButtonStep;
            Buttons[Tool.TypeStyle].SetBounds(U(4),row,step+U(6),U(32));
            Buttons[Tool.Bold].SetBounds(U(10)+step,row,step,U(32));
            Buttons[Tool.Italic].SetBounds(U(10)+step*2,row,step,U(32));
            Buttons[Tool.Underline].SetBounds(U(10)+step*3,row,step,U(32));
            Buttons[Tool.Bullets].SetBounds(Divider+U(4),row,step,U(32));
            Buttons[Tool.Align].SetBounds(Divider+U(4)+step,row,step+U(8),U(32));
            Buttons[Tool.Ink].SetBounds(Divider+U(12)+step*2,row,step+U(8),U(32));
            Buttons[Tool.Paper].SetBounds(w-U(22)-step,row,step,U(32));
            using var path=Art.Rounded(new RectangleF(0,0,w,h),U(8));
            var old=Region;
            Region=new Region(path);
            old?.Dispose();
        }
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            Arrange();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g=e.Graphics;
            int w=Width,h=Height;
            if (w<20 || h<20) return;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using (var rim = new Pen(Color.FromArgb(65,Art.Ink),scale))
            using (var path=Art.Rounded(new RectangleF(.5f,.5f,w-1,h-1),U(8))) g.DrawPath(rim,path);
            if(Data.Locked) return;
            using (var tint = new SolidBrush(Color.FromArgb(15,124,77,8)))
                g.FillRectangle(tint,0,0,w,U(40));
            using (var edge = new Pen(Color.FromArgb(35,Art.Ink))) {
                g.DrawLine(edge,U(12),h-U(44),w-U(12),h-U(44));
                g.DrawLine(edge,Divider,h-U(31),Divider,h-U(13));
            }
            using var line=Art.Stroke(Color.FromArgb(135,Art.Ink),1.4f*scale);
            for(int i=0;i<2;i++) g.DrawLine(line,w-U(6),h-U(11+i*5),w-U(11+i*5),h-U(6));
        }
        private void ApplyLock()
        {
            Edit.ReadOnly=Data.Locked;
            LockButton.Active=Data.Locked;
            LockButton.AccessibleName=Data.Locked?"Desbloquear pegatina":"Bloquear pegatina";
            tips.SetToolTip(LockButton,LockButton.AccessibleName+"  (Ctrl+L)");
            tips.SetToolTip(this,Data.Locked?null:"Arrastrá la parte superior para mover la pegatina.");
        }
        internal void ToggleLock()
        {
            if (!EditorReady) return;
            FinishDrag();
            if(!Data.Locked) CaptureText();
            Data.Locked=!Data.Locked;
            Cursor=Cursors.Default;
            ApplyLock();
            Arrange();
            RefreshTools();
            RefreshHover();
            Invalidate(true);
            Changed?.Invoke();
            Flush?.Invoke();
        }
        private bool Grip(Point p) => p.X>=Width-U(22) && p.Y>=Height-U(24);
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Raise();
            if(e.Button!=MouseButtons.Left) return;
            if (!Data.Locked && (Grip(e.Location) || e.Y<U(40))) {
                origin=Cursor.Position;
                initial=Data.Bounds;
                resizing=Grip(e.Location);
                moving=!resizing;
                Capture=true;
            } else FocusText();
        }
        protected override void WndProc(ref Message m)
        {
            if(m.Msg==0x007B && EditorReady) {
                if(Data.Locked) EditMenu(Cursor.Position);
                else Options();
                return;
            }
            base.WndProc(ref m);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!moving && !resizing) {
                Cursor=Data.Locked?Cursors.Default:Grip(e.Location)?Cursors.SizeNWSE:e.Y<U(40)?Cursors.SizeAll:Cursors.Default;
                return;
            }
            Point p=Cursor.Position;
            Rectangle box=initial;
            if (moving) {
                box.Offset(p.X-origin.X,p.Y-origin.Y);
                // Clamp only on release so the note can cross monitor boundaries.
                Desktop.Position(Handle,Host,box,false);
                Data.Bounds=box;
            } else {
                Rectangle a=Screen.FromRectangle(initial).WorkingArea;
                box.Width=Math.Min(a.Right-initial.X,initial.Width+p.X-origin.X);
                box.Height=Math.Min(a.Bottom-initial.Y,initial.Height+p.Y-origin.Y);
                Place(box,false);
            }
        }
        protected override void OnMouseUp(MouseEventArgs e) { FinishDrag(); base.OnMouseUp(e); }
        protected override void OnMouseCaptureChanged(EventArgs e) {
            if (!Capture) FinishDrag();
            base.OnMouseCaptureChanged(e);
        }
        private void FinishDrag()
        {
            if(!moving && !resizing) return;
            moving=resizing=false;
            Capture=false;
            if (EditorReady) { Place(Data.Bounds,false); Changed?.Invoke(); }
        }
        internal void Refit() { if (!moving && !resizing) Place(Data.Bounds,false); }

        private ContextMenuStrip MenuForNote()
        {
            popup?.Dispose();
            popup=new ContextMenuStrip { ShowImageMargin=true };
            return popup;
        }
        private void ShowAt(ContextMenuStrip menu, Tool tool, bool up)
        {
            var b=Buttons[tool];
            var p=b.PointToScreen(new Point(b.Width/2,up?-U(3):b.Height+U(3)));
            menu.Show(p,up ? ToolStripDropDownDirection.AboveLeft:ToolStripDropDownDirection.BelowLeft);
        }
        private void Options()
        {
            if (Data.Locked) { EditMenu(Cursor.Position); return; }
            var m=MenuForNote();
            m.Items.Add("Nueva pegatina",null,(_,__)=>AddNote?.Invoke(this));
            m.Items.Add(LockItem());
            m.Items.Add("Eliminar esta pegatina…",null,(_,__)=>BeginInvoke(new Action(()=>RemoveNote?.Invoke(this))));
            CommonMenu?.Invoke(m);
            ShowAt(m,Tool.More,false);
        }
        private ToolStripMenuItem LockItem()
        {
            var item=new ToolStripMenuItem(Data.Locked?"Desbloquear pegatina":"Bloquear pegatina") {
                ShortcutKeyDisplayString="Ctrl+L"
            };
            item.Click+=(_,__)=>ToggleLock();
            return item;
        }
        private static Bitmap Swatch(Color c,int size)
        {
            var image=new Bitmap(size,size);
            using var g=Graphics.FromImage(image);
            using var b=new SolidBrush(c);
            using var p=new Pen(Color.FromArgb(80,Art.Ink));
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.FillEllipse(b,1,1,size-3,size-3);
            g.DrawEllipse(p,1,1,size-3,size-3);
            return image;
        }
        internal void ChangePaper(int index)
        {
            if (Data.Locked) return;
            Data.Paper=index;
            Edit.BackColor=hint.BackColor=BackColor=Art.Papers[index];
            Invalidate(true);
            Changed?.Invoke();
        }
        private void Palette(bool paper)
        {
            if(Data.Locked) return;
            var m=MenuForNote();
            var colors=paper ? Art.Papers : Art.Inks;
            var names=paper ? Art.PaperNames : Art.InkNames;
            m.Items.Add(paper ? "Color del papel":"Color del texto").Enabled=false;
            m.Items.Add(new ToolStripSeparator());
            for(int i=0;i<colors.Length;i++) {
                int index=i;
                Color c=colors[i];
                var icon=Swatch(c,U(18));
                bool chosen=paper ? Data.Paper==index : Edit.SelectionColor.ToArgb()==c.ToArgb();
                m.Items.Add(names[i]+(chosen?"   ✓":""),icon,(_,__)=> {
                    FocusText();
                    if(paper) ChangePaper(index); else Edit.SetInk(c);
                });
                m.Disposed+=(_,__)=>icon.Dispose();
            }
            if (!paper) {
                m.Items.Add(new ToolStripSeparator());
                m.Items.Add("Otro color…",null,(_,__)=>BeginInvoke(new Action(ChooseColor)));
            }
            ShowAt(m,paper?Tool.Paper:Tool.Ink,true);
        }
        private void ChooseColor()
        {
            using var dlg=new ColorDialog { FullOpen=true, AnyColor=true, Color=Edit.SelectionColor };
            using var owner=new DialogAnchor(Data.Bounds);
            if (dlg.ShowDialog(owner)==DialogResult.OK && EditorReady) Edit.SetInk(dlg.Color);
            FocusText();
        }
        private void AddAlignmentChoices(ToolStripItemCollection items)
        {
            var current=Edit.ParagraphAlignment;
            void Add(string text,HorizontalAlignment value,string shortcut) {
                var item=new ToolStripMenuItem(text) {
                    Checked=current==value, ShortcutKeyDisplayString=shortcut
                };
                item.Click+=(_,__)=> {
                    if (!EditorReady || Data.Locked) return;
                    FocusText();
                    Edit.AlignParagraphs(value);
                };
                items.Add(item);
            }
            Add("Alinear a la izquierda",HorizontalAlignment.Left,"Ctrl+1");
            Add("Centrar",HorizontalAlignment.Center,"Ctrl+2");
            Add("Alinear a la derecha",HorizontalAlignment.Right,"Ctrl+3");
        }
        private void AlignmentMenu()
        {
            if(Data.Locked) return;
            var menu=MenuForNote();
            AddAlignmentChoices(menu.Items);
            ShowAt(menu,Tool.Align,true);
        }
        private void ChooseType()
        {
            if (!EditorReady || Data.Locked) return;
            Edit.GetTypeStyle(out string face,out float? size);
            using var dlg=new TypePicker(Data.Bounds,BackColor,face,size,scale);
            using var owner=new DialogAnchor(Data.Bounds);
            var result=dlg.ShowDialog(owner);
            owner.Hide();
            if(!EditorReady || Data.Locked) return;
            FocusText();
            if(result==DialogResult.OK) Edit.SetTypeStyle(dlg.ChosenFace,dlg.ChosenSize);
        }
        private void EditMenu(Point point)
        {
            var m=MenuForNote();
            m.Items.Add(LockItem());
            if(!Data.Locked) {
                var fontItem=new ToolStripMenuItem("Fuente y tamaño…") { ShortcutKeyDisplayString="Ctrl+T" };
                fontItem.Click+=(_,__)=>BeginInvoke(new Action(ChooseType));
                m.Items.Add(fontItem);
                var align=new ToolStripMenuItem("Alineación del texto");
                AddAlignmentChoices(align.DropDownItems);
                m.Items.Add(align);
                m.Items.Add(new ToolStripSeparator());
                m.Items.Add("Deshacer",null,(_,__)=>Edit.Undo()).Enabled=Edit.CanUndo;
                m.Items.Add("Rehacer",null,(_,__)=>Edit.Redo()).Enabled=Edit.CanRedo;
            }
            m.Items.Add(new ToolStripSeparator());
            if(!Data.Locked) m.Items.Add("Cortar",null,(_,__)=>Edit.Cut()).Enabled=Edit.SelectionLength>0;
            m.Items.Add("Copiar",null,(_,__)=>Edit.Copy()).Enabled=Edit.SelectionLength>0;
            if(!Data.Locked) m.Items.Add("Pegar",null,(_,__)=>Edit.Paste());
            m.Items.Add("Seleccionar todo",null,(_,__)=>Edit.SelectAll());
            m.Show(point);
        }
        protected override void Dispose(bool disposing)
        {
            loading=true;
            if (disposing) { tips.Dispose(); popup?.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // Keep modal dialogs independent from Explorer's top-level window.
    internal sealed class DialogAnchor : Form
    {
        internal DialogAnchor(Rectangle near)
        {
            FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual;
            Bounds=near;
            Opacity=0;
            Show();
        }
    }
}
