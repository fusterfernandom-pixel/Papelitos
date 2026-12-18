using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.Versioning;

[assembly: AssemblyTitle("Papelitos")]
[assembly: AssemblyProduct("Papelitos")]
[assembly: AssemblyDescription("Pegatinas para el escritorio de Windows")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

namespace Papelitos
{
    internal static class Program
    {
        internal static readonly string DirectoryPath=Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PapelitosEscritorio");
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using var mutex=new Mutex(true,@"Local\Papelitos.Escritorio.738A9CA8",out bool first);
            using var activate=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Papelitos.Activar.738A9CA8");
            if(!first) { activate.Set(); return; }
            try {
                var repo=new Storage(DirectoryPath);
                var records=repo.Read(out bool recovered);
                using var app=new Board(records,repo,activate,recovered,args.Length>0 && args[0]=="--inicio");
                Application.Run(app);
            } catch (Exception e) {
                MessageBox.Show("No se pudo abrir Papelitos.\n\n"+e.Message+"\n\nCarpeta de datos:\n"+DirectoryPath,
                    "Papelitos",MessageBoxButtons.OK,MessageBoxIcon.Error);
            } finally { mutex.ReleaseMutex(); }
        }
    }
}
