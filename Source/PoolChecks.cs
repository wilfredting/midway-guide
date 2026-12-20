using System;
using System.Collections.Generic;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckGuidePool(Action<string> log){
   var data=DB.Data;var pool=data.Guides;
   var tiers=data.difficulties.Keys.Where(k=>{int n;return int.TryParse(k,out n)&&n>=4;}).ToArray();
   Check(pool.matches==tiers.Sum(k=>data.difficulties[k].matches),"Guide counts numeric tiers 4 and above exactly once");
   foreach(var id in DB.Heroes){
     var rows=tiers.Where(data.heroes[id].ContainsKey).Select(k=>data.heroes[id][k]).ToArray();
     var s=pool.heroes[id];
     Check(s.games==rows.Sum(t=>t.games)&&s.wins==rows.Sum(t=>t.wins),"Pooled games and wins for "+id);
     foreach(int tier in new[]{1,4,5,6}){
       var run=new Run{Hero=id,Diff=tier};
       Check(new Coach(run).S==s&&run.Diff==tier,"Guide source independent of actual difficulty for "+id);
     }
   }
   log(pool.matches+" Tier 4+ runs across "+tiers.Length+" difficulty tiers for "+DB.Heroes.Count+" heroes");

   // A missing hero at tier 5, a sparse high tier, and conflicting totals.
   var a=new Stats{games=5,wins=2,
     items=new[]{new Row{item="gear",n=2,wr=1}},
     teammates=new[]{new Row{hero="ally",n=2,wr=1}},
     shop=new[]{new Row{item="gear",offered=8,bought=2,wr=.5}},
     lto=new[]{new Row{item="gear",offered=2}},
     augments=new[]{new Row{augment="enhance",n=1,hosts=new[]{"a","b"}}},
     skill_builds=new[]{new Row{order=new[]{"Q","W"},n=2}},
     skill_order=new[]{new Row{ability="Q",share=1}},
     build_path=new[]{new Row{item="gear",share=.5,round=8}},
     checkpoints=new Dictionary<string,Checkpoint>{{"4",new Checkpoint{players=4,items=new[]{new Row{item="gear",n=2}}}}},
     dialogs=new Dictionary<string,Row[]>{{"A",new[]{new Row{option="gold",offered=4,picked=2,wr=.5}}}}};
   var b=new Stats{games=15,wins=4,
     teammates=new[]{new Row{hero="ally",n=6,wr=0}},
     shop=new[]{new Row{item="gear",offered=12,bought=6,wr=0}},
     lto=new[]{new Row{item="gear",offered=2,bought=1,wr=.75}},
     augments=new[]{new Row{augment="enhance",n=5,hosts=new[]{"b","a"}}},
     skill_builds=new[]{new Row{order=new[]{"W","Q"},n=2},new Row{order=new[]{"Q","W"},n=1}},
     skill_order=new[]{new Row{ability="W",share=.75},new Row{ability="Q",share=.75}},
     build_path=new[]{new Row{item="gear",share=.75,round=12}},
     checkpoints=new Dictionary<string,Checkpoint>{{"4",new Checkpoint{players=12,items=new[]{new Row{item="gear",n=2}}}}},
     dialogs=new Dictionary<string,Row[]>{{"A",new[]{new Row{option="gold",offered=6,picked=3,wr=0}}},
       {"B",new[]{new Row{option="gold",offered=1,picked=0}}}}};
   var ignored=new Stats{games=999,wins=999};
   var feed=new Feed{
     difficulties=new Dictionary<string,Level>{{"3",new Level{matches=999}},{"4",new Level{matches=10,wr=.2}},
       {"5",new Level{matches=30,wr=.6}},{"35",new Level{matches=10,wr=.5}},{"all",new Level{matches=1049}}},
     heroes=new Dictionary<string,Dictionary<string,Stats>>{
       {"hero",new Dictionary<string,Stats>{{"3",ignored},{"4",a},{"35",b},{"all",ignored}}}}};
   var sample=new GuidePool(feed);var stat=sample.heroes["hero"];
   Check(sample.matches==50&&sample.wr==.5&&stat.games==20&&stat.wr==.3,"Tier 4+ match and hero denominators");
   Check(stat.items.Single().rate==.1&&stat.checkpoints["4"].items.Single().rate==.25&&
     stat.teammates.Single().wr==.25&&stat.augments.Single().hosts[0]=="b","Counts, checkpoints, pairs and host ranks");
   Check(stat.shop.Single().take_rate==.4&&stat.shop.Single().wr==.125&&stat.lto.Single().wr==.75&&
     stat.dialogs["A"].Single().pick_rate==.5&&stat.dialogs["A"].Single().wr==.2&&stat.dialogs["B"].Single().wr==null,
     "Separate offer, buyer and vendor samples");
   Check(stat.skill_builds.Length==2&&stat.skill_builds[0].n==3&&stat.skill_builds[0].order[0]=="Q"&&
     stat.skill_order.Length==2&&stat.skill_order[0].ability=="W"&&stat.skill_order[0].share==.5&&
     stat.build_path.Single().share==4.0/6&&stat.build_path.Single().round==11,"Opening, positional and build path weighting");
   Check(new GuidePool(feed).heroes["hero"].shop.Single().bought==8&&a.shop[0].bought==2,"Repeated pooling leaves raw rows intact");
   log("Tier 4+ weighting, missing tiers, sparse heroes, host ranks, winner paths and offers");
 }
}
}
