using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.IO;
namespace Midway {
public static partial class Program {
 static partial void Start(){
   bool first;
   using(var single=new System.Threading.Mutex(true,"Local\\MidwayPlayerGuide_Win",out first)){
     if(!first&&Environment.GetCommandLineArgs().Contains("--after-update")){
        try{first=single.WaitOne(30000);}catch(System.Threading.AbandonedMutexException){first=true;}
     }
     if(!first){MessageBox.Show("Midway Guide is already open. Look for it on your taskbar.","Midway Guide");return;}
     try{Application.Run(new Desk());}finally{single.ReleaseMutex();}
   }
 }
}
public partial class Desk {
 const int W=1192,H=788;
 public Profile P;public Run R;
 internal Run preview;
 internal const int PlanSection=6;
 public int Tab,Mode,Detail=PlanSection;
 int over=-1;
 float zoom=1,marginX,marginY;
 List<Tuple<Rectangle,Action>> hits=new List<Tuple<Rectangle,Action>>();
 Graphics g;
 readonly Icon appIcon=new Icon(typeof(Desk),"Midway.ico");
 readonly Bitmap emblem;
 static Color bg=Ink.Bg,layer=Ink.Layer,line=Ink.Line,up=Ink.Raised,white=Ink.Paper,sub=Ink.Dim,muted=Ink.Faint,mint=Ink.Mint,gold=Ink.Gold,dark=Ink.Dark;
 public Desk(){
   P=Profile.Load();R=new Run{Hero=P.LastHero,Diff=P.Difficulty};
   BackColor=bg;Text=GuideVersion.Label+"    /    Puppet King";StartPosition=FormStartPosition.CenterScreen;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;KeyPreview=true;
   var area=Screen.PrimaryScreen.WorkingArea;
   float fac=Math.Min(1.22f,Math.Min((area.Width-32f)/W,(area.Height-66f)/H));
   ClientSize=new Size((int)(W*fac),(int)(H*fac));MinimumSize=new Size(820,556);ResizeRedraw=true;
   Icon=appIcon;
   using(var large=new Icon(appIcon,64,64))emblem=large.ToBitmap();
 }
 protected override void Dispose(bool disposing){
   base.Dispose(disposing);
   if(disposing){emblem.Dispose();appIcon.Dispose();}
 }
 void Save(){if(ReplayTest)return;try{P.Save();}catch(Exception ex){DB.Warning="Could not save progress. "+ex.Message;}}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);Draw(e.Graphics,ClientSize);}
 protected override void OnActivated(EventArgs e){base.OnActivated(e);Invalidate();}
 protected override void OnMouseMove(MouseEventArgs e){
    int i=Hit(e.X,e.Y);if(i!=over){over=i;Cursor=i<0?Cursors.Default:Cursors.Hand;Invalidate();}
 }
 protected override void OnMouseLeave(EventArgs e){over=-1;Invalidate();}
 int Hit(int x,int y){return hits.FindLastIndex(t=>t.Item1.Contains((int)((x-marginX)/zoom),(int)((y-marginY)/zoom)));}
 protected override void OnMouseDown(MouseEventArgs e){
    int i=Hit(e.X,e.Y);if(i<0||e.Button!=MouseButtons.Left)return;
    generation++;eyes.ResetShopAdvice();over=-1;hits[i].Item2();Invalidate();
 }
 protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Escape&&Tab==1&&RecipeItem!=null){recipes.Pop();Invalidate();}else if(e.KeyCode==Keys.Escape&&Tab!=0){Tab=0;Invalidate();}else if(e.KeyCode==Keys.F8&&!shortcut){Toggle();}base.OnKeyDown(e);}
 void Add(int x,int y,int w,int h,Action a){hits.Add(Tuple.Create(new Rectangle(x,y,w,h),a));}
 void T(string t,int x,int y,int w,int h,float fs,Color c,bool bold=false,int align=0){Ink.Text(g,t,x,y,w,h,fs,c,bold,align);}
 new void Tag(string s,int x,int y,int w,Color? c=null){T(s,x,y,w,21,11,c??muted,true);}
 void Box(int x,int y,int w,int h,Color c,int rad=9,Color? edge=null,float stroke=1){Ink.Box(g,x,y,w,h,c,rad,edge,stroke);}
 void Button(string t,int x,int y,int w,int h,Action click,bool active=false,bool solid=false){
   bool hover=over==hits.Count;Add(x,y,w,h,click);
   Box(x,y,w,h,solid?mint:active?Ink.C("183A38"):hover?Ink.C("314460"):up,7,active||solid?mint:line);
   T(t,x+4,y,w-8,h,13,solid?dark:active?mint:white,true,1);
 }
 void ImageAt(string id,int x,int y,int w,int h,int radius=7,bool shade=false){
    Bitmap image;
    if(!Art.Portrait.TryGetValue(id,out image)&&!Art.Icons.TryGetValue(id,out image)){
      Box(x,y,w,h,up,radius);T(string.Concat(DB.Name(id).Split(' ').Where(v=>v.Length>0).Take(2).Select(v=>v[0])),x,y,w,h,16,sub,true,1);return;
    }
    var state=g.Save();
    using(var path=Ink.Path(new RectangleF(x,y,w,h),radius)){
      g.SetClip(path);float f=Math.Max((float)w/image.Width,(float)h/image.Height);
      g.DrawImage(image,x+(w-image.Width*f)/2,y+(h-image.Height*f)*.23f,image.Width*f,image.Height*f);
      if(shade)using(var paint=new SolidBrush(Color.FromArgb(146,9,16,31)))g.FillRectangle(paint,x,y,w,h);
    }
    g.Restore(state);
 }
 void OpenMenu(IEnumerable<string> ids,Func<string,string> title,Action<string> selected){
   var list=ids.ToList();
   using(var dialog=new Form{Icon=appIcon,Text="Midway Guide  /  Select",ClientSize=new Size(445,502),StartPosition=FormStartPosition.CenterParent,BackColor=bg,MinimizeBox=false,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
    var box=new TextBox{Location=new Point(17,18),Width=411,Font=Ink.Face(18),BackColor=up,ForeColor=white,BorderStyle=BorderStyle.FixedSingle};
    var items=new ListBox{Location=new Point(17,58),Size=new Size(411,425),Font=Ink.Face(17),BackColor=layer,ForeColor=white,BorderStyle=BorderStyle.None,IntegralHeight=false};
    var filtered=new List<string>();Action populate=()=>{
      items.BeginUpdate();items.Items.Clear();filtered=list.Where(x=>DB.Key(title(x)).Contains(DB.Key(box.Text))).ToList();
      foreach(var id in filtered)items.Items.Add("  "+title(id));if(filtered.Count>0)items.SelectedIndex=0;items.EndUpdate();
    };
    Action choose=()=>{if(items.SelectedIndex>=0){selected(filtered[items.SelectedIndex]);dialog.Close();}};
    box.TextChanged+=(s,e)=>populate();items.DoubleClick+=(s,e)=>choose();dialog.KeyPreview=true;dialog.KeyDown+=(s,e)=>{
      if(e.KeyCode==Keys.Escape)dialog.Close();if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;choose();}
      if(box.Focused&&e.KeyCode==Keys.Down&&items.SelectedIndex+1<items.Items.Count){items.SelectedIndex++;e.SuppressKeyPress=true;}
      if(box.Focused&&e.KeyCode==Keys.Up&&items.SelectedIndex>0){items.SelectedIndex--;e.SuppressKeyPress=true;}
    };
    dialog.Controls.Add(box);dialog.Controls.Add(items);populate();dialog.ShowDialog(this);
   }
 }
 void NumberDialog(string title,int val,int max,Action<int> accept,int min=0){
    using(var f=new Form{Icon=appIcon,Text=title,BackColor=bg,FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(310,100),MaximizeBox=false,MinimizeBox=false}){
      var num=new NumericUpDown{Minimum=min,Maximum=max,Value=Math.Max(min,Math.Min(val,max)),Location=new Point(25,31),Width=140,Font=Ink.Face(20),BackColor=up,ForeColor=white};
      var save=new Button{Text="Update",Location=new Point(180,28),Size=new Size(108,40),Font=Ink.Face(15,true),BackColor=mint,ForeColor=bg,DialogResult=DialogResult.OK};
      f.Controls.Add(num);f.Controls.Add(save);f.AcceptButton=save;num.Select(0,10);if(f.ShowDialog(this)==DialogResult.OK)accept((int)num.Value);
    }
 }
 void ChooseLevel(){
    OpenMenu(Enumerable.Range(1,6).Select(n=>n.ToString()),s=>s+"   "+Coach.Levels[int.Parse(s)],s=>{R.Diff=P.Difficulty=int.Parse(s);if(preview!=null)preview.Diff=R.Diff;Save();});
 }
 // Inspecting an option must never lock the reader, change the real run
 // or make a candidate eligible for automatic victory credit.
 internal void PreviewGuide(string id){
    preview=new Run{Hero=id,Diff=R.Diff,Team=R.Team.Where(h=>h!=id).ToList(),ManualTeam=R.ManualTeam};
    recipes.Clear();page=0;Detail=PlanSection;Tab=1;
 }
 internal void FollowGuide(){
    if(preview!=null)ChooseMine(preview.Hero);
    else{
      eyes.Arm(R.Hero,true);review=false;
      if(R.Lineup.Contains(R.Hero))R.SetLineup(R.Lineup,R.Hero,R.Viewing);
      else R.Mine=R.Hero;
      R.Team.Remove(R.Hero);
    }
    LastScan="Tracking "+DB.Name(R.Hero)+" by request";
 }
 void SelectHero(string id){
    ChooseMine(id);Tab=1;
 }
 void ChooseMine(string id){
    var prior=R;
    if(prior.Hero!=id)R=new Run{Hero=id,Diff=prior.Diff,ManualTeam=prior.ManualTeam,Team=prior.Team.Where(h=>h!=id).ToList()};
    if(prior.Lineup.Contains(id))R.SetLineup(prior.Lineup,id,prior.Viewing);
    else{R.Mine=id;R.Viewing=null;R.Lineup=new string[0];R.Team.Remove(id);}
    P.LastHero=id;NewRun(true);Save();
 }
 void DrawLineup(){
    string[] picks=R.Lineup.Length==4&&!R.ManualTeam?R.Lineup:new[]{R.Mine}.Concat(R.Team).Where(id=>id!=null).Distinct().Take(4).ToArray();
    Tag("LINEUP    /    "+picks.Length+" OF 4"+(R.ManualTeam?"    /    MANUAL":""),840,329,302,mint);
    for(int i=0;i<4;i++){
       int y=355+67*i;
       if(i>=picks.Length){Box(840,y,303,64,bg,8);T("Waiting for a pick",855,y,269,64,14,muted);continue;}
       string id=picks[i];bool mine=id==R.Mine,view=id==R.Viewing;
       Color tone=mine?mint:view?gold:Ink.C("9BCAFF");
       bool hover=over==hits.Count;
       Add(840,y,303,64,()=>ChooseMine(id));
       Box(840,y,303,64,mine?Ink.C("183A38"):hover?up:bg,8,hover?white:mine?mint:line);
       ImageAt(id,847,y+6,51,52);
       string name=DB.Name(id);
       T(name,908,y,156,64,name.Length>=16?13:15,white,true);
       T(mine?"YOU":view?"VIEWING":R.Mine==null?"PICKED":"ALLY",1065,y,66,64,11,tone,true,2);
    }
    T(R.Mine==null?"Select your hero above.":"Select a row to change your hero.",841,629,305,28,14,sub);
    if(R.Mine!=null)Button("Open my run guide",841,668,301,40,()=>Tab=1,true);
    else T("Your hero is unconfirmed.",841,668,302,40,15,gold,true);
 }
 public void Draw(Graphics graphics,Size size){
    g=graphics;g.Clear(bg);var original=g.Save();
    zoom=Math.Min((float)size.Width/W,(float)size.Height/H);
    marginX=(size.Width-zoom*W)/2;marginY=(size.Height-zoom*H)/2;
    g.TranslateTransform(marginX,marginY);g.ScaleTransform(zoom,zoom);
    g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
    hits.Clear();Box(0,0,W,74,layer,0);Box(0,73,W,1,line,0);
    g.DrawImage(emblem,23,13,48,48);
    T(GuideVersion.Label,79,10,190,33,18,white,true);Tag(ReplayTest?"REPLAY TEST     /     UNSAVED":"DOTA  2     /     MADNESS",81,39,204,ReplayTest?gold:mint);
    string[] tabs={"Draft room","Run guide","Courier","Overlay",recording?"Vision • REC":"Vision"};
    for(int i=0;i<tabs.Length;i++){
      int n=i,x=269+i*111;bool hover=over==hits.Count;Add(x,12,110,58,()=>{Tab=n;});
      T(tabs[i],x,13,110,47,15,Tab==i?mint:hover?white:sub,true,1);if(Tab==i)Box(x+9,70,92,3,mint,1);
    }
    Box(841,30,9,9,enabled?mint:gold,5);T(Status,858,16,202,39,13,sub);
    Button(enabled?"Pause":"Resume",1062,18,102,36,Toggle,!enabled);
    if(Tab!=1){preview=null;recipes.Clear();}
    if(Tab==0||Tab==2)Draft(Tab==2);else if(Tab==1)Guide();else if(Tab==4)Inspector();else Setup();
    Box(29,744,W-58,1,line,0);
    Tag("DOTA "+DB.Version,30,756,104);
    T(ReplayTest?"Replay test is on. Turn it off in Overlay before playing a live run.":DB.Warning!=""?DB.Warning:review?"Result needs review. Check Courier to confirm your hero.":DB.Update+"    /    "+DB.Data.generated.Substring(0,10),128,749,460,34,13,ReplayTest||DB.Warning!=""||review?gold:sub);
    Button(update!=null&&!updateBusy?(readyPath==null?"Update to ":"Restart ")+update.Number:updateStatus,602,750,174,31,UpdateClick,false,update!=null&&!updateBusy);
    T((shortcut?"Ctrl + Alt + F8":"F8 in app")+"  Pause     /     "+CaptureKeys+(captureKey==Keys.None?"":"  Screenshot"),785,749,375,34,13,sub,false,2);
    g.Restore(original);g=null;
 }
 void Draft(bool courier){
   var coach=new Coach(R);
   var choices=new DraftChoices(coach,P,P.Cogs,DB.Heroes,R.DraftLocks);
   var best=choices.TeamFit;var next=choices.Uncleared;
   bool shared=choices.Shared;
   bool lineup=R.Mine!=null||!R.ManualTeam&&R.Lineup.Length==4;
   string heading=R.Mine!=null?"Your hero · "+DB.Name(R.Mine):lineup?"All four heroes picked":
      P.Clears.Count==DB.Heroes.Count?"Courier collection complete":"Pick your next hero";
   string view=R.Viewing!=null?"Player View follows "+DB.Name(R.Viewing)+". ":"";
   T(courier?"Courier progress":heading,28,89,782,46,32,white,true);
   T(courier?"Select a hero to add or undo a confirmed Puppet King or Insanity clear.":
      lineup?view+(R.Mine==null?"Select yourself in the lineup on the right.":"Your hero is marked YOU. Select a row to change it."):
      R.ManualTeam?"Manual team active. Choose Reset to auto to read teammates from Dota again.":
      "The overlay reads locked picks in Dota. Select a teammate here to switch to manual.",30,137,680,24,15,sub);
   Button(R.Diff+"   "+Coach.Levels[R.Diff]+"   ▾",832,105,170,40,ChooseLevel);
   Button(P.Cogs+" Cogs   ✎",1014,105,149,40,()=>NumberDialog("Available Cogs",P.Cogs,99999,n=>{P.Cogs=n;Save();}));
   if(R.Diff<5)Tag("COURIER CLEARS NEED TIER 5 OR HIGHER",835,149,330,gold);
   if(!courier){
     Button("Teammates",30,180,133,34,()=>Mode=0,Mode==0);Button("Unlocks",172,180,107,34,()=>Mode=1,Mode==1);
     Button("My hero",288,180,101,34,()=>Mode=2,Mode==2);
     T(Mode==0?lineup?"Edit teammates manually":"Select up to three allies":Mode==1?"Toggle heroes you have unlocked":"Pick a hero to open their guide",404,178,290,38,14,sub);
     Button(R.ManualTeam?"Reset to auto":"Reset team",683,180,111,34,()=>{R.Team.Clear();R.ManualTeam=false;R.SetLineup(new string[0],null,null);NewRun(false);});
   }else{
     Tag("COSMIC CHAOS BABY ROSHAN",30,185,350,gold);
     T(review?"Check your last result":"Local checklist   /   "+P.Clears.Count+" of 31",390,176,402,39,15,review?gold:sub,true,2);
   }
   for(int i=0;i<DB.Heroes.Count;i++){
      string id=DB.Heroes[i];int x=30+i%8*96,y=231+i/8*125;
      bool clear=P.Clears.Contains(id),owned=choices.Unlocked(id),ally=R.Team.Contains(id),hover=over==hits.Count;
      bool a=!courier&&!lineup&&best!=null&&id==best.Id,b=!courier&&!lineup&&next!=null&&id==next.Id;
      bool mine=R.Mine==id,viewed=R.Viewing==id,picked=lineup&&!R.ManualTeam&&R.Lineup.Contains(id);
      string badge=mine?"YOU":viewed&&(!R.ManualTeam||ally)?"VIEW":picked&&R.Mine==null?"PICKED":ally?"ALLY":null;
      Color tone=mine?mint:viewed?gold:Ink.C("9BCAFF");
      Add(x,y,89,116,()=>{
        if(courier){if(clear)P.Clears.Remove(id);else P.Credit(id,5,true);review=false;Save();}
        else if(Mode==1){
           R.DraftLocks=R.DraftLocks.Where(k=>k!=id).ToArray();
           if(!owned){if(!P.Owned.Contains(id))P.Owned.Add(id);}
           else if(!DB.Free.Contains(id))P.Owned.Remove(id);
           Save();
        }
        else if(Mode==2)SelectHero(id);
        else if(mine)Tab=1;
        else if(ally){R.Team.Remove(id);R.ManualTeam=true;}
        else if(R.Team.Count<3){R.Team.Add(id);R.ManualTeam=true;}
      });
      Color rim=courier?(clear?gold:line):badge!=null?tone:a?mint:b?gold:line;
      bool outlined=!courier&&P.OutlineClears&&clear;
      if(outlined)rim=Ink.CourierRed;
      else if(hover)rim=white;
      Box(x,y,89,116,layer,8);ImageAt(id,x+1,y+1,87,85,7,courier?!clear:!owned);
      if(courier&&clear||a&&b){Box(x+5,y+6,25,22,bg,4);Ink.Crown(g,x+8,y+10,19,gold);}
      else if(!courier&&badge!=null){int bw=badge=="PICKED"?55:44;Box(x+5,y+5,bw,20,tone,4);T(badge,x+6,y+4,bw-2,21,11,dark,true,1);}
      else if(!courier&&!owned){Box(x+5,y+6,41,19,bg,5);T("100",x+5,y+5,41,20,11,gold,true,1);}
      else if(clear){Box(x+5,y+5,21,20,bg,4);T("✓",x+5,y+4,21,20,14,gold,true,1);}
      if(!courier&&!owned&&(badge!=null||a&&b)){
         Box(x+43,y+62,41,19,bg,5);T("100",x+43,y+62,41,20,11,gold,true,1);
      }
      var name=DB.Name(id).Replace("Keeper of the Light","Keeper").Replace("Legion Commander","Legion Cmdr.").Replace("Crystal Maiden","C. Maiden").Replace("Spirit Breaker","S. Breaker").Replace("Troll Warlord","Troll");
      T(name,x+1,y+85,87,28,name.Length>10?11:12,white,true,1);
      Box(x,y,89,116,Color.Transparent,8,rim,outlined?3:rim==line?1:2);
   }
   Box(702,606,89,116,layer,8,line);
   T(P.Clears.Count+"/31",702,632,89,38,21,gold,true,1);T("CLEARED",702,666,89,24,10,sub,true,1);
   int rx=820;Box(rx,180,343,550,layer,13,line);
   Tag("COSMIC CHAOS BABY ROSHAN",rx+20,198,310,gold);
   T(P.Clears.Count+" / 31",rx+17,216,163,48,31,white,true);
   T((31-P.Clears.Count)+" remaining",rx+160,224,164,34,14,sub,false,2);
   for(int i=0;i<31;i++)Box(rx+20+i*10,273,7,8,i<P.Clears.Count?gold:Ink.C("384760"),2);
   if(!courier){
      bool hover=over==hits.Count;
      Add(837,288,308,35,()=>{P.OutlineClears=!P.OutlineClears;Save();});
      Box(841,296,19,19,P.OutlineClears?Ink.CourierRed:bg,4,hover?white:P.OutlineClears?Ink.CourierRed:muted,1.5f);
      if(P.OutlineClears)Ink.Text(g,"✓",840,294,21,22,15,dark,true,1,"Segoe UI Symbol");
      T("Outline courier clears in red",871,287,272,36,14,hover?white:sub,true);
   }
   if(courier){
     T(P.Clears.Count==31?"Collection complete":"Cleared heroes",rx+20,305,303,35,21,white,true);
     int ct=0;foreach(string id in P.Clears){ImageAt(id,rx+20+ct%6*51,355+ct/6*49,43,43);ct++;}
     T("Repeat wins count once.",rx+20,645,301,27,15,sub);
     Button("Back to draft",rx+20,675,302,38,()=>Tab=0,true);
   }else if(lineup)DrawLineup();
   else{
     Candidate(next,329,"COURIER PICK",shared?mint:gold,shared,choices);
     if(!shared&&best!=null)Candidate(best,462,"BEST TEAM FIT",mint,false,choices);
     else if(shared){
       Box(839,465,305,101,Ink.C("262C34"),8);
       Ink.Crown(g,856,482,23,gold);T("Also the best team fit",889,470,245,35,16,gold,true);
       T("Win on Tier 5+ for courier credit.",855,510,284,34,14,sub);
     }
     Tag("CURRENT TEAM    /    "+R.Team.Count+" OF 3    /    "+(R.ManualTeam?"MANUAL":"AUTO"),840,592,302);
     for(int i=0;i<3;i++){Box(841+i*52,621,44,41,up,7,line);if(i<R.Team.Count)ImageAt(R.Team[i],841+i*52,621,44,41);else T("+",841+i*52,620,44,41,18,sub,false,1);}
     T(DB.Heroes.Count(choices.Unlocked)+"/31 unlocked",997,621,144,41,13,sub,false,2);
     T(coach.F.Guides.matches.ToString("N0")+" Tier 4+ runs   ·   all heroes",840,676,306,33,14,sub);
   }
 }
 void Candidate(Pick p,int y,string title,Color tone,bool crown,DraftChoices choices){
   Tag(title,840,y,296,tone);
   if(p==null){T(choices.Blocked??"No eligible hero yet",840,y+28,304,32,14,sub);return;}
   bool hover=over==hits.Count;Add(838,y+22,313,99,()=>PreviewGuide(p.Id));
   ImageAt(p.Id,841,y+29,64,74);Box(841,y+29,64,74,Color.Transparent,7,hover?white:tone,2);
   if(crown)Ink.Crown(g,887,y+22,22,gold);
   T(p.Label,919,y+24,225,32,19,white,true);T(p.Why,919,y+56,231,22,13,sub);
   T((choices.Unlocked(p.Id)?"Preview guide":"Preview  ·  100 Cogs to unlock")+"   →",919,y+80,224,25,13,tone,true);
   Box(840,y+123,302,1,line,0);
 }
}
}
