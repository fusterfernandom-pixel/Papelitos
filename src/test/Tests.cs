using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Linq;
using System.Diagnostics;

namespace Papelitos
{
    internal static class Tests
    {
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] static extern bool IsChild(IntPtr parent,IntPtr child);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder text,int size);
        private static string Class(IntPtr hwnd) {
            var sb=new System.Text.StringBuilder(150);
            GetClassName(hwnd,sb,sb.Capacity);
            return sb.ToString();
        }
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool PostMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
        private static void TypeText(Editor editor,string text)
        {
            foreach (char ch in text)
                PostMessage(editor.Handle,0x0102,(IntPtr)(int)ch,(IntPtr)1);
            Pump(120);
        }
        private static void Check(bool ok,string title)
        {
            if(!ok) throw new Exception(title);
            Console.WriteLine("OK  "+title);
        }
        private static void Pump(int ms)
        {
            var timer=Stopwatch.StartNew();
            while(timer.ElapsedMilliseconds<ms) { Application.DoEvents(); Thread.Sleep(10); }
        }
        private static bool Exposed(Note n)
        {
            Rectangle r=Desktop.BoundsOf(n.Handle);
            var center=WindowFromPoint(new Point(r.X+r.Width/2,r.Y+r.Height/2));
            Console.WriteLine("Área {0} | Visibilidad {1} | Ventana {2} | Clase {3} | Primer plano {4}",
               r,Desktop.IsWindowVisible(n.Handle),Desktop.IsIconic(n.Handle),Class(center),Class(GetForegroundWindow()));
            return Desktop.IsWindowVisible(n.Handle) && !Desktop.IsIconic(n.Handle) &&
                (center==n.Handle || IsChild(n.Handle,center));
        }
        private static void Click(Note n,Tool tool)
        {
            var c=tool==Tool.Lock ? n.LockButton : n.Buttons[tool];
            var xy=(IntPtr)(((c.Height/2)<<16) | (c.Width/2));
            var mid=c.PointToScreen(new Point(c.Width/2,c.Height/2));
            Console.WriteLine("Prueba de {0}, botón visible en {1} = {2}",tool,mid,WindowFromPoint(mid)==c.Handle);
            Desktop.SendMessage(c.Handle,0x201,(IntPtr)1,xy);
            Desktop.SendMessage(c.Handle,0x202,IntPtr.Zero,xy);
            Pump(40);
        }
        private static void Sample(Note n)
        {
            var ed=n.Edit;
            ed.Text="Para hoy\nLlamar a Julián\nRevisar el presupuesto\nReservar la sala";
            ed.SelectAll();
            ed.AlignParagraphs(HorizontalAlignment.Left);
            ed.Select(0,8);
            ed.Toggle(Editor.Bold);
            ed.SetTypeStyle("Georgia",19f);
            ed.AlignParagraphs(HorizontalAlignment.Center);
            ed.Select(9,ed.TextLength-9);
            ed.ToggleList();
            ed.Select(ed.Text.IndexOf("Julián"),6);
            ed.SetInk(Art.Inks[1]);
            ed.Toggle(Editor.Italic);
            ed.Select(ed.Text.IndexOf("presupuesto"),11);
            ed.Toggle(Editor.Underline);
            ed.SetInk(Art.Inks[6]);
            ed.Select(ed.TextLength,0);
        }
        private static void Picture(Note n,string filename)
        {
            Pump(100);
            using var b=new Bitmap(n.Width,n.Height);
            n.DrawToBitmap(b,n.ClientRectangle);
            b.Save(filename);
        }
        private static void HoverPicture(Note n,string filename)
        {
            Pump(80);
            var button=n.LockButton;
            var rect=button.RectangleToScreen(button.ClientRectangle);
            // Inspect only our test button, never the surrounding desktop.
            foreach(int x in new[]{1,rect.Width/2,rect.Width-2})
                foreach(int y in new[]{1,rect.Height/2,rect.Height-2})
                    if(WindowFromPoint(new Point(rect.Left+x,rect.Top+y))!=button.Handle)
                        throw new Exception("El candado no está por encima del texto.");
            using var actual=new Bitmap(rect.Width,rect.Height);
            using(var g=Graphics.FromImage(actual))
                g.CopyFromScreen(rect.Location,Point.Empty,rect.Size);
            actual.Save(Path.ChangeExtension(filename,"boton.png"));
            int dark=0;
            for(int x=0;x<rect.Width;x++) for(int y=rect.Height/2;y<rect.Height;y++)
                if(actual.GetPixel(x,y).GetBrightness()<.48f) dark++;
            Console.WriteLine("Píxeles oscuros de la mitad inferior del candado en pantalla: "+dark);
            Check(dark>25,"Cuerpo del candado visible por encima del papel");
            using var frame=new Bitmap(n.Width,n.Height);
            n.DrawToBitmap(frame,n.ClientRectangle);
            // DrawToBitmap prints overlapping children in reverse order. Keep the real button on top.
            using(var g=Graphics.FromImage(frame)) g.DrawImageUnscaled(actual,button.Location);
            frame.Save(filename);
        }
        private static void SetUsingPicker(Note n,string name,string size,string dir)
        {
            bool invoked=false, applied=false;
            using var timer=new System.Windows.Forms.Timer { Interval=120 };
            timer.Tick+=(_,__)=> {
                var dlg=Application.OpenForms.OfType<TypePicker>().FirstOrDefault();
                if(dlg==null || !dlg.Visible) return;
                timer.Stop();
                invoked=true;
                var names=(ComboBox)dlg.Controls["families"];
                var sizes=(ComboBox)dlg.Controls["sizes"];
                var apply=(Button)dlg.Controls["apply"];
                Console.WriteLine("Selector: {0} fuentes, valor inicial {1} / {2}",names.Items.Count,names.Text,sizes.Text);
                string previous=sizes.Text;
                sizes.Text="0";
                bool valid=!apply.Enabled;
                sizes.Text=size??previous;
                if(name!=null) names.Text=name;
                if(dir!=null) {
                    using var bmp=new Bitmap(dlg.Width,dlg.Height);
                    dlg.DrawToBitmap(bmp,new Rectangle(0,0,dlg.Width,dlg.Height));
                    bmp.Save(Path.Combine(dir,"selector.png"));
                }
                if (valid && apply.Enabled) { applied=true; apply.PerformClick(); }
                else dlg.Close();
            };
            timer.Start();
            Click(n,Tool.TypeStyle);
            Check(invoked && applied,"Diálogo Aa, validación y aplicación");
        }
        private static void UnlockMenu(Note n, bool editor)
        {
            var p=n.PointToScreen(new Point(editor?48:6,editor?65:5));
            var pt=(IntPtr)((p.Y<<16) | (p.X&0xffff));
            Desktop.SendMessage(editor?n.Edit.Handle:n.Handle,0x7b,editor?n.Edit.Handle:n.Handle,pt);
            Pump(20);
            var field=typeof(Note).GetField("popup",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var menu=(ContextMenuStrip)field.GetValue(n);
            Check(menu.Visible && menu.Items[0].Text=="Desbloquear pegatina","Clic derecho para desbloquear");
            Check(menu.Items.OfType<ToolStripMenuItem>().Select(i=>i.Text)
                .SequenceEqual(new[]{"Desbloquear pegatina","Copiar","Seleccionar todo"}),"Menú de solo lectura");
            menu.Items[0].PerformClick();
            menu.Close();
            Pump(30);
            Check(!n.Data.Locked && !n.Edit.ReadOnly && n.Buttons.Values.All(b=>b.Visible),"Se recuperan ambas barras y la edición al desbloquear");
        }
        private static void CheckLocked(Note note)
        {
            Check(note.Data.Locked && note.Edit.ReadOnly && note.Buttons.Values.All(c=>!c.Visible) &&
                  !note.Controls.OfType<Label>().Single().Visible &&
                  note.Edit.Top<30 && note.Height-note.Edit.Bottom<30,"Bloqueada, sin barras y con texto de solo lectura");
        }
        private static bool Command(Editor ed, Keys keys)
        {
            var method=typeof(Editor).GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var message=Message.Create(ed.Handle,0x100,(IntPtr)(keys & Keys.KeyCode),(IntPtr)1);
            return (bool)method.Invoke(ed,new object[]{message,keys});
        }
        private static void AlignByMenu(Note n, HorizontalAlignment value,string dir=null)
        {
            var order=new[]{HorizontalAlignment.Left,HorizontalAlignment.Center,HorizontalAlignment.Right};
            var ed=n.Edit;
            var before=ed.ParagraphAlignment;
            int start=ed.SelectionStart, length=ed.SelectionLength;
            Click(n,Tool.Align);
            var field=typeof(Note).GetField("popup",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var menu=(ContextMenuStrip)field.GetValue(n);
            Check(menu!=null && menu.Visible && menu.Items.Count==3,"Menú con tres opciones de alineación");
            for(int i=0;i<3;i++)
                Check(((ToolStripMenuItem)menu.Items[i]).Checked==(order[i]==before),"Indicador de "+menu.Items[i].Text);
            if (dir!=null) {
                using var b=new Bitmap(menu.Width,menu.Height);
                menu.DrawToBitmap(b,menu.ClientRectangle);
                b.Save(Path.Combine(dir,"alineacion.png"));
            }
            menu.Items[Array.IndexOf(order,value)].PerformClick();
            menu.Close();
            Pump(40);
            Check(ed.SelectionStart==start && ed.SelectionLength==length && ed.SelectionAlignment==value &&
                  ed.ParagraphAlignment==value && n.Buttons[Tool.Align].Alignment==value,
                  "Alineación "+value+" sin perder la selección");
        }
        private static void CheckReadOnly(Note n)
        {
            var ed=n.Edit;
            CheckLocked(n);
            string before=ed.Rtf, text=ed.Text, saved=n.Data.Rtf;
            int start=ed.SelectionStart, count=ed.SelectionLength;
            n.FocusText();
            Command(ed,Keys.Control|Keys.A);
            Check(text.Length>0 && ed.SelectedText==text,"Texto seleccionable al bloquear");
            TypeText(ed,"x");
            Desktop.SendMessage(ed.Handle,0x100,(IntPtr)Keys.Delete,(IntPtr)1);
            foreach(int msg in new[]{0x0300,0x0302,0x0303,0x0304,0x00C7,0x0454})
                Desktop.SendMessage(ed.Handle,msg,IntPtr.Zero,IntPtr.Zero);
            foreach(var key in new[]{Keys.B,Keys.I,Keys.U,Keys.T,Keys.Shift|Keys.L,Keys.Shift|Keys.C,Keys.V,Keys.X,Keys.Z,Keys.Y})
                if(!Command(ed,Keys.Control|key)) throw new Exception("Atajo sin bloquear: "+key);
            ed.Toggle(Editor.Bold);
            ed.ToggleList();
            ed.SetTypeStyle("Arial",22f);
            ed.SetInk(Color.Red);
            foreach(var key in new[]{Keys.D1,Keys.D2,Keys.D3}) {
                Check(Command(ed,Keys.Control|key) && ed.Rtf==before,"Alineación protegida con "+key);
            }
            ed.AlignParagraphs(HorizontalAlignment.Right);
            ed.Select(start,count);
            Check(ed.Text==text && ed.Rtf==before && saved==n.Data.Rtf,"Escribir, borrar, cortar, pegar, deshacer y cambiar formato no alteran la nota");
        }
        private static void CheckHover(Note n,string dir)
        {
            Point saved=Cursor.Position;
            Point outside=n.PointToScreen(new Point(-10,n.Height/2));
            Point body=n.PointToScreen(new Point(n.Width/2,n.Height/2));
            Point button=n.PointToScreen(new Point(n.LockButton.Left+16,n.LockButton.Top+16));
            try {
                Cursor.Position=outside;
                Pump(90);
                if(Cursor.Position!=outside && Desktop.GetShellWindow()==IntPtr.Zero) {
                    Console.WriteLine("Sin puntero en la sesión aislada. Probar con --programa.");
                    return;
                }
                Check(!n.LockButton.Visible,"Candado oculto al salir");
                Cursor.Position=body;
                Pump(100);
                Check(n.LockButton.Visible && n.LockButton.AccessibleName=="Bloquear pegatina","Candado abierto al entrar sobre el texto");
                HoverPicture(n,Path.Combine(dir,"abierto.png"));
                Cursor.Position=button;
                Pump(80);
                Check(WindowFromPoint(button)==n.LockButton.Handle,"El candado recibe el clic tras atravesar la nota");
                Click(n,Tool.Lock);
                CheckLocked(n);
                Check(n.LockButton.Visible && n.LockButton.AccessibleName=="Desbloquear pegatina","Candado cerrado tras bloquear");
                Cursor.Position=outside;
                Pump(100);
                Check(!n.LockButton.Visible,"El candado se oculta sin mostrar las barras");
                Cursor.Position=body;
                Pump(100);
                Check(n.LockButton.Visible && WindowFromPoint(button)==n.LockButton.Handle,"Al volver sobre el papel bloqueado solo aparece el candado");
                HoverPicture(n,Path.Combine(dir,"cerrado.png"));
                Cursor.Position=button;
                Pump(70);
                Click(n,Tool.Lock);
                Check(!n.Edit.ReadOnly && !n.Data.Locked && n.Buttons.Values.All(b=>b.Visible),
                    "El candado abierto habilita la edición y las barras");
                Cursor.Position=outside;
                Pump(80);
                Check(!n.LockButton.Visible,"El candado se oculta también en modo editable");
            } finally { Cursor.Position=saved; Pump(50); }
        }
        private static void ShellTest()
        {
            IntPtr host=Desktop.View();
            Check(host!=IntPtr.Zero,"Vista de escritorio disponible");
            Desktop.MatchDpi(host);
            var target=Board.NextBox(Screen.PrimaryScreen.WorkingArea,Desktop.Scale(host),Array.Empty<Rectangle>());
            using var n=new Note(host,new NoteData { Bounds=target });
            n.Attach();
            Sample(n);
            Pump(220);
            Check(Desktop.GetParent(n.Handle)==host,"Anclaje real en SHELLDLL_DefView");
            Check(Desktop.BoundsOf(n.Handle)==target,"Posición inicial "+Desktop.BoundsOf(n.Handle));
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            bool toggled=false;
            try {
                if (!Exposed(n)) {
                    shell.ToggleDesktop();
                    toggled=true;
                    Pump(950);
                    Console.WriteLine("Se activó Mostrar escritorio.");
                } else Console.WriteLine("Escritorio ya en primer plano.");
                Check(Exposed(n),"La nota está por encima de los iconos y recibe clics en Mostrar escritorio");
                n.ToggleLock();
                CheckLocked(n);
                Check(Exposed(n),"Sigue visible con bloqueo");
                Check(Desktop.GetParent(n.Handle)==host && Desktop.BoundsOf(n.Handle)==target,"Sigue anclada en la posición original");
                if (Screen.AllScreens.Length>1) {
                    var other=Screen.AllScreens.First(s=>!s.Primary);
                    var alt=Board.NextBox(other.WorkingArea,Desktop.Scale(host),Array.Empty<Rectangle>());
                    n.Place(alt,true);
                    Pump(100);
                    Check(Exposed(n) && Desktop.BoundsOf(n.Handle)==alt,"Segunda pantalla "+alt);
                    n.Place(target,true);
                }
            } finally {
                if(toggled) { shell.ToggleDesktop(); Pump(700); }
                Marshal.FinalReleaseComObject(shell);
            }
            Check(Desktop.GetParent(n.Handle)==host && !Desktop.IsIconic(n.Handle) && Desktop.BoundsOf(n.Handle)==target,
                "Sigue anclada tras restaurar las ventanas");
        }
        private static void BoardTest(string dir)
        {
            var host=Desktop.View();
            Check(host!=IntPtr.Zero,"Vista de escritorio disponible");
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            bool toggled=false;
            try {
                ExerciseBoard(dir,()=>{
                    shell.ToggleDesktop();
                    toggled=true;
                    Console.WriteLine("Mostrar escritorio");
                    Pump(900);
                });
            } finally {
                if(toggled) { shell.ToggleDesktop(); Pump(600); }
                Marshal.FinalReleaseComObject(shell);
            }
        }
        private static void ExerciseBoard(string dir,Action expose)
        {
            Check(Desktop.View()!=IntPtr.Zero,"Escritorio disponible");
            var storage=new Storage(dir);
            using var signal=new EventWaitHandle(false,EventResetMode.AutoReset);
            using(var board=new Board(new List<NoteData>(),storage,signal,false,true)) {
                Pump(120);
                Check(board.OpenNotes.Count==1,"Primera nota al abrir el programa");
                var note=board.OpenNotes[0];
                if (!Exposed(note)) expose();
                Check(Exposed(note),"Nota accesible después de Mostrar escritorio");
                Console.WriteLine("Indicador para escribir: "+note.Controls.OfType<Label>().Single().Visible);
                Picture(note,Path.Combine(dir,"ventana.png"));
                var ed=note.Edit;
                note.FocusText();
                Pump(80);
                Check(ed.Focused,"Foco en el editor anclado");
                TypeText(ed,"Notas de prueba");
                Check(ed.Text=="Notas de prueba","Escritura real por mensajes WM_CHAR");
                ed.Select(0,5);
                Click(note,Tool.Bold);
                Console.WriteLine("Negrita: {0}. Selección: {1}.",ed.Effects,ed.SelectedText);
                Check((ed.Effects&1)!=0,"Formato en la pegatina anclada");
                SetUsingPicker(note,"Georgia","18",null);
                ed.GetTypeStyle(out var face,out var points);
                Check(face=="Georgia" && points==18f,"Fuente y tamaño en el escritorio real");
                AlignByMenu(note,HorizontalAlignment.Center);
                Click(note,Tool.More);
                var field=typeof(Note).GetField("popup",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                var m=(ContextMenuStrip)field.GetValue(note);
                Check(m!=null && m.Visible,"Menú de la pegatina");
                m.Items[1].PerformClick();
                m.Close();
                CheckReadOnly(note);
                UnlockMenu(note,true);
                ed.Select(ed.TextLength,0);
                CheckHover(note,dir);
                Click(note,Tool.New);
                Check(board.OpenNotes.Count==2,"Creación de una segunda nota");
                Check(board.OpenNotes[1].Edit.Focused,"Lista para escribir en la nota recién creada");
                note.ToggleLock();
                Pump(1200);
                var trayMenu=(ContextMenuStrip)typeof(Board).GetField("menu",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(board);
                for(int i=0;i<2;i++) {
                    trayMenu.Show(note.Data.Bounds.Location);
                    Check(trayMenu.Visible && trayMenu.Items.Count>3,"Menú del área de notificación");
                    trayMenu.Close();
                }
                Check(storage.Read(out _).Count==2,"Guardado automático de la aplicación");
                Check(Desktop.GetParent(note.Handle)==Desktop.View(),"Se conserva el anclaje al actualizar la aplicación");
            }
            Pump(80);
            using (var reopened=new Board(storage.Read(out _),storage,signal,false,true)) {
                Pump(80);
                var first=reopened.OpenNotes[0];
                Check(first.Edit.Text=="Notas de prueba" && first.Data.Locked,"Reapertura con texto y bloqueo");
                CheckReadOnly(first);
                first.Edit.Select(0,5);
                first.Edit.GetTypeStyle(out var family,out var pts);
                Check(family=="Georgia" && pts==18f,"Reapertura con fuente y tamaño");
                Check(first.Edit.ParagraphAlignment==HorizontalAlignment.Center,"Reapertura centrada");
                Check((first.Edit.Effects&1)==1,"Reapertura con formato");
            }
        }
        private static void LocalTest(string dir)
        {
            using var window=new Form { Width=740, Height=500, StartPosition=FormStartPosition.Manual, Left=110, Top=110 };
            window.Show();
            IntPtr parent=window.Handle;
            Pump(50);
            Rectangle target=new Rectangle(window.PointToScreen(new Point(40,42)),new Size(324,296));
            var data=new NoteData { Bounds=target };
            using var n=new Note(parent,data);
            n.Attach();
            Check(Desktop.GetParent(n.Handle)==parent,"Ventana hija");
            Check(Desktop.BoundsOf(n.Handle)==target,"Coordenadas de pantalla "+Desktop.BoundsOf(n.Handle));
            Picture(n,Path.Combine(dir,"vacia.png"));
            var ed=n.Edit;
            n.FocusText();
            Pump(70);
            Check(ed.Focused,"Foco del editor");
            AlignByMenu(n,HorizontalAlignment.Center,dir);
            TypeText(ed,"Título");
            Check(ed.ParagraphAlignment==HorizontalAlignment.Center,"Centrar antes de escribir");
            ed.Clear();
            Command(ed,Keys.Control|Keys.D1);
            Check(ed.ParagraphAlignment==HorizontalAlignment.Left,"Ctrl+1 alinea a la izquierda");
            n.ToggleLock();
            CheckLocked(n);
            UnlockMenu(n,false);
            ed.GetTypeStyle(out _,out var defaultSize);
            SetUsingPicker(n,"Verdana",null,null);
            ed.GetTypeStyle(out var firstFace,out var firstSize);
            Check(firstSize==defaultSize && firstFace=="Verdana","Cambiar solo la fuente con el tamaño predeterminado de Windows");
            SetUsingPicker(n,"Arial","17,5",dir);
            Click(n,Tool.Bold);
            ed.SetInk(Art.Inks[6]);
            TypeText(ed,"Texto de prueba");
            ed.Select(0,4);
            Check((ed.Effects&Editor.Bold)!=0 && ed.SelectionColor.ToArgb()==Art.Inks[6].ToArgb(),
                "Activación de negrita y color antes de escribir");
            ed.GetTypeStyle(out var font,out var size);
            Check(font=="Arial" && size==17.5f,"Fuente y tamaño antes de escribir");
            ed.Clear();
            ed.SetTypeStyle("Segoe UI",13f);
            if((ed.Effects&Editor.Bold)!=0) ed.Toggle(Editor.Bold);
            ed.SetInk(Art.Ink);
            ed.Text="Buenas tardes\nMañana: café, té y ñandú ☕";
            ed.Select(0,6);
            Click(n,Tool.Bold);
            Check((ed.Effects&Editor.Bold)!=0,"Botón de negrita");
            ed.Select(0,13);
            Click(n,Tool.Italic);
            Click(n,Tool.Underline);
            ed.SetInk(Art.Inks[1]);
            ed.Select(0,6);
            Check((ed.Effects&7)==7,"Negrita, cursiva y subrayado combinados");
            ed.Select(7,6);
            Check((ed.Effects&7)==6,"Selección mixta sin pérdida de formato");
            ed.Select(0,6);
            ed.SetTypeStyle("Georgia",18f);
            ed.Select(7,6);
            ed.SetTypeStyle("Arial",12f);
            ed.Select(0,13);
            SetUsingPicker(n,null,"16",null);
            ed.Select(0,6);
            ed.GetTypeStyle(out font,out size);
            Check(font=="Georgia" && size==16f && (ed.Effects&7)==7,"Cambiar solo tamaño preserva la primera fuente y sus estilos");
            ed.Select(7,6);
            ed.GetTypeStyle(out font,out size);
            Check(font=="Arial" && size==16f && (ed.Effects&7)==6,"Cambiar solo tamaño preserva la segunda fuente y sus estilos");
            ed.SetTypeStyle(null,11f);
            ed.Select(0,13);
            SetUsingPicker(n,"Verdana",null,null);
            ed.Select(0,6);
            ed.GetTypeStyle(out font,out size);
            Check(font=="Verdana" && size==16f && (ed.Effects&7)==7,"Cambiar solo fuente conserva el primer tamaño");
            ed.Select(7,6);
            ed.GetTypeStyle(out font,out size);
            Check(font=="Verdana" && size==11f && (ed.Effects&7)==6,"Cambiar solo fuente conserva el segundo tamaño");
            ed.Select(14,5);
            Click(n,Tool.Bullets);
            Check(ed.SelectionBullet,"Viñetas activadas");
            Click(n,Tool.Bullets);
            Check(!ed.SelectionBullet,"Viñetas desactivadas");
            Click(n,Tool.Bullets);
            ed.Select(2,0);
            AlignByMenu(n,HorizontalAlignment.Center);
            ed.Select(17,0);
            Check(ed.ParagraphAlignment==HorizontalAlignment.Left && ed.SelectionBullet,"El párrafo siguiente no cambia");
            AlignByMenu(n,HorizontalAlignment.Right);
            ed.SelectAll();
            Check(ed.ParagraphAlignment==null,"Detección de alineaciones mixtas");
            AlignByMenu(n,HorizontalAlignment.Left);
            Command(ed,Keys.Control|Keys.D2);
            Check(ed.ParagraphAlignment==HorizontalAlignment.Center,"Ctrl+2 centra varios párrafos");
            ed.Select(14,5);
            Command(ed,Keys.Control|Keys.D3);
            Check(ed.ParagraphAlignment==HorizontalAlignment.Right && ed.SelectionBullet,"Ctrl+3 alinea con viñetas a la derecha");
            ed.Select(0,6);
            Check(ed.ParagraphAlignment==HorizontalAlignment.Center && (ed.Effects&7)==7 &&
                ed.SelectionColor.ToArgb()==Art.Inks[1].ToArgb(),"El primer párrafo conserva el centrado, sus estilos y color");
            n.ChangePaper(5);
            n.Place(new Rectangle(target.X+25,target.Y+24,391,335),true);
            Check(n.Width==391 && n.Height==335 && n.Edit.Width>300,"Cambio de tamaño");
            n.CaptureText();
            n.ToggleLock();
            CheckReadOnly(n);
            var store=new Storage(dir);
            store.Save(new[]{data,new NoteData { Bounds=target }});
            store.Save(new[]{data,new NoteData { Bounds=target }});
            var back=store.Read(out bool recovered);
            Check(!recovered && back.Count==2 && back[0].Bounds==data.Bounds && back[0].Paper==5,"Guardado y recarga de dos notas");
            using(var second=new Note(parent,back[0])) {
                second.Attach();
                CheckReadOnly(second);
                var editor=second.Edit;
                Check(ed.Text==editor.Text,"Texto en español y Unicode");
                editor.Select(0,6);
                editor.GetTypeStyle(out font,out size);
                Check(font=="Verdana" && size==16f,"Persistencia de la fuente y el tamaño");
                Check(editor.ParagraphAlignment==HorizontalAlignment.Center,"Persistencia del centrado por párrafo");
                Check((editor.Effects&7)==7 && editor.SelectionColor.ToArgb()==Art.Inks[1].ToArgb(),"Persistencia de formatos y color");
                editor.Select(14,5);
                Check(editor.SelectionBullet,"Persistencia de viñetas");
                Check(editor.ParagraphAlignment==HorizontalAlignment.Right,"Persistencia del párrafo a la derecha");
            }
            UnlockMenu(n,true);
            File.WriteAllText(Path.Combine(dir,"pegatinas.xml"),"fallo de lectura simulado");
            Check(store.Read(out bool ok).Count==2 && ok,"Recuperación a partir de la copia anterior");
            n.Place(target,true);
            n.ChangePaper(0);
            ed.Clear();
            ed.SetTypeStyle("Segoe UI",13f);
            Sample(n);
            Picture(n,Path.Combine(dir,"muestra.png"));
            if(Desktop.GetShellWindow()==IntPtr.Zero) CheckHover(n,dir);
            n.ToggleLock();
            n.FocusText();
            CheckLocked(n);
            Picture(n,Path.Combine(dir,"bloqueada.png"));
            UnlockMenu(n,true);
            n.Place(new Rectangle(target.X,target.Y,264,174),true);
            Picture(n,Path.Combine(dir,"minima.png"));
            var tools=n.Buttons.Values.Where(x=>x.Top>100).OrderBy(x=>x.Left).ToList();
            Check(tools.Count==8 && tools.Zip(tools.Skip(1),(a,b)=>a.Right<=b.Left).All(ok=>ok),
                "Los ocho botones caben en la nota más angosta");
            AlignByMenu(n,HorizontalAlignment.Right);
            AlignByMenu(n,HorizontalAlignment.Left);
            n.Place(target,true);
            ed.Select(0,8);
            Picture(n,Path.Combine(dir,"seleccion.png"));
            Click(n,Tool.Ink);
            var field=typeof(Note).GetField("popup",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            using(var menu=(ContextMenuStrip)field.GetValue(n)) {
                Check(menu!=null && menu.Visible,"Paleta visible");
                menu.Items[3].PerformClick();
                Pump(30);
                Check(ed.SelectionColor.ToArgb()==Art.Inks[1].ToArgb(),"Paleta aplica el color a la selección");
            }
            bool created=false;
            n.AddNote=_=>created=true;
            Click(n,Tool.New);
            Check(created,"Botón para crear otra pegatina");
            Command(ed,Keys.Control|Keys.L);
            CheckReadOnly(n);
            Command(ed,Keys.Control|Keys.L);
            ed.SelectAll();
            TypeText(ed,"Editable");
            Check(ed.Text=="Editable" && !n.Data.Locked && !ed.ReadOnly,"Ctrl+L restaura la edición después del bloqueo");
            n.Place(new Rectangle(-66333,88000,42,48),true);
            Check(n.Width>=264 && n.Height>=174 && Screen.FromRectangle(data.Bounds).WorkingArea.Contains(data.Bounds),
                "Reubicación automática al desconectar una pantalla");
        }
        [STAThread]
        public static int Main(string[] args)
        {
            try {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                if(args.Length>0 && args[0]=="--escritorio") ShellTest();
                else {
                    string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"resultado-"+DateTime.Now.ToString("HHmmssfff"));
                    Directory.CreateDirectory(dir);
                    Console.WriteLine(dir);
                    if(args.Length>0 && args[0]=="--programa") BoardTest(dir);
                    else LocalTest(dir);
                }
                Console.WriteLine("PRUEBAS COMPLETADAS");
                return 0;
            } catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        }
    }
}
