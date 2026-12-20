using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public partial class Vision {
 // The upgrade tool uses the socket grid but operates on occupied gems.
 // The top-left curse badge and its shadow extend past the midpoint.
 // Keep the exposed side of the inner circle sampled by MedalColors.
 static readonly int[] GemCells=VisibleGemCells().ToArray();
 static IEnumerable<int> VisibleGemCells(){
    int i=0;
    for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++){
       if(x*x+y*y>20)continue;
       if(x>1||y>1)yield return i;
       i+=3;
    }
 }
 static int GemError(int[] sample,int[] reference){
    int total=0;
    foreach(int i in GemCells)for(int k=0;k<3;k++)total+=Math.Abs(sample[i+k]-reference[i+k]);
    return total/(3*GemCells.Length);
 }
 // A close color alone can match an unrelated dark skill. Require
 // correlated detail across the visible part of the gear as well.
 static bool GemDetail(int[] sample,int[] reference){
    double aa=0,bb=0,ab=0;
    for(int c=0;c<3;c++){
       double sa=0,sb=0;
       foreach(int i in GemCells){
          int a=sample[i+c],b=reference[i+c];
          sa+=a;sb+=b;aa+=a*a;bb+=b*b;ab+=a*b;
       }
       aa-=sa*sa/GemCells.Length;bb-=sb*sb/GemCells.Length;ab-=sa*sb/GemCells.Length;
    }
    return bb>0&&aa>=.16*bb&&ab>=.62*Math.Sqrt(aa*bb);
 }
 sealed class GemArt {
    internal string Id,Shared;
    internal bool Linked,Eligible;
    internal int[] Image;
    internal string Label {
       get {
          if(Shared==null)return DB.Name(Id);
          // The art is ambiguous. Display both possible sources.
          return DB.Name(Id).Split(' ')[0]+" / "+DB.Name(Shared).Split(' ')[0];
       }
    }
 }
 static List<GemArt> UpgradeArt(Run run){
    var skills=Coach.AugmentSpells(run.Hero).ToArray();
    var targets=Art.SkillArt.Where(p=>skills.Contains(p.Id)&&p.Gem!=null)
       .Select(p=>new GemArt{Id=p.Id,Image=p.Gem,Eligible=Coach.AugmentRank(run,p.Id)>0}).ToList();
    foreach(var id in run.Relics.OrderBy(s=>s,StringComparer.Ordinal)){
       var links=DB.Links.ContainsKey(id)?DB.Links[id].Intersect(skills).ToArray():new string[0];
       var linked=targets.Where(t=>links.Contains(Coach.AugmentSlot(t.Id))).ToArray();
       foreach(var t in linked)t.Linked=true;
       Pattern relic;
       if(!Art.Items.TryGetValue(RelicPrefix+id,out relic)||relic.Medal==null)continue;
       // Compression and cropping can slightly change a shared icon.
       var shared=linked.Where(t=>GemError(t.Image,relic.Medal)<4&&SameMedalDetail(t.Image,relic.Medal)).ToArray();
       foreach(var t in shared)t.Shared=id;
       if(shared.Length==0)
          targets.Add(new GemArt{Id=id,Linked=true,Image=relic.Medal,Eligible=links.Length==0||links.Any(s=>Coach.AugmentRank(run,s)>0)});
    }
    return targets;
 }
 static GemArt MatchUpgrade(Plane screen,int cx,int cy,Func<int,int> z,List<GemArt> targets){
    if(targets.Count==0)return null;
    var errors=Enumerable.Repeat(int.MaxValue,targets.Count).ToArray();
    var samples=new int[targets.Count][];
    int slack=Math.Max(2,z(2));
    for(int w=z(24);w<=z(32);w+=2)
    for(int x=-slack;x<=slack;x++)for(int y=-slack;y<=slack;y++){
       var patch=screen.MedalColors(cx+x,cy+y,w);
       if(patch==null)continue;
       for(int i=0;i<targets.Count;i++){
          int error=GemError(patch,targets[i].Image);
          if(error<errors[i]){errors[i]=error;samples[i]=patch;}
       }
    }
    int best=errors.Min();
    if(best>28)return null;
    int index=Array.IndexOf(errors,best);
    var hit=targets[index];
    // Unlearned abilities still compete in matching. Never relabel an
    // unavailable gem as its nearest eligible neighbor.
    if(!GemDetail(samples[index],hit.Image))return null;
    for(int i=0;i<targets.Count;i++)
       if(targets[i].Id!=hit.Id&&errors[i]<best+4)return null;
    // Reject a shaky match if the centered art is a much closer fit
    // to a different hero's spell or an unowned souvenir.
    if(best>=20){
       var center=screen.MedalColors(cx,cy,z(28));
       if(center!=null&&(Art.Abilities.Values.Any(p=>p.Gem!=null&&GemError(center,p.Gem)<best-5)||
          Art.Items.Values.Any(p=>p.Medal!=null&&GemError(center,p.Medal)<best-5)))return null;
    }
    return hit;
 }
 static void ObserveSocket(VisionFacts facts,int index,int slot,Rectangle box,int tier,GemArt gem,bool empty){
    if(empty||tier>0){
       string rarity=tier==1?"Common":tier==2?"Uncommon":tier==3?"Rare":"High tier";
       string key="Host "+index+" socket "+(slot+1);
       facts.Put(key,empty?"Empty":rarity,box,"Socket outline and rim");
       if(!empty)facts.Put(key+" effect",gem==null?null:gem.Label,box,"Icon only · hover for stats",
          gem!=null&&gem.Shared!=null?VisionFacts.Unsure:VisionFacts.Current);
    }
 }
 internal static bool UpgradeGemAdvice(Reading a,Plane screen,List<Readout> lines,Func<int,int> z,bool observeOnly=false){
    var title=lines.Where(l=>l.Y>screen.H/2&&DB.Key(l.Text).Contains("chooseanaugmenttoupgrade"))
       .OrderBy(l=>Math.Abs(l.Box.Width-z(225))).ThenBy(l=>l.Y).FirstOrDefault();
    if(title==null)return false;
    a.Facts.Screen=a.Mode="Augment Upgrader";
    var art=EquipmentArt();var run=a.State;
    var targets=UpgradeArt(run);
    var focus=new HashSet<string>(new BuildPlan(run).Links());
    int best=0;string bestGem=null;Mark mark=null;bool uncertain=false,shared=false;
    for(int row=0;row<3;row++)for(int col=0;col<3;col++){
       int x=title.X+z(304*col-444),y=title.Y+z(48+64*row);
       var area=new Rectangle(x-z(38),y-z(31),z(76),z(62));
       var host=screen.Search(art,area,z(60),z(44),1,false,.93).FirstOrDefault();
       if(host==null)continue;
       string id=EquipmentId(host.Id);
       int index=1+row*3+col;
       a.Facts.Put("Host "+index,DB.Name(id),host.Box,"Item artwork");
       int cy=host.Box.Top+host.Box.Height/2;
       for(int slot=0;slot<6;slot++){
          int cx=host.Box.Right+z(28+32*slot);
          int tier=screen.AugmentTier(cx,cy,z,false);
          var gem=tier>0?MatchUpgrade(screen,cx,cy,z,targets):null;
          var box=new Rectangle(cx-z(15),cy-z(15),z(30),z(30));
          ObserveSocket(a.Facts,index,slot,box,tier,gem,tier==0&&screen.EmptyGear(cx,cy,z));
          if(observeOnly||tier<1||tier>3||gem==null||!gem.Eligible)continue;
          int score=(gem.Linked?8:0)+tier*2+(row<2?1:0);
          if(focus.Contains(gem.Id))score+=2;
          if(score==best&&(shared||gem.Shared!=null||bestGem==gem.Id))uncertain=true;
          if(score<=best)continue;
          uncertain=false;shared=gem.Shared!=null;
          best=score;bestGem=gem.Id;
          string tierName=tier==3?"Rare":tier==2?"Uncommon":"Common";
          mark=new Mark(box,"UPGRADE · "+DB.Name(id),tierName+" · "+gem.Label+" · hover for stats");
       }
    }
    if(uncertain)mark=new Mark(Rectangle.Empty,"CHECK AUGMENTS","Tied icons · hover to compare the bonuses");
    if(!observeOnly)a.Marks.Add(mark??new Mark(Rectangle.Empty,"CHECK AUGMENTS","Hover to verify the ability and bonus"));
    return true;
 }
}
}
