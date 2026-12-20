using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Midway {
public partial class Desk {
 int fieldIndex;
 bool showMarked,showWhole;
 void Inspector(){
    var entry=selected??latest;
    T("Vision inspector",30,91,395,39,27,white,true);
    T(failureKey?"Ctrl + Alt + F7   /   Report a reading in Dota":"Report hotkey unavailable",31,130,455,25,14,sub);
    Button(recording?"Stop recording":"Start calibration",527,101,170,42,SetRecording,recording,!recording);
    Button(limitGB+" GB limit",708,101,110,42,()=>ManageStorage(false));
    Button("Delete diagnostics",829,101,174,42,()=>ManageStorage(true));
    Button("Latest saved",1014,101,148,42,()=>Browse(0));
    Box(30,170,1132,68,layer,9,line);
    var facts=entry==null?null:entry.Facts;
    Tag(selected!=null?"SAVED OBSERVATION":"LAST OBSERVATION",47,180,203,mint);
    T(facts==null?"Waiting for Dota":facts.Screen+"  ·  "+entry.Elapsed+" ms",47,199,290,30,16,white,true);
    int left=334;
    foreach(var key in new[]{VisionFacts.Current,VisionFacts.Previous,VisionFacts.Unsure,VisionFacts.Missing}){
       int width=key==VisionFacts.Previous?184:125;
       Tag(key.ToUpperInvariant(),left,180,width-2);
       T(facts==null?"–":facts.Fields.Count(f=>f.Confidence==key).ToString(),left,199,width-2,29,19,key==VisionFacts.Unsure?gold:white,true);
       left+=width;
    }
    if(selected!=null){
       Button("‹",927,186,44,36,()=>Browse(-1));Button("›",979,186,44,36,()=>Browse(1));
       Button("Live",1031,186,111,36,()=>SelectRecord(null));
    }else T(recording?"Recording locally":"Recording off",910,178,229,47,15,recording?gold:sub,true,2);
    Box(30,253,623,433,layer,10,line);Box(669,253,493,433,layer,10,line);
    Tag("FIELD",49,268,190);Tag("VALUE",263,268,190);Tag("CONFIDENCE",476,268,160);
    int count=facts==null?0:facts.Fields.Count;
    if(fieldIndex>=count||fieldIndex<0)fieldIndex=0;
    int start=fieldIndex/10*10;
    if(count==0){
       T("No fields to inspect yet",50,336,580,37,22,white,true,1);
       T("The last live scan appears here when Dota is in focus.",51,380,577,31,15,sub,false,1);
       T("Use Latest saved to review a report or a calibration run.",51,412,577,31,15,sub,false,1);
    }
    for(int i=start;i<Math.Min(count,start+10);i++){
       var field=facts.Fields[i];int n=i,y=299+(i-start)*33;
       if(i==fieldIndex||over==hits.Count)Box(40,y,603,32,i==fieldIndex?Ink.C("1A3A3B"):up,5);
       Add(40,y,603,32,()=>{fieldIndex=n;showWhole=false;});
       T(field.Key,49,y,208,32,13,white,true);
       T(field.Value==""?"–":field.Value,263,y,205,32,13,sub);
       T(field.Confidence,476,y,159,32,13,field.Confidence==VisionFacts.Current?mint:field.Confidence==VisionFacts.Unsure?gold:sub);
    }
    T(count==0?"No readings":(start+1)+" – "+Math.Min(count,start+10)+" of "+count,49,638,282,36,14,sub);
    if(start>0)Button("‹ Previous",414,638,110,34,()=>fieldIndex=start-10);
    if(start+10<count)Button("Next ›",532,638,100,34,()=>fieldIndex=start+10);
    var fieldNow=count==0?null:facts.Fields[fieldIndex];
    Tag("EVIDENCE",687,268,151,mint);
    if(selectedImage!=null){
       Button(showWhole?"Region":"Whole image",873,263,123,32,()=>showWhole=!showWhole);
       Button(showMarked?"Show clean":"Show marks",1007,263,137,32,()=>{
          try{SelectRecord(archive,!showMarked);}catch(Exception ex){diagnosticStatus=ex.Message;}
       });
    }
    Box(686,308,458,188,bg,6);
    if(selectedImage!=null){
       var bounds=new Rectangle(Point.Empty,selectedImage.Size);
       var region=showWhole||fieldNow==null||fieldNow.Area.IsEmpty?bounds:
          Rectangle.Intersect(bounds,Rectangle.Inflate(fieldNow.Area,14,13));
       if(region.Width<=0||region.Height<=0)region=bounds;
       float ratio=Math.Min(448f/region.Width,178f/region.Height);
       int dw=(int)(region.Width*ratio),dh=(int)(region.Height*ratio);
       g.DrawImage(selectedImage,new Rectangle(915-dw/2,402-dh/2,dw,dh),region,GraphicsUnit.Pixel);
    }else{
       T(recording?"Recording local samples":"Screenshots stay off during ordinary play.",694,358,442,35,16,white,true,1);
       T("Open a saved report to inspect its pixels.",694,397,442,32,14,sub,false,1);
    }
    T(fieldNow==null?"Select a field":fieldNow.Key+"  ·  "+(fieldNow.Value==""?"?":fieldNow.Value),688,505,455,29,15,white,true);
    T(fieldNow==null?"":fieldNow.Source,688,534,455,26,14,sub);
    T(entry==null?"":entry.Reason+"  ·  "+entry.At.Substring(11,8)+" UTC",688,561,455,25,13,muted);
    T(entry==null?"":entry.Advice,688,587,455,31,13,gold,true);
    if(selected!=null){
       if(fieldNow!=null)Button("Correct & approve",688,633,211,36,()=>ApproveField(fieldNow),true);
       Button(replayStop!=null?"Stop replay":"Replay recording",910,633,233,36,ReplayRecording);
    }else T("Only approved examples become build checks.",688,630,455,39,14,sub);
    T(diagnosticStatus==""?"Local only  /  Save a report to review a single decision. Calibration also samples transitions and unchanged screens.":diagnosticStatus,31,694,937,44,14,sub);
    T("Missed saves  "+dropped,966,694,192,44,13,dropped>0?gold:muted,false,2);
 }
 void ApproveField(Observation field){
    using(var dialog=new Form{Icon=appIcon,Text="Approve a vision example",BackColor=bg,FormBorderStyle=FormBorderStyle.FixedDialog,
       StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(540,219),MaximizeBox=false,MinimizeBox=false}){
       var label=new Label{Text=field.Key+"  /  Expected value",ForeColor=white,Font=Ink.Face(16,true),Bounds=new Rectangle(20,19,500,28)};
       var input=new TextBox{Text=field.Value,Font=Ink.Face(17),BackColor=up,ForeColor=white,Bounds=new Rectangle(20,53,500,34)};
       var note=new Label{Text="Use ? for an unreadable field. Approval keeps both images and tests this value on every build. It does not change your run or train the guide.",
          ForeColor=sub,Font=Ink.Face(14),Bounds=new Rectangle(20,96,495,56)};
       var save=new Button{Text="Approve example",Font=Ink.Face(15,true),BackColor=mint,ForeColor=bg,
          DialogResult=DialogResult.OK,Bounds=new Rectangle(317,163,202,37)};
       var cancel=new Button{Text="Cancel",Font=Ink.Face(15,true),BackColor=up,ForeColor=white,DialogResult=DialogResult.Cancel,Bounds=new Rectangle(194,163,112,37)};
       dialog.Controls.AddRange(new Control[]{label,input,note,save,cancel});dialog.CancelButton=cancel;
       if(dialog.ShowDialog(this)!=DialogResult.OK)return;
       try{
          Calibration.Approve(archive,Calibration.Approved,field.Key,input.Text);
          diagnosticStatus="Approved · "+field.Key+" = "+input.Text.Trim()+" · protected from cleanup";
       }catch(Exception ex){diagnosticStatus="Approval failed · "+ex.Message;}
    }
 }
}
}
