using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
namespace Midway {
public partial class Desk {
 int page;
 void TogglePlan(){P.HidePlan=!P.HidePlan;Save();Invalidate();}
 StrategyReview strategyReview=new StrategyReview();
 void ToggleReview(){
    if(!P.AiReview){
       if(!StrategyReview.Configured){
          EditReviewKey();
          return;
       }
       if(MessageBox.Show(this,"Send hero, stage, items, souvenirs and eligible build goals to OpenAI for GPT-6 Luna to review when your build changes? API usage may cost money. Player names, screenshots and recordings stay on this PC. You can turn review off here.","Optional AI review",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
    }
    P.AiReview=!P.AiReview;strategyReview=new StrategyReview();R.Review=null;R.Note=null;Save();
 }
 void PlanPage(RunPlan p){
    Tag("PLAN   /   "+p.Boss.ToUpperInvariant(),51,347,182,mint);
    if(!ReplayTest&&preview==null){
       Button("API key",239,344,86,34,EditReviewKey);
       Button(P.AiReview?"AI · "+strategyReview.Status:"AI review off",334,344,139,34,ToggleReview,P.AiReview);
    }
    Button("Recipes",483,344,109,34,()=>{
       if(p.FocusId==null||!HasParts(p.FocusId))FindRecipe();else OpenRecipe(p.FocusId);
    });
    Button(P.HidePlan?"Show in game":"Hide in game",602,344,148,34,TogglePlan,!P.HidePlan);
    T(p.Direction,49,370,528,36,24,white,true);
    T(p.Loadout.Change==null?p.Reason:p.Loadout.Change+" · "+p.Loadout.Reason,50,406,690,23,14,sub);
    Box(48,442,704,72,Ink.C("18363B"),8,Ink.C("2D605A"));
    T(p.Action,60,448,679,29,17,mint,true);
    T(p.Detail,60,477,679,28,14,white);
    string[] labels={"STAGE GOALS","GOLD","REROLLS","TEAM"};
    string[] values={p.Goals,p.Budget,p.Rolls,p.Team};
    for(int i=0;i<labels.Length;i++){
       int y=520+28*i;
       Tag(labels[i],51,y+3,113);
       T(values[i],167,y,582,27,14,i==1?gold:white,i==0);
    }
    Tag("FINAL BUILD",51,636,113);
    T("Click to pin / reset",51,659,113,22,12,sub);
    for(int i=0;i<p.Loadout.EndgameItems.Length;i++){
       int slot=i,x=167+i%3*196,y=632+i/3*28;
       string id=p.Loadout.EndgameItems[i];
       bool pinned=p.Loadout.Pins[i]!=null,hover=over==hits.Count;
       Add(x,y,190,25,()=>p.Loadout.TogglePin(preview??R,slot));
       Box(x,y,190,25,hover?Ink.C("314460"):up,5,pinned?Ink.C("81C8FF"):line);
       ImageAt(id,x+4,y+3,26,19,3);
       int space=pinned?134:151;
       string name=RecipePaths.Label(id);
       T(name,x+34,y,space,25,g.MeasureString(name,Ink.Face(13)).Width>space?11:13,mint);
       if(pinned)Ink.DrawPin(g,x+172,y+6,1);
    }
    Tag("OPTIONS",51,691,113);
    T(string.Join("  ·  ",p.Loadout.Alternates.Select(DB.Name)),167,688,582,27,14,sub);
 }
 void Guide(){
    var R=preview??this.R;
    var c=new Coach(R);string hero=R.Hero;
    ImageAt(hero,30,96,62,70);T(DB.Name(hero),108,90,370,48,30,white,true);Tag((preview!=null?"PREVIEW":R.Mine==hero?"YOU":R.Viewing==hero?"VIEWING":"RUN GUIDE")+"    /    "+Coach.Levels[R.Diff].ToUpperInvariant()+"    /    VIDEO "+c.Strategy.Chapter+" + TIER 4+",110,137,370,mint);
    Button("Change hero   ▾",484,108,148,40,()=>OpenMenu(DB.Heroes,DB.Name,SelectHero));
    Button("Reset run",644,108,113,40,()=>{this.R=new Run{Diff=P.Difficulty,Hero=P.LastHero};NewRun(false);});
    Button("Follow "+DB.Name(hero),769,108,235,40,FollowGuide,true);
    Button("Difficulty "+R.Diff+"   ▾",1016,108,146,40,ChooseLevel);
    Box(30,189,1132,68,layer,9,line);
    Button("Round   "+R.Stage,46,205,123,36,()=>NumberDialog("Current round",R.Stage,13,i=>R.Stage=i,1));
    Button("Gold   "+(R.Gold<0?"?":R.Gold.ToString()),179,205,120,36,()=>NumberDialog("Current gold",R.Gold,99999,i=>R.Gold=i));
    Button("Lives   "+(R.Lives<0?"?":R.Lives.ToString()),309,205,110,36,()=>NumberDialog("Spare lives",R.Lives,12,i=>R.Lives=i));
    Button("Points spent   "+R.Spent,429,205,154,36,()=>NumberDialog("Ability points spent",R.Spent,35,c.SetPoints));
    string nextSkill=c.NextSkill();
    Tag("NEXT SKILL",615,211,96,mint);T(DB.Name(nextSkill),712,200,277,44,19,white,true);
    T(R.LevelButtons!=0?"Available now":"Estimated",986,201,156,43,13,sub,false,2);
    string[] sections={"Items","Souvenirs","Augments","Abilities","Vendors","Upgrades","Plan"};
    for(int i=0;i<sections.Length;i++){int n=i;Button(sections[i],30+(i+1)%7*107,276,100,38,()=>{recipes.Clear();Detail=n;page=0;},Detail==i);}
    Box(30,330,742,398,layer,11,line);
    Box(794,276,368,452,layer,11,line);
    Tag("CURRENT BUILD",816,293,180);
    Button("Allied auras  "+Vision.AuraIds.Count(R.Covered),989,284,150,31,()=>OpenMenu(Vision.AuraIds.OrderByDescending(R.Covered).ThenBy(DB.Name),
      R.AuraLabel,id=>{
        if(R.Covered(id)){R.AddedAuras.Remove(id);R.IgnoredAuras.Add(id);}
        else{R.IgnoredAuras.Remove(id);R.AddedAuras.Add(id);}
      }),Vision.AuraIds.Any(R.Covered));
    var boss=new FinalBoss(R);
    T(boss.Summary,816,317,337,24,14,boss.HasEuls?mint:gold);
    var relics=c.Relics();var items=c.Items();var aug=c.Augments();
    Button("+ Item",816,355,150,34,()=>OpenMenu(items.Select(p=>p.Id).Concat(DB.Data.Guides.Equipment)
       .Where(id=>DB.Data.Guides.Obtainable(id,R.Hero)).Distinct().Except(R.Owned),RecipePaths.Label,s=>R.Owned.Add(s)));
    Button("+ Souvenir",978,355,159,34,()=>OpenMenu(relics.Select(p=>p.Id),
       id=>DB.Name(id)+"  ·  "+SouvenirRoles.For(id).Full,s=>{R.AddRelic(s);page=0;}));
    var held=R.Relics.Concat(R.Owned).ToList();
    // Keep the chapter's item goals visible while there is room below the build.
    if(held.Count<=4&&!R.FinalShop&&Detail!=PlanSection){
      var goals=items.Where(t=>t.Goal==t.Id&&!FinalBoss.IsEscape(t.Id)&&
          !R.AvoidDuplicate(t.Id)&&!c.Strategy.Discouraged(t.Id,R.Stage)&&t.Score>.10).Take(Math.Min(5,7-held.Count)).ToList();
      int y=412+held.Count*31;
      if(goals.Count>0){
        Tag("VIDEO "+c.Strategy.Chapter+(goals.Any(g=>g.Source!=null)?" + SOUVENIRS":"")+"    /    ITEM GOALS",816,y,322,gold);
        foreach(var goal in goals){
          y+=31;ImageAt(goal.Id,817,y,28,24,4);
          T(goal.Label,854,y,194,24,14,white,true);
          T(goal.Source!=null?"Souvenir":(c.Strategy.Timing(goal.Id,R.Stage)??"Build"),1048,y,83,24,13,sub,false,2);
        }
      }else if(held.Count==0)T("No gear yet. Using Tier 4+ priorities.",816,y,322,26,15,white,true);
    }
    int first=0;
    foreach(var k in held.Take(9)){
       string id=k;int y=399+first++*31;bool relic=R.Relics.Contains(id);
       if(over==hits.Count)Box(811,y,335,30,up,4);
       Add(811,y,335,30,()=>{R.RemoveGear(id);page=0;});
       ImageAt(relic?"item_dark_carnival_relic_"+id:id,817,y+2,28,25,4);
       bool inspect=!relic&&HasParts(id);
       if(relic){
          T(DB.Name(id),854,y-2,255,18,13,gold,true);
          T(SouvenirRoles.For(id).Full,854,y+14,255,16,11,sub);
       }else T(DB.Name(id),854,y,inspect?192:260,28,14,white,true);
       if(inspect)Button("Parts",1048,y+2,60,26,()=>OpenRecipe(id));T("×",1111,y,25,27,17,sub,false,1);
    }
    if(held.Count>9)Button("Edit all "+held.Count+" entries",816,681,317,32,()=>OpenMenu(held,DB.Name,s=>{R.RemoveGear(s);page=0;}));
    else T(R.FinalShop?"Last shop · spend for this fight.":R.Lives==0?"Protect your last life.":R.Stage>=9?"Aim for 5 team lives before Encore.":R.Stage==4||R.Stage==8?"Aim for 3 spare lives across the team.":"Keep free rolls for a pre-boss target.",816,681,325,28,14,sub);
    if(RecipeItem!=null){RecipePage(R);return;}
    if(Detail==PlanSection){PlanPage(new RunPlan(c,items));return;}
    List<Pick> rows;
    switch(Detail){
     case 0:rows=items;break;
     case 1:rows=relics;break;
     case 2:rows=aug;break;
     case 3:rows=c.Plan();break;
     case 4:rows=c.Vendors().Where(t=>!t.VendorSkip).GroupBy(t=>t.Id.Split('.')[0]).Select(t=>t.First()).ToList();break;
     default:
       rows=Upgrades.Milestones();
       break;
    }
    if(page*7>=rows.Count)page=0;
    bool reference=R.FinalShop&&Detail==0&&!boss.Active&&!items.Any(p=>p.Source!=null);
    if(reference)rows=rows.OrderBy(item=>item.Label).ToList();
    Tag(reference?"LAST SHOP    /    ITEM REFERENCE    /    CLICK TO ADD":Detail<=1?"PRIORITIES    /    CLICK TO ADD":Detail==2?"AUGMENT    /    SUGGESTED SOCKET":Detail==3?"SKILL PRIORITY    /    FIRST AVAILABLE":Detail==4?"PREFERRED DEALS":"UPGRADE PATH    /    ALL HEROES",48,345,470,mint);
    if(Detail==0)Button("Find recipe",370,341,118,30,FindRecipe);
    T((rows.Count==0?"0":(page*7+1).ToString())+" – "+Math.Min(page*7+7,rows.Count)+" of "+rows.Count,490,340,155,32,13,sub,false,2);
    if(page>0)Button("‹",665,341,40,30,()=>page--);
    if(rows.Count>(page+1)*7)Button("›",712,341,40,30,()=>page++);
    int row=0;
    foreach(var t in rows.Skip(page*7).Take(7)){
       int y=379+row*48;var p=t;
       bool highlight=Detail==3?p.Id==nextSkill:!reference&&row==0&&page==0;
       if((Detail<2&&hits.Count==over)||highlight)Box(41,y,718,45,Ink.C("1E3041"),6);
       bool parts=Detail==0&&HasParts(p.Id);
       if(Detail<2)Add(41,y,parts?630:718,45,()=>{if(Detail==0)R.Owned.Add(p.Id);else R.AddRelic(p.Id);page=0;});
       T((page*7+row+1).ToString("00"),46,y,34,44,12,muted,true,1);
       string icon=Detail==1?"item_dark_carnival_relic_"+p.Id:p.Id;
       if(icon!=null&&Art.Icons.ContainsKey(icon))ImageAt(icon,86,y+6,40,33,4);
       string label=Detail==2?Coach.AugName(p.Id,R.Hero):Detail==0&&DB.Names.ContainsKey(p.Id+"L")?RecipePaths.Label(p.Id):p.Label;
       string detail=reference?"Check the current shop price":p.Why;
       if(Detail==0&&!p.Id.StartsWith("item_recipe_")&&!RecipePaths.InPool(p.Id,R.Hero))detail="Limited offer only";
       else if(Detail==0&&!reference&&p.Source==null&&!detail.StartsWith("Video ")&&!detail.StartsWith("Ally ")&&!detail.StartsWith("Final boss")&&parts)
          detail=string.Join(" + ",RecipePaths.Best(p.Id,R.Owned,R.Hero).Select(RecipePaths.Label));
       if(Detail==4)detail=p.Id.Split('.')[0].Replace("ogremagi","Fortuna").Replace("eggkeeper","Eggmund").Replace("tonko","Keeno").Replace("lifebroker","Asmodeal").Replace("augmentsmith","Shifty").Replace("augmenttuner","Smitty").Replace("souvenirdealer","Crumpy").Replace("scrolldealer","Pogo").Replace("scrappy","Recycleseus");
       if(Detail==4){
          label=char.ToUpperInvariant(detail[0])+detail.Substring(1);
          detail=p.Label+"   ·   "+p.Why;
       }
       if(Detail==1){
          var e=new SouvenirEvidence(c,p.Id);
          T((e.Key?"★ ":"")+label,139,y+1,253,22,14,e.Key?gold:white,true);
          T(SouvenirRoles.For(p.Id).Full,139,y+21,253,21,12,Ink.C("81C8FF"),true);
          T(e.Overall,401,y+1,349,21,13,mint,true);
          string starter=c.AtDoor?c.Strategy.StarterNote(p.Id):null;
          T(starter??e.Fit,401,y+21,349,21,12,sub);
       }else{
          T(label,139,y,Detail==2?336:258,44,14,highlight?mint:white,true);
          T(detail,Detail==2?478:401,y,Detail==2?271:parts?260:349,44,13,sub);
       }
       if(parts)Button("Parts",677,y+7,74,31,()=>OpenRecipe(p.Id));
       row++;
    }
 }
 void ToggleGameData(){
   bool remove=gameData.Enabled;
   string text=remove?"Remove Midway Guide’s Dota data configuration and stop its local listener?":
      "Enable Dota Game State Integration on this PC?\n\nThe guide adds gamestate_integration_midway_guide.cfg in Dota’s configuration folder. Dota will send game updates to this PC only. Disable here to remove that file.";
   if(MessageBox.Show(this,text+"\n\nRestart Dota after changing this setting.","Midway Guide  /  Dota data",
      MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
   if(remove)gameData.Disable();else gameData.Enable();
   lastFields="";lastSample=null;sampleTime=DateTime.MinValue;dataStatus=gameData.Status;
 }
 bool showData;
 GameSample lastSample;
 DateTime sampleTime,refreshDataPanel;
 void DrawDataCheck(){
   bool live=sampleTime==DateTime.MinValue;
   var data=ReplayTest?null:live?GameSample.Parse(gameData.Latest()):lastSample;
   string title=live?"DOTA DATA    /    CURRENT FEED":"DOTA DATA    /    LAST SCAN AT "+sampleTime.ToString("HH:mm:ss");
   Tag(title,52,204,483,mint);
   string status=ReplayTest?"Replay test uses the screen only.":!live&&eyes.cameraFrame?"Player View detected. This scan used the screen only.":!gameData.Enabled?"Enable Dota data to check a live match.":
      live?"Focus Dota in a live Midway match, then return here.":
      data==null?"No usable local player data on this scan.":lastFields==""?"Screen only. No matching fields on this scan.":"Matched or used    ·    "+lastFields;
   Box(51,249,658,50,up,8);
   T(status,64,249,632,50,15,!ReplayTest&&lastFields!=""?mint:white,true);
   Action<int,string,string> row=(i,name,value)=>{
     int y=312+35*i;
     Tag(name,54,y+5,124);
     T(string.IsNullOrEmpty(value)?"—":value,187,y,521,31,14,white);
   };
   row(0,"HERO REPORTED",data!=null&&data.Hero!=null?DB.Name(data.Hero):null);
   row(1,"GOLD",data!=null&&data.Gold>=0?data.Gold.ToString("N0"):null);
   row(2,"DRAFT PICKS",data==null?null:string.Join("  ·  ",data.Picks.Select(DB.Name)));
   row(3,"SKILL LEVELS",data==null?null:string.Join("  ·  ",data.Ranks.Select(p=>DB.Name(p.Key)+" "+p.Value)));
   for(int i=0;i<3;i++){
      var slots=data==null?new string[0]:data.Slots.Skip(i*3).Take(3).ToArray();
      row(4+i,i==2?"BACKPACK":i==1?"SLOTS 4 – 6":"SLOTS 1 – 3",string.Join("  ·  ",slots.Select(k=>k==null?"—":k==""?"Empty":DB.Name(k))));
   }
   T("A dash means data was unavailable. Prices, pins and reward cards come from the screen.",53,553,656,22,13,sub);
 }
 void Setup(){
   T("Overlay setup",29,87,510,49,31,white,true);
   T("English   /   2560 × 1440 borderless   /   Click an item to see its recipe, pin it or replace it",31,137,660,23,15,sub);
   Button(ReplayTest?"Replay test on":"Replay test off",782,103,181,41,ToggleReplay,ReplayTest);
   Button(enabled?"Pause overlay":"Resume overlay",981,103,181,41,Toggle,true);
   Box(30,186,701,399,Ink.C("111B29"),12,line);
   Button(showData?"Alignment":"Check data",564,197,145,36,()=>showData=!showData,showData);
   if(showData)DrawDataCheck();
   else{
   Tag("ALIGNMENT PREVIEW    /    SIMULATED DRAFT",52,204,501);
   var cards=new List<Mark>();
   var state=g.Save();g.TranslateTransform(39,230);
   string[] demo={"axe","oracle","mars","muerta","lina","mirana"};
   for(int i=0;i<6;i++){
     var h="npc_dota_hero_"+demo[i];int x=30+i*105;ImageAt(h,x,112,94,120);T(DB.Name(h),x-3,238,100,22,13,sub,true,1);
     if(P.Clears.Contains(h)){
        if(P.OutlineClears)cards.Add(Mark.ClearedCard(new Rectangle(x,112,94,120)));
     }else if(i==1||i==4)cards.Add(new Mark(new Rectangle(x+11,130,72,72),DB.Name(h),i==1?"Team fit":"Courier pick",i==4));
   }
   Ink.DrawMarks(g,cards,new Size(685,350),P.OffsetX,P.OffsetY);
   g.Restore(state);
   T("Adjust the outlines if they appear off-center on your display.",51,531,659,28,14,sub,false,1);
   }
   Button("X   "+P.OffsetX+" px",31,604,136,38,()=>NumberDialog("Horizontal offset (pixels)",P.OffsetX,150,i=>{P.OffsetX=i;Save();},-150));
   Button("Y   "+P.OffsetY+" px",179,604,136,38,()=>NumberDialog("Vertical offset (pixels)",P.OffsetY,150,i=>{P.OffsetY=i;Save();},-150));
   Button("Center",327,604,102,38,()=>{P.OffsetX=P.OffsetY=0;Save();});
   Button("Test a screenshot…",450,604,281,38,TestImage);
   T(CaptureKeys+(captureKey==Keys.None?"":"    ·    Save Dota with visible highlights"),32,654,500,33,15,mint,true);
   Button("Open screenshots",535,654,196,35,OpenShots);
   T(shotMessage==""?LastScan:shotMessage,32,693,699,30,14,sub);
   Box(756,186,406,543,layer,12,line);
   Tag("LOCAL RECOGNITION",778,205,336,mint);
   T(Art.Status,778,229,365,31,15,white,true);
   T(ReplayTest?"Use Player Perspective with the HUD visible.":"Focus Dota and enter the Midway draft.",778,260,366,24,14,sub);
   T(ReplayTest?"Replay results are discarded.":"Ctrl + Alt + F8 pauses the overlay.",778,284,366,24,14,sub);
   Tag("DOTA GAME STATE INTEGRATION",778,316,364,mint);
   Button(gameData.Enabled?"Disable Dota data":"Enable Dota data",778,343,178,36,ToggleGameData,gameData.Enabled);
   var status=gameData.Status;
   T(status,969,343,168,36,14,status=="Connected"?mint:white,true);
   string fields=status=="Port changed"?"New local port · restart Dota after your match.":
      status=="Port busy"||status=="Listener blocked"||status=="Listener stopped"?"Retrying the local connection automatically.":
      status=="Config conflict"?"Edited configuration left unchanged.":
      ReplayTest?"Replay test uses screen reading only.":!enabled?"Overlay paused.":status=="Connected"?
      (lastFields==""?"Waiting for matching Midway data.":"Last match · "+lastFields):
      status=="Waiting for Dota"?"Restart Dota after enabling.":"Optional · local to this PC";
   T(fields,778,383,367,24,13,sub);
   Box(778,414,360,1,line,0);Tag("STATS & APP UPDATES",778,430,325,mint);
   T(DB.Data.Guides.matches.ToString("N0")+" Tier 4+ runs   /   DC Build Brain",778,457,355,28,15,white,true);
   T("thewondercow guides   ·   Stats "+DB.Data.generated.Substring(0,10),778,487,358,25,14,sub);
   Button(P.Network?"Auto-check on":"Auto-check off",778,527,178,36,()=>{P.Network=!P.Network;Save();if(P.Network){RefreshData();if(update==null)CheckForUpdate(false);}else DB.Update="Local data only";},P.Network);
   Button("Refresh stats",968,527,170,36,RefreshData);
   T("App downloads always ask first.",778,565,360,24,13,sub);
   Tag("ACCOUNT RISK",778,594,360,gold);
   T("Account risk remains uncertain.",778,621,360,25,15,white,true);
   T("Screen readings, Dota data and progress",778,652,365,25,14,sub);
   T("stay on this computer.",778,676,355,25,14,sub);
 }
 void TestImage(){
   using(var dialog=new OpenFileDialog{Filter="Screenshots|*.png;*.jpg;*.jpeg;*.bmp"}){
     if(dialog.ShowDialog()!=DialogResult.OK)return;
     try{
       using(var original=new Bitmap(dialog.FileName))using(var b=new Bitmap(original,original.Size)){
         var reader=new Vision(true);
         if(R.Mine==R.Hero||R.Viewing==R.Hero)reader.Arm(R.Hero,R.Mine==R.Hero);
         var data=System.Threading.Tasks.Task.Run(()=>reader.Preview(b,new Run{Hero=R.Hero,Diff=R.Diff},P)).GetAwaiter().GetResult();
         LastScan="Test · "+data.DisplaySummary;using(var output=new Bitmap(b)){
           var marks=data.Display(P.HidePlan,planKey);
           var items=PanelItems.Visible(marks);
           Stamp(output,marks,P.OffsetX,P.OffsetY);
           using(var f=new Form{Icon=appIcon,Text=LastScan+"   /   No changes saved",Width=1150,Height=720,BackColor=bg,StartPosition=FormStartPosition.CenterParent}){
             var picture=new PictureBox{Image=output,SizeMode=PictureBoxSizeMode.Zoom,Dock=DockStyle.Fill};
             Action repaint=()=>{
                var previous=items;
                marks=data.Display(P.HidePlan,planKey);
                items=PanelItems.Visible(marks);
                items.Restore(previous);
                using(var canvas=Graphics.FromImage(output))canvas.DrawImageUnscaled(b,0,0);
                Stamp(output,marks,P.OffsetX,P.OffsetY);
                picture.Invalidate();
             };
             if(items!=null)picture.MouseClick+=(sender,e)=>{
                if(e.Button!=MouseButtons.Left)return;
                var size=picture.ClientSize;
                float scale=Math.Min((float)size.Width/b.Width,(float)size.Height/b.Height);
                int x=(size.Width-(int)(b.Width*scale))/2,y=(size.Height-(int)(b.Height*scale))/2;
                if(scale<=0||!items.Click(new Point((int)((e.X-x)/scale),(int)((e.Y-y)/scale))))return;
                repaint();
             };
             f.KeyPreview=true;
             f.KeyDown+=(sender,e)=>{
                if(items==null||!items.Editing)return;
                items.Key(e.KeyCode);repaint();
             };
             f.KeyPress+=(sender,e)=>{
                if(items==null||!items.Editing)return;
                items.Type(e.KeyChar);repaint();e.Handled=true;
             };
             f.MouseWheel+=(sender,e)=>{
                if(items==null||!items.Open)return;
                items.Scroll(-Math.Sign(e.Delta)*3);repaint();
             };
             f.Controls.Add(picture);f.ShowDialog(this);
           }
         }
       }
     }catch(Exception ex){LastScan=ex.GetBaseException().Message;}
   }
 }
}
}
