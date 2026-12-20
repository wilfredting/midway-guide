using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Midway {
// The sheet is a set of priorities, not another statistical sample.
// Preserve observed levels, real offers and the current run's constraints.
internal sealed class HeroStrategy {
 internal readonly string Chapter;
 internal readonly string[][] Routes;
 internal readonly HashSet<string> Early,Targets,Defer,Avoid,Vendors;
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
    // The display omits attribute levels. Do not put the final ultimate
    // into the level-15 slot. Return to recorded level data after 14.
    Routes=data.Skip(2).Take(2).Select(route=>route.Take(14).Select(c=>spells["qwerd".IndexOf(c)]).ToArray()).ToArray();
    Early=Items(data[4]);Targets=Items(data[5]);Defer=Items(data[6]);Avoid=Items(data[7]);
    Vendors=new HashSet<string>(data[8].Split(','));
 }
 internal int Route(Run run,string starter){
    var skills=DB.Skills[run.Hero];
    if(run.Spent<0||run.Ranks.Sum()!=run.Spent)return -1;
    int chosen=-1,weight=-1;
    var boosted=new HashSet<string>(run.Relics.Where(DB.Links.ContainsKey).SelectMany(id=>DB.Links[id]));
    var focus=boosted.Count>1?new HashSet<string>(new BuildPlan(run).Links()):null;
    for(int i=0;i<Routes.Length;i++){
       var route=Routes[i];
       if(run.Spent>route.Length)continue;
       var early=route.Take(5).FirstOrDefault(s=>Array.IndexOf(skills,s)>=3);
       if(early!=null&&early!=starter&&!(run.Spent<=5&&run.Ranks[Array.IndexOf(skills,early)]>0))continue;
       if(starter!=null&&early!=starter&&run.Spent<5)continue;
       var ranks=new int[skills.Length];
       for(int n=0;n<run.Spent;n++)ranks[Array.IndexOf(skills,route[n])]++;
       if(!ranks.SequenceEqual(run.Ranks.Take(skills.Length)))continue;
       // Prefer the compatible video path that levels a boosted ability
       // sooner. Keep the first path on ties and never undo learned ranks.
       int score=0;
       for(int n=run.Spent;n<route.Length;n++)if(boosted.Contains(route[n]))score+=(route.Length-n)*(focus!=null&&focus.Contains(route[n])?2:1);
       if(score>weight){chosen=i;weight=score;}
    }
    return chosen;
 }
 internal bool Discouraged(string item,int stage){
    return Avoid.Contains(item)||stage<=4&&Defer.Contains(item);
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
   if(id=="scrolldealer.upgrade_tool")return !run.Hero.EndsWith("_muerta")&&!run.Hero.EndsWith("_largo");
   if(id=="eggkeeper.take_egg")return run.Lives>=2;
   if(id=="souvenirdealer.augment")return run.Relics.Count>0;
   return Vendors.Contains(id);
 }
}
}
