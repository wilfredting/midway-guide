using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Midway {
// The sheet is a set of priorities, not another statistical sample.
// Preserve observed levels, real offers and the current run's constraints.
internal sealed class HeroStrategy {
 internal readonly string Chapter;
 internal readonly string[] Priority,Alternate,Starters;
 internal readonly HashSet<string> Early,Targets,Defer,Avoid,Vendors,VendorSkips;
 static readonly Dictionary<string,HeroStrategy> All=Read();
 static Dictionary<string,HeroStrategy> Read(){
    var result=new Dictionary<string,HeroStrategy>();
    using(var file=new StreamReader(DB.Res("strategy.tsv"))){
      string line;
      while((line=file.ReadLine())!=null){
        if(line.StartsWith("#")||line.Trim().Length==0)continue;
        var fields=line.Split('\t');
        var id="npc_dota_hero_"+fields[0];
        result.Add(id,new HeroStrategy(fields,DB.Skills[id]));
      }
    }
    return result;
 }
 internal static HeroStrategy For(string hero){return All[hero];}
 static HashSet<string> Items(string value){
   return new HashSet<string>(value.Split(',').Where(t=>t!="-").Select(t=>"item_"+t));
 }
 HeroStrategy(string[] data,string[] spells){
    Chapter=data[1];
    Func<string,string[]> order=s=>s.Select(c=>spells["qwerd".IndexOf(c)]).ToArray();
    Priority=order(data[2]);
    Alternate=data[3]=="-"?null:order(data[3]);
    Early=Items(data[4]);Targets=Items(data[5]);Defer=Items(data[6]);Avoid=Items(data[7]);
    var deals=data[8].Split(',');
    Vendors=new HashSet<string>(deals.Where(t=>t!="-"&&!t.StartsWith("!")));
    VendorSkips=new HashSet<string>(deals.Where(t=>t.StartsWith("!")).Select(t=>t.Substring(1)));
    Starters=data[9].Split(',').Where(t=>t!="-").ToArray();
 }
 internal string StarterNote(string id){
    int rank=Array.IndexOf(Starters,id);
    return rank<0?null:"Video "+Chapter+" · starter #"+(rank+1);
 }
 static bool Prefer(Run run,string[] boosted,string candidate,string current){
    if(!boosted.Contains(candidate))return false;
    if(!boosted.Contains(current))return true;
    if(run.Relics.Count==1)return false;
    var focus=new BuildPlan(run).Links().ToArray();
    return focus.Contains(candidate)&&!focus.Contains(current);
 }
 internal string[] SkillPriority(Run run){
    if(run.Relics.Count==0)return Priority;
    var boosted=run.Relics.Where(DB.Links.ContainsKey).SelectMany(id=>DB.Links[id]).ToArray();
    if(boosted.Length==0)return Priority;
    var order=Priority;
    if(Alternate!=null){
       int first=0;
       while(first<Priority.Length&&Priority[first]==Alternate[first])first++;
       if(first<Priority.Length&&Prefer(run,boosted,Alternate[first],Priority[first]))order=Alternate;
    }
    // Keep the chosen opener and special skills in place. A souvenir can
    // favor the other follow-up even when there is no alternate opening.
    var basics=DB.Skills[run.Hero].Take(3);
    var follow=order.Where(basics.Contains).Skip(1).ToArray();
    if(!Prefer(run,boosted,follow[1],follow[0]))return order;
    var adjusted=(string[])order.Clone();
    adjusted[Array.IndexOf(order,follow[0])]=follow[1];
    adjusted[Array.IndexOf(order,follow[1])]=follow[0];
    return adjusted;
 }
 internal bool Discouraged(string item,int stage){
    // A weak result at the ownership checkpoint can coexist with a
    // strong late finish. Release the delay after the 3-1 shop.
    return Avoid.Contains(item)||stage<=FinalBoss.StartStage&&Defer.Contains(item);
 }
 // Missing the first offer does not erase permanent upgrades. Keep
 // unfinished goals in view past 3-1, but retire cheap opening pieces.
 internal string Timing(string id,int stage){
    if(Discouraged(id,stage)||stage>=7&&Coach.Starter(id))return null;
    if(stage<=4&&Early.Contains(id))return "Early";
    if(Targets.Contains(id)&&(stage<=9||DB.Cost(id)>=1200))return stage<=9?"By 3-1":"Catch up";
    if(stage<=9&&Early.Contains(id)&&DB.Cost(id)>=1200)return "Missed early";
    return null;
 }
 internal void Prioritize(Run run,Dictionary<string,Pick> map){
    // A first-offer recommendation is a preference when the item is
    // available. The shop still checks price, components, slots and curses.
    int stage=run.Stage;
    foreach(var id in Targets.Concat(Early).Distinct()){
       string timing=Timing(id,stage);
       if(timing==null||run.Owned.Contains(id)||run.AvoidDuplicate(id))continue;
       Pick stat;map.TryGetValue(id,out stat);
       double score=timing=="Early"?.82:timing=="Missed early"?.70:stage<=4?.56:stage<=9?.78:.61;
       if(stat!=null)score+=Math.Min(.18,Math.Max(0,stat.Score)*.25);
       map[id]=new Pick(id,score,"Video "+Chapter+" · "+timing){Goal=id};
    }
    foreach(var p in map.Values)if(Discouraged(p.Id,stage)){
       p.Score=Math.Min(p.Score,.09);
       p.Why="Video "+Chapter+(Avoid.Contains(p.Id)?" · avoid":" · delay");
    }
 }
 internal bool Favors(string id,Run run){
   if(id=="bashy.glass_cannon"&&run.Lives==0)return false;
   if(id=="doozy.universal_amplifier"||id=="ditto.duplicate")return true;
   if(id=="scrolldealer.upgrade_tool")return true;
   if(id=="eggkeeper.take_egg")return run.Lives>=2;
   if(id=="souvenirdealer.augment"&&run.Relics.Count==0)return false;
   return Vendors.Contains(id);
 }
}
}
