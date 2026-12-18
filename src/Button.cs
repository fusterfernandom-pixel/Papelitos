using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Papelitos
{
    internal enum Tool { New, More, TypeStyle, Bold, Italic, Underline, Bullets, Align, Ink, Paper, Lock }
    internal sealed class Glyph : Control
    {
        internal readonly Tool Kind;
        private bool hover, pressed, active;
        private Color sample;
        private HorizontalAlignment? alignment;
        internal HorizontalAlignment? Alignment {
            get => alignment;
            set { if(alignment!=value) { alignment=value; Invalidate(); } }
        }
        internal Glyph(Tool kind, string name)
        {
            Kind = kind;
            AccessibleName = name;
            AccessibleRole = AccessibleRole.PushButton;
            TabStop = false;
            DoubleBuffered=true;
            SetStyle(ControlStyles.Selectable,false);
            SetStyle(ControlStyles.SupportsTransparentBackColor,true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }
        internal bool Active {
            set { if (active!=value) { active=value; Invalidate(); } }
        }
        internal Color Sample {
            set { if (!sample.Equals(value)) { sample=value; Invalidate(); } }
        }
        protected override void OnMouseEnter(EventArgs e) { hover=true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover=false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnMouseCaptureChanged(EventArgs e) { pressed=false; Invalidate(); base.OnMouseCaptureChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            float s = Height/32f;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(Width/2f, Height/2f);
            g.ScaleTransform(s,s);
            if (Kind==Tool.Lock)
                Art.RoundFill(g,new RectangleF(-15,-15,30,30),8,
                    Color.FromArgb(pressed ? 62 : hover ? 42 : 20,Art.Ink));
            else if (pressed || hover || active)
                Art.RoundFill(g,new RectangleF(1-Width/(2*s),-15,Width/s-2,30),6,
                    Color.FromArgb(pressed ? 57 : active ? (hover?50:36) : 22,Art.Ink));
            using var pen=Art.Stroke(Art.Ink,1.65f);
            using var ink=new SolidBrush(Art.Ink);
            switch(Kind)
            {
                case Tool.Lock:
                    float center=active ? 0 : -2.5f;
                    float hinge=active ? -4.4f : center+4.4f;
                    pen.Width=1.8f;
                    g.DrawLine(pen,hinge,-1.6f,hinge,-5);
                    g.DrawArc(pen,hinge,-9.4f,8.8f,8.8f,180,180);
                    g.DrawLine(pen,hinge+8.8f,-5,hinge+8.8f,active ? -1.6f : -4);
                    using (var body=Art.Rounded(new RectangleF(center-7,-1.7f,14,10.5f),2.4f))
                        g.DrawPath(pen,body);
                    g.FillEllipse(ink,center-1.55f,1.1f,3.1f,3.1f);
                    g.DrawLine(pen,center,3.2f,center,5.5f);
                    break;
                case Tool.New:
                    pen.Width=2;
                    g.DrawLine(pen,-7,0,7,0);
                    g.DrawLine(pen,0,-7,0,7);
                    break;
                case Tool.More:
                    for(int x=-7;x<=7;x+=7) g.FillEllipse(ink,x-1.8f,-1.8f,3.6f,3.6f);
                    break;
                case Tool.TypeStyle:
                    using(var font=new Font("Segoe UI",17f,FontStyle.Regular,GraphicsUnit.Pixel))
                    using(var fmt=new StringFormat { Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center }) {
                        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                        g.DrawString("Aa",font,ink,0,-1f,fmt);
                    }
                    break;
                case Tool.Bold: case Tool.Italic: case Tool.Underline: case Tool.Ink:
                    bool color = Kind==Tool.Ink;
                    string text=Kind==Tool.Bold ? "N" : Kind==Tool.Italic ? "C" : color ? "A" : "S";
                    var style=Kind==Tool.Bold ? FontStyle.Bold : Kind==Tool.Italic ? FontStyle.Italic : FontStyle.Regular;
                    using(var font=new Font("Segoe UI",color ? 16.5f : 18f,style,GraphicsUnit.Pixel))
                    using(var fmt = new StringFormat { Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center }) {
                        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                        g.DrawString(text,font,ink,color?-4:0,color?-3f:Kind==Tool.Underline?-2f:-1f,fmt);
                    }
                    if (Kind==Tool.Underline) g.DrawLine(pen,-5.5f,7,5.5f,7);
                    if (color) {
                        Art.RoundFill(g,new RectangleF(-12f,5.5f,16f,3.5f),1.6f,sample.IsEmpty?Art.Ink:sample);
                        pen.Width=1.45f;
                        g.DrawLines(pen,new[]{new Point(8,-1),new Point(11,2),new Point(14,-1)});
                    }
                    break;
                case Tool.Bullets:
                    for(int y=-6;y<=6;y+=6) {
                        g.FillEllipse(ink,-9,y-1.6f,3.2f,3.2f);
                        g.DrawLine(pen,-2,y,8,y);
                    }
                    break;
                case Tool.Align:
                    for (int i=0;i<4;i++) {
                        float half=i%2==0 || alignment==null ? 8 : 4.5f;
                        float mid=alignment==HorizontalAlignment.Center ? -4 :
                            alignment==HorizontalAlignment.Right ? 4-half : -12+half;
                        g.DrawLine(pen,mid-half,-7+i*4.6f,mid+half,-7+i*4.6f);
                    }
                    pen.Width=1.45f;
                    g.DrawLines(pen,new[]{new Point(8,-1),new Point(11,2),new Point(14,-1)});
                    break;
                case Tool.Paper:
                    using (var p=new GraphicsPath()) {
                        p.AddBezier(0,9,-6,9,-10,5,-10,0);
                        p.AddBezier(-10,0,-10,-6,-5,-10,1,-10);
                        p.AddBezier(1,-10,6,-10,10,-6,10,-2);
                        p.AddBezier(10,-2,10,4,2,0,3,5);
                        p.AddBezier(3,5,4,8,2,9,0,9);
                        g.DrawPath(pen,p);
                    }
                    foreach (Point pt in new[]{new Point(-5,2),new Point(-5,-3),new Point(0,-6),new Point(5,-3)})
                        g.FillEllipse(ink,pt.X-1.6f,pt.Y-1.6f,3.2f,3.2f);
                    break;
            }
        }
    }
}
