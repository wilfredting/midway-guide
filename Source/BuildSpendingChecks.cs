using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 // Replay prices without the previous version's BUY banner obscuring a row.
 static Vision.Shelf Quote(string id,int price,params string[] details){
    return new Vision.Shelf(id,price,new Rectangle(100,100,60,44),Rectangle.Empty){
       HasIcon=true,Details=details.Select(t=>Line(t,0,0)).ToList()};
 }
 static Mark Decide(Run run,Vision.ShopScan shop){
    var r=run.Clone();
    var read=new Reading{State=r};
    new Vision(true).Grid(read,shop,1440,new Coach(r),new List<Found>(),n=>n);
    return read.Primary;
 }
 static void CheckCasterBoots(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_kunkka",Stage=2,Lives=2,Gold=642,Spent=3,
       Ranks=new[]{1,2,0,0,0,0,0},Owned={"item_boots","item_chainmail"}};
    run.AddRelic("curiosity");
    var plan=new Coach(run).Forecast();
    Check(plan.Direction==BuildPlan.Cast&&plan.Loadout.Boots=="item_berserkers_sabatons",
       "Grand Magus Staff Kunkka plans Sabatons of Mordiggian");
    var phase=Quote("item_phase_boots",450);
    phase.Parts.Add(Quote("item_blades_of_attack",450));
    var skadi=Quote("item_skadi",5590);
    skadi.Parts.Add(Quote("item_orb_of_frost",550,"TIDEBRINGER","CLEAVE RANGE: +125","COMMON"));
    var shop=new Vision.ShopScan{Recipes={phase,skadi}};
    var shopView=new Reading{State=run.Clone(),Backstage=plan,ShoppingBreak=true};
    new Vision(true).Grid(shopView,shop,1440,new Coach(shopView.State),new List<Found>(),n=>n);
    var pick=shopView.Primary;
    Check(pick.ItemId==phase.Id&&pick.PurchasePrice==450&&pick.BuildId==plan.Loadout.Boots,
       "Finish Phase Boots for the planned Sabatons · "+pick.Title+" / "+pick.Why);
    var shown=shopView.Display(false,true);
    Check(shown.All(m=>m.Badge||m.Panel==plan&&m.HideFocus)&&
       shown.Any(m=>m.Badge&&!m.Gold&&m.ItemId==phase.Id&&m.Upgrade==plan.Loadout.Boots&&m.Box.Right<pick.Box.Left)&&
       shopView.DisplaySummary=="Shop"&&shopView.Display(true,true).Count==0,
       "Show Sabatons beside Phase Boots without a purchase prompt or duplicate in the panel");
    run.Gold=449;
    Check(Decide(run,shop).PurchasePrice==0,"Do not recommend unaffordable Phase Boots");
    var snapfire=new Run{Hero="npc_dota_hero_snapfire",Stage=2,Lives=2,Gold=642,Owned={"item_boots","item_chainmail"}};
    snapfire.AddRelic("dragon_shells");
    Check(new Coach(snapfire).Forecast().Loadout.Boots=="item_dc_force_boots"&&Decide(snapfire,shop).PurchasePrice==0,
       "Preserve Boots of Speed when Force Boots are planned");
    run.Gold=642;
    run.Owned.Remove("item_chainmail");
    shop.Recipes.Clear();
    shop.Singles.Add(phase.Parts[0]);
    Check(Decide(run,shop).PurchasePrice==0,"A boots goal does not authorize loose attack items");
    log("Caster boots · Kunkka's Sabatons, Snapfire's Force Boots, affordability and loose Blades of Attack");
 }
 static void CheckBuildSpending(Action<string> log){
    CheckCasterBoots(log);
    Check(RecipePaths.AntiqueUpgrades("item_mage_slayer","npc_dota_hero_void_spirit").Single()=="item_dc_princes_knife"&&
       !RecipePaths.AntiqueUpgrades("item_mage_slayer","npc_dota_hero_oracle").Any()&&
       !RecipePaths.AntiqueUpgrades("item_maelstrom","npc_dota_hero_void_spirit").Any(),
       "Only show a direct antique upgrade available to this hero");
    var rolls=new[]{"All stats: -2","Strength: -3","Spell Amp: -1%","Lose 3% Move Speed","Max Health: -10%",
       "Shop items cost 7% more Gold.","Attack Speed: -5%","Agility: -3","Intellect: -6","Damage: -5","Mana: -30"};
    var points=new[]{1.86,1.26,1.12,1.08,.93,.86,.82,.49,.43,.38,.19};
    var harm=new[]{"SEVERE","HIGH","HIGH","HIGH","MED","MED","LOW","LOW","LOW","LOW","LOW"};
    Coach judge=null;
    Func<string[],string> penalty=lines=>Vision.Grade(judge,new Vision.AugmentCard{
       Rarity="eldritch",Lines=lines.Select(t=>Line(t,0,0)).ToList()});
    foreach(var hero in DB.Heroes){
       judge=new Coach(new Run{Hero=hero,Lives=2});
       var bonus=judge.Augments().First();
       var options=new[]{bonus};
       var slots=new Dictionary<string,Readout>{{bonus.Id,Line("Augment",300,400)}};
       var mixed=Drawback.Rank(options,slots,new List<Readout>{Line(rolls[0],300,501)},judge.R,n=>n,false,options).Single();
       Check(mixed.Score==bonus.Score&&mixed.Why.Contains("All stats"),hero+" · preserve a paired bonus in the picker");
       for(int i=0;i<rolls.Length;i++){
          var loss=Drawback.Parse(rolls[i]);
          Check(loss!=null&&Math.Abs(100*loss.Cost(judge.R)-points[i])<1e-9&&penalty(new[]{rolls[i]})==harm[i]&&
             loss.Points(judge.R,true)==.01&&loss.Harm(judge.R,true)=="≈0",hero+" · full and paired "+rolls[i]);
       }
    }
    judge=new Coach(new Run{Hero=DB.Sniper});
    var health=Drawback.Parse("LOSE 70/0 MAX HEALTH.");
    Check(health!=null&&health.Stat=="Max health"&&health.Amount==7&&health.Percent&&
       Drawback.Parse("LOSE MAX HEALTH.")==null,"Read the door prize's 7% health cost without guessing missing amounts");
    Check(penalty(new[]{"ELDRITCH"})=="?"&&penalty(rolls)=="?"&&penalty(new[]{"Damage: -5","Damage: -9"})=="?",
       "Unreadable or conflicting penalties stay unranked");
    Check(penalty(new[]{"All stats: -1"})=="SEVERE"&&Drawback.Parse("All stats: -1").Cost(judge.R)==
       Drawback.Parse("All stats: -6").Cost(judge.R),"One estimate per item regardless of the printed magnitude");
    var caster=new Run{Hero="npc_dota_hero_lina",Stage=10,Lives=0};
    caster.AddRelic("splintered_bolt");
    Check(Math.Abs(health.Cost(caster)-.0093)<1e-9&&Drawback.Parse("Item cost: +3%").Cost(judge.R)==
       Drawback.Parse("Item cost: +7%").Cost(caster),"No stage or last-life multiplier");
    judge=new Coach(caster);
    caster.AddRelic("berserkers_blood");
    Check(penalty(new[]{"Mana: -30"})=="NONE","No mana pool means no loss");
    log("Eldritch · "+rolls.Length+" video estimates across "+DB.Heroes.Count+" heroes, paired benefits, no mana and unknown rolls");
    var team=new Run{Hero=DB.Sniper,Stage=8,Lives=1,AllyLives=new[]{1,0,0}};
    Check(new Coach(team).Forecast().Team.Contains("3 before boss"),"Team reserve for the first two bosses");
    team.Stage=12;
    Check(new Coach(team).Forecast().Team.Contains("5 before Encore"),"Keep the team reserve into the second phase");
    team.AllyLives[2]=-1;
    Check(!team.NeedsTeamLife&&new Coach(team).Forecast().Team.Contains("unknown"),"Hidden lives cannot establish a shortage");
    var escapeShop=new Vision.ShopScan();
    var column=Quote(FinalBoss.Wind,6800);
    column.Parts.Add(Quote(FinalBoss.Euls,2600));
    column.Parts.Add(Quote("item_mystic_staff",2800));
    escapeShop.Recipes.Add(column);
    escapeShop.Singles.Add(Quote(FinalBoss.Euls,2600));
    var mirana=new Run{Hero="npc_dota_hero_mirana",Stage=8,Lives=2,Gold=7000};
    Check(Decide(mirana,escapeShop).PurchasePrice==0,"Wait on the Wind Waker column through the Stage 2 finale");
    mirana.Stage=9;
    Check(Decide(mirana,escapeShop).ItemId==FinalBoss.Wind,"Start shopping for Wind Waker at 3-1");
    mirana.Gold=2600;
    Check(Decide(mirana,escapeShop).ItemId==FinalBoss.Euls,"Take Eul's when Wind Waker is too expensive at 3-1");
    log("Wind Waker · stage 2 finale, stage 3 upgrade and Eul's fallback");
    const string boots="item_treads_of_ermacor",crit="item_greater_crit";
    var run=new Run{Hero="npc_dota_hero_snapfire",Stage=4,Lives=2,Gold=1623,
       Owned=new List<string>{"item_boots","item_bracer","item_lesser_crit"},Spent=6,Ranks=new[]{2,0,3,1,0,0,0}};
    run.AddRelic("eldwurms_heart");
    var failures=new List<string>();
    Action<bool,string> expect=(ok,detail)=>{if(!ok)failures.Add(detail);};
    var gear=new Coach(run).Forecast();
    var innate=new Vision.AugmentCard{Lines=Quote("",0,"BOOMSTICK","MAX DAMAGE AMP: +6%","COMMON").Details,Rarity="common"};
    expect(Vision.Grade(new Coach(run),innate)!="?"&&Vision.Grade(new Coach(new Run{Hero="npc_dota_hero_mars"}),innate)=="?",
       "Boomstick is a Snapfire modifier, not evidence of a Mars souvenir");
    expect(gear.Direction==BuildPlan.Attack&&gear.Loadout.EndgameItems.Contains(boots),"Missing Treads · "+gear.FinalBuild);
    var shop=new Vision.ShopScan();
    var phase=Quote("item_phase_boots",950);
    phase.Parts.Add(Quote("item_chainmail",500,"SHOP ITEM COST: +2%","ELDRITCH"));
    phase.Parts.Add(Quote("item_blades_of_attack",450));
    shop.Recipes.Add(phase);
    var pick=Decide(run,shop);
    expect(pick.PurchasePrice==0,"Crystalys already owned · "+pick.Title);
    shop.Recipes.Clear();shop.Recipes.Add(Quote("item_bracer",727));
    expect(Decide(run,shop).ItemId=="item_bracer","A second Bracer reaches Vambrace");
    shop.Recipes.Clear();shop.Recipes.Add(phase);
    run.Owned.Remove("item_lesser_crit");
    pick=Decide(run,shop);
    expect(pick.ItemId=="item_blades_of_attack"&&pick.BuildId==crit,"Shared part should advance Daedalus · "+pick.Title+" / "+pick.Why);
    run.Stage=5;run.Gold=5831;run.Owned.AddRange(new[]{"item_lesser_crit","item_bracer"});
    var mask=Quote("item_mask_of_madness",2580);
    mask.Parts.Add(Quote("item_lifesteal",1680,"FIRESNAP COOKIE","IMPACT RADIUS: +170","LEGENDARY"));
    shop.Recipes.Clear();shop.Recipes.Add(mask);
    expect(Decide(run,shop).PurchasePrice==0,"Do not pay 780 extra for Cookie radius, even via a whole Mask");
    mask.Parts[0]=Quote("item_lifesteal",900);
    expect(Decide(run,shop).ItemId=="item_lifesteal","A clean Mask for Satanic is still useful");
    mask.Parts[0]=Quote("item_lifesteal",1680,"FIRESNAP COOKIE","IMPACT RADIUS: +170","LEGENDARY");
    shop.Recipes.Add(Quote("item_dc_vambrace",990));
    shop.Augment=Quote("Augment Amplifier",1500,"AUGMENT AMPLIFIER","AUGMENT POWER: +25%","RARE");
    expect(Decide(run,shop).ItemId=="item_dc_vambrace","Combine two Bracers");
    shop.Recipes.Clear();
    expect(Decide(run,shop).PurchasePrice==0,"No confirmed amplifier host");
    var stageTwo=run.Clone();
    stageTwo.Gold=1641;
    stageTwo.Owned=new List<string>{"item_boots","item_dc_vambrace",crit};
    var treads=Quote("item_power_treads",900);
    treads.Parts.Add(Quote("item_gloves",450));
    treads.Parts.Add(Quote("item_belt_of_strength",450));
    var choice=new Vision.ShopScan{Augment=shop.Augment};
    choice.Recipes.Add(treads);
    choice.Cards.Add(new Vision.AugmentCard{Standalone=true,Lines=shop.Augment.Details,Rarity="rare",Box=shop.Augment.Icon});
    var observed=new Reading{State=stageTwo.Clone(),Shop=choice,ShoppingBreak=true,Backstage=new Coach(stageTwo).Forecast()};
    new Vision(true).Grid(observed,choice,1440,new Coach(observed.State),new List<Found>(),n=>n);
    expect(observed.SocketNote!=null&&observed.Display(false,true).Any(m=>m.Grade=="S?"),
       "Flag conditional Amplifier grade when its socket is unverified");
    pick=Decide(stageTwo,choice);
    expect(pick.ItemId==treads.Id&&pick.PurchasePrice==900&&pick.BuildId==boots,
       "Finish Power Treads alongside Vambrace before saving a shared Belt for Dragon Lance · "+pick.Title);
    stageTwo.Gold=899;
    expect(Decide(stageTwo,choice).ItemId!=treads.Id,"Only recommend an affordable boots completion");
    stageTwo.Gold=1641;
    treads.Parts[1]=Quote("item_belt_of_strength",950,"FIRESNAP COOKIE","IMPACT RADIUS: +100","UNCOMMON");
    treads.Price=1400;
    expect(Decide(stageTwo,choice).ItemId!=treads.Id,"Never promote boots with a weak surcharge");
    run.Owned=new List<string>{"item_power_treads","item_dc_vambrace",crit,"item_dragon_lance"};
    run.Ranks=new[]{4,1,4,1,0,0,0};run.Spent=10;
    run.Stage=6;run.Gold=846;
    shop.Augment=null;
    shop.Recipes.Add(Quote(boots,2000));
    var glimmer=Quote("item_glimmer_cape",2060);
    glimmer.Parts.Add(Quote("item_shawl",360));
    shop.Recipes.Add(glimmer);
    pick=Decide(run,shop);
    expect(pick.Title=="SAVE"&&pick.PlanCost==2000&&pick.BuildId==boots,"Shawl · "+pick.Title+" / "+pick.Why);
    shop.Specials.Add(Quote("item_shawl",360));
    shop.Singles.Add(Quote("item_fluffy_hat",200));
    expect(Decide(run,shop).PurchasePrice==0,"A sale cannot move unrelated gear into the build");
    shop.Specials.Clear();shop.Singles.Clear();
    run.Stage=8;run.Gold=1310;run.Owned.Add("item_satanic");
    var staff=Quote("item_force_staff",2600);
    staff.Parts.Add(Quote("item_fluffy_hat",400,"SCATTERBLAST","DAMAGE: +125","COMMON","HEALTH: -30"));
    shop.Recipes[1]=staff;
    pick=Decide(run,shop);
    expect(pick.Title=="SAVE"&&pick.PlanCost==2000&&pick.BuildId==boots,"Fluffy Hat · "+pick.Title+" / "+pick.Why);
    run.Gold=2000;
    expect(Decide(run,shop).ItemId==boots,"Buy the completed boots once affordable");
    var late=run.Clone();
    late.Stage=9;late.Gold=5365;late.Spent=17;late.Ranks=new[]{4,4,4,2,0,0,0};
    late.Owned=new List<string>{boots,crit,"item_dragon_lance","item_satanic"};
    late.AddRelic("mark");
    var shred=Quote("Lil' Shredder",1600,"LIL' SHREDDER","BASE DAMAGE PER SHOT: +40",
       "ATTACK DAMAGE: +8%","RARE","ATTACK SPEED: -15");
    var lateShop=new Vision.ShopScan{Augment=shred};
    var array=Quote("item_specialists_array",3350);
    array.Parts.Add(Quote("item_blade_of_alacrity",1000,"STRENGTH: -6","ELDRITCH"));
    array.Parts.Add(Quote("item_broadsword",1800,"FIRESNAP COOKIE","IMPACT RADIUS: +135","RARE"));
    lateShop.Recipes.Add(array);
    expect(Decide(late,new Vision.ShopScan{Recipes={array}}).ItemId!=array.Id,
       "An alternate goal cannot justify 800 extra for Cookie radius");
    foreach(bool pinned in new[]{false,true}){
       shred.Pinned=pinned;
       var scroll=Decide(late,lateShop);
       expect(scroll.PurchasePrice==1600&&scroll.Why.Contains("Attack speed"),"Late Shredder · "+scroll.Title+" / "+scroll.Why);
    }
    late.Gold=4000;
    expect(Decide(late,lateShop).PurchasePrice==0,"Leave enough for Eul's before buying a discretionary scroll");
    late.Gold=5365;late.Ranks[2]=0;
    expect(Decide(late,lateShop).PurchasePrice==0,"Require a confirmed skill for a late scroll");
    var wind=late.Clone();wind.Stage=11;wind.Lives=1;wind.Gold=6740;wind.Owned.Add(FinalBoss.Euls);
    var windShop=new Vision.ShopScan{Footer=Line("C' Re-roll Shop 190",1254,1177),RollPrice=190};
    windShop.Recipes.Add(Quote(FinalBoss.Wind,5000));
    Func<Reading> decideWind=()=>{
       var a=new Reading{State=wind,Backstage=new Coach(wind).Forecast(),ShoppingBreak=true};
       new Vision(true).Grid(a,windShop,1440,new Coach(wind),new List<Found>(),n=>n);
       return a;
    };
    expect(decideWind().Primary.Alternative==null,"Wait for a stable reroll price");
    var both=decideWind();var alt=both.Primary.Alternative;
    expect(both.Primary.ItemId==FinalBoss.Wind&&alt!=null&&alt.RollQuote==190&&alt.Why.Contains("Wind Waker")&&
       !alt.Tint.IsEmpty&&alt.Tint!=Ink.Mint&&both.Display(false,true).All(m=>m.Badge||m.Panel!=null)&&
       both.Display(true,true).Count==0,"Keep both Wind Waker and the alternate reroll off the shop overlay");
    windShop.RollPrice=200;
    expect(!windShop.Visible(alt),"A changed roll price invalidates the alternative");
    wind.Gold=5900;decideWind();
    expect(decideWind().Primary.Alternative==null,"Do not spend the life reserve on another roll");
    wind.Gold=6740;wind.Owned.Add("item_monkey_king_bar");decideWind();
    expect(decideWind().Primary.Alternative==null,"A sixth slot is already occupied");
    wind.Owned.Remove("item_monkey_king_bar");
    windShop.Hearts=1;windShop.RollPrice=-1;windShop.Footer=null;
    windShop.Life=Quote("Extra life",800);
    windShop.Life.Icon=new Rectangle(980,760,55,40);
    var spare=decideWind();var life=spare.Primary.Alternative;
    expect(life!=null&&life.PurchasePrice==800&&life.ItemId=="Extra life"&&!spare.Display(false,true).Contains(life),
       "A spare life as an alternative stays hidden");
    windShop.Recipes.Clear();
    var oneLife=decideWind();
    expect(oneLife.Primary.ItemId=="Extra life"&&!oneLife.Display(false,true).Contains(oneLife.Primary)&&
       oneLife.Display(true,true).Count==0,"No life prompt while one heart remains");
    wind.Lives=windShop.Hearts=0;
    var empty=decideWind();
    expect(empty.Primary.ItemId=="Extra life"&&empty.Primary.PurchasePrice==800&&empty.Primary.Box==windShop.Life.Icon&&
       empty.Display(false,true).Single(m=>!m.Badge&&m.Panel==null)==empty.Primary&&
       empty.Display(true,true).Single()==empty.Primary,"Keep the zero-life purchase on the life offer even with the plan hidden");
    empty.Obscured=true;
    expect(empty.Display(true,true).Count==0,"Do not highlight an obscured life offer");
    run.Stage=10;run.Gold=3157;
    run.Owned=new List<string>{boots,crit,"item_dragon_lance","item_satanic",FinalBoss.Euls};
    var blade=Quote("item_blade_of_alacrity",2200,"SCATTERBLAST","LEVELS: +2","LEGENDARY");
    var yasha=Quote("item_yasha",3700);
    yasha.Parts.Add(blade);shop.Recipes.Clear();shop.Recipes.Add(yasha);
    var card=new Vision.AugmentCard{Rarity="legendary",Lines=blade.Details};
    string grade=Vision.Grade(new Coach(run),card);
    expect(grade=="C"||grade=="D","Off-build Scatterblast +2 · "+grade);
    pick=Decide(run,shop);
    expect(pick.PurchasePrice==0&&pick.Why.Contains("1,200")&&pick.Why.Contains("Scatterblast"),
       "Explain the 1,200 surcharge · "+pick.Why);
    run.Gold=6000;
    expect(Decide(run,shop).PurchasePrice==0,"Reject the surcharge via a whole Yasha");
    shop.Recipes.Clear();
    shop.Augment=Quote("Scatterblast",1500,"SCATTERBLAST","LEVELS: +2","LEGENDARY");
    expect(Decide(run,shop).PurchasePrice==0,"An unrelated spell cannot bypass the plan in the standalone slot");
    shop.Augment=null;shop.Recipes.Add(yasha);
    run.Owned.Remove(crit);
    var crystal=Quote("item_lesser_crit",2250);
    crystal.Parts.Add(Quote("item_claymore",1600,"LIL' SHREDDER","ATTACKS: +1","COMMON"));
    shop.Recipes[0]=crystal;
    expect(Decide(run,shop).PurchasePrice==0,"Save Daedalus sockets even on desirable skill rolls");
    crystal.Parts[0]=Quote("item_claymore",1350);
    expect(Decide(run,shop).PurchasePrice>0,"Clean Crystalys path still available");
    run.Owned=new List<string>{"item_phase_boots"};
    var changed=new Coach(run).Forecast().Loadout;
    expect(changed.Boots=="item_slippers_of_the_abyss"&&!changed.Ranked.Contains(boots),
       "Buying Phase Boots commits to its available upgrade");
    run.Owned.Clear();run.Relics.Clear();run.AddRelic("dragon_shells");
    expect("SA".Contains(Vision.Grade(new Coach(run),card)),"Keep Dragon Shells synergy for a spellcaster");
    Check(failures.Count==0,string.Join(" | ",failures));
    log("Physical Snapfire · shared parts, boots, weak premiums, saving and linked caster control");
 }
}
}
