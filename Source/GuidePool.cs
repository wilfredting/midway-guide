using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Midway {
// Run.Diff still identifies the actual game for display and courier credit.
// Guide recommendations always draw from the same Harlequin-and-up sample.
internal sealed class GuidePool {
 internal readonly int matches;
 internal readonly double wr;
 internal readonly Dictionary<string,Stats> heroes=new Dictionary<string,Stats>();
 // Direct purchases are separate from recipe permissions. A limited
 // offer for a finished item never unlocks its ingredient tree.
 internal readonly HashSet<string> Equipment=new HashSet<string>();
 internal readonly HashSet<string> Products=new HashSet<string>();
 readonly Dictionary<string,HashSet<string>> direct=new Dictionary<string,HashSet<string>>();
 internal bool Obtainable(string id,string hero){
    HashSet<string> offers;
    return RecipePaths.InPool(id,hero)||hero!=null&&direct.TryGetValue(hero,out offers)&&offers.Contains(id);
 }

 internal static bool Included(string key){
   int tier;
   return int.TryParse(key,NumberStyles.None,CultureInfo.InvariantCulture,out tier)
      &&tier>=4&&key==tier.ToString(CultureInfo.InvariantCulture);
 }
 internal GuidePool(Feed source,Dictionary<string,Stats> summaries=null){
   // Higher Insanity tiers may have gaps, and a hero might not appear at all
   // in a given tier. Never add "all", or count each match once per player.
   var tiers=source.difficulties.Keys.Where(Included).OrderBy(k=>int.Parse(k)).ToArray();
   var levels=tiers.Select(k=>source.difficulties[k]).ToArray();
   if(levels.Any(l=>l.matches<0||l.wr<0||l.wr>1))throw new InvalidDataException();
   matches=levels.Sum(l=>l.matches);
   if(matches==0)throw new InvalidDataException();
   wr=levels.Sum(l=>l.wr*l.matches)/matches;
   foreach(var hero in source.heroes){
     var samples=tiers.Where(hero.Value.ContainsKey).Select(k=>hero.Value[k]).ToArray();
     if(samples.Any(s=>s.games<0||s.wins<0||s.wins>s.games))throw new InvalidDataException();
     if(samples.Any(s=>s.games>0)){
        var pooled=summaries==null?Combine(samples.Where(s=>s.games>0).ToArray()):summaries[hero.Key];
        if(pooled.games!=samples.Sum(s=>s.games)||pooled.wins!=samples.Sum(s=>s.wins))throw new InvalidDataException();
        heroes.Add(hero.Key,pooled);
     }
   }
   foreach(string hero in DB.Heroes)Equipment.UnionWith(RecipePaths.Personal(hero));
   Products.UnionWith(Equipment.Where(DB.Parts.ContainsKey));
   foreach(var pair in heroes){
      var offers=new HashSet<string>();
      foreach(var row in pair.Value.lto.Where(r=>r.offered>0)){
         string item=row.item=="item_boots_of_bearing"?"item_dc_boots_of_bearing":row.item;
         if(item!=null&&(Equipment.Contains(item)||item=="item_soul_ring"))offers.Add(item);
      }
      direct[pair.Key]=offers;
   }
   Equipment.Add("item_soul_ring");
 }

 static readonly Row[] Empty=new Row[0];
 static Stats Combine(Stats[] samples){
   var total=new Stats{games=samples.Sum(s=>s.games),wins=samples.Sum(s=>s.wins)};
   total.wr=(double)total.wins/total.games;
   total.items=Rows(samples.SelectMany(s=>s.items??Empty),total.games);
   total.souvenirs=Rows(samples.SelectMany(s=>s.souvenirs??Empty),total.games);
   total.augments=Rows(samples.SelectMany(s=>s.augments??Empty),total.games);
   total.teammates=Rows(samples.SelectMany(s=>s.teammates??Empty),total.games);
   total.shop=Rows(samples.SelectMany(s=>s.shop??Empty));
   total.scrolls=Rows(samples.SelectMany(s=>s.scrolls??Empty));
   total.lto=Rows(samples.SelectMany(s=>s.lto??Empty));
   total.dialogs=samples.Where(s=>s.dialogs!=null).SelectMany(s=>s.dialogs)
     .GroupBy(p=>p.Key).ToDictionary(g=>g.Key,g=>Rows(g.SelectMany(p=>p.Value??Empty)));
   total.checkpoints=samples.Where(s=>s.checkpoints!=null).SelectMany(s=>s.checkpoints)
     .GroupBy(p=>p.Key).ToDictionary(g=>g.Key,g=>{
        int players=g.Sum(p=>p.Value.players);
        return new Checkpoint{players=players,items=Rows(g.SelectMany(p=>p.Value.items??Empty),players)};
     });
   total.build_path=BuildPath(samples,total.wins);
   // Preserve the source's three-opening shortlist after counting all tiers.
   // A lone off-plan run mustn't displace the normal fallback on a prefix match.
   total.skill_builds=samples.SelectMany(s=>s.skill_builds??Empty)
     .Where(r=>r.order!=null&&r.order.Length>0&&r.n>0)
     .GroupBy(r=>string.Join("\u001f",r.order))
     .Select(g=>new Row{order=g.First().order.ToArray(),n=g.Sum(r=>r.n)})
     .OrderByDescending(r=>r.n).Take(3).ToArray();
   total.skill_order=SkillOrder(samples);
   return total;
 }

 // The feed truncates several lists per tier. Frequencies use the full pooled
 // game/checkpoint count and therefore represent reported minimum shares.
 // Offer rates and win estimates use only the observations actually reported.
 static Row[] Rows(IEnumerable<Row> values,int players=0){
   return values.GroupBy(r=>r.item??r.augment??r.souvenir??r.hero??r.option)
     .Where(g=>!string.IsNullOrEmpty(g.Key)).Select(g=>{
       Row first=g.First();
       var row=new Row{item=first.item,hero=first.hero,souvenir=first.souvenir,augment=first.augment,
         option=first.option,n=g.Sum(r=>r.n),offered=g.Sum(r=>r.offered),
         picked=g.Sum(r=>r.picked),bought=g.Sum(r=>r.bought)};
       if(players>0)row.rate=(double)row.n/players;
       if(row.offered>0){
         row.take_rate=(double)row.bought/row.offered;
         row.pick_rate=(double)row.picked/row.offered;
       }
       int count=0; double wins=0;
       foreach(var r in g){
         if(!r.wr.HasValue)continue;
         int weight=Math.Max(r.n,Math.Max(r.picked,r.bought));
         count+=weight;wins+=weight*r.wr.Value;
       }
       if(count>0)row.wr=wins/count;
       // Host counts aren't published. Combine the three ranked suggestions
       // by reciprocal rank weighted by each tier's augment sample.
       if(g.Any(r=>r.hosts!=null))
          row.hosts=g.Where(r=>r.hosts!=null).SelectMany(r=>r.hosts.Select((id,i)=>new{id,score=r.n/(i+1.0)}))
            .GroupBy(h=>h.id).OrderByDescending(h=>h.Sum(x=>x.score)).Take(3).Select(h=>h.Key).ToArray();
       return row;
     }).OrderByDescending(r=>r.n).ThenByDescending(r=>r.offered).ToArray();
 }

 // Only six core items and the leading ability per position are reported.
 // Weight their support by wins, and weight timing by estimated adopters.
 static Row[] BuildPath(Stats[] samples,int wins){
   if(wins==0)return Empty;
   return samples.SelectMany(s=>(s.build_path??Empty).Select(r=>new{r.item,r.round,count=r.share*s.wins}))
     .Where(x=>x.count>0).GroupBy(x=>x.item).Select(g=>{
       double count=g.Sum(x=>x.count);
       return new Row{item=g.Key,share=count/wins,round=g.Sum(x=>x.count*x.round)/count};
     }).OrderByDescending(r=>r.share).Take(6).OrderBy(r=>r.round).ToArray();
 }

 static Row[] SkillOrder(Stats[] samples){
   return samples.Where(s=>s.wins>0).SelectMany(s=>(s.skill_order??Empty)
     .Select((r,index)=>new{index,r.ability,s.wins,count=s.wins*r.share}))
     .GroupBy(x=>x.index).OrderBy(g=>g.Key).Select(position=>{
       var best=position.GroupBy(x=>x.ability).Select(g=>new{ability=g.Key,votes=g.Sum(x=>x.count)})
         .OrderByDescending(x=>x.votes).First();
       return new Row{ability=best.ability,share=best.votes/position.Sum(x=>x.wins)};
     }).ToArray();
 }
}
}
