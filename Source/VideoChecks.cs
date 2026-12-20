using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
namespace Midway {
public static partial class Program {
 static void CheckVendorChoices(Action<string> log){
   using(var image=new Bitmap(1920,1080)){
     var screen=new Plane(image);
     string hero="npc_dota_hero_mars";
     var run=new Run{Hero=hero,Lives=2};
     var eye=new Vision(true);eye.Arm(hero,true);
     var lines=new List<Readout>{Line("Keeno",520,300),Line("Take the Gold",1200,460),
         Line("Cooldown Reduction Augment",950,460),Line("Area of Effect Augment",700,460)};
     Func<Reading> read=()=>eye.Evaluate(lines,screen,run.Clone(),new Profile());
     var first=read();
     Check(first.Mode=="Vendor"&&first.Marks.Single().Title==DB.Name("tonko.aoe_bonus")&&
         first.Marks.Single().Why.StartsWith("Video "),"Visible video-backed Keeno pick");
     lines.RemoveAt(3);
     var second=read();
     Check(second.Mode=="Vendor"&&second.Marks.Single().Why.StartsWith("Tier 4+")&&
         lines.Any(l=>l.Text==second.Marks.Single().Title),"Missing video pick falls back to visible Keeno options");
     lines[0]=Line("Tubby",520,300);lines[2]=Line("Shrink Augment",950,460);
     Check(read().Marks.Single().Title==DB.Name("tubby.gold"),"Take the Gold belongs to the named vendor");
   }
   log("NPC cards · Keeno video choice, fallback for an absent card, Tubby with a shared gold label");
 }
 static void CheckStrategies(Action<string> log){
   int starts=0;
   foreach(var id in DB.Heroes){
     var run=new Run{Hero=id,Lives=2};var c=new Coach(run);var sheet=c.Strategy;
     var skills=DB.Skills[id];
     Check(sheet.Routes.Length==2&&sheet.Chapter.Contains(":"),id+" chapter and two paths");
     foreach(var order in sheet.Routes){
       var ranks=new int[skills.Length];
       for(int i=0;i<order.Length;i++){
         int k=Array.IndexOf(skills,order[i]);
         Check(k>=0&&++ranks[k]<=(id.EndsWith("invoker")?7:k>=3?3:4),id+" rank limit "+(i+1));
         if(k<3)Check(ranks[k]<=i/2+1,id+" basic skill timing "+(i+1));
         if(k>=3&&i<5)Check(DB.Early.Any(s=>DB.Links[s].Contains(order[i])),id+" early ability supported");
       }
     }
     Check(skills.Take(3).Contains(c.NextSkill()),id+" first point needs no special unlock");
     foreach(string relic in DB.Early.Where(key=>DB.Links[key].Any(skills.Contains)).Concat(new string[]{null})){
       var trial=new Coach(run.Clone());
       if(relic!=null)trial.R.Relics.Add(relic);
       for(int point=0;point<14;point++){
         string next=trial.NextSkill();
         var index=Array.IndexOf(skills,next);
         Check(index>=0&&trial.CanLearn(index),id+" / "+relic+" point "+(point+1));
         if(index>=3&&point<5)Check(relic!=null&&DB.Links[relic].Contains(next),id+" early starter "+relic);
         trial.Advance(next);
       }
       if(relic!=null)Check(skills.Skip(3).Any(s=>DB.Links[relic].Contains(s)&&trial.R.Ranks[Array.IndexOf(skills,s)]>0),id+" unlocked skill used");
       starts++;
     }
     var list=c.Items();
     foreach(var k in sheet.Early.Concat(sheet.Targets).Concat(sheet.Defer).Concat(sheet.Avoid))
         Check(DB.Cost(k)>0,id+" valid item "+k);
     Check(!sheet.Avoid.Overlaps(sheet.Targets)&&!sheet.Early.Overlaps(sheet.Defer),id+" consistent priorities");
     var vendors=c.Vendors();
     foreach(var tag in sheet.Vendors){
        Check(DB.NPC.ContainsKey(tag),id+" vendor "+tag);
        var group=tag.Split('.')[0]+".";
        if(vendors.Any(v=>v.Id==tag))Check(vendors.First(v=>v.Id.StartsWith(group)).Id==tag,id+" first choice "+tag);
     }
     Check(vendors.Any(p=>p.Why.StartsWith("Video "))&&list.Any(p=>!p.Why.StartsWith("Video ")),id+" mixed advice");
   }
   var captain=new Run{Hero="npc_dota_hero_kunkka",Spent=17};
   captain.Ranks[3]=3;captain.Relics.Add("tiny_boat");
   Check(!new Coach(captain).CanLearn(3),"Tiny Boat cannot grant a fourth rank");
   captain.Relics.Add("captains_wheel");
   Check(new Coach(captain).CanLearn(3),"Captain's Wheel grants a fourth rank");
   var mars=new Run{Hero="npc_dota_hero_mars",Lives=2};var guide=new Coach(mars);
   Check(guide.Route==0&&guide.NextSkill()=="mars_spear_dc","Spear opening");
   mars.Ranks[1]=1;mars.Spent=1;
   Check(guide.Route==1&&guide.NextSkill()=="mars_spear_dc","Rebuke route");
   mars.Ranks[2]=1;mars.Spent++;
   Check(guide.Route==-1&&guide.SkillSource(2)=="Tier 4+"&&guide.NextSkill()!=null,"Off-route fallback");
   Check(guide.Vendors().First(v=>v.Id.StartsWith("tonko.")).Id=="tonko.aoe_bonus","Mars at Keeno");
   mars.Lives=0;
   Check(!guide.Vendors().Any(x=>x.Id=="bashy.glass_cannon"||x.Id=="eggkeeper.take_egg"),"No unsafe NPC override");
   mars.Stage=8;
   var armor="item_dc_arcanists_armor";
   Check(guide.Items().Single(p=>p.Id==armor).Why.StartsWith("Video "),"Armor goal");
   mars.AllyAuras.Add(armor);
   Check(guide.Items().Single(p=>p.Id==armor).Score<.18,"Ally aura overrides video");
   mars.AllyAuras.Add("item_bloodstone");
   Check(mars.Covered("item_bloodstone")&&!mars.AvoidDuplicate("item_bloodstone"),"Personal Bloodstone still eligible");
   mars.IgnoredAuras.Add(armor);
   Check(guide.Items().Single(p=>p.Id==armor).Score>.7,"Manual correction restores route");
   mars.Owned.Add(armor);
   Check(!guide.Items().Any(p=>p.Id==armor||p.Id=="item_consecrated_wraps"),"No repurchasing the route");
   var sniper=new Run();var sniperGuide=new Coach(sniper);
   Check(sniperGuide.Route==-1&&sniperGuide.NextSkill()=="sniper_shrapnel","Locked ultimate uses fallback");
   sniper.Relics.Add("training_scope");
   Check(sniperGuide.Route==0&&sniperGuide.NextSkill()=="sniper_assassinate_dc","Early route unlocked");
   var wind=new Coach(new Run{Hero="npc_dota_hero_windrunner",Stage=6});
   Check(wind.Items().Single(x=>x.Id=="item_aghanims_shard").Score<.18,"Avoid a poor hero-specific shard");
   var oracle=new Coach(new Run{Hero="npc_dota_hero_oracle"});
   Check(oracle.Items().Single(x=>x.Id=="item_aghanims_shard").Score>.5,"Oracle's opening Shard");
   log(starts+" openings simulated through 14 points with and without early unlocks");
   log("31 video chapters · 62 skill routes · hero items, vendors, early unlocks, off-route fallback and duplicate auras");
 }
}
}
