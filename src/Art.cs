using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Papelitos
{
    internal static class Art
    {
        internal static Color Hex(int value) => Color.FromArgb(unchecked((int)0xFF000000) | value);
        internal static readonly Color[] Papers = {
            Hex(0xFFF1AD), Hex(0xFFD5BD), Hex(0xFAD1DD), Hex(0xE5D8FF),
            Hex(0xC5E8FB), Hex(0xC7F1DC), Hex(0xE4F2B8), Hex(0xFAF8F2)
        };
        internal static readonly string[] PaperNames = {
            "Manteca", "Durazno", "Rosa", "Lavanda", "Celeste", "Menta", "Lima", "Marfil"
        };
        internal static readonly Color[] Inks = {
            Hex(0x292A32), Hex(0xA9213F), Hex(0xBA4500), Hex(0x875600),
            Hex(0x146345), Hex(0x005D79), Hex(0x204EB3), Hex(0x7535A8)
        };
        internal static readonly string[] InkNames = {
            "Grafito", "Rojo", "Naranja", "Ocre", "Verde", "Petróleo", "Azul", "Violeta"
        };
        internal static readonly Color Ink = Inks[0];
        internal static GraphicsPath Rounded(RectangleF r, float radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X,r.Y,d,d,180,90);
            path.AddArc(r.Right-d,r.Y,d,d,270,90);
            path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);
            path.AddArc(r.X,r.Bottom-d,d,d,90,90);
            path.CloseFigure();
            return path;
        }
        internal static void RoundFill(Graphics g, RectangleF rect, float radius, Color color)
        {
            using var p = Rounded(rect,radius);
            using var b = new SolidBrush(color);
            g.FillPath(b,p);
        }
        internal static Pen Stroke(Color color, float width) => new Pen(color,width) {
            StartCap=LineCap.Round, EndCap=LineCap.Round, LineJoin=LineJoin.Round
        };
        internal static Bitmap Logo(int size)
        {
            var result = new Bitmap(size,size);
            using var g = Graphics.FromImage(result);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(size/64f,size/64f);
            using var path = new GraphicsPath();
            path.AddArc(4,9,10,10,180,90);
            path.AddArc(50,9,10,10,270,90);
            path.AddLine(60,42,43,59);
            path.AddArc(4,49,10,10,90,90);
            path.CloseFigure();
            using var grad = new LinearGradientBrush(new Rectangle(4,9,56,50),Hex(0xFFF5AD),Hex(0xFFCB50),80);
            using var border = Stroke(Hex(0x96622C),1.6f);
            g.FillPath(grad,path);
            g.DrawPath(border,path);
            using var fold = new SolidBrush(Hex(0xE8972C));
            g.FillPolygon(fold,new[]{new Point(43,59),new Point(43,42),new Point(60,42)});
            using var line = Stroke(Hex(0x7B5725),3.1f);
            g.DrawLine(line,15,23,48,23);
            g.DrawLine(line,15,33,43,33);
            g.DrawLine(line,15,43,32,43);
            return result;
        }
    }
}
