using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Midway {
public partial class Desk {
 const int FailureId=91;
 bool failureKey,recording;
 DateTime requestUntil,lastSaved;
 string session=Calibration.Session(),signature="";
 volatile string diagnosticStatus="";
 readonly Queue<string> recent=new Queue<string>();
 CaptureRecord latest,selected;
 Bitmap selectedImage;
 string archive;
 int limitGB=5,inFlight,dropped;
 Task pending=Task.FromResult(0);
 CancellationTokenSource replayStop;
 long Limit {get{return limitGB*1000000000L;}}
 void SetupVision(){
    failureKey=RegisterHotKey(Handle,FailureId,0x4003,(uint)Keys.F7);
    try{
       string path=DB.FilePath("diagnostic-limit.txt");
       if(File.Exists(path))limitGB=Math.Max(1,Math.Min(50,int.Parse(File.ReadAllText(path))));
    }catch{limitGB=5;}
 }
 void ReportFailure(){
    if(Located(GetForegroundWindow()).IsEmpty||!enabled||ReplayTest)return;
    requestUntil=DateTime.UtcNow.AddSeconds(3);
    diagnosticStatus="Waiting for the next foreground scan";
    next=DateTime.MinValue;
 }
 void StopVision(){
    if(failureKey)UnregisterHotKey(Handle,FailureId);
    if(replayStop!=null)replayStop.Cancel();
    SelectRecord(null);
    pending.GetAwaiter().GetResult();
 }
 void BeginSession(){
    recent.Clear();session=Calibration.Session();signature="";latest=null;
    requestUntil=DateTime.MinValue;
 }
 void SetRecording(){
    if(ReplayTest){diagnosticStatus="Turn off Replay test first.";return;}
    if(!recording){
       if(MessageBox.Show(this,"Save local Dota images, visible chat, readings and advice through decisions and transitions? Recording stops when you turn it off or close the guide. Older samples expire at the storage limit.","Start calibration",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return;
       BeginSession();SelectRecord(null);dropped=0;
    }
    recording=!recording;diagnosticStatus=recording?"Recording local Dota samples":"Recording stopped";
 }
 void ObserveFrame(Reading read,Bitmap clean,int elapsed,bool manual){
    if(ReplayTest)return;
    try{
       var record=eyes.Record(R,read,session,"Live",elapsed,recent);
       latest=record;recent.Enqueue(record.Summary());while(recent.Count>8)recent.Dequeue();
       if(Tab==4&&selected==null)Invalidate();
       if(clean==null||!recording&&!manual)return;
       string digest=read.Facts.Signature()+"|"+record.Advice;
       var now=DateTime.UtcNow;
       if(!manual&&digest==signature&&(now-lastSaved).TotalSeconds<5)return;
       if(Interlocked.CompareExchange(ref inFlight,0,0)>=(manual?6:4)){
          dropped++;diagnosticStatus="Recorder busy · sample missed";return;
       }
       var balance=read.Facts.Get("Gold");
       record.Reason=manual?"Player report":balance!=null&&balance.Confidence==VisionFacts.Unsure?"Wallet conflict":
          read.Facts.Screen=="Unclassified"?"Unclassified screen":digest==signature?"Periodic check":
          read.Marks.Count==0?"Transition · no guidance":"Decision changed";
       var original=(Bitmap)clean.Clone();
       Bitmap marked=null;
       try{
          marked=(Bitmap)clean.Clone();
          Stamp(marked,read.Display(P.HidePlan,planKey),P.OffsetX,P.OffsetY);
       }catch{original.Dispose();if(marked!=null)marked.Dispose();throw;}
       signature=digest;lastSaved=now;
       long limit=Limit;
       Interlocked.Increment(ref inFlight);
       pending=pending.ContinueWith(t=>{
          using(original)using(marked){
             try{
                Calibration.Save(Calibration.Root,record,original,marked,limit);
                diagnosticStatus=record.Reason+" · saved "+now.ToLocalTime().ToString("HH:mm:ss");
             }catch(Exception e){diagnosticStatus="Save failed · "+e.GetBaseException().Message;}
             finally{Interlocked.Decrement(ref inFlight);}
          }
       },TaskScheduler.Default);
    }catch(Exception e){diagnosticStatus="Diagnostics · "+e.GetBaseException().Message;}
 }
 void SelectRecord(string path,bool marked=false){
    var record=path==null?null:Calibration.Load(path);
    var image=path==null?null:Calibration.Image(path,marked);
    if(selectedImage!=null)selectedImage.Dispose();
    if(path!=archive){fieldIndex=0;showWhole=false;}
    selectedImage=image;selected=record;archive=path;showMarked=marked;
 }
 void Browse(int direction){
    try{
       var files=Calibration.Files(Calibration.Root);
       if(files.Length==0){diagnosticStatus="No saved observations yet.";return;}
       int current=Array.IndexOf(files,archive);
       int index=current<0||direction==0?files.Length-1:Math.Max(0,Math.Min(files.Length-1,current+direction));
       SelectRecord(files[index]);
       diagnosticStatus="Saved image "+(index+1)+" of "+files.Length;
    }catch(Exception e){diagnosticStatus=e.Message;}
 }
 void ManageStorage(bool delete){
    if(!pending.IsCompleted||replayStop!=null){diagnosticStatus="Wait for writing or replay to finish.";return;}
    try{
       if(delete){
          if(MessageBox.Show(this,"Delete the local diagnostic recordings? Approved examples and regular screenshots will be kept.",
                "Delete diagnostics",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
          recording=false;SelectRecord(null);BeginSession();Calibration.Trim(Calibration.Root,0);
          diagnosticStatus="Diagnostics cleared · approved examples kept";
       }else NumberDialog("Local diagnostic storage in GB",limitGB,50,n=>{
          if(n<limitGB&&MessageBox.Show(this,"Remove oldest unprotected recordings above the new limit?","Reduce storage",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
          DB.SafeWrite(DB.FilePath("diagnostic-limit.txt"),System.Text.Encoding.UTF8.GetBytes(n.ToString()));
          limitGB=n;SelectRecord(null);Calibration.Trim(Calibration.Root,Limit);diagnosticStatus="Storage limit updated";
       },1);
    }catch(Exception e){diagnosticStatus=e.Message;}
 }
 async void ReplayRecording(){
    if(replayStop!=null){replayStop.Cancel();return;}
    if(selected==null)return;
    string id=selected.Session;
    var stop=replayStop=new CancellationTokenSource();
    diagnosticStatus="Re-reading saved frames locally…";
    try{diagnosticStatus=await Task.Run(()=>Calibration.ReplaySession(Calibration.Root,id,stop.Token));}
    catch(OperationCanceledException){diagnosticStatus="Replay stopped";}
    catch(Exception e){diagnosticStatus=e.GetBaseException().Message;}
    finally{stop.Dispose();replayStop=null;if(!IsDisposed)Invalidate();}
 }
}
}
