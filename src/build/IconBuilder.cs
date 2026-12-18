using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Papelitos
{
    internal static class IconBuilder
    {
        public static void Main(string[] args)
        {
            int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
            var chunks = new List<byte[]>();
            using var writer = new BinaryWriter(File.Create(args[0]));
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)sizes.Length);
            int offset = 6 + 16*sizes.Length;
            foreach (int size in sizes) {
                using var ms = new MemoryStream();
                using var bmp = Art.Logo(size);
                bmp.Save(ms, ImageFormat.Png);
                var data = ms.ToArray();
                chunks.Add(data);
                writer.Write((byte)size);
                writer.Write((byte)size);
                writer.Write((ushort)0);
                writer.Write((ushort)1);
                writer.Write((ushort)32);
                writer.Write(data.Length);
                writer.Write(offset);
                offset += data.Length;
            }
            foreach(var data in chunks) writer.Write(data);
            if(args.Length>1) {
                using var side=new Bitmap(493,312,PixelFormat.Format24bppRgb);
                using var banner=new Bitmap(493,58,PixelFormat.Format24bppRgb);
                using (var g=Graphics.FromImage(side)) {
                    g.Clear(Color.White);
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    using var b=new LinearGradientBrush(new Rectangle(0,0,164,312),
                        Art.Hex(0xFFF9DF),Art.Hex(0xFFE29F),80f);
                    g.FillRectangle(b,0,0,164,312);
                    using var dots=new SolidBrush(Color.FromArgb(38,130,80,30));
                    for(int y=10;y<312;y+=16) for(int x=10;x<163;x+=16)
                        g.FillEllipse(dots,x,y,2,2);
                    var saved=g.Save();
                    g.TranslateTransform(82,149);
                    g.RotateTransform(-9f);
                    using var logo=Art.Logo(112);
                    g.DrawImageUnscaled(logo,-56,-56);
                    g.Restore(saved);
                }
                using (var g=Graphics.FromImage(banner)) {
                    g.Clear(Color.White);
                    using var logo=Art.Logo(46);
                    g.DrawImageUnscaled(logo,437,5);
                }
                side.Save(Path.Combine(args[1],"Fondo.bmp"),ImageFormat.Bmp);
                banner.Save(Path.Combine(args[1],"Franja.bmp"),ImageFormat.Bmp);
            }
        }
    }
}
