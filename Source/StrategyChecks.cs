using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
namespace Midway {
public static partial class Program {
 static void CheckStrategy(Action<string> log){
    CheckLinaPriority(log);
    var lina=new Run{Hero="npc_dota_hero_lina",Spent=8,Ranks=new[]{3,2,1,2,0,0,0}};
    var guide=new Coach(lina);
    Func<Pick> keeno=()=>guide.Vendors().First(p=>p.Id.StartsWith("tonko."));
    Check(keeno().Id=="tonko.aoe_bonus","Lina keeps the general Keeno preference without Splintered Bolt");
    Check(guide.NextSkill()=="lina_dragon_slave_dc","Lina 3/2/1/2 finishes Dragon Slave");
    lina.AddRelic("splintered_bolt");
    Check(keeno().Id=="tonko.cooldown_reduction"&&keeno().Why.Contains("Laguna Blade")&&keeno().Source=="splintered_bolt",
       "Keeno favors repeated Laguna Blade casts with Splintered Bolt");
    Check(guide.NextSkill()=="lina_dragon_slave_dc","Splintered Bolt keeps Dragon Slave first when Laguna is locked");
    lina.ObserveRanks(new[]{3,5,1,2});
    Check(guide.NextSkill()=="lina_dragon_slave_dc","A fifth Light Strike Array rank cannot unlock Laguna early");
    lina.ObserveRanks(new[]{4,2,1,2});
    Check(guide.NextSkill()=="lina_light_strike_array","Switch to Light Strike Array after Dragon Slave");
    lina.ObserveRanks(new[]{4,4,1,2});
    Check(guide.NextSkill()=="lina_laguna_blade","Prioritize the next available Laguna Blade rank");
    log("Lina · max priority with early Laguna Blade and bonus ranks");
    CheckAppUpdate(log);
    Check(ReviewKey.Valid("sk-proj-"+new string('x',40))&&!ReviewKey.Valid("sk-short")&&
       !ReviewKey.Valid("sk-proj-"+new string('x',40)+" bad")&&!ReviewKey.Valid(null),"Validate masked key input locally");
    foreach(string hero in DB.Heroes){
       var plan=new Coach(new Run{Hero=hero,Stage=1,Gold=900,Lives=2}).Forecast();
       Check(plan.AugmentTargets.Length>=6&&plan.AugmentTargets.Length<=8,hero+" · modifier goals");
       foreach(var target in plan.AugmentTargets){
          var words=Coach.AugName(target,hero).Split('·');
          var card=new Vision.AugmentCard{Rarity="rare",Lines=new List<Readout>{Line(words[0].Trim(),1730,220)}};
          if(words.Length>1){
             var stat=words.Last().Trim();
             if(stat=="Cooldown Mana Cost"){
                card.Lines.Add(Line("Cooldown: -16%",1730,256));card.Lines.Add(Line("Mana Cost: -8%",1730,276));
             }else card.Lines.Add(Line(stat+": +2",1730,256));
          }
          Check(Vision.IsAugmentTarget(card,plan),hero+" · star for "+target);
       }
       Check(plan.Loadout.Alternates.Length<=2&&plan.Loadout.EndgameItems.All(k=>DB.Names.ContainsKey(k)),hero+" · valid goals");
       Check(plan.FinalItems.Distinct().Count()==6&&plan.FinalItems.Contains("Wind Waker"),hero+" · six slots from the first shop · "+plan.FinalBuild);
       for(int stage=1;stage<=13;stage++){
          var model=new Coach(new Run{Hero=hero,Stage=stage,Gold=2000,Lives=2});
          var stock=model.Items();
          var goals=model.Loadout;
          var needs=new Requirements(goals,model.R);
          Check(goals.CoreItems.Contains(FinalBoss.Wind)==(stage>=9)&&
             needs.Missing.ContainsKey(FinalBoss.Wind)==(stage>=9)&&
             needs.Missing.ContainsKey(FinalBoss.Euls)==(stage>=9)&&
             (stage>=9||!stock.Any(p=>FinalBoss.IsEscape(p.Id)||FinalBoss.IsEscape(p.Goal))),
             hero+" · start the Wind Waker path at 3-1 · round "+stage);
          Check(goals.EndgameItems.Distinct().Count()==6&&goals.EndgameItems.Last()==FinalBoss.Wind&&
             goals.EndgameItems.Count(EndgamePlan.IsFootwear)==1&&RecipePaths.Craftable(goals.Boots,hero)&&
             !goals.Alternates.Any(EndgamePlan.IsFootwear),hero+" · round "+stage+" · "+string.Join(",",goals.EndgameItems));
       }
    }
    log("Six distinct slots including one boots path and Wind Waker · "+DB.Heroes.Count()+" heroes × 13 rounds");
    var snap=new Run{Hero="npc_dota_hero_snapfire",Stage=6,Gold=5300,Lives=2,Spent=9,Ranks=new[]{4,1,2,2,0,0,0}};
    snap.AddRelic("dragon_shells");
    snap.Owned.AddRange(new[]{"item_boots","item_aether_lens","item_kaya_and_sange","item_octarine_core","item_black_king_bar","item_void_stone"});
    var forecast=new Coach(snap).Forecast();
    Check(forecast.Loadout.CoreItems.Contains("item_dc_spell_prism")&&forecast.Loadout.CoreItems.Length==3,
       "Spell Prism is a caster goal · "+forecast.FinalBuild);
    var shopItems=new Coach(snap).Items();
    Check(shopItems.Any(p=>p.Id=="item_ring_of_health"&&p.Goal=="item_dc_spell_prism"),"Ring of Health advances Spell Prism");
    Check(!shopItems.Any(p=>p.Id=="item_void_stone"&&p.Goal==FinalBoss.Wind),"No second Void Stone for Wind Waker in stage 2");
    var late=snap.Clone();late.Stage=9;
    Check(new Coach(late).Items().Any(p=>p.Id=="item_void_stone"&&p.Goal!=null),"Second Void Stone needed in stage 3");
    snap.Owned.Add("item_void_stone");
    Check(!new Coach(snap).Items().Any(p=>p.Id=="item_void_stone"&&p.Goal!=null),"Stop at two Void Stones");
    log("Nested parts and independent allocation");
    var picks=new Coach(snap).Relics();
    Check(picks.First(p=>p.Id=="autocannon").Why.Contains("Dragon Shells")&&picks.First(p=>p.Id=="autocannon").Why.Contains("Conditional"),"Explain Autocannon without assuming the bonus stacks");
    Check(new Coach(snap).Forecast().FinalItems.Length==6,"Snapfire full build");
    var read=new Reading{State=snap,Backstage=new Coach(snap).Forecast(),Shop=new Vision.ShopScan()};
    read.Shop.Recipes.Add(new Vision.Shelf("item_dc_quickening_charm",2500,new Rectangle(632,249,88,68),Rectangle.Empty));
    read.Shop.Recipes[0].Parts.Add(new Vision.Shelf("item_ring_of_health",700,new Rectangle(518,390,80,60),Rectangle.Empty));
    var screen=read.Display(false,true);
    read.HoverItem="item_ring_of_health";
    Check(read.Display(false,true).Last().Parts.Id=="item_ring_of_health","Hover a leaf part to see its upgrades");
    Check(screen.Any(m=>m.Gold&&m.ItemId=="item_ring_of_health"),"Star nested part in another column");
    var sniper=new Run();
    double before=new Coach(sniper).Items().First(x=>x.Id=="item_dc_ballista").Score;
    sniper.Owned.Add("item_dragon_lance");
    var changed=new Coach(sniper).Items();
    Check(changed.All(x=>x.Id!="item_dragon_lance")&&changed.First(x=>x.Id=="item_dc_ballista").Score>before,
       "Upgrade bonus "+before+" to "+changed.First(x=>x.Id=="item_dc_ballista").Score+" "+string.Join("/",changed.Where(p=>p.Id=="item_dragon_lance").Select(p=>p.Why)));
    var run=new Run{Hero=snap.Hero,Stage=6,Gold=3100,Lives=2};
    run.AddRelic("dragon_shells");
    var original=new Coach(run).Forecast().Loadout;
    var session=new StrategyReview();
    Check(session.Request(run,false)==null,"Private by default");
    var empty=run.Clone();empty.Relics.Clear();
    Check(session.Request(empty,true)==null,"Opening the guide never sends a paid review");
    var request=session.Request(run,true);
    var payload=new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(request.Body) as Dictionary<string,object>;
    Check((string)payload["model"]=="gpt-6-luna"&&!(bool)payload["store"]&&
       (string)((Dictionary<string,object>)payload["reasoning"])["effort"]=="none","GPT-6 Luna · fast structured review without response storage");
    Check(request!=null&&request.Body.Contains(run.Hero)&&!request.Body.Contains("Gold")&&!request.Body.Contains("cost")&&!request.Body.Contains("profile"),"Only strategic game facts");
    var noKey=new StrategyReview(()=>false,_=>{throw new Exception("Private mode cannot dispatch");});
    noKey.Observe(empty);noKey.Observe(run);
    var timeout=new System.Threading.Tasks.TaskCompletionSource<string>();
    var offline=new StrategyReview(()=>true,_=>timeout.Task);
    var localChoice=new Coach(run).Items().First().Id;
    offline.Observe(empty);offline.Observe(run);
    Check(offline.Status=="Reviewing"&&new Coach(run).Items().First().Id==localChoice,"Keep deciding while waiting");
    timeout.SetResult(null);offline.Observe(run);
    Check(noKey.Status=="Key missing"&&offline.Status=="Local plan"&&!session.Accept(run,request,"{bad")&&
       new Coach(run).Items().First().Id==localChoice&&run.Review==null,"No key, timeout or invalid reply keeps local choice");
    var proposed=original.EndgameItems.Take(5).Reverse().Concat(new[]{FinalBoss.Wind}).ToArray();
    var json=new System.Web.Script.Serialization.JavaScriptSerializer();
    string proposal=json.Serialize(new {core=proposed,alternatives=original.Alternates,reason="fit"});
    var response=json.Serialize(new {status="completed",output=new[]{new {content=new[]{new {type="output_text",text=proposal}}}}});
    Check(StrategyReview.Extract(response)==proposal&&StrategyReview.Extract(response.Replace("completed","incomplete"))==null,"Ignore incomplete responses");
    run.Gold+=90;
    Check(session.Request(run,true)==null,"Rerolls never request a review");
    Check(!session.Accept(run,request,proposal.Replace(FinalBoss.Wind,"item_lesser_crit")),"No removing escape");
    var noBoots=json.Serialize(new {core=proposed.Select(id=>id==original.Boots?original.Alternates.First():id),
       alternatives=new string[0],reason="fit"});
    Check(!session.Accept(run,request,noBoots),"A review cannot drop the only pair of boots");
    var skillChange=run.Clone();skillChange.Ranks[0]++;
    Check(!session.Accept(skillChange,request,proposal),"Ignore a reply after a skill change");
    var socketChange=run.Clone();socketChange.Sockets=new[]{new SocketInvestment("item_boots",1,0,"Rare","bonus")};
    Check(!session.Accept(socketChange,request,proposal),"Ignore a reply after a socket change");
    Check(session.Accept(run,request,proposal),"Local proposal passes");
    var reviewed=new Coach(run).Forecast().Loadout;
    Check(reviewed.Change!=null&&reviewed.EndgameItems[0]==original.EndgameItems[4],"Review changes priority");
    run.AddRelic("autocannon");
    Check(!session.Accept(run,request,proposal)&&new Coach(run).Forecast().Loadout.Change==null,"Stale proposal rejected");
    Check(session.Request(run,true)!=null&&session.Request(run,true)==null,"One review after souvenir");
    run.Owned.Add("item_boots");
    Check(session.Request(run,true)==null,"No review for starter");
    run.Owned.Add("item_octarine_core");
    Check(session.Request(run,true)!=null,"Review completed major item");
    run.Stage=9;
    Check(session.Request(run,true)!=null,"New stage review");
    var example=new Coach(snap);
    var wishlistRun=new Run{Hero=snap.Hero,Stage=2,Diff=5};wishlistRun.AddRelic("dragon_shells");
    var wishlist=new Coach(wishlistRun).Forecast();
    Check(!wishlist.WishlistHeader.Contains("%")&&wishlist.WishlistRates["shopkeepers_favor"].StartsWith("+13.79%"),
       "Only show the signed difference from the Tier 4+ hero baseline");
    var measured=CombinationResults.Compare(snap,"autocannon");
    Check(measured.Contains("-6.39%")&&measured.Contains("limited"),"Measured pair vs same hero and held set · "+measured);
    var evidence=new SouvenirEvidence(example,"autocannon");
    Check(!evidence.Key&&evidence.Overall.Count(c=>c=='%')==1&&evidence.Purchase.Count(c=>c=='%')==1,"Separate overall and paid differences");
    Check(evidence.Overall.StartsWith("-3.85%")&&evidence.Purchase.StartsWith("-2.34%"),
       "Measure against the same Tier 4+ Snapfire baseline before rounding · "+evidence.Overall+" · "+evidence.Purchase);
    var build=DB.Version;
    try{
       DB.Version="99999";
       Check(SouvenirEvidence.Outdated&&CombinationResults.Caption.Contains("build"),"Flag a new game build on both evidence sources");
    }finally{DB.Version=build;}
    Check(!forecast.KeySouvenirs.Contains("side_gunner"),"An attack scaling souvenir cannot get a win rate star for a confirmed caster");
    Check(forecast.AugmentTargets.Length>=6&&!forecast.AugmentTargets.Take(3).Any(id=>id.Contains("lil_shredder")),"Spell plan prioritizes spell modifiers");
    var one=snap.Clone();one.Owned.Remove("item_void_stone");
    var view=new Reading{State=one,Backstage=new Coach(one).Forecast(),Shop=new Vision.ShopScan(),HoverItem="item_pers"};
    Check(view.Display(false,true).Last().Parts.Rows.Any(t=>t.Id=="item_void_stone"&&t.Have),
       "The first Void Stone is available to Perseverance before stage 3");
    view.State=late;view.Backstage=new Coach(late).Forecast();
    var conflict=view.Display(false,true).Last().Parts;
    Check(conflict.Warning!=null&&conflict.Warning.Contains("Void Stone")&&conflict.Warning.Contains("Eul")&&
       !conflict.Rows.Any(t=>t.Id=="item_void_stone"&&t.Have),"Respect Eul's reservation while inspecting Perseverance");
    view.HoverItem=FinalBoss.Euls;
    Check(view.Display(false,true).Last().Parts.Rows.Any(t=>t.Id=="item_void_stone"&&t.Have),"Allocate the first stone once to Eul's");
    view.HoverItem="item_pers";view.State=late.Clone();view.State.Owned.Add("item_void_stone");
    Check(view.Display(false,true).Last().Parts.Warning==null,"A spare Void Stone is usable on the other path");
    var scan=new Vision.ShopScan();
    var first=new Vision.Shelf("item_bracer",150,new Rectangle(20,30,32,24),Rectangle.Empty);
    var second=new Vision.Shelf("item_bracer",850,new Rectangle(95,30,32,24),Rectangle.Empty);
    scan.Singles.AddRange(new[]{first,second,new Vision.Shelf("item_null_talisman",300,Rectangle.Empty,Rectangle.Empty),
       new Vision.Shelf("item_null_talisman",300,Rectangle.Empty,Rectangle.Empty)});
    Check(RecipePaths.Best("item_dc_vambrace",new string[0],snap.Hero,scan).SequenceEqual(new[]{"item_null_talisman","item_null_talisman"}),"Use each sale quote once");
    Check(RecipePaths.Best("item_dc_vambrace",new[]{"item_bracer"},"npc_dota_hero_sniper").SequenceEqual(
       new[]{"item_wraith_band","item_wraith_band"}),"Use the hero's starter without a confirmed second limited offer");
    view.HoverItem=second.Id;view.HoverSlot=second;view.Shop=scan;
    Check(view.Display(false,true).Last().Parts.Price==850,"Inspect the exact hovered copy");
    var buy=new Mark(second.Icon,"BUY"){PurchasePrice=850,ItemId=second.Id};
    Check(scan.Visible(buy),"The second copy is readable");
    scan.Singles.Remove(second);
    Check(!scan.Visible(buy),"Another copy cannot replace an obscured ingredient");
    Check(!scan.Visible(new Mark(first.Icon,"PIN"){ShopPin=true}),"Do not mark an obscured pin");
    var missing=DB.Names.Keys.Where(k=>k.StartsWith(Vision.RelicPrefix)).Select(k=>k.Substring(Vision.RelicPrefix.Length))
       .Except(picks.Select(p=>p.Id)).Except(snap.Relics).First();
    using(var frame=new Bitmap(2560,1440)){
       var eye=new Vision();eye.Arm(snap.Hero,true);
       var lines=new List<Readout>{Line("Choose your free souvenir",1180,270),Line(DB.Name(missing),730,560),
          Line(picks[0].Label,1180,560),Line(picks[1].Label,1630,560)};
       var cards=eye.Evaluate(lines,new Plane(frame),snap.Clone(),new Profile());
       Check(cards.RewardCards.ContainsKey(missing)&&cards.Display(false,true).Last().Notes.Any(t=>t.EndsWith("No data")),
          "A valid reward without a statistical row remains visible · "+cards.Summary);
    }
 }
}
}
