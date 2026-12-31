using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

class IconMaker {
    static Image Art;
    static byte[] Draw(int n){
        using(var im=new Bitmap(n,n)) using(var g=Graphics.FromImage(im)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.DrawImage(Art,new Rectangle(0,0,n,n));
            using(var ms=new MemoryStream()){im.Save(ms,ImageFormat.Png);return ms.ToArray();}
        }
    }
    static void Main(){
        using(var art=Image.FromFile("docs/cobra.png")){
        Art=art;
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
        File.WriteAllBytes("build/Icon.png",Draw(512));
        }
        Art=null;
    }
}
