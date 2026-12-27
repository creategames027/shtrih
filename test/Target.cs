using System;
using System.Drawing;
using System.Windows.Forms;
class Demo:Form {
 [STAThread]static void Main(){
   var f=new Demo{Text="Штрих · пробное окно",Width=470,Height=310,StartPosition=FormStartPosition.Manual,Left=760,Top=385,ShowInTaskbar=false,BackColor=Color.FromArgb(221,248,241)};
   f.Controls.Add(new Label{Text="Проверка перемещения\nи восстановления окна",Font=new Font("Segoe UI",18f),Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.FromArgb(27,46,74)});
   var timeout=new Timer{Interval=55000};timeout.Tick+=(o,e)=>f.Close();timeout.Start();
   Application.Run(f);
 }
}
