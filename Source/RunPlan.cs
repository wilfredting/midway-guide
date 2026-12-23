using System;
using System.Collections.Generic;
using System.Linq;

namespace Midway {
// A visible offer is useful only until its context changes. The build
// remains reproducible from confirmed choices without a log of advice.
internal sealed class PlanNote {
 internal readonly string Key,Action,Detail,Target,BuildId;
 internal readonly int Price;
 internal readonly bool Estimate;
 internal static string Context(Run r){
    return string.Join("|",r.Hero,r.EndgamePins.Stamp,r.Stage,r.Gold,r.Lives,r.TeamLives,r.Spent,string.Join(",",r.Ranks),
       string.Join(",",r.Sockets.Select(s=>s.Signature)),string.Join(",",r.Team),string.Join(",",r.Owned),string.Join(",",r.Relics),
       string.Join(",",r.AllyAuras),string.Join(",",r.AddedAuras),string.Join(",",r.IgnoredAuras));
 }
 internal readonly int Rolls;
 internal static bool Changed(PlanNote a,PlanNote b){
    if(a==null||b==null)return a!=b;
    return a.BuildId!=b.BuildId||a.Action!=b.Action||a.Detail!=b.Detail||a.Rolls!=b.Rolls||a.Target!=b.Target||a.Price!=b.Price||a.Estimate!=b.Estimate||a.Key!=b.Key;
 }
 internal PlanNote(Reading read){
    var r=read.State;Key=Context(r);
    Rolls=r.Budget==null?0:r.Budget.Used;
    var first=read.Primary;
    if(first==null)return;
    BuildId=first.BuildId;
    Action=first.Title;Detail=first.Why;
    Target=first.PlanTarget;Price=first.PlanCost;Estimate=first.PlanEstimate;
    if(first.PurchasePrice>0){Target=first.PurchaseName;Price=first.PurchasePrice;}
 }
}
public sealed class RunPlan {
 internal readonly string[] FinalItems,BuildGoals;
 internal readonly EndgamePlan Loadout;
 internal readonly HashSet<string> CoreParts,GoalParts;
 internal readonly string FocusId;
 internal readonly string[] AugmentTargets,Wishlist;
 internal readonly string ShardGrade;
 internal readonly HashSet<string> KeySouvenirs;
 internal readonly HashSet<string> KeyAugments;
 readonly string[] relicsHeld;
 internal string AugmentIcon(string id){
    var relic=relicsHeld.FirstOrDefault(k=>id.StartsWith("relic_"+k+"_",StringComparison.Ordinal));
    return relic!=null?Vision.RelicPrefix+relic:Coach.AugmentSkill(id,Hero)??"item_dark_carnival_affix_"+id;
 }
 internal readonly string Hero;
 internal readonly string[] Owned;
 public readonly string Direction,Reason,Action,Detail,Goals,Budget,Boss,FinalBuild,Team,NextSkill,Escape,Rolls,Focus;
 internal RunPlan(Coach c,List<Pick> items){
    var r=c.R;var plan=new BuildPlan(r);var escape=c.Loadout.Escape;
    var note=r.Note!=null&&r.Note.Key==PlanNote.Context(r)?r.Note:null;
    var live=note!=null&&note.Action!=null;
    Hero=r.Hero;Loadout=c.Loadout;Owned=r.Owned.ToArray();
    var shard=items.FirstOrDefault(p=>p.Id=="item_aghanims_shard");
    ShardGrade=shard==null?"?":Vision.ValueGrade(shard.Score);
    CoreParts=RecipePaths.Ingredients(Loadout.CoreItems,Hero);
    GoalParts=RecipePaths.Ingredients(Loadout.ShoppingItems.Except(Loadout.CoreItems),Hero);
    var relics=c.Relics();
    Wishlist=relics.Take(3).Select(p=>p.Id).ToArray();
    KeySouvenirs=new HashSet<string>();
    foreach(var pick in relics){
       var evidence=new SouvenirEvidence(c,pick.Id);
       if(evidence.Key)KeySouvenirs.Add(pick.Id);
    }
    AugmentTargets=c.AugmentTargets(plan);
    KeyAugments=new HashSet<string>(AugmentTargets.Take(3));
    relicsHeld=r.Relics.ToArray();
    Direction=plan.Direction;Reason=plan.Reason;Boss=plan.NextBoss;Escape=escape.Summary;
    NextSkill=DB.Name(c.NextSkill());
    var goals=items.Where(p=>p.Score>=.23&&p.Id==p.Goal&&!FinalBoss.IsEscape(p.Id)&&!r.AvoidDuplicate(p.Id)).ToList();
    BuildGoals=new[]{note==null?null:note.BuildId,escape.Active?escape.Target:null}
       .Concat(goals.Select(p=>p.Id)).Concat(Loadout.ShoppingItems)
       .Where(id=>CoreParts.Contains(id)||GoalParts.Contains(id))
       .Where(id=>RecipePaths.Craftable(id,r.Hero)&&!r.Owned.Contains(id)&&(!plan.Excludes(id)||r.EndgamePins.Contains(id)))
       .Distinct().ToArray();
    var next=new List<string>();
    if(note!=null&&note.Target!=null)next.Add(note.Target);
    if(r.Lives==0||r.NeedsTeamLife&&r.Lives<3)next.Add("Extra life");
    if(escape.Active&&!next.Contains(DB.Name(escape.Target)))next.Add(escape.HasEuls?"Wind Waker":"Eul's");
    next.AddRange(goals.Select(p=>p.Label));
    Focus=next.FirstOrDefault()??"Improve equipped gear";
    FocusId=note!=null&&note.Target!=null?note.BuildId:Focus=="Extra life"?null:
       escape.Active?escape.Target:goals.Count==0?null:goals[0].Id;
    Goals=next.Count==0?Focus:string.Join("  ·  ",next.Distinct(StringComparer.OrdinalIgnoreCase).Take(3));
    Detail=live?note.Detail:goals.Count>0&&goals[0].Label==Focus?goals[0].Why:escape.Active?escape.Summary:Reason;
    // Show the destination of an early purchase without quoting the
    // full upgrade price or opening its recipe instead of the component's.
    if(FocusId!=null&&Focus==DB.Name(FocusId)&&HeroStrategy.For(Hero).Early.Contains(FocusId)){
       var upgrade=RecipePaths.Parents(FocusId,Hero).FirstOrDefault(Loadout.CoreItems.Contains);
       if(upgrade!=null)Focus+=" → "+DB.Name(upgrade);
    }
    Action=live?note.Action:r.FinalShop?"Spend for this fight":"Aim for "+Focus;
    FinalItems=Loadout.EndgameItems.Select(DB.Name).ToArray();
    FinalBuild=string.Join("  ·  ",FinalItems);
    int life=live&&r.Budget!=null&&r.Budget.Stage==r.Stage&&r.Budget.Gold==r.Gold?r.Budget.Life:BuildPlan.LifeReserve(r);
    int quote=note!=null?note.Price:0;
    bool restoring=Focus.Equals("extra life",StringComparison.OrdinalIgnoreCase);
    if(restoring)life=0;
    int estimate=restoring?800:escape.Active?escape.Estimate:goals.Count==0?0:BuildPlan.Remaining(r,goals[0].Id);
    int price=quote>0?quote:estimate;
    Budget=r.Gold<0?"Waiting for wallet":price<=0?"Check the next shop":(quote>0&&!note.Estimate?"":"Est. ")+price.ToString("N0")+" gold"+
       (price>r.Gold?"  ·  "+(price-r.Gold).ToString("N0")+" short":"  ·  in reach");
    if(life>0)Budget+="  ·  keep "+life+" for life";
    if(live&&!restoring&&(Action=="SAVE"||Action.StartsWith("PIN"))&&quote==0)Budget=Detail;
    var b=r.Budget;
    Rolls=b==null||b.Stage!=r.Stage||b.Gold!=r.Gold||!b.Stable?"Recheck offers before rolling":
       b.Used+" / 2 paid rolls used  ·  "+Math.Max(0,r.Gold-price-life).ToString("N0")+" gold above reserves";
    Team=(r.TeamLives<0?"Team lives unknown":r.TeamLives+" team lives")+"  ·  "+
       (r.NeedsTeamLife?(r.Stage>=12?"Aim for 5 before Encore":"Aim for 3 before boss"):
        plan.TeamNeed!=null?"Need "+plan.TeamNeed.ToLowerInvariant():r.Team.Count<3?"Waiting for lineup":"Roles covered");
 }
}
}
