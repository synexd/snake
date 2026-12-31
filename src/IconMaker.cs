using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

class IconMaker {
    static byte[] Draw(int n){
        using(var im=new Bitmap(n,n)) using(var g=Graphics.FromImage(im)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.ScaleTransform(n/256f,n/256f);
            var ink=Color.FromArgb(6,54,30);
            var body=new GraphicsPath();
            body.StartFigure();
            body.AddBezier(24,179, 21,231, 100,244, 169,224);
            body.AddBezier(169,224, 231,208, 230,144, 169,122);
            body.AddBezier(169,122, 130,107, 70,110, 79,81);
            body.AddBezier(79,81, 85,61, 124,72, 143,77);
            body.AddLine(143,77,147,30);
            body.AddBezier(147,30, 95,8, 26,21, 22,81);
            body.AddBezier(22,81, 15,145, 93,151, 141,163);
            body.AddBezier(141,163, 176,173, 161,193, 137,198);
            body.AddBezier(137,198, 79,211, 48,201, 24,179);
            body.CloseFigure();
            var outline=new Pen(ink,n<40?11:8){LineJoin=LineJoin.Round};
            g.DrawPath(outline,body);
            g.FillPath(new LinearGradientBrush(new Rectangle(0,15,0+1,225),Color.FromArgb(149,246,43),Color.FromArgb(7,167,75),90),body);
            g.DrawBezier(new Pen(Color.FromArgb(198,255,106),9){StartCap=LineCap.Round,EndCap=LineCap.Round},39,77,46,38,79,32,116,38);
            g.DrawBezier(new Pen(Color.FromArgb(114,245,64),9){StartCap=LineCap.Round,EndCap=LineCap.Round},62,124,111,149,169,125,191,171);
            var head=new GraphicsPath();
            head.AddBezier(110,44, 128,-2, 182,10, 219,45);
            head.AddBezier(219,45, 247,74, 221,100, 196,100);
            head.AddBezier(196,100, 135,102, 92,92, 110,44);
            head.CloseFigure();
            var fork=new Point[]{new Point(185,88),new Point(206,88),new Point(214,115),new Point(246,108),new Point(222,133),new Point(238,163),new Point(202,143)};
            g.DrawPolygon(new Pen(Color.Maroon,5){LineJoin=LineJoin.Round},fork);
            g.FillPolygon(new SolidBrush(Color.FromArgb(255,34,57)),fork);
            g.DrawPath(outline,head);
            g.FillPath(new LinearGradientBrush(new Rectangle(100,10,130,90),Color.FromArgb(183,255,62),Color.FromArgb(53,198,50),90),head);
            g.FillEllipse(Brushes.White,135,28,42,47);
            g.FillEllipse(new SolidBrush(ink),145,32,32,40); g.FillEllipse(Brushes.White,152,37,11,12);
            g.FillEllipse(new SolidBrush(ink),205,56,10,12);
            if(n>=64)g.DrawArc(new Pen(ink,5){StartCap=LineCap.Round,EndCap=LineCap.Round},155,62,61,24,22,128);
            using(var ms=new MemoryStream()){im.Save(ms,ImageFormat.Png);return ms.ToArray();}
        }
    }
    static void Main(){
        var sizes=new[]{16,20,24,32,40,48,64,128,256};
        var images=new List<byte[]>();
        using(var w=new BinaryWriter(File.Create("build/Snake.ico"))){
            w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
            int pos=6+16*sizes.Length;
            foreach(int n in sizes){
                byte[] bytes=Draw(n);images.Add(bytes);
                w.Write((byte)n);w.Write((byte)n);w.Write((short)0);w.Write((short)1);w.Write((short)32);
                w.Write(bytes.Length);w.Write(pos);pos+=bytes.Length;
            }
            foreach(var b in images)w.Write(b);
        }
        File.WriteAllBytes("build/Icon.png",images[images.Count-1]);
    }
}
