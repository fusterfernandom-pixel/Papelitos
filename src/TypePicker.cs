using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Papelitos
{
    internal sealed class TypePicker : Form
    {
        private const string Mixed="Varios";
        private readonly string initialFace;
        private readonly float? initialSize;
        private readonly ComboBox families, sizes;
        private readonly Label preview, help;
        private readonly Button apply;
        private Font sampleFont;
        private static readonly Lazy<string[]> names=new Lazy<string[]>(ReadFonts);

        internal string ChosenFace { get; private set; }
        internal float? ChosenSize { get; private set; }
        private static string[] ReadFonts()
        {
            var fonts=FontFamily.Families;
            try {
                return fonts.Select(f=>f.Name).Where(n=>n.Length<32 && !n.StartsWith("@"))
                    .Distinct(StringComparer.CurrentCultureIgnoreCase).OrderBy(n=>n).ToArray();
            } finally { foreach(var f in fonts) f.Dispose(); }
        }
        internal TypePicker(Rectangle note,Color paper,string face,float? points,float scale)
        {
            initialFace=face;
            initialSize=points;
            int U(int d)=>(int)Math.Round(d*scale);
            Text="Fuente y tamaño";
            AutoScaleMode=AutoScaleMode.None;
            FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=MinimizeBox=ShowIcon=ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual;
            ClientSize=new Size(U(398),U(263));
            Font=new Font("Segoe UI",10f);
            ForeColor=Art.Ink;
            BackColor=Color.White;
            var area=Screen.FromRectangle(note).WorkingArea;
            Location=new Point(Math.Max(area.Left,Math.Min(note.Left+(note.Width-Width)/2,area.Right-Width)),
                               Math.Max(area.Top,Math.Min(note.Top+(note.Height-Height)/2,area.Bottom-Height)));
            Label Title(string caption,int left,int width) => new Label {
                Text=caption, Left=U(left),Top=U(14),Width=U(width),Height=U(23),TextAlign=ContentAlignment.MiddleLeft
            };
            families=new ComboBox {
                Left=U(18),Top=U(40),Width=U(247),Name="families",AccessibleName="Fuente",
                DropDownStyle=ComboBoxStyle.DropDown, MaxDropDownItems=12, IntegralHeight=false,DropDownHeight=U(248),
                AutoCompleteSource=AutoCompleteSource.ListItems, AutoCompleteMode=AutoCompleteMode.Append
            };
            sizes=new ComboBox {
                Left=U(278),Top=U(40),Width=U(102),Name="sizes",AccessibleName="Tamaño en puntos",
                DropDownStyle=ComboBoxStyle.DropDown, IntegralHeight=false,DropDownHeight=U(225)
            };
            if(face==null) families.Items.Add(Mixed);
            families.Items.AddRange(names.Value);
            families.Text=face??Mixed;
            if(!points.HasValue) sizes.Items.Add(Mixed);
            sizes.Items.AddRange(new object[]{"6","8","9","10","11","12","13","14","15","16","18","20","22","24","26","28","32","36","40","44","48","54","60","72","96"});
            sizes.Text=points?.ToString("0.##",CultureInfo.CurrentCulture)??Mixed;
            preview=new Label {
                Left=U(18),Top=U(82),Width=U(362),Height=U(92),BackColor=paper,
                Text="Aa Bb 123",TextAlign=ContentAlignment.MiddleCenter,UseMnemonic=false,
                AutoSize=false,AccessibleName="Vista previa"
            };
            help=new Label {
                Left=U(18),Top=U(180),Width=U(362),Height=U(28),TextAlign=ContentAlignment.MiddleLeft,
                Font=new Font("Segoe UI",9f)
            };
            var cancel=new Button {
                Text="Cancelar",Left=U(172),Top=U(213),Width=U(98),Height=U(33),
                UseVisualStyleBackColor=true,DialogResult=DialogResult.Cancel
            };
            apply=new Button {
                Text="Aplicar",Name="apply",Left=U(282),Top=U(213),Width=U(98),Height=U(33),
                BackColor=Art.Ink,ForeColor=Color.White,FlatStyle=FlatStyle.Flat
            };
            apply.FlatAppearance.BorderSize=0;
            Controls.AddRange(new Control[]{Title("&Fuente",18,247),families,Title("&Tamaño (pt)",278,104),sizes,preview,help,apply,cancel});
            AcceptButton=apply;
            CancelButton=cancel;
            apply.Click+=(_,__)=> { RefreshSample(); if(apply.Enabled) DialogResult=DialogResult.OK; };
            families.TextChanged+=(_,__)=>RefreshSample();
            sizes.TextChanged+=(_,__)=>RefreshSample();
            Shown+=(_,__)=> { families.Focus(); families.SelectAll(); };
            RefreshSample();
        }
        private void RefreshSample()
        {
            string face=families.Text.Trim();
            bool keepFace=(initialFace==null && face==Mixed) ||
                string.Equals(initialFace,face,StringComparison.CurrentCultureIgnoreCase);
            int pos=families.FindStringExact(face);
            if(!keepFace && (pos<0 || face.Length==0)) {
                Message("Elegí una fuente de la lista.",true);
                return;
            }
            string value=sizes.Text.Trim().Replace(',','.');
            bool mixedSize=initialSize==null && value==Mixed;
            float size=initialSize??13f;
            // RichEdit can report a fractional size inherited from the display DPI.
            // A family-only edit must keep that original measurement intact.
            if(!mixedSize && (!float.TryParse(value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out size) ||
                (size!=initialSize && (size<1 || size>200 || size*2!=Math.Round(size*2))))) {
                Message("Usá un tamaño de 1 a 200 pt, en pasos de 0,5.",true);
                return;
            }
            ChosenFace=keepFace ? null : (string)families.Items[pos];
            ChosenSize=mixedSize || size==initialSize ? (float?)null : size;
            Font font;
            try {
                font=new Font(ChosenFace??initialFace??"Segoe UI",Math.Min(size,46f),FontStyle.Regular,GraphicsUnit.Point);
            } catch(ArgumentException) {
                Message("Elegí otra fuente para la vista previa.",true);
                return;
            }
            var old=sampleFont;
            sampleFont=font;
            preview.Font=font;
            old?.Dispose();
            Message(size>46 ? "Vista previa reducida. Se aplicará el tamaño elegido." :
                (initialFace==null && keepFace) || mixedSize ? "«Varios» conserva los formatos de la selección." :
                "Podés escribir el nombre de la fuente y el tamaño.",false);
        }
        private void Message(string text,bool error)
        {
            apply.Enabled=!error;
            help.ForeColor=error ? Art.Inks[1] : Color.DimGray;
            help.Text=text;
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing) sampleFont?.Dispose();
            base.Dispose(disposing);
        }
    }
}
