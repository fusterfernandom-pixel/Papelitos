using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer=System.Windows.Forms.Timer;

namespace Papelitos
{
    internal sealed class Board : ApplicationContext
    {
        private readonly Storage store;
        private readonly EventWaitHandle activate;
        private readonly List<NoteData> records;
        internal readonly List<Note> OpenNotes = new();
        private readonly Timer pulse=new() {Interval=1000};
        private readonly Timer saver=new() {Interval=550};
        private readonly NotifyIcon tray;
        private readonly Icon logo;
        private readonly ContextMenuStrip menu=new();
        private readonly NativeWindow lifetime;
        private IntPtr host;
        private bool dirty, fault, stopping, notifyReady, recovered;
        private int waits;
        private string layout;
        private const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string StartupName="PapelitosEscritorio";
        internal Board(List<NoteData> data,Storage repo,EventWaitHandle signal,bool recovery,bool auto)
        {
            records=data;
            store=repo;
            activate=signal;
            recovered=recovery;
            notifyReady=!auto;
            Desktop.MatchDpi(Desktop.View());
            lifetime=new SessionWindow(FlushOnShutdown);
            logo=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            tray=new NotifyIcon { Icon=logo, Text="Papelitos · Doble clic para crear una pegatina",ContextMenuStrip=menu,Visible=true };
            tray.DoubleClick+=(_,__)=>New(Screen.FromPoint(Cursor.Position));
            menu.Opening+=(_,__)=>TrayMenu();
            TrayMenu();
            saver.Tick+=(_,__)=>Flush();
            pulse.Tick+=(_,__)=> {
                Sync();
                if(activate.WaitOne(0)) {
                    if(records.Count==0 && host!=IntPtr.Zero) New(Screen.PrimaryScreen);
                    Reminder();
                }
            };
            pulse.Start();
            Sync();
        }
        private void Reminder()
        {
            if (recovered) {
                Notify("Se recuperó la copia de respaldo. La versión dañada se conservó en la carpeta de datos.",true);
                recovered=false;
            } else if(host==IntPtr.Zero) Notify("Esperando a que Windows termine de cargar el escritorio.",true);
            else Notify("Presioná Win + D para ver tus pegatinas. Usá el botón + para crear otra.");
        }
        private void Notify(string text,bool error=false)
        {
            tray.ShowBalloonTip(4000,"Papelitos",text,error?ToolTipIcon.Warning:ToolTipIcon.Info);
        }
        private string LayoutKey(IntPtr view) => Desktop.BoundsOf(view)+"|"+Desktop.Scale(view)+"|"+
            string.Join(";",Screen.AllScreens.Select(s=>s.WorkingArea.ToString()));
        private void Sync()
        {
            if (stopping) return;
            var view=Desktop.View();
            if(view==IntPtr.Zero) {
                host=IntPtr.Zero;
                if(++waits==12) Notify("Todavía no se encontró el escritorio de Windows. Se volverá a intentar automáticamente.",true);
                return;
            }
            waits=0;
            string state=LayoutKey(view);
            if (host!=view || layout!=state || OpenNotes.Count!=records.Count ||
                OpenNotes.Any(n=>n.IsDisposed || !n.IsHandleCreated || !Desktop.IsWindow(n.Handle) || Desktop.GetParent(n.Handle)!=view)) {
                Flush();
                foreach(var n in OpenNotes) n.Dispose();
                OpenNotes.Clear();
                host=view;
                Desktop.MatchDpi(host);
                layout=LayoutKey(host);
                if (records.Count==0) New(Screen.PrimaryScreen);
                else foreach(var data in records) ShowNote(data);
                if (notifyReady || recovered) { notifyReady=false; Reminder(); }
                return;
            }
            IntPtr icons=Desktop.FindWindowEx(host,IntPtr.Zero,"SysListView32",null);
            if (icons!=IntPtr.Zero && Desktop.GetWindow(host,5)==icons)
                foreach(var n in OpenNotes) n.Raise();
            foreach(var n in OpenNotes) {
                if(!Desktop.IsWindowVisible(n.Handle)) n.Refit();
                n.RefreshHover();
            }
        }
        private void ShowNote(NoteData data)
        {
            var note=new Note(host,data) {
                AddNote=src=>New(Screen.FromRectangle(src.Data.Bounds),true),
                RemoveNote=Delete, Changed=MarkDirty, Flush=()=>Flush(), CommonMenu=CommonMenu
            };
            note.Attach();
            OpenNotes.Add(note);
        }
        internal static Rectangle NextBox(Rectangle area,float scale,IEnumerable<Rectangle> occupied)
        {
            int w=(int)(324*scale),h=(int)(296*scale),pad=(int)(22*scale),gap=(int)(16*scale);
            Rectangle r=new(area.Right-pad-w,area.Top+pad,w,h);
            var boxes=occupied.ToList();
            for(int x=r.X;x>=area.Left;x-=w+gap)
                for(int y=r.Y;y+h<=area.Bottom;y+=h+gap) {
                    var candidate=new Rectangle(x,y,w,h);
                    if(!boxes.Any(b=>b.IntersectsWith(candidate))) return candidate;
                }
            int step=(int)(36*scale)*(boxes.Count%7);
            r.Offset(-step,step);
            return r;
        }
        private void New(Screen screen, bool editImmediately=false)
        {
            if (host==IntPtr.Zero || !Desktop.IsWindow(host)) { Reminder(); return; }
            var data=new NoteData { Bounds=NextBox(screen.WorkingArea,Desktop.Scale(host),records.Select(x=>x.Bounds)),
                Paper=new[]{0,5,2,4,3,1,6,7}[records.Count%8] };
            records.Add(data);
            ShowNote(data);
            if(editImmediately) OpenNotes[OpenNotes.Count-1].FocusText();
            MarkDirty();
        }
        private void Delete(Note n)
        {
            using(var owner=new DialogAnchor(n.Data.Bounds)) {
                var choice=MessageBox.Show(owner,"¿Querés eliminar esta pegatina y su contenido?",
                    "Papelitos",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
                if(choice!=DialogResult.Yes) return;
            }
            records.Remove(n.Data);
            OpenNotes.Remove(n);
            n.Dispose();
            MarkDirty();
            Flush();
            if(records.Count==0) Notify("Para crear una pegatina, hacé doble clic en el ícono de Papelitos junto al reloj o abrí el programa de nuevo.");
        }
        private void MarkDirty()
        {
            dirty=true;
            if(!saver.Enabled) saver.Start();
        }
        private void FlushOnShutdown() { if(!stopping) Flush(); }
        private bool Flush()
        {
            saver.Stop();
            if(!dirty) return true;
            try {
                store.Save(records);
                dirty=false;
                if(fault) { fault=false; saver.Interval=550; Notify("Las pegatinas se guardaron correctamente."); }
                return true;
            } catch(Exception e) {
                if(!fault) Notify("No se pudo guardar. Se volverá a intentar. "+e.Message,true);
                fault=true;
                saver.Interval=5000;
                saver.Start();
                return false;
            }
        }
        private bool IsStartup()
        {
            try { using var key=Registry.CurrentUser.OpenSubKey(RunKey);
                return key?.GetValue(StartupName) as string == StartupCommand; }
            catch { return false; }
        }
        private string StartupCommand => "\""+Application.ExecutablePath+"\" --inicio";
        private void SetStartup(bool enabled)
        {
            try {
                using var key=Registry.CurrentUser.CreateSubKey(RunKey);
                if (enabled) key.SetValue(StartupName,StartupCommand,RegistryValueKind.String);
                else key.DeleteValue(StartupName,false);
            } catch(Exception ex) { Notify("No se pudo cambiar el inicio con Windows. "+ex.Message,true); }
        }
        private void CommonMenu(ContextMenuStrip m)
        {
            m.Items.Add(new ToolStripSeparator());
            var auto=new ToolStripMenuItem("Iniciar con Windows") { Checked=IsStartup() };
            auto.Click+=(_,__)=>SetStartup(!auto.Checked);
            m.Items.Add(auto);
            m.Items.Add("Guardar y salir de Papelitos",null,(_,__)=>Quit());
        }
        private void TrayMenu()
        {
            while (menu.Items.Count!=0) menu.Items[0].Dispose();
            menu.Items.Add("Nueva pegatina",null,(_,__)=>New(Screen.FromPoint(Cursor.Position)));
            if(OpenNotes.Count>0) {
                var list=new ToolStripMenuItem("Mis pegatinas");
                int i=0;
                foreach(var n in OpenNotes.ToArray()) {
                    var text=n.Edit.Text.Trim().Split('\n')[0].Trim();
                    if(text.Length>34) text=text.Substring(0,34)+"…";
                    string caption=(++i).ToString()+". "+(text==""?"Sin texto":text).Replace("&","&&");
                    list.DropDownItems.Add(caption,null,(_,__)=> { if(!n.IsDisposed) { n.Refit(); n.Raise(); } });
                }
                menu.Items.Add(list);
            }
            CommonMenu(menu);
        }
        private void Quit()
        {
            if (!Flush()) {
                if(MessageBox.Show("No se pudieron guardar los últimos cambios. ¿Querés salir y perder esos cambios?",
                    "Papelitos",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)
                    return;
            }
            stopping=true;
            ExitThread();
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing) {
                if(!stopping) Flush();
                stopping=true;
                pulse.Dispose();
                saver.Dispose();
                foreach(var n in OpenNotes) n.Dispose();
                tray.Visible=false;
                tray.Dispose();
                logo.Dispose();
                menu.Dispose();
                lifetime.DestroyHandle();
            }
            base.Dispose(disposing);
        }
        private sealed class SessionWindow : NativeWindow
        {
            private readonly Action flush;
            internal SessionWindow(Action action) {
                flush=action;
                CreateHandle(new CreateParams { Caption="Papelitos · Sesión", ExStyle=0x80 });
            }
            protected override void WndProc(ref Message m) {
                if (m.Msg==0x11 || m.Msg==0x16) flush();
                base.WndProc(ref m);
            }
        }
    }
}
