using System;
using System.Collections.Generic;
using System.Linq;

namespace Midway {
// Pick actual end slots before giving credit to any shop ingredients.
// A second route can be worth noticing without being a seventh active item.
internal sealed class EndgamePlan {
 const string Ristuls="item_ristuls_devotion",Scepter="item_ultimate_scepter";
 internal readonly string[] EndgameItems,ShoppingItems,Alternates;
 internal readonly string[] CoreItems,Ranked,GuideOrder;
 internal readonly string[] Required;
 internal readonly string Change,Reason,Lower;
 internal readonly string Boots;
 internal readonly string Hero;
 internal readonly ItemPins Pins;
 internal readonly FinalBoss Escape;
 internal readonly Requirements Needs;
 readonly HashSet<string> displaced=new HashSet<string>();
 internal bool Replaced(string id){return displaced.Contains(id);}
 readonly Stats stats;
 internal bool TogglePin(Run run,int slot){
    if(slot<0||slot>=EndgameItems.Length||run.Hero!=Hero||run.EndgamePins!=Pins)return false;
    if(Pins[slot]!=null)run.ResetItems(slot);
    else Pin(run,slot,EndgameItems[slot]);
    return true;
 }
 internal bool Choose(Run run,int slot,string id){
    if(run.Hero!=Hero||run.EndgamePins!=Pins||!Options(slot,"").Any(o=>o.Id==id&&o.Enabled))return false;
    Pin(run,slot,id);
    return true;
 }
 void Pin(Run run,int slot,string id){
    var accepted=Change!=null?run.Review:null;
    run.SetEndgamePins(Pins.With(slot,id));
    // Retain the accepted order for the other positions. The next plan
    // validates it again with this choice fixed and the new candidate pool.
    if(accepted!=null)run.Review=accepted.WithChoice(run,slot,id);
 }
 internal ItemOption[] Options(int slot,string query){
    return ItemOptions.For(this,stats,slot,query);
 }
 internal static bool Conflict(string a,string b){
    return a==b||DB.Parts[a].Intersect(DB.Parts[b]).Any(t=>DB.Cost(t)>=1800);
 }
 static readonly HashSet<string> footwear=new HashSet<string>(
    DB.Parts.Keys.Where(id=>Coach.BuiltInto(new[]{id}).Contains("item_boots")));
 internal static bool IsFootwear(string id){return footwear.Contains(id);}
 readonly HashSet<string> bootPath;
 internal bool OtherBoots(string id){return IsFootwear(id)&&id!=Boots&&!bootPath.Contains(id);}
 static string[] Pool(string direction){
    string route=direction==BuildPlan.Attack?
       "greater_crit monkey_king_bar satanic hydras_breath butterfly treads_of_ermacor dc_ballista":
       direction==BuildPlan.Cast?
       "dc_spell_prism octarine_core dc_force_boots kaya_and_sange bloodstone":
       direction==BuildPlan.Aid?
       "guardian_greaves dc_arcanists_armor octarine_core solar_crest shivas_guard lotus_orb":
       "shivas_guard heart dc_arcanists_armor assault octarine_core guardian_greaves";
    return (route+" black_king_bar ultimate_scepter dc_apex heart shivas_guard lotus_orb").Split(' ')
       .Select(x=>"item_"+x).Distinct().ToArray();
 }
 internal EndgamePlan(Run r,BuildPlan plan,Dictionary<string,Pick> stock,Vision.ShopScan shop,FinalBoss escape){
    Escape=escape;
    Hero=r.Hero;stats=DB.Data.Guides.heroes[Hero];Pins=r.EndgamePins;
    var strategy=HeroStrategy.For(r.Hero);
    var pool=Pool(plan.Direction);
    var consumed=Coach.BuiltInto(r.Owned.Concat(new[]{Pins.Escape}));
    // Shop priorities also include intermediate purchases. Only the last
    // upgrade available to this hero can occupy a final slot or an option.
    var finished=ItemOptions.Finished[Hero];
    var upgrades=finished.Where(IsFootwear).ToArray();
    var eligible=finished.Where(id=>!IsFootwear(id)&&DB.Names.ContainsKey(id)&&DB.Cost(id)>=2500&&!FinalBoss.IsEscape(id)&&
          !plan.Excludes(id)&&!consumed.Contains(id)&&!r.AvoidDuplicate(id)&&
          (!strategy.Discouraged(id,r.Stage)||r.Owned.Contains(id))).Concat(upgrades).ToArray();
    var paths=eligible.ToDictionary(id=>id,id=>Coach.BuiltInto(new[]{id}));
    // A chapter can name an intermediate purchase such as Enchanted
    // Quiver. Carry its priority to a unique finish, without stacking
    // bonuses or crediting every branch of a shared ingredient.
    var targets=new HashSet<string>(strategy.Targets);
    foreach(string part in strategy.Targets.Where(id=>!plan.Excludes(id))){
       var finals=eligible.Where(id=>paths[id].Contains(part)).Take(2).ToArray();
       if(finals.Length==1)targets.Add(finals[0]);
    }
    var preferred=new HashSet<string>(pool.Concat(r.Owned).Concat(targets).Concat(upgrades)
       .Concat(stock.Values.Where(p=>p.Source!=null||p.Goal==p.Id).Select(p=>p.Id)));
    // Today's budget and timing can depress the shop score of a common
    // finish. Use the hero's Tier 4+ win share separately, outside the role
    // pool. Leave boots, team auras and competing chapter routes alone.
    var frequent=new HashSet<string>(stats.build_path.Where(row=>stats.wins>=150&&row.share>.5)
       .Select(row=>row.item).Where(id=>id!=Ristuls&&eligible.Contains(id)&&!IsFootwear(id)&&
          (plan.Direction==BuildPlan.Attack||!Coach.DamageItem(id))&&
          !targets.Any(t=>t!=id&&eligible.Contains(t)&&Conflict(t,id))));
    preferred.UnionWith(frequent);
    Func<string,double> rate=id=>{
       Pick p;stock.TryGetValue(id,out p);
       int position=Array.IndexOf(pool,id);
       double score=position<0?0:Math.Max(.08,.51-position*.055);
       if(targets.Contains(id))score+=.43;
       if(p!=null&&p.Score>=.35&&shop!=null&&shop.Recipes.Any(s=>s.Pinned&&!s.Conflict&&s.Id==id)&&
          r.Owned.Any(paths[id].Contains))score+=.74;
       if(p!=null){
          score+=Math.Min(.36,Math.Max(0,p.Score)*.45);
          if(p.Source!=null&&plan.Matches(p.Source))score+=.32;
          if(p.Goal==id)score+=.13;
       }
       // Give a majority finish the same weight as a completed target once.
       if(r.Owned.Contains(id)||frequent.Contains(id))score+=1.05;
       if(r.Owned.Contains(id))score+=.05*r.SocketWeight(id);
       foreach(string part in r.Owned.Where(paths[id].Contains))
          score+=Math.Min(.38,DB.Cost(part)/6000.0)+.03*r.SocketWeight(part);
       if(id=="item_dc_apex"&&r.Owned.Contains("item_dc_vambrace"))score+=.45;
       return score;
    };
    // Keep a completed pair or finish the branch that consumed our Boots
    // of Speed. A high-scoring shop column cannot start a second pair.
    Boots=upgrades.OrderByDescending(r.Owned.Contains)
       .ThenByDescending(id=>r.Owned.Any(part=>IsFootwear(part)&&paths[id].Contains(part)))
       .ThenBy(id=>plan.Excludes(id)||strategy.Discouraged(id,r.Stage)||r.AvoidDuplicate(id))
       .ThenByDescending(pool.Contains).ThenByDescending(rate).ThenBy(id=>id,StringComparer.Ordinal).FirstOrDefault();
    bootPath=Boots==null?new HashSet<string>():paths[Boots];
    // The aura follows the current role. Largo keeps Scepter across pivots.
    var required=new List<string>();
    if((plan.Direction==BuildPlan.Guard||plan.Direction==BuildPlan.Aid)&&eligible.Contains(Ristuls))required.Add(Ristuls);
    if(Hero=="npc_dota_hero_largo"&&eligible.Contains(Scepter))required.Add(Scepter);
    var candidates=required.Concat(eligible.Where(id=>!OtherBoots(id)).Except(required).OrderByDescending(preferred.Contains)
       .ThenByDescending(rate).ThenBy(id=>id,StringComparer.Ordinal)).ToArray();
    var chosen=new List<string>();
    if(Boots!=null)chosen.Add(Boots);
    foreach(string id in candidates){
       if(chosen.Any(k=>Conflict(k,id)))continue;
       chosen.Add(id);
       if(chosen.Count==ItemPins.EscapeSlot)break;
    }
    GuideOrder=Ranked=candidates.Where(id=>preferred.Contains(id)||chosen.Contains(id)).ToArray();
    chosen=Ranked.Where(chosen.Contains).ToList();
    // Putting boots first in the row doesn't raise their shopping priority.
    var priority=chosen.Concat(new[]{Pins.Escape}).ToArray();
    var defaults=priority;
    EndgameItems=priority.OrderByDescending(id=>id==Boots).ToArray();
    if(Pins.Any){
       var ranked=Ranked.Concat(ItemOptions.Fallback(stats,finished)).Distinct().ToArray();
       EndgameItems=Pins.Arrange(EndgameItems,ranked,required);
       Boots=EndgameItems[ItemPins.BootsSlot];bootPath=paths[Boots];
       priority=priority.Concat(ranked).Concat(EndgameItems).Distinct().Where(EndgameItems.Contains).ToArray();
       Ranked=Ranked.Where(id=>!OtherBoots(id)).Concat(EndgameItems.Take(ItemPins.EscapeSlot)).Distinct().ToArray();
    }
    Required=required.Where(EndgameItems.Contains).ToArray();
    Alternates=Ranked.Except(EndgameItems).Take(2).ToArray();
    var review=r.Review;
    if(review!=null&&review.Stamp==StrategyReview.Stamp(r)){
       var main=review.core.Take(ItemPins.EscapeSlot).ToArray();
       var ids=main.Concat(review.alternatives).ToArray();
       bool usable=ids.Distinct().Count()==ids.Length&&ids.All(Ranked.Contains)&&main.First()==Boots&&
          Required.All(main.Contains)&&
          !review.core.Where((id,i)=>Pins[i]!=null&&Pins[i]!=id).Any()&&review.core.Last()==Pins.Escape&&
          EndgameItems.Take(ItemPins.EscapeSlot).Where(r.Owned.Contains).All(main.Contains)&&
          !main.Any(k=>main.Any(id=>id!=k&&Conflict(k,id)));
       if(usable&&(!review.core.SequenceEqual(EndgameItems)||!review.alternatives.SequenceEqual(Alternates))){
          var old=EndgameItems.Take(ItemPins.EscapeSlot).Concat(Alternates).ToArray();
          var up=ids.Where((k,i)=>Array.IndexOf(old,k)<0||Array.IndexOf(old,k)>i).FirstOrDefault();
          var lower=old.Where((k,i)=>Array.IndexOf(ids,k)<0||Array.IndexOf(ids,k)>i);
          Change="AI · "+review.Event+(up==null?"":" · "+DB.Name(up));
          Reason=review.reason=="fit"?plan.Direction+" fit":review.reason=="investment"?"Build on owned parts":"Prepare for "+plan.NextBoss;
          Lower=string.Join(", ",lower.Select(DB.Name));
          EndgameItems=review.core;Alternates=review.alternatives;
          GuideOrder=Alternates.Concat(GuideOrder).Distinct().ToArray();
          priority=Required.Concat(EndgameItems.Except(Required)).ToArray();
       }
    }
    if(Pins.Any){
       // Parts shared with another goal still earn their normal credit.
       displaced=RecipePaths.Ingredients(defaults.Except(EndgameItems),Hero);
       displaced.ExceptWith(RecipePaths.Ingredients(EndgameItems,Hero));
    }
    ShoppingItems=priority.Where(id=>!Escape.Skip(id)).ToArray();
    CoreItems=ShoppingItems.Where(id=>!FinalBoss.IsEscape(id)).Take(3).Concat(ShoppingItems.Where(FinalBoss.IsEscape)).ToArray();
    Needs=new Requirements(this,r,shop);
 }
}
}
