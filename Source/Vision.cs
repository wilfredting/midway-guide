using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace Midway {
public class Mark {
 public Rectangle Box;public string Title,Why;public bool Gold,Crown,Quiet,Estimate,ShopPin,Gear;public Color Tint;
 internal UpgradePlan Board;
 internal RunPlan Panel;
 internal PanelItems Items;
 internal RecipePreview Parts;
 internal RecipeDiagram Diagram;
 internal bool Badge,HideSide,HideFocus,NativeUpgrade,CourierClear;
 internal string Upgrade;
 internal Point UpgradeLink;
 internal Mark Alternative;
 internal int? RollQuote;
 internal string Grade;
 internal SouvenirLabel Souvenir;
 internal List<string> Notes;
 internal string ItemId,BuildId;
 internal string PlanTarget;
 internal bool PlanEstimate,AfterRelease;
 internal int PurchasePrice,PlanCost;
 internal string PurchaseName;
 internal static Mark ClearedCard(Rectangle card){
    return new Mark(card,"",quiet:true){CourierClear=true,Tint=Ink.CourierRed};
 }
 public Mark(Rectangle box,string title,string why="",bool gold=false,bool crown=false,bool quiet=false){
    Box=box;Title=title;Why=why;Gold=gold;Crown=crown;Quiet=quiet;
 }
}
public class Reading {
 internal readonly VisionFacts Facts=new VisionFacts();
 internal RunPlan Backstage;
 internal void RefreshPlan(){
    var guide=new Coach(State);
    Backstage=new RunPlan(guide,guide.Items(OriginalShop??Shop));
 }
 internal Mark Primary{get{return Marks.Count>1&&Marks[0].AfterRelease?Marks[1]:Marks.FirstOrDefault();}}
 internal Vision.ShopScan Shop,OriginalShop;
 internal Vision.ItemPopup Popup;
 internal string HoverItem;
 internal Found HoverGear;
 internal List<Found> Inventory=new List<Found>();
 internal Vision.AugmentCard SocketHover;
 internal string SocketNote;
 internal Vision.Shelf HoverSlot;
 internal bool Obscured,ShoppingBreak,DoorPrize;
 internal readonly Dictionary<string,Rectangle> RewardCards=new Dictionary<string,Rectangle>();
 // Keep progress outlines out of Primary, Summary and the recommendation log.
 internal List<Mark> ClearedCards;
 bool InShop{get{return Shop!=null||Facts.Screen=="Shop";}}
 // Keep the full shop evaluation for the Plan tab, recipes and scan stability.
 // Only a missing personal life warrants an action over the shop itself.
 Mark Prompt{get{
    var pick=Primary;
    if(!InShop||pick==null)return pick;
    return State!=null&&State.Lives==0&&(pick.ItemId=="Extra life"||pick.PlanTarget=="Extra life")?pick:null;
 }}
 public List<Mark> Display(bool collapsed,bool shortcut,bool cycleKey=false,string inspect=null){
    if(ClearedCards!=null)return ClearedCards.Concat(Marks).ToList();
    if(Backstage==null&&!InShop)return Marks;
    var display=new List<Mark>();
    var prompt=Prompt;
    if(Facts.Screen=="HUD")display.AddRange(Marks);
    else if(prompt!=null&&!Obscured)display.Add(prompt);
    if(collapsed||Backstage==null)return display;
    var option=prompt==null?null:prompt.Alternative;
    if(option!=null&&!Obscured&&Facts.Screen=="Vendor"&&
       (Popup==null||!Popup.Box.IntersectsWith(option.Box)))display.Add(option);
    var notes=PlanBadges.Add(this,display);
    var panel=new Mark(Rectangle.Empty,shortcut?"CTRL + ALT + F6":"RUN GUIDE"){
       Panel=Backstage,HideSide=!ShoppingBreak,HideFocus=InShop,Notes=notes,Parts=RecipePreview.For(this,inspect,cycleKey),
       Items=ShoppingBreak?new PanelItems(this):null};
    if(Popup!=null||HoverGear!=null&&HoverGear.Id==HoverItem){
       string id=Popup!=null?Popup.Id:HoverItem;
       if(RecipePaths.Parents(id,Backstage.Hero).Any())
          panel.Diagram=new RecipeDiagram(id,Backstage,Popup!=null?Popup.Box:HoverGear.Box,Shop);
    }else if(inspect!=null&&panel.Parts!=null&&panel.Parts.Id==inspect)
       panel.Diagram=new RecipeDiagram(inspect,Backstage,Rectangle.Empty);
    if(!panel.HideSide||panel.Diagram!=null||Facts.Screen!="HUD")display.Add(panel);
    return display;
 }
 public Run State;public List<Mark> Marks=new List<Mark>();
 public List<string> Unlocked=new List<string>();
 internal string[] CourierClears;
 public string Mode="Waiting for Midway",Clear=null;public int Balance=-1;
 internal string DisplayMode{get{return InShop&&Marks.Any(m=>m.ShopPin)?"Shop":Mode;}}
 internal string DisplaySummary{get{return InShop&&(Prompt==null||Obscured)?DisplayMode:Summary;}}
 public string Summary {get{
   var pick=(Mode.StartsWith("Draft")?Marks.FirstOrDefault(m=>m.Gold):null)??Primary;
   return pick!=null&&!string.IsNullOrWhiteSpace(pick.Title)?Mode+"  /  "+pick.Title:Mode;
 }}
}
public partial class Vision {
 internal static readonly Regex StageCaption=new Regex(@"\b(?:stage|arena|round)\s*([1-3])\s*(?:[-–.]\s*([1-4])|[:\-]?\s*(finale))\b",RegexOptions.IgnoreCase);
 Reader ocr;bool live,known;int wins;string prevVictory="";
 string lastHero="";int seenHero;DateTime lastEvent=DateTime.MinValue;
 bool singlePreview,watchedRun,doorPrizeSeen;
 HashSet<string> earlier=new HashSet<string>();


 string[] priorIcons; // immutable, sorted and includes repeated components
 string[] seenRelics;
 // Team edits can restart the scanner without replacing the current build.
 internal Vision Restart(Run run){
    return new Vision(replay){watchedRun=watchedRun,seenRelics=seenRelics==null?null:seenRelics.Where(run.Relics.Contains).ToArray()};
 }
 HashSet<string> priorRelics=new HashSet<string>();
 // Scan on a copy. A frame can be discarded if focus, window bounds or
 // run changes while Windows OCR is busy. Only accepted scans count.
 internal Vision ForFrame(){
   var next=(Vision)MemberwiseClone();
   next.earlier=new HashSet<string>(earlier);
   next.priorRelics=new HashSet<string>(priorRelics);
   return next;
 }
 public void Reset(){shiftyItem=null;live=known=watchedRun=false;lastEvent=DateTime.MinValue;ClearHistory();}
 public void Arm(string hero,bool manual=false){live=known=true;pinned=manual;lastHero=hero;seenHero=2;lastEvent=DateTime.UtcNow;}
 static int Number(string raw,string pattern,int fallback){
   var m=Regex.Match(raw,pattern,RegexOptions.IgnoreCase);int i;
   return m.Success&&int.TryParse(m.Groups[1].Value.Replace(",",""),out i)?i:fallback;
 }
 public static Readout Find(List<Readout> lines,string q){
   var key=DB.Key(q);if(key.Length==0)return null;
   foreach(var l in lines)if(DB.Key(l.Text)==key)return l;
   if(key.Length<6)return null;
   foreach(var l in lines){
     var t=DB.Key(l.Text);
     if(t.Length>=key.Length&&t.Length<key.Length+5&&t.Contains(key)&&Regex.IsMatch(t.Replace(key,""),"^[0-9]+$"))return l;
     if(key.Length>=8&&Math.Abs(key.Length-t.Length)<=1&&Similar(t,key))return l;
   }
   return null;
 }
 static bool Similar(string a,string b){
    int misses=0,i=0,j=0;while(i<a.Length&&j<b.Length){
      if(a[i]!=b[j]){if(++misses>1)return false;if(a.Length>b.Length){i++;continue;}if(a.Length<b.Length){j++;continue;}}
      i++;j++;
    }
    return misses+(a.Length-i)+(b.Length-j)<=1;
 }
 public Reading Read(Bitmap bmp,Run state,Profile profile){
   if(ocr==null)ocr=new Reader();
   var lines=ocr.Scan(bmp);
   return Evaluate(lines,new Plane(bmp),state,profile);
 }
 public Reading Preview(Bitmap bmp,Run state,Profile profile){
   var lines=new Reader().Scan(bmp);var frame=new Plane(bmp);
   var isolated=ForFrame();isolated.singlePreview=true;
   var a=isolated.Evaluate(lines,frame,state.Clone(),profile);
   // This is one image. Running OCR again cannot corroborate ownership.
   return a;
 }
 static Dictionary<string,Readout> Locate(IEnumerable<Pick> choices,List<Readout> lines,Func<Pick,string> names){
   var map=new Dictionary<string,Readout>();
   foreach(var p in choices){
     var found=Find(lines,names(p));
     if(found!=null&&!map.Values.Contains(found))map[p.Id]=found;
   }
   return map;
 }
 public Reading Evaluate(List<Readout> lines,Plane screen,Run state,Profile profile){
   DataUsed="";
   state.LevelButtons=0;
   // Saved screenshots include the guide. Its wishlist and augment targets
   // can look like a reward picker and suppress the actual level buttons.
   // Filter only the left panel, preserving real cards with the same names.
   Func<Readout,bool> inPlan=t=>t.X<screen.W*.17&&t.Y>screen.H*.10&&t.Y<screen.H*.78;
   if(lines.Any(t=>inPlan(t)&&DB.Key(t.Text)=="augmenttargets"))
      lines=lines.Where(t=>!inPlan(t)).ToList();
   // Replay controls can fade or disappear during a seek. Remember the
   // session across copies of this reader, hero changes and new draft frames.
   bool controls=SpectatorData||lines.Any(l=>SpectatorControl(screen,l));
   if(controls||state.Viewing!=null)watchedRun=true;
   if(watchedRun&&!controls&&lines.Any(l=>Regex.IsMatch(DB.Key(l.Text),"^(findmatch|returntodashboard|spendpointstounlockupgrades|increasemaximumupgradepoints)$"))){
      watchedRun=false;state.Viewing=null;
   }
   cameraFrame=controls||watchedRun&&LiveData==null;
   var previousBoard=priorAuras;
   var previousMedals=priorRelics;
   var read=Inspect(lines,screen,state,profile);
   if(read.Facts.Screen!="Result")wins=0;
   ConfirmCourier(read);
   RememberSockets(read);RememberInvestment(read);
   if(ObserveOnly)read.Marks.Clear();
   if(previousMedals==priorRelics)priorRelics.Clear();
   if(previousBoard==priorAuras)priorAuras=null; // No usable scoreboard in this frame.
   if(!ObserveOnly)StabilizeShop(read,screen,lines);
   if(!ObserveOnly){
      read.State.Note=null;
      bool planScreen=read.Facts.Screen=="Shop"||read.Facts.Screen=="Vendor"||read.Mode=="Shifty"||read.Facts.Screen=="Smitty"||read.Facts.Screen=="Backstage"||read.Facts.Screen=="Reward"||
          read.Facts.Screen=="Sockets"||read.Facts.Screen=="Augment Upgrader";
      if(planScreen)read.State.Note=new PlanNote(read);
      bool hudPlan=read.HoverGear!=null||read.SocketHover!=null||read.Popup!=null||read.Facts.Screen=="HUD"&&read.Inventory.Count>0;
      if((planScreen||hudPlan)&&DB.Heroes.Contains(read.State.Hero))read.RefreshPlan();
   }
   if(replay||watchedRun||ObserveOnly||singlePreview){
     read.CourierClears=null;
     read.Clear=null;read.Balance=-1;read.Unlocked.Clear();
     if((replay||watchedRun)&&(read.Mode.StartsWith("Result")||read.Mode.StartsWith("Confirmed clear")))
        read.Mode="Replay result · no credit";
   }
   return read;
 }
 Reading Inspect(List<Readout> lines,Plane screen,Run state,Profile profile){
   var a=new Reading{State=state};var r=state;int w=screen.W,h=screen.H;
   double scale=h/1080.0;Func<int,int> z=v=>(int)Math.Round(v*scale);
   var text=string.Join(" | ",lines.Where(x=>x.X>w*.22||x.Y<h*.55).Select(x=>x.Text.ToLowerInvariant()));
   Func<string,bool> has=q=>Regex.IsMatch(text,q);
   if(has("mystery shuffle|track the shuffling boxes")&&has("big coin|small coin|shuffling boxes|remember")){
     if(lines.Any(l=>l.Y<h*.065&&Math.Abs(l.X-w/2)<w*.08&&DB.Key(l.Text)=="escape")){
        a.Mode="Leaving Mystery Shuffle";return a;
     }
     a.Facts.Screen="Shuffle";a.Mode="Mystery Shuffle";return a;
   }
   bool shop=has(@"re.?roll shop|shop\s*free\s*\(\s*\d+\s*\)|limited time offer|craftable from inventory|funhouse shop"),
    exchange=has("strange exchange")&&has("survival|resources|fortune|upgrades"),
    draft=has("choose your hero|lock in (a |your )?hero|hero selection|choose a hero")||has("recent changes")&&has("agility|universal|intelligence"),
    eventCard=has("free souvenir|crumpy|choose your reward|choose a souvenir|souvenir augment|door prize|choose an augment"),
    midway=has("midway of madness|cogliacci|backstage|puppet king|midway massacre|strange exchange|crumpy|dark carnival");
   bool gameArea=has("backstage|midway massacre|cogliacci|door prize|free souvenir");
   // At smaller HUD sizes the roll button can disappear from OCR. Keep
   // the paid grid out of the free reward picker even in that case.
   if(!shop&&has("backstage")&&lines.Count(l=>GridTotal(l,h))>=2)shop=true;
   // The lock screen shares the dashboard's upgrade hint. A centered
   // hero confirmation still identifies the draft when Recent Changes fades.
   bool spendPoints=has("spend points to unlock upgrades");
   var lockedHero=LockedHero(lines,w,h);
   if(lockedHero!=null&&(midway||spendPoints))draft=true;
   int observed=ObservedDifficulty(lines,w,h,draft);
   if(observed==0)observed=Math.Min(6,Number(text,@"ascension\s*[:|]?\s*(\d{1,2})\b",0));
   if(midway&&NamedHero(lines,@"(?:you are )?playing as|your hero|you locked in")!=null){live=true;lastEvent=DateTime.UtcNow;}
   // The dashboard achievements contain "Defeat Cogliacci". Recognize the
   // point board before looking for a result or a selected hero.
   if(observed>0)a.Facts.Put("Difficulty",observed.ToString(),new Rectangle(0,0,z(217),z(112)),"Difficulty badge");
   bool counter=has("upgrade points remaining");
   bool dashboard=midway&&!draft&&(spendPoints||has("increase maximum upgrade points"));
   if(dashboard||counter&&(midway||exchange||spendPoints)){
     a.Facts.Screen="Upgrades";
     // The achievement tooltip can cover the entire upgrade counter.
     if(!replay&&!cameraFrame&&!ObserveOnly)a.CourierClears=ReadCourier(screen,lines);
     if(counter&&UpgradeBoard(a,screen,lines,ObserveOnly)){wins=0;return a;}
     if(dashboard){a.Mode="Upgrades · waiting for the point counter";wins=0;return a;}
   }
   if(StageSummary(lines,w,h)){
      ReadSummary(a,screen,lines);
      return a;
   }
   List<Found> cards=null;
   if(!draft&&!exchange&&!shop&&!eventCard&&!gameArea&&
      (!known||has("recent changes|agility|intelligence|universal|random")||DateTime.UtcNow>=nextDraftProbe)){
     // A full row of aligned Midway portraits is sufficient even if OCR
     // loses the title or groups the attribute headings together.
     cards=DraftCards(screen,z,false);
     draft=cards.Count>0;
     nextDraftProbe=draft?DateTime.MinValue:DateTime.UtcNow.AddSeconds(1);
   }
   int cogs=profile.Cogs;
   if(draft||exchange||midway){
     int available=Number(text,@"[x×*]\s*([\d,]+)\s*available\b",
       Number(text,@"\bcogs?\s*[:x]?\s*([\d,]+)",Number(text,@"(?:^|\|)\s*([\d,]+)\s*cogs?\s*(?:\||$)",-1)));
     if(available>=0&&available<100000)a.Balance=cogs=available;
   }
   if(a.Balance>=0)a.Facts.Put("Cogs",a.Balance.ToString(),Rectangle.Empty,"Printed Cogs");
   if(lockedHero!=null&&(live||draft||has("ready up"))){
     a.Facts.Screen="Locked in";a.Facts.Put("Hero",DB.Name(lockedHero),Rectangle.Empty,"Locked portrait");
     if(!postPick&&(!live||known)){
       ClearHistory();r=new Run{Hero=lockedHero,Diff=r.Diff,Team=r.Team.ToList(),ManualTeam=r.ManualTeam};a.State=r;
     }
     Follow(r,lockedHero);postPick=true;
     bool viewing=replay||watchedRun||Local!=null&&Local.Hero!=null&&Local.Hero!=lockedHero;
     SyncDraft(r,lines,null,viewing?null:lockedHero,screen,viewing?lockedHero:null);
     if(observed>0)r.Diff=observed;
     if(!viewing)a.Unlocked.Add(lockedHero);
     a.Mode=(viewing?"Viewing · ":"Locked in · ")+DB.Name(lockedHero);
     if(r.Lineup.Length==4)ShowConfirmedDraft(a);return a;
   }
   if(postPick&&(draft||midway&&has("ready up|recent changes")&&!shop&&!gameArea)){
     bool viewing=replay||watchedRun;
     SyncDraft(r,lines,null,viewing?null:r.Hero,screen,viewing?r.Hero:null);
     a.Mode=(viewing?"Viewing · ":"Locked in · ")+DB.Name(r.Hero);
     if(r.Lineup.Length==4)ShowConfirmedDraft(a);return a;
   }
   if(!draft&&!exchange)postPick=false;
   if(draft&&(!exchange||has("choose your hero"))){
     if(cards==null)cards=DraftCards(screen,z,true);
     var boxes=cards.ToDictionary(hit=>hit.Id,hit=>hit.Box);
     var locked=new HashSet<string>(cards.Where(hit=>hit.Lock).Select(hit=>hit.Id));
     var captions=lines.Where(x=>x.Y>h*.60&&(cards.Count<8||Math.Abs(x.Y-cards[0].Box.Bottom)<z(30))).ToList();
     foreach(var id in DB.Heroes){
       var nm=DB.Name(id);var label=Find(captions,nm);
       if(label!=null&&!boxes.ContainsKey(id))boxes[id]=new Rectangle(label.X-z(25),label.Y-z(69),z(50),z(80));
     }
     if(!midway&&boxes.Count<5)return a;
     a.Unlocked.AddRange(cards.Where(hit=>!hit.Dark&&!hit.Lock&&hit.Fit>.88).Select(hit=>hit.Id));
     if(!live||known&&!pinned){
       r=new Run{Diff=state.Diff,Hero=profile.LastHero,ManualTeam=state.ManualTeam};
       if(r.ManualTeam)r.Team=state.Team.ToList();
       a.State=r;ClearHistory();priorAvailable=null;
     }
     live=true;known=pinned;seenHero=0;lastEvent=DateTime.UtcNow;
     if(observed>0)r.Diff=observed;
     SyncDraft(r,lines,cards,pinned?r.Hero:null,screen);
     var draftLocks=cards.Count>0?locked.ToArray():r.DraftLocks;
     if(!watchedRun&&!replay)r.DraftLocks=draftLocks;
     a.Facts.Screen="Draft";
     foreach(var hit in cards)a.Facts.Put("Draft · "+DB.Name(hit.Id),hit.Lock?"Locked":hit.Dark?"Unavailable":"Available",hit.Box,"Portrait and lock");
     if(ObserveOnly)return a;
     if(profile.OutlineClears)
        a.ClearedCards=boxes.Where(b=>profile.Clears.Contains(b.Key))
           .Select(b=>Mark.ClearedCard(b.Value)).ToList();
     if(ShowConfirmedDraft(a))return a;
     var unavailable=cards.Where(hit=>hit.Dark&&!hit.Lock).Select(hit=>hit.Id);
     var draftOptions=new DraftChoices(new Coach(r),profile,cogs,boxes.Keys.Except(unavailable),draftLocks,a.Unlocked);
     var teamFit=draftOptions.TeamFit;var fresh=draftOptions.Uncleared;
     a.Mode="Draft · "+(draftOptions.Blocked??boxes.Count+" heroes found");
     Action<Pick,bool,bool> outline=(pick,yellow,crown)=>{
       if(pick==null)return;var box=boxes[pick.Id];int side=Math.Min(box.Height,Math.Max(32,box.Width+z(5)));
       string suffix=draftOptions.Unlocked(pick.Id)?"":"  ·  Unlock 100 Cogs";
       a.Marks.Add(new Mark(new Rectangle(box.X+(box.Width-side)/2,box.Y+(box.Height-side)/2,side,side),pick.Label+suffix,draftOptions.Why(pick,r.Diff),yellow,crown));
     };
     if(teamFit!=null){outline(teamFit,false,draftOptions.Shared);if(!draftOptions.Shared)outline(fresh,true,false);}
     return a;
   }
   if(exchange){
     a.Facts.Screen="Exchange";a.Mode="Strange Exchange";
     if(ObserveOnly)return a;
     foreach(string target in Upgrades.ExchangePerks){
       var node=Find(lines,target);if(node!=null&&!lines.Any(x=>Math.Abs(x.X-node.X)<z(80)&&Math.Abs(x.Y-node.Y)<z(38)&&Regex.IsMatch(x.Text,"owned|maxed",RegexOptions.IgnoreCase))){
        a.Marks.Add(new Mark(node.Box,target,"Check the point cost before spending"));return a;
       }
     }
     a.Marks.Add(new Mark(Rectangle.Empty,"UPGRADES",string.Join(" → ",Upgrades.Milestones().Take(3).Select(p=>p.Id))));return a;
   }
   if(has("find match|return to dashboard|battle cup|radiant victory|dire victory")&&!midway){Reset();return a;}
   bool midStage=observed>0&&lines.Any(l=>Math.Abs(l.X-w/2)<h*.15&&l.Y<h*.10&&StageCaption.IsMatch(l.Text))&&
       has("survive|get backstage|defeat boss");
   if(shop||eventCard&&midway||gameArea||midStage){live=true;lastEvent=DateTime.UtcNow;}
   // "Defeat Boss" is a live objective. Only a standalone result heading ends a run.
   bool result=lines.Any(x=>Regex.IsMatch(x.Text.Trim(),@"^(victory|defeat)[!]?$",RegexOptions.IgnoreCase)&&
       !(x.X<w*.22&&x.Y<h*.4&&DB.Key(x.Text)=="defeat"));
   if(result&&has("hero summary|stage summary|eldritch kills|boss damage|ascension"))midway=true;
   if(!live&&!replay&&!(midway&&result))return a;
   if(!replay&&DateTime.UtcNow-lastEvent>TimeSpan.FromMinutes(6)&&!result){Reset();return a;}
   if(result&&midway){
     a.Mode="Result · check courier progress";
     var ok=lines.Any(x=>Regex.IsMatch(x.Text.Trim(),@"^victory[!]?$",RegexOptions.IgnoreCase));
     a.Facts.Screen="Result";a.Facts.Put("Result",ok?"Victory":"Defeat",Rectangle.Empty,"Result heading");
     bool final=has("gold earned|total damage|damage dealt|damage taken|accolades|boss damage|run summary|healing done");
     if(!ok&&has(@"\bdefeat\b")){a.Mode="Run ended · no new clear";wins=0;return a;}
     if(ok&&known&&final&&r.Diff==observed&&!has(@"victory\s*\?"))
        ConfirmWin(a,r.Mine??r.Hero,observed);
     else wins=0;
     return a;
   }
   wins=0;
   if(observed>0&&(midway||midStage))r.Diff=observed;
   List<Found> skills;bool identified;
   bool following=ReadHero(a,screen,lines,z,out skills,out identified);
   // Decide from the current frame before a reward, vendor or socket
   // menu replaces the screen label. "Get Backstage" is a fight objective.
   a.ShoppingBreak=shop||lines.Any(t=>t.Y<h*.10&&Math.Abs(t.X-w/2)<h*.2&&
      (DB.Key(t.Text)=="backstage"||DB.Key(t.Text).StartsWith("upnext")));
   a.Facts.Screen=shop?"Shop":eventCard?"Reward":a.ShoppingBreak?"Backstage":"HUD";
   if(ReadScoreboard(a,screen,lines,z,following)){a.Facts.Screen="Scoreboard";return a;}
   if(!following){
      a.Facts.Screen="Checking HUD";
      a.Facts.Put("Hero",known?DB.Name(r.Hero):null,new Rectangle(w/2-z(440),h-z(190),z(288),z(190)),"Player HUD unconfirmed",VisionFacts.Previous);
      return a;
   }
   // The draft can pass while the guide is paused. A confirmed opening
   // starts a fresh build even if the same hero was selected twice.
   if(identified&&shop)doorPrizeSeen=false;
   if(identified&&!doorPrizeSeen&&!shop&&has("claim your door prize|choose your free souvenir")){
      var headerLines=lines.Where(t=>t.Y<z(100)&&Math.Abs(t.X-w/2)<z(210)).ToArray();
      if(headerLines.Any(t=>DB.Key(t.Text)=="intro")&&headerLines.Any(t=>DB.Key(t.Text)=="upnextstage11")){
         bool manual=pinned;
         ClearHistory();Arm(r.Hero,manual);doorPrizeSeen=true;
         r=new Run{Hero=r.Hero,Diff=r.Diff,ManualTeam=r.ManualTeam,Team=r.Team.ToList(),
            Lineup=r.Lineup,Mine=r.Mine,Viewing=r.Viewing,DraftLocks=r.DraftLocks};
         a.State=r;
      }
   }
   var sample=identified&&Local!=null&&Local.Hero==r.Hero?Local:null;
   if(identified)ReadParty(r,screen);
   var hudRanks=ReadRanks(screen,r,skills,identified);
   if(sample!=null){
      DataUsed="Hero";
      if(sample.ApplyRanks(r,hudRanks))DataUsed+=" · skills";
   }
   int gold=Balance(lines,w,h,shop);
   // A tooltip can also say "Gold: ...". A grid shop requires an actual
   // wallet reading, including when the two visible counters disagree.
   if(gold<0&&(!shop||!lines.Any(l=>GridTotal(l,h))&&!has(@"total\s*:")))gold=Number(text,@"\bgold\s*[: ]\s*([\d,]+)",-1);
   gold=LiveBalance(gold,sample,lines,w,h,shop);
   if(shop||gold>=0)r.Gold=gold>=0&&gold<100000?gold:-1;
   int lives=Number(text,@"\blives\s*[: ]\s*([0-3])\b",-1);
   if(lives>=0)r.Lives=lives;
   var header=lines.Where(l=>l.Y<z(100)&&Math.Abs(l.X-w/2)<z(210)).ToArray();
   var stage=header.Select(l=>StageCaption.Match(l.Text)).FirstOrDefault(m=>m.Success);
   bool finale=header.Any(l=>DB.Key(l.Text).Contains("grandfinale")||
        h<=720&&DB.Key(l.Text)=="upnextgrand"&&l.Y>z(60)&&header.Any(t=>DB.Key(t.Text)=="backstage")||
        DB.Key(l.Text).EndsWith("grand")&&header.Any(t=>t.X>l.X&&Math.Abs(t.Y-l.Y)<z(10)&&DB.Key(t.Text)=="finale"));
   if(stage==null){
      // Overlapping hero bars can hide the left edge of the small
      // Backstage subtitle while leaving "AGE 3-2" legible.
      if(shop&&header.Any(l=>DB.Key(l.Text)=="backstage"))
         stage=header.Where(l=>Math.Abs(l.Y-z(76))<z(8)).Select(l=>Regex.Match(l.Text,
            @"^(?:T?AGE\s+)?([1-3])\s*[-–]\s*([1-4])$",RegexOptions.IgnoreCase)).FirstOrDefault(m=>m.Success);
   }
   if(stage==null&&h<=720&&header.Any(l=>DB.Key(l.Text)=="backstage")){
      // The act number followed by a colon is specific to the act finale.
      // Do not infer one from a missing digit after a dash.
      stage=header.Where(l=>Math.Abs(l.Y-z(76))<z(8)&&Regex.IsMatch(l.Text,
          @"\bnext:\s*stage\s+[1-3]:$",RegexOptions.IgnoreCase))
          .Select(l=>StageCaption.Match(l.Text+" FINALE")).FirstOrDefault(m=>m.Success);
   }
   if(stage==null){
      // Small dashes in "UP NEXT: STAGE 3-1" can be read as the digit 1.
      stage=header.Select(l=>Regex.Match(l.Text,@"^up next:\s*stage\s+([1-3])1([1-4])$",RegexOptions.IgnoreCase)).FirstOrDefault(m=>m.Success);
   }
   if(finale)r.Stage=13;
   else if(stage!=null)r.Stage=Math.Max(1,Math.Min(13,(int.Parse(stage.Groups[1].Value)-1)*4+(stage.Groups[3].Success?4:int.Parse(stage.Groups[2].Value))));
   else if(has("up next: sideshow"))r.Stage=Math.Min(13,Number(text,@"sideshow\s*(\d)",1)*4+1);
   // A reopened shop after a delay is not evidence of stage progression.
   // A manually followed hero may still be selected in the guide while
   // another unit's inventory is showing. Wait for a recognizable HUD.
   var bag=identified?ReadInventory(r,screen,z):new List<Found>();
   if(identified)ReadSouvenirs(r,screen,z);
   else{priorIcons=null;priorRelics.Clear();}
   if(r.Lives<0&&has("last life"))r.Lives=lives=0;
   var labels=lines.Where(l=>l.Y>h*.1&&l.Y<h*.89&&l.X>w*.06&&l.X<w*.96).ToList();
   bool socket=has("choose a socket|apply this augment|choose an empty socket|click an empty socket|drag into a socket");
   var scan=shop&&!socket?ScanShop(screen,lines,r.Gold,z):null;
   if(!socket&&!ObserveOnly){
      a.SocketHover=ReadSocketHover(lines,w,h,z);
      if(identified&&ShopCursor.HasValue&&!eventCard&&a.SocketHover==null)a.HoverGear=InventoryHover(bag,ShopCursor.Value);
      if(scan!=null){
         a.Popup=scan.Popup;
         ReadRecipeUpgrades(screen,scan,r.Hero,z);
      }
      else if(a.HoverGear!=null||a.ShoppingBreak)
         a.Popup=ItemPopup.Find(screen,lines,EquipmentNames(EquipmentArt()),z);
      if(a.HoverGear!=null&&a.HoverGear.Id==null){
         if(a.Popup==null)a.HoverGear=null;
         else a.HoverGear.Id=a.Popup.Id;
      }
      if(a.Popup!=null)a.HoverItem=a.Popup.Id;
      else if(a.HoverGear!=null)a.HoverItem=a.HoverGear.Id;
      if(identified&&!eventCard)a.Inventory=VisibleGear(screen,z,bag,a.Popup);
   }
   if(identified)ObserveSale(scan,a.Facts,screen,lines,bag,z);
   int bar=ReadHearts(a,screen,identified);
   if(lives<0&&bar>=0)r.Lives=lives=bar;
   if(scan!=null&&scan.Hearts>=0)r.Lives=lives=scan.Hearts;
   var buttons=ObserveHud(a,screen,z,identified,shop,finale||stage!=null||has("up next: sideshow"),gold,lives,hudRanks,bag,skills,scan,lines);
   if(socket)a.Facts.Screen="Sockets";
   if(!socket&&UpgradeGemAdvice(a,screen,lines,z,ObserveOnly))return a;
   if(!socket&&!shop&&SmittyAdvice(a,screen,lines,bag,z,ObserveOnly))return a;
   bool souvenirDialog=!shop&&has("choose your free souvenir|door prize|crumpy|choose your reward|choose a souvenir");
   if(!socket&&!shop)ObserveCards(a.Facts,screen,labels,z,souvenirDialog);
   if(ObserveOnly&&!socket)return a;
   if(socket){SocketAdvice(a,screen,lines,ObserveOnly?null:new Coach(r),bag,z);return a;}
   var coach2=new Coach(r);
   if(!shop&&RecycleAdvice(a,screen,lines,bag,z))return a;
   if(!shop&&ShiftyAdvice(a,screen,labels,gold,z))return a;
   if(shop&&Grid(a,scan,h,coach2,bag,z))return a;
   if(shop&&(lines.Any(l=>GridTotal(l,h))||has(@"re.?roll shop.*free|shop\s*free\s*\(\s*\d+\s*\)|limited time offer|total\s*:"))){
     a.Mode="Shop · checking item rows";return a;
   }
   if(shop&&r.Gold<0){a.Mode="Shop · checking gold";return a;}
   bool opening=!shop&&has("choose your free souvenir|door prize");
   // Start from printed titles. A full-screen artwork search can also
   // match curtains, the vendor and the frame of the menu.
   bool door=opening&&coach2.AtDoor;
   var relics=shop?coach2.PaidRelics().Where(p=>!priorRelics.Contains(p.Id)).ToList():coach2.Relics(door);
   if(souvenirDialog){
      // A real card can be absent from the Tier 4+ sample. Keep unranked
      // cards local to this dialog, out of the wishlist and owned build.
      var unknown=DB.Names.Keys.Where(k=>k.StartsWith(RelicPrefix)).Select(k=>k.Substring(RelicPrefix.Length))
         .Except(relics.Select(p=>p.Id)).Except(r.Relics).ToArray();
      foreach(string id in unknown)relics.Add(new Pick(id,.1,"No data"));
   }
   bool crumpy=!shop&&!opening&&has("crumpy|choose your reward");
   // A saved screenshot can repeat the selected title in the guide caption.
   // Prefer the printed card row for both souvenirs and augment offers.
   var rewardLabels=crumpy?labels.OrderBy(l=>Math.Abs(l.Y-z(417))).ToList():labels;
   var titles=opening?labels.Where(l=>l.Y>h*.30&&l.Y<h*.53).ToList():rewardLabels;
   var offers=Locate(relics,titles,p=>p.Label);
   if(!shop){
     var improve=Find(rewardLabels,"Legendary Souvenir Augment")??Find(rewardLabels,"Rare Souvenir Augment");
     if(improve!=null){
       // The HUD medal needs two scans before it can change inventory.
       // A fresh, unambiguous sighting can still price this random reward.
       var rewardCoach=coach2;
       if(priorRelics.Any(id=>!r.Relics.Contains(id)&&!r.IgnoredRelics.Contains(id))){
          var preview=r.Clone();preview.Relics.UnionWith(priorRelics.Except(r.IgnoredRelics));rewardCoach=new Coach(preview);
       }
       var upgrade=rewardCoach.SouvenirUpgrade(DB.Key(improve.Text).StartsWith("legendary"));
       if(upgrade!=null){offers[upgrade.Id]=improve;relics.Add(upgrade);}
     }
   }
   // Crumpy has three equally spaced cards. Align from the printed titles and keep
   // the square centered on the circular artwork, including the random upgrade.
   int[] columns={w/2-z(156),w/2+z(161),w/2+z(477)};
   // Door prizes use the same medal row as later Crumpy rewards. Require
   // a printed title on that row before filling gaps from the artwork.
   Func<int,bool> hasTitle=x=>offers.Values.Any(t=>Math.Abs(t.X-x)<z(36)&&Math.Abs(t.Y-z(417))<z(20));
   if((opening||crumpy)&&columns.Any(hasTitle)){
      foreach(int x in columns){
         if(hasTitle(x))continue;
         string id=MedalAt(screen,x,z(358),z(59),r.Hero)??MedalAt(screen,x,z(358),z(63),r.Hero);
         if(id==null||offers.ContainsKey(id)||!relics.Any(p=>p.Id==id))continue;
         offers[id]=new Readout(DB.Name(id),new Rectangle(x-z(31),z(386),z(62),z(62)));
      }
   }
   bool layout=!shop&&columns.Count(x=>offers.Values.Any(t=>Math.Abs(t.X-x)<z(34)&&Math.Abs(t.Y-z(417))<z(20)))>=2;
   if(layout){
     foreach(var key in offers.Keys.ToArray()){
       var slot=offers[key];var x=columns.OrderBy(c=>Math.Abs(slot.X-c)).First();
       if(Math.Abs(x-slot.X)>z(36)||Math.Abs(slot.Y-z(417))>z(100)){offers.Remove(key);continue;}
       offers[key]=new Readout(slot.Text,new Rectangle(x-z(31),z(386),z(62),z(62)));
     }
     if(offers.Count!=3||offers.Values.Select(t=>t.X).Distinct().Count()!=3){
        a.Mode="Checking reward cards";
        a.Marks.Add(new Mark(Rectangle.Empty,"CHECKING REWARDS",offers.Values.Select(t=>t.X).Distinct().Count()+" of 3 cards confirmed"));
        return a;
     }
     eventCard=true;
   }
   if(opening){
     var row=offers.Values.OrderBy(l=>l.X).ToList();
     if(row.Count!=3||row.Max(l=>l.Y)-row.Min(l=>l.Y)>z(32)||
        row[1].X-row[0].X<z(135)||row[2].X-row[1].X<z(135)){
       a.Mode="Checking the three door prizes";return a;
     }
   }
   if(!shop&&offers.Count>=2)eventCard=true;
   if(!shop&&eventCard&&(offers.Count>=2||offers.Count==1&&!has("choose your free souvenir|door prize"))){
     var good=Drawback.Rank(relics,offers,labels,r,z,true).First();
     a.DoorPrize=door;
     a.Facts.Screen="Reward";
     var selected=offers[good.Id];
     var box=layout?new Rectangle(selected.X-z(29),z(329),z(58),z(58)):selected.Box;
     foreach(var entry in offers.Where(x=>DB.Names.ContainsKey(RelicPrefix+x.Key))){
        var card=entry.Value;
        // The OCR box is the title. Anchor each comparison to the medal
        // above it, including prizes that aren't the recommended pick.
        var medal=new Rectangle(card.X-z(29),layout?z(329):card.Y-z(88),z(58),z(58));
        Pattern art;
        if(!layout&&Art.Items.TryGetValue(RelicPrefix+entry.Key,out art)){
           var area=new Rectangle(card.X-z(42),card.Y-z(101),z(84),z(84));
           var icon=screen.Search(new[]{art},area,z(55),z(55),Math.Max(2,z(2)),false,.86).FirstOrDefault();
           if(icon!=null){
              medal=icon.Box;
              if(entry.Key==good.Id)box=medal;
           }
        }
        a.RewardCards[entry.Key]=medal;
        if(ShopCursor.HasValue&&Math.Abs(ShopCursor.Value.X-card.X)<z(108)&&
           Math.Abs(ShopCursor.Value.Y-card.Y)<z(206))a.HoverItem=entry.Key;
     }
     a.Marks.Add(new Mark(box,good.Label,good.Why){ItemId=good.Id});a.Mode="Souvenir";return a;
   }
   if(!shop&&VendorAdvice(a,screen,labels,coach2,gold,z))return a;
   if(shop||a.Popup==null&&has("augment|socket")){
     var augment=coach2.Augments();
     var match=Locate(augment,labels,p=>Coach.AugName(p.Id,r.Hero));
     foreach(var aug in augment.Where(x=>!match.ContainsKey(x.Id))){
       var name=Coach.AugName(aug.Id,r.Hero).Split('·').Last().Trim();
       if(name.Length<6)continue;
       var line=Find(labels,name);
       if(line!=null&&!match.Values.Contains(line)){
         string ability=Coach.AugName(aug.Id,r.Hero).Split('·').First().Trim();
         if(ability==name||labels.Any(l=>Math.Abs(l.X-line.X)<z(132)&&Math.Abs(l.Y-line.Y)<z(72)&&DB.Key(l.Text).Contains(DB.Key(ability))))match[aug.Id]=line;
       }
     }
     var goods=coach2.Items();var visible=Locate(goods,labels,p=>p.Label);
     var merged=labels.Where(x=>x.Text.Length<=75).Select(x=>new {box=x,key=DB.Key(x.Text)}).ToArray();
     foreach(var p in augment){
        if(match.ContainsKey(p.Id))continue;
        var parts=Coach.AugName(p.Id,r.Hero).Split('·').Select(DB.Key).ToArray();
        if(parts.Length<2||parts[1].Length<4)continue;
        var target=merged.FirstOrDefault(x=>x.key.Contains(parts[0])&&x.key.Contains(parts[1]));
        if(target!=null)match[p.Id]=target.box;
     }
     if(shop){
       var look=goods.Where(p=>Art.Items.ContainsKey(p.Id)).Select(p=>Art.Items[p.Id]);
       var area=new Rectangle(w/7,h/6,w*5/7,h*5/9);
       var icons=screen.Search(look,area,z(79),z(58),Math.Max(4,z(6)),false,.925);
       foreach(var ent in icons)visible[ent.Id]=new Readout(DB.Name(ent.Id),ent.Box);
     }
     if(!shop&&match.Count>0){var best=Drawback.Rank(augment,match,labels,r,z,false,augment).First();a.Marks.Add(new Mark(match[best.Id].Box,Coach.AugName(best.Id,r.Hero),best.Why));a.Mode="Augment";return a;}
     if(shop){
       foreach(var p in offers)visible[p.Key]=p.Value;
       // A text-only shop can resemble the free augment picker. Apply the
       // same skill, evidence and spending checks as the shop side panel.
       var paid=new List<Pick>();
       foreach(var p in augment.Where(p=>match.ContainsKey(p.Id))){
          var card=match[p.Id];
          string skill=Coach.AugmentSkill(p.Id,r.Hero);
          if(skill!=null){
             var details=labels.Where(l=>Math.Abs(l.X-card.X)<z(123)&&Math.Abs(l.Y-card.Y)<z(70)).ToList();
             var offer=SkillOffer(coach2,skill,details,PremiumBonus(r,skill,null,details),p.Id);
             if(offer.Score<(r.FinalShop?.18:.23)||!Standalone(r,offer,details))continue;
             paid.Add(offer);
          }else{
             if(p.Id.StartsWith("relic_")&&!r.Relics.Any(id=>p.Id.StartsWith("relic_"+id+"_")))continue;
             if((p.Id=="item_active_bonus"||p.Id=="item_extra_charge")&&!r.Owned.Any(id=>SocketRules.Supports(p.Id,id)))continue;
             if(!Standalone(r,p,new List<Readout>()))continue;
             paid.Add(p);
          }
          visible[p.Id]=card;
       }
       var options=Drawback.Rank(goods.Concat(relics).Concat(paid),visible,labels,r,z,false,paid);
       var price=new Dictionary<string,int>();
       foreach(var p in options){
        var label=visible[p.Id];
        var quote=lines.Where(l=>l.Y>=label.Y&&l.Y<label.Y+z(170)&&Math.Abs(l.X-label.X)<z(84)&&Regex.IsMatch(l.Text,@"^[\d,\s]{2,9}$")).OrderBy(l=>l.Y).Take(1);
        int amount=ShopPrice(screen,quote,r.Gold,p.Id,match.ContainsKey(p.Id));
        if(amount>0)price[p.Id]=amount;
       }
       var life=Find(labels,"Lives")??Find(labels,"Extra Life");
       if(life!=null&&r.Lives==0&&r.Gold>=800){visible["life"]=life;options.Add(new Pick("life",1,"Recovery"));}
       var roll=Find(lines,"Re-roll Shop");int amountRoll=Number(text,@"re.?roll shop\s*[(]?\s*([\d,]+)",has(@"free \(")?0:-1);
       if(roll!=null&&amountRoll<0)amountRoll=lines.Where(l=>Math.Abs(l.X-roll.X)<z(135)&&Math.Abs(l.Y-roll.Y)<z(50)).Select(x=>Number(x.Text,@"^(\d+)$",-1)).Max();
       foreach(var old in earlier.Except(visible.Keys))if(!r.Owned.Contains(old))r.Passed.Add(old);
       earlier=new HashSet<string>(visible.Keys);
       var rec=price.Count==0&&options.Count>0&&!options.Any(p=>p.Id=="life")?
         new Pick("check",0,"Waiting for a readable price"):coach2.Shop(options,price,amountRoll,false);
       a.Mode="Shop";
       if(rec!=null){
         if(rec.Id=="check"||rec.Id=="save"||rec.Id=="reroll"||rec.Id=="done")a.Marks.Add(new Mark(rec.Id=="reroll"&&roll!=null?roll.Box:Rectangle.Empty,rec.Id.ToUpperInvariant(),rec.Why));
         else if(rec.Why.StartsWith("Pin"))a.Marks.Add(new Mark(Rectangle.Empty,"PIN · "+rec.Label,"Use the pin above the item"));
         else if(rec.Id=="life")a.Marks.Add(new Mark(life.Box,"Extra life",rec.Why){ItemId="Extra life"});
         else a.Marks.Add(new Mark(visible[rec.Id].Box,match.ContainsKey(rec.Id)?Coach.AugName(rec.Id,r.Hero):rec.Label,rec.Why));
       }
       return a;
     }
   }
   if(!eventCard&&identified&&skills.Count>1){
     var ids=DB.Skills[r.Hero];
     for(int k=0;k<buttons.Length;k++)if(!buttons[k].IsEmpty)r.LevelButtons|=1<<k;
     if(r.LevelButtons!=0){
       string next=coach2.NextSkill();
       a.Marks.Add(new Mark(buttons[Array.IndexOf(ids,next)],"Level "+DB.Name(next),quiet:true));
     }
   }
   return a;
 }
}
}
