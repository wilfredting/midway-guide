using System;
using System.Drawing;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace Midway {
public partial class Desk {
 public static void CaptureKeyCheck(Action<string> log){
    // Test actual registration on the interactive desktop without opening or focusing a window.
    foreach(var key in new[]{Keys.F9,Keys.F10}){
      if(!RegisterHotKey(IntPtr.Zero,CaptureId,0x4003,(uint)key))continue;
      UnregisterHotKey(IntPtr.Zero,CaptureId);
      log("Registered and released Ctrl + Alt + "+key);return;
    }
    throw new Exception("Both screenshot shortcuts are in use.");
 }
 [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] static extern IntPtr WindowStyle(IntPtr h,int index);
 // Opt-in integration check only. No Dota session or screen capture is used.
 public static void WindowCheck(Action<string> log){
    using(var desk=new Desk()){
      desk.P.Network=false;desk.enabled=false;desk.ShowInTaskbar=false;desk.Opacity=0;
      desk.Show();Application.DoEvents();desk.clock.Stop();
      if(!desk.shortcut)throw new Exception("Ctrl+Alt+F8 is in use");
      if(desk.captureKey==Keys.None)throw new Exception("Screenshot shortcut is in use");
      log("Window created and Ctrl + Alt + F8 registered");
      var mark=new Mark(new Rectangle(40,65,70,70),"Guide test");
      bool painted=false;desk.overlay.Paint+=(sender,e)=>painted=true;
      desk.overlay.Opacity=0;
      desk.overlay.Draw(new Rectangle(-400,-400,240,160),new List<Mark>{mark},desk.P);
      desk.overlay.Update();
      Application.DoEvents();
      if(!desk.overlay.ShownOnScreen||!painted||desk.overlay.Bounds!=new Rectangle(-400,-400,240,160))throw new Exception("Overlay display check failed. Visible "+desk.overlay.ShownOnScreen+" painted "+painted+" bounds "+desk.overlay.Bounds);
      long styles=WindowStyle(desk.overlay.Handle,-20).ToInt64();
      log("Overlay styles "+styles.ToString("X")+" · foreground "+(GetForegroundWindow()==desk.overlay.Handle));
      if((styles&0x08080028)!=0x08080028||GetForegroundWindow()==desk.overlay.Handle)throw new Exception("Click-through style check failed.");
      desk.Toggle();if(desk.overlay.ShownOnScreen)throw new Exception("Overlay hide failed.");
      desk.Close();Application.DoEvents();
      log("Click-through, layered and no-activation window styles · hide and clean shutdown");
    }
 }
}
}
