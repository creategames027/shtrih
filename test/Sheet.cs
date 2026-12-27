using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
namespace Shtrih {
class Sheet {
 public static void Main(){
  var modes=Act.Labels.Keys.Concat(new[]{"land","fall","held","wall","vault","takeoff","sit","walk","walk","run","run","crawl","crawl","climb","think","jump"}).ToArray();
  using(var a=new Bitmap(1500,((modes.Length+7)/8)*178))using(var g=Graphics.FromImage(a)){
    g.Clear(Color.FromArgb(240,243,250));
    for(int i=0;i<modes.Length;i++){
      int x=i%8*187+94,y=i/8*178+135;string m=modes[i];
      if(i/8%2==1)g.FillRectangle(Brushes.DimGray,x-94,y-135,187,178);
      g.DrawLine(Pens.LightSteelBlue,x-91,y,x+91,y);
      double t=i<31?.125:.1*i;
      var r=Rig.At(m,t,.38,t,0,i>=31);Art.Draw(g,r,m,.38,t,x,y,1.27,1,0,0);
      g.DrawString(m,SystemFonts.CaptionFont,i/8%2==1?Brushes.White:Brushes.Black,x-22,y+10);
    }
    a.Save("test/sheet.png",ImageFormat.Png);
  }
  var brain=new Brain();
  foreach(string s in new[]{"беги влево, прыгни, помаши","Беги вправо, прыгни и присядь","сядь на край","залезь на окно","на корточки","привет","приляг","беги вправо, прыгни и помаши","беги по рабочему столу","создай файл «заметка.txt» с текстом «Привет, мир!»","создай проба.txt с текстом тест","переименуй проба.txt в пример.txt","удали тест.txt","волшебство","щелкни","следуй за мной","сделай сальто","ползи вправо","заберись на ближайшее окно","ляг и проползи влево","создай папку тест","танцуй","подвинь окно влево"})try{Console.WriteLine(s+" => "+String.Join(" ",brain.Plan(s).Select(q=>q.tool+q.name+q.to+q.text)));}catch(Exception e){Console.WriteLine(e.Message);}
 }
}
}
