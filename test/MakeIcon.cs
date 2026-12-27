using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
namespace Shtrih {
class MakeIcon {
 [STAThread] public static void Main(){
    int[] sizes={16,20,24,32,40,48,64,96,128,256};
    using(var fs=File.Create("src/Shtrih.ico"))using(var bw=new BinaryWriter(fs)){
       bw.Write((short)0);bw.Write((short)1);bw.Write((short)sizes.Length);
       int offset=6+16*sizes.Length;
       foreach(int s in sizes){
         using(var pic=Dashboard.Avatar(0,s))using(var mem=new MemoryStream()){
           pic.Save(mem,ImageFormat.Png);
           byte[] bytes=mem.ToArray();
           bw.Write((byte)s);bw.Write((byte)s);bw.Write((byte)0);bw.Write((byte)0);bw.Write((short)1);bw.Write((short)32);
           bw.Write(bytes.Length);bw.Write(offset);
           long table=fs.Position;fs.Position=offset;bw.Write(bytes);offset+=bytes.Length;fs.Position=table;
         }
       }
    }
 }
}
}
