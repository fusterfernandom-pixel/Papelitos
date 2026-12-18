using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Papelitos
{
    internal sealed class NoteData
    {
        internal Rectangle Bounds;
        internal int Paper;
        internal bool Locked;
        internal string Rtf = "";
    }

    internal sealed class Storage
    {
        private readonly string path, backup;
        internal Storage(string directory)
        {
            path = Path.Combine(directory, "pegatinas.xml");
            backup = path+".bak";
        }
        private static List<NoteData> ReadFile(string file)
        {
            using var input = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null });
            var doc = XDocument.Load(input);
            if (doc.Root?.Name != "papelitos" || (string)doc.Root.Attribute("version") != "1")
                throw new InvalidDataException("Versión desconocida del archivo de notas.");
            var notes = new List<NoteData>();
            foreach (var item in doc.Root.Elements("nota")) {
                int paper = (int)item.Attribute("papel");
                var data = new NoteData {
                    Bounds = new Rectangle((int)item.Attribute("x"),(int)item.Attribute("y"),
                        (int)item.Attribute("ancho"),(int)item.Attribute("alto")),
                    Paper = paper>=0 && paper<Art.Papers.Length ? paper : 0,
                    Locked = (bool?)item.Attribute("fija") ?? false,
                    Rtf = Encoding.UTF8.GetString(Convert.FromBase64String(item.Value))
                };
                if (data.Rtf.Length!=0 && !data.Rtf.StartsWith(@"{\rtf",StringComparison.Ordinal))
                    throw new InvalidDataException("Formato de texto no válido.");
                notes.Add(data);
            }
            return notes;
        }
        internal List<NoteData> Read(out bool recovered)
        {
            recovered = false;
            if (!File.Exists(path) && !File.Exists(backup)) return new List<NoteData>();
            try { return ReadFile(path); }
            catch (Exception) when (File.Exists(backup)) {
                var result = ReadFile(backup);
                if (File.Exists(path))
                    File.Move(path,path+"."+Guid.NewGuid().ToString("N")+".danado");
                recovered = true;
                return result;
            }
        }
        internal void Save(IEnumerable<NoteData> notes)
        {
            var doc = new XElement("papelitos",new XAttribute("version",1),
                notes.Select(n=>new XElement("nota",
                    new XAttribute("x",n.Bounds.X),new XAttribute("y",n.Bounds.Y),
                    new XAttribute("ancho",n.Bounds.Width),new XAttribute("alto",n.Bounds.Height),
                    new XAttribute("papel",n.Paper),new XAttribute("fija",n.Locked),
                    Convert.ToBase64String(Encoding.UTF8.GetBytes(n.Rtf)))));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path+".tmp";
            using (var stream = new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)) {
                doc.Save(stream);
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temp, path, backup);
            else File.Move(temp,path);
        }
    }
}
