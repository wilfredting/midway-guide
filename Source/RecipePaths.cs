using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Midway {
internal static class RecipePaths {
 // The shop's short title is shared by every level of Dagon and
 // Necronomicon. Use the client level label when browsing recipes.
 internal static string Label(string id){
    string level;
    return DB.Names.TryGetValue(id+"L",out level)?level:DB.Name(id);
 }
 static readonly Dictionary<string,List<string[]>> routes=Load();
 static Dictionary<string,List<string[]>> Load(){
    var map=DB.Parts.ToDictionary(p=>p.Key,p=>new List<string[]>{p.Value.Where(x=>x!="").ToArray()});
    using(var file=new StreamReader(DB.Res("routes.tsv"))){
       string line;
       while((line=file.ReadLine())!=null){
          var row=line.Split('\t');
          map[row[0]].Add(row[1].Split(';'));
       }
    }
    return map;
 }
 static readonly ILookup<string,string> parents=routes.SelectMany(p=>p.Value.SelectMany(a=>a).Distinct()
    .Where(k=>k!=p.Key).Select(k=>new {part=k,goal=p.Key})).ToLookup(t=>t.part,t=>t.goal);
 // The two installed lists contain finished items. Expand down to the
 // leaves, never up through unrelated recipes sharing one ingredient.
 static readonly Dictionary<string,HashSet<string>> antiques=new Dictionary<string,HashSet<string>>();
 static readonly Dictionary<string,HashSet<string>> personal=LoadPools();
 static Dictionary<string,HashSet<string>> LoadPools(){
    var byHero=new Dictionary<string,HashSet<string>>();
    var starters=new Dictionary<string,string>();
    foreach(string name in new[]{"regular.tsv","antiques.tsv"}){
       using(var file=new StreamReader(DB.Res(name))){
          string line;
          while((line=file.ReadLine())!=null){
             if(line.StartsWith("#")||line.Length==0)continue;
             var row=line.Split('\t');
             if(!byHero.ContainsKey(row[0]))byHero.Add(row[0],new HashSet<string>());
             if(name=="regular.tsv")starters.Add(row[0],"item_"+row[2]);
             var items=row[1].Split(' ').Select(item=>"item_"+item);
             if(name=="antiques.tsv")antiques.Add(row[0],new HashSet<string>(items));
             byHero[row[0]].UnionWith(items);
          }
       }
    }
    // Main-shop items observed across every hero in the bundled Tier 4+
    // records, including shared items omitted from individual lists.
    const string shared="aether_lens consecrated_wraps cyclone dagon_5 falcon_blade glimmer_cape mage_slayer pavise pipe radiance ristuls_devotion vanguard vladmir wind_waker";
    foreach(var pair in byHero){
       var set=pair.Value;
       foreach(string id in shared.Split(' '))set.Add("item_"+id);
       var stack=new Stack<string>(set);
       while(stack.Count!=0){
          string current=stack.Pop();
          // Other starter items may arrive whole in limited offers and
          // can be used in pairs for Vambrace.
          if(Coach.Starter(current)&&current!=starters[pair.Key]){set.Remove(current);continue;}
          foreach(var child in Choices(current).SelectMany(a=>a))
             if(!child.StartsWith("item_recipe_")&&set.Add(child))stack.Push(child);
       }
    }
    return byHero;
 }
 internal static IEnumerable<string> Personal(string hero){
    HashSet<string> list;
    return hero!=null&&personal.TryGetValue(hero,out list)?list:Enumerable.Empty<string>();
 }
 internal static bool InPool(string id,string hero,Vision.ShopScan shop=null){
    if(id==null)return false;
    HashSet<string> list;
    return (hero==null?personal.Values.Any(pool=>pool.Contains(id)):
       personal.TryGetValue(hero,out list)&&list.Contains(id))||
       shop!=null&&shop.Recipes.Any(s=>!s.Conflict&&s.Id==id&&s.HasIcon&&s.Price>0);
 }
 internal static bool Craftable(string id,string hero){
    return id!=null&&DB.Data.Guides.Products.Contains(id)&&InPool(id,hero);
 }
 internal static IEnumerable<string> Parents(string id,string hero=null){
    return parents[id].Where(k=>Craftable(k,hero));
 }
 internal static IEnumerable<string> AntiqueUpgrades(string id,string hero){
    HashSet<string> pool;
    return hero!=null&&antiques.TryGetValue(hero,out pool)?Parents(id,hero).Where(pool.Contains):Enumerable.Empty<string>();
 }
 internal static IEnumerable<string[]> Choices(string id){
    return routes.ContainsKey(id)?routes[id]:Enumerable.Empty<string[]>();
 }
 internal static HashSet<string> Ingredients(IEnumerable<string> goals,string hero){
    var parts=new HashSet<string>();
    var pending=new Stack<string>(goals);
    while(pending.Count>0){
       var id=pending.Pop();
       if(!parts.Add(id)||!Craftable(id,hero))continue;
       foreach(var part in Choices(id).SelectMany(p=>p))pending.Push(part);
    }
    return parts;
 }
 internal static string[] Best(string id,IEnumerable<string> owned,string hero,Vision.ShopScan shop=null){
    if(!routes.ContainsKey(id)||!InPool(id,hero,shop))return new string[0];
    var paths=routes[id];
    if(paths.Count==1)return paths[0];
    var offers=shop==null?new Vision.Shelf[0]:shop.Recipes.Where(s=>!s.Conflict)
       .SelectMany(s=>s.Parts).Concat(shop.Singles).Concat(shop.Specials)
       .Where(s=>!s.Disabled&&!s.Conflict&&s.Price>0).ToArray();
    var column=shop==null?null:shop.Recipes.FirstOrDefault(s=>s.Id==id&&!s.Conflict);
    return paths.OrderByDescending(p=>column==null?0:column.Parts.Count(s=>p.Contains(s.Id)))
       .ThenBy(p=>{
          var bag=owned.ToList();
          var quotes=offers.OrderBy(s=>s.Price).ToList();
          int cost=0;
          foreach(var part in p){
             if(bag.Remove(part))continue;
             var quote=quotes.FirstOrDefault(s=>s.Id==part);
             if(quote!=null)quotes.Remove(quote);
             // Do not plan on rolling a second limited-only starter.
             if(quote==null&&Coach.Starter(part)&&!InPool(part,hero))return int.MaxValue;
             cost+=quote==null?Math.Max(1,DB.Cost(part)):quote.Price;
          }
          return cost;
       }).ThenByDescending(p=>p.Count(k=>offers.Any(s=>s.Id==k))).First();
 }
}
// Each required copy belongs to one goal. Equipping a completed ingredient
// satisfies its entire subtree without spending any loose parts below it.
internal sealed class Requirements {
 internal readonly Dictionary<string,List<string>> Missing=new Dictionary<string,List<string>>();
 internal readonly Dictionary<string,List<string>> Reserved=new Dictionary<string,List<string>>();
 internal readonly Dictionary<string,List<string>> Assigned=new Dictionary<string,List<string>>();
 readonly List<string> bag;
 readonly string[] original;
 readonly List<string> priority;
 readonly Vision.ShopScan shop;
 readonly EndgamePlan plan;
 readonly string owner;
 // A HUD slot and an OWNED label in several columns can all represent
 // the same copy. Use the largest count from any one observation.
 internal static void IncludeCopies(List<string> items,IEnumerable<string> observed){
    foreach(var group in observed.GroupBy(id=>id))
       for(int i=items.Count(k=>k==group.Key);i<group.Count();i++)items.Add(group.Key);
 }
 internal static List<string> Inventory(Run run,Vision.ShopScan scan){
    var bag=run.Owned.ToList();
    if(scan!=null)foreach(var recipe in scan.Recipes.Where(s=>!s.Conflict))
       IncludeCopies(bag,recipe.Parts.Where(s=>s.Owned).Select(s=>s.Id));
    return bag;
 }
 internal Requirements(EndgamePlan plan,Run run,Vision.ShopScan scan=null,bool includeAlternates=true,IEnumerable<string> visible=null){
    this.plan=plan;shop=scan;owner=run.Hero;bag=Inventory(run,scan);
    if(visible!=null)IncludeCopies(bag,visible);
    priority=plan.CoreItems.OrderByDescending(FinalBoss.IsEscape).ToList();
    var goals=priority.Concat(plan.ShoppingItems.Except(plan.CoreItems));
    original=bag.ToArray();
    foreach(string goal in goals)Visit(goal,goal,new HashSet<string>());
    // A lone limited starter can still form a matching pair. Show its
    // destination without assuming a second copy will appear in the shop.
    List<string> vambraces;
    if(visible!=null&&Missing.TryGetValue("item_dc_vambrace",out vambraces)){
       foreach(string goal in vambraces){
          if(Assigned.Any(p=>Coach.Starter(p.Key)&&p.Value.Contains(goal)))continue;
          string starter=bag.FirstOrDefault(id=>Coach.Starter(id)&&visible.Contains(id));
          if(starter==null)break;
          Add(Assigned,starter,goal);
          bag.Remove(starter);
       }
    }
    if(!includeAlternates)return;
    foreach(string alt in plan.Alternates){
       bag.Clear();bag.AddRange(original);
       Visit(alt,alt,new HashSet<string>());
    }
 }
 void Visit(string id,string goal,HashSet<string> chain){
    if(!chain.Add(id))return;
    if(bag.Remove(id)){
       if(plan.EndgameItems.Contains(goal))Add(Assigned,id,goal);
       if(plan.CoreItems.Contains(goal))Add(Reserved,id,goal);
    }else{
       Add(Missing,id,goal);
       if(RecipePaths.InPool(id,owner,shop))
          foreach(var part in RecipePaths.Best(id,bag,owner,shop))Visit(part,goal,chain);
    }
    chain.Remove(id);
 }
 static void Add(Dictionary<string,List<string>> map,string id,string goal){
    if(!map.ContainsKey(id))map[id]=new List<string>();
    map[id].Add(goal);
 }
 internal List<string> Available(string id,IEnumerable<string> owned){
    var available=owned.ToList();
    List<string> goals;
    string target=Missing.TryGetValue(id,out goals)?goals.First():null;
    foreach(var pair in Reserved)
       foreach(string goal in pair.Value)
          if(target==null||!priority.Contains(target)||priority.IndexOf(goal)<priority.IndexOf(target))
             available.Remove(pair.Key);
    return available;
 }
 internal string ActiveGoal(string id){
    List<string> goals;
    return Missing.TryGetValue(id,out goals)?goals.FirstOrDefault(plan.EndgameItems.Contains):null;
 }
 internal bool OnPlan(string id,int stage){
    return !plan.OtherBoots(id)&&!plan.Escape.Skip(id)&&!plan.Replaced(id)&&(ActiveGoal(id)!=null||FinalBoss.IsEscape(id)||
       HeroStrategy.For(owner).Timing(id,stage)!=null);
 }
 internal bool BlocksChoice(string id,string replacing){
    if(original.Contains(id)||!Reserved.Keys.Any(k=>DB.Cost(k)>=1800))return false;
    var available=original.ToList();
    foreach(var part in Reserved.Where(p=>DB.Cost(p.Key)>=1800))
       foreach(var goal in part.Value.Where(g=>g!=replacing))available.Remove(part.Key);
    return MissingReservation(id,original,available)!=null;
 }
 internal string Conflict(string id,IEnumerable<string> owned){
    if(plan.OtherBoots(id)&&plan.Boots!=null)return "Keep boots for "+DB.Name(plan.Boots);
    return MissingReservation(id,owned,Available(id,owned));
 }
 string MissingReservation(string id,IEnumerable<string> owned,List<string> available){
    var queue=new Queue<string>(RecipePaths.Best(id,owned,owner,shop));
    for(int visited=0;queue.Count>0&&visited<100;visited++){
       string part=queue.Dequeue();
       if(available.Remove(part))continue;
       List<string> goals;
       if(Reserved.TryGetValue(part,out goals)&&owned.Contains(part))
          return "Keep "+DB.Name(part)+" for "+DB.Name(goals[0]==FinalBoss.Wind&&!owned.Contains(FinalBoss.Euls)?FinalBoss.Euls:goals[0]);
       foreach(var child in RecipePaths.Best(part,available,owner,shop))queue.Enqueue(child);
    }
    return null;
 }
 internal void Rank(Run r,BuildPlan build,Dictionary<string,Pick> stock,HashSet<string> consumed){
    foreach(var pick in stock.Values.Where(p=>plan.Replaced(p.Id)||plan.Replaced(p.Goal)).ToArray())stock.Remove(pick.Id);
    foreach(string id in stock.Keys.Where(plan.OtherBoots).ToList())stock.Remove(id);
    foreach(var p in stock.Values.Where(p=>plan.OtherBoots(p.Goal))){
       p.Goal=null;p.Source=null;p.Score=.12;p.Why="Different boots path";
    }
    if(plan.Change!=null){
       foreach(var pick in stock.Values.Where(p=>p.Goal!=null&&!FinalBoss.IsEscape(p.Goal)&&
          !plan.EndgameItems.Contains(p.Goal)&&plan.Ranked.Contains(p.Goal))){
          pick.Score*=.55;pick.Goal=null;
       }
    }
    foreach(var entry in Missing){
       string id=entry.Key,goal=entry.Value[0];
       if(plan.Replaced(id)||plan.Replaced(goal))continue;
       // A caster may need Phase Boots for Sabatons. Keep the chosen
       // boots path eligible without promoting loose attack components.
       bool plannedBoots=goal==plan.Boots&&EndgamePlan.IsFootwear(id);
       bool pinned=plan.Pins.Contains(goal);
       // Manual routes are visible even when they fail a purchase check.
       if(!plannedBoots&&(build.Excludes(id)||pinned&&build.Excludes(goal)))continue;
       if(r.AvoidDuplicate(id)||HeroStrategy.For(r.Hero).Discouraged(id,r.Stage))continue;
       bool core=plan.CoreItems.Contains(goal);
       bool alternative=plan.Alternates.Contains(goal);
       // A backup Apex alone should not put spent Treads ingredients
       // back on the shopping list. An active goal can need a fresh copy.
       if(alternative&&consumed.Contains(id))continue;
       Pick p;
       if(!stock.TryGetValue(id,out p))stock[id]=p=new Pick(id,.12,"Build option");
       if(plan.Change!=null&&core&&!FinalBoss.IsEscape(goal)){
          p.Score+=.09;p.Goal=goal;p.Why=DB.Name(goal)+" · "+plan.Reason;
       }
       if(FinalBoss.IsEscape(id)&&r.Stage>=FinalBoss.StartStage||p.Goal==id&&p.Score>=.42)continue;
       if(id==goal&&p.Source!=null)continue;
       double floor=alternative?.19:core?.37:.27;
       if(id==goal&&r.Stage>4)floor+=.10;
       if(pinned||p.Score<floor||p.Goal==null&&(core&&!FinalBoss.IsEscape(goal)||goal==plan.Boots)){
          p.Score=Math.Max(p.Score,floor);
          var held=RecipePaths.Best(id,r.Owned,r.Hero,shop).FirstOrDefault(r.Owned.Contains);
          p.Why=id!=goal?"Builds toward "+DB.Name(goal):held!=null?"Builds on "+DB.Name(held):build.Direction+" · endgame";
          if(!alternative&&floor>=.23)p.Goal=goal;
       }
    }
 }
}
}
