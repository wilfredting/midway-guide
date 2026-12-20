using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Midway {
public partial class Desk {
 const int CaptureId=89;
 Keys captureKey=Keys.None;
 bool savingShot;
 string shotMessage="";
 string CaptureKeys {get{return captureKey==Keys.None?"Screenshot key unavailable":"Ctrl + Alt + "+captureKey;}}
 static string ShotFolder {get{return DB.FilePath("Screenshots");}}
 void RegisterCapture(){
    foreach(var key in new[]{Keys.F9,Keys.F10}){
      if(RegisterHotKey(Handle,CaptureId,0x4003,(uint)key)){captureKey=key;return;}
    }
 }
 void OpenShots(){
    try{
      Directory.CreateDirectory(ShotFolder);
      Process.Start(new ProcessStartInfo(ShotFolder){UseShellExecute=true});
    }catch(Exception e){shotMessage="Cannot open screenshots · "+e.Message;}
 }
 // Draw on the UI thread, just as the visible layer does. Keep its capture exclusion
 // enabled so the live reader never has to interpret the guide's own text or outlines.
 internal static void Stamp(Bitmap pixels,List<Mark> marks,int dx,int dy){
    using(var canvas=Graphics.FromImage(pixels))Ink.DrawMarks(canvas,marks,pixels.Size,dx,dy);
 }
 internal static string SaveShot(Bitmap pixels){
    Directory.CreateDirectory(ShotFolder);
    string name="Midway "+DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss-fff")+".png";
    string path=Path.Combine(ShotFolder,name);
    using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
      pixels.Save(f,ImageFormat.Png);
    return name;
 }
 async void CaptureShot(){
    if(savingShot||IsDisposed)return;
    var window=GetForegroundWindow();var rect=Located(window);
    if(rect.IsEmpty)return;
    savingShot=true;
    try{
       using(var pixels=new Bitmap(rect.Width,rect.Height,PixelFormat.Format32bppRgb)){
         if(GetForegroundWindow()!=window)return;
         using(var g=Graphics.FromImage(pixels))
           g.CopyFromScreen(rect.Location,Point.Empty,rect.Size,CopyPixelOperation.SourceCopy);
         if(GetForegroundWindow()!=window||Located(window)!=rect)return;
         bool marked=enabled&&overlay.ShownOnScreen&&overlay.Bounds==rect&&overlay.Marks.Count>0;
         if(marked)Stamp(pixels,overlay.Marks,overlay.Dx,overlay.Dy);
         string name=await Task.Run(()=>SaveShot(pixels));
         shotMessage=(marked?"Saved with highlights · ":"Saved without highlights · ")+name;
       }
    }catch(Exception e){shotMessage="Could not save screenshot · "+e.GetBaseException().Message;}
    finally{savingShot=false;if(!IsDisposed)Invalidate();}
 }
}
}
