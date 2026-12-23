using System;
using System.Linq;
using System.Collections.Generic;

namespace Midway {
// Cloned scans share immutable choices until the player changes a slot.
internal sealed class ItemPins {
 internal static readonly ItemPins Empty=new ItemPins(new string[6]);
 readonly string[] slots;
 ItemPins(string[] values){slots=values;}
 internal string this[int slot]{get{return slots[slot];}}
 internal bool Any{get{return this!=Empty;}}
 internal string Escape{get{return slots[5]??FinalBoss.Wind;}}
 internal string Stamp{get{return string.Join(",",slots);}}
 internal bool Contains(string id){return id!=null&&slots.Contains(id);}
 internal ItemPins With(int slot,string id){
    var copy=slots.ToArray();copy[slot]=id;
    return copy.Any(x=>x!=null)?new ItemPins(copy):Empty;
 }
 internal string[] Arrange(string[] defaults,IEnumerable<string> ranked){
    var result=slots.ToArray();
    Func<string,bool> fits=id=>!result.Take(5).Any(other=>other!=null&&EndgamePlan.Conflict(id,other));
    result[5]=Escape;
    if(result[0]==null)result[0]=new[]{defaults[0]}.Concat(ranked.Where(EndgamePlan.IsFootwear)).First(fits);
    for(int i=1;i<5;i++)
       if(result[i]==null&&fits(defaults[i]))result[i]=defaults[i];
    for(int i=1;i<5;i++)
       if(result[i]==null)result[i]=ranked.First(id=>!EndgamePlan.IsFootwear(id)&&!FinalBoss.IsEscape(id)&&fits(id));
    return result;
 }
}

internal sealed class ItemOption {
 internal readonly string Id,Grade,Status;
 internal bool Enabled{get{return Grade!=null;}}
 internal ItemOption(string id,string grade,string status=null){Id=id;Grade=grade;Status=status;}
}

internal static class ItemOptions {
 // The last upgrade can differ by hero. Keep the union for explaining
 // unavailable results, without admitting them into a hero's plan.
 internal static readonly Dictionary<string,string[]> Finished=DB.Heroes.ToDictionary(hero=>hero,
    hero=>RecipePaths.Personal(hero).Where(id=>RecipePaths.Craftable(id,hero)&&
       !RecipePaths.Parents(id,hero).Any()).ToArray());
 static readonly string[] all=Finished.Values.SelectMany(ids=>ids).Distinct().OrderBy(DB.Name).ToArray();
 static readonly string[] escape={FinalBoss.Wind,FinalBoss.Euls};
 static readonly Dictionary<string,string> aliases=new Dictionary<string,string>{
    {"item_black_king_bar","bkb"},{"item_ultimate_scepter","aghs"},{"item_monkey_king_bar","mkb"},
    {"item_guardian_greaves","gg"},{FinalBoss.Wind,"ww"},{FinalBoss.Euls,"cyclone"},
    {"item_greater_crit","crit"},{"item_sange_and_yasha","sny"},{"item_bfury","bfury"},{"item_assault","ac"}
 };
 static bool Matches(string id,string query){
    string alias;
    return query.Length==0||DB.Key(RecipePaths.Label(id)).Contains(query)||
       aliases.TryGetValue(id,out alias)&&alias.Contains(query)||EndgamePlan.IsFootwear(id)&&"boots".Contains(query);
 }
 // Relative position among this slot's replacements, before search.
 static string Grade(int index,int count){
    if(count<=5)return "SABCD"[index].ToString();
    return index==0?"S":index<3?"A":index<8?"B":index<16?"C":"D";
 }
 internal static IEnumerable<string> Fallback(Stats stats,IEnumerable<string> ids){
    var held=stats.items.ToLookup(row=>row.item);
    var offers=stats.shop.Concat(stats.lto??new Row[0]).ToLookup(row=>row.item);
    return ids.OrderByDescending(id=>held[id].Sum(row=>row.n))
       .ThenByDescending(id=>offers[id].Select(row=>row.take_rate).DefaultIfEmpty().Max()).ThenBy(DB.Name);
 }
 internal static ItemOption[] For(EndgamePlan plan,Stats stats,int slot,string query){
    if(slot<0||slot>=plan.EndgameItems.Length)return new ItemOption[0];
    var pool=Finished[plan.Hero];
    Func<string,bool> fits=id=>slot==5?FinalBoss.IsEscape(id):!FinalBoss.IsEscape(id)&&EndgamePlan.IsFootwear(id)==(slot==0);
    var others=plan.EndgameItems.Take(5).Where((id,index)=>index!=slot).ToArray();
    var ranked=slot==5?escape:plan.Ranked.Concat(Fallback(stats,pool)).Distinct().Where(fits);
    var choices=ranked.Except(plan.EndgameItems)
       .Where(id=>slot==5||!others.Any(other=>EndgamePlan.Conflict(id,other))).ToArray();
    var rows=choices.Select((id,i)=>new ItemOption(id,Grade(i,choices.Length)))
       .Concat(plan.EndgameItems.Where(fits).Select(id=>new ItemOption(id,null,"IN PLAN")));
    if(slot!=5)rows=rows.Concat(all.Where(fits).Except(pool).Select(id=>new ItemOption(id,null,"UNAVAILABLE")));
    string key=DB.Key(query);
    return rows.Where(o=>Matches(o.Id,key)).ToArray();
 }
}
}
