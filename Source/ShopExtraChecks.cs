using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckShopExtras(Action<string> log,Profile profile){
   if(!Art.Items.ContainsKey("item_desolator"))return;
   using(var image=new Bitmap(2560,1440)){
     var plane=new Plane(image);
     CheckAbilityShop(plane,profile,log);
     var run=new Run{Hero="npc_dota_hero_windrunner",Stage=12,Lives=2};
     var reader=new Vision();reader.Arm(run.Hero);
     var roll=new Readout(".roll Shop FREE (2)",new Rectangle(1305,1173,178,32));
     var gold=Line("179",1053,1170);
     var lines=new List<Readout>{
       Line("Limited time offer",1990,385),roll,gold,
       Line("Desolator",372,160),Line("TOTAL: 4,000",372,332),
       Line("Dragon Lance",775,160),Line("TOTAL: 1,550",775,332),
       Line("Orb of Blight",374,829),Line("300 A 550*",365,853),
       Line("Blade of Alacrity",800,392),Line("1 ,ooo",733,419)
     };
     Func<List<Mark>> read=()=>reader.Evaluate(lines,plane,run.Clone(),profile).Marks;
     var marks=read();
     Check(marks.Single().Title=="SAVE","Save scarce rerolls when only 179 gold is available");
     gold.Text="975";
     var offered=lines.GetRange(7,2);lines.RemoveRange(7,2);
     marks=read();
     Check(marks.Single().Title=="FREE REROLL"&&marks.Single().Box.Contains(1254,1187)&&
       marks.Single().Why.Contains("look for"),"A pre-boss free reroll has an explicit target and marks the arrow");
     run.Stage=11;
     Check(read().Single().Title=="SAVE","Avoid speculative rerolls between bosses");
     run.Stage=12;
     roll.Text="Re-roll Shop FREE (0)";
     Check(read().Single().Title=="SAVE","No free reroll with zero uses");
     lines.InsertRange(7,offered);
     gold.Text="549";
     Check(read().Single().Title=="SAVE","Reject struck-through price on a surcharge");
     gold.Text="550";
     var orb=read().Single();
     Check(orb.Title=="BUY · Orb of Blight"&&orb.Why.StartsWith("550")&&orb.Box.Contains(349,859),
       "Use the adjusted price when the coin is read as a star");
     lines.RemoveRange(7,2);
     gold.Text="1,000";
     Check(read().Single().Title=="BUY · Blade of Alacrity","Recover a split 1,000 price with letter zeros");
     lines[8].Text="2 ,ooo";lines[6].Text="TOTAL: 2,550";gold.Text="2,000";
     Check(read().Single().Title=="SAVE","Never invent a price from a nonmatching number");
     lines.RemoveRange(7,2);
     lines.AddRange(new[]{
       Line("Mithril Hammer",386,391),Line("1,600 A 1,850",385,417),
       Line("Mithril Hammer",386,609),Line("1,600",328,636)
     });
     gold.Text="1,600";
     var hammer=read().Single();
     Check(hammer.Title=="BUY · Mithril Hammer"&&hammer.Box.Contains(349,639),
       "Match the price to the affordable second copy in a two-Hammer recipe");
     run.Owned.Add("item_mithril_hammer");
     lines[8].Text="Owned";
     Check(read().Single().Box.Contains(349,639),"One Hammer does not satisfy a two-Hammer recipe");
     run.Owned.Add("item_mithril_hammer");
     Check(read().Single().Title=="SAVE","No third Hammer");
     run.Owned.Clear();lines[8].Text="1,600 A 1,850";
     run.Stage=4;gold.Text="1,040";
     lines.AddRange(new[]{
       Line("DAMAGE: -5",265,704),Line("ELDRITCH",372,761),
       Line("Orb of Blight",374,829),Line("300 A 550*",365,853),
       Line("Windrun",266,896),Line("HEALTH: -30",269,1016)
     });
     Check(!read().Any(m=>m.Title.StartsWith("BUY")),"An unlearned bonus cannot excuse an Eldritch penalty");
     run.Ranks[2]=1;
     var augmented=read().Single();
     Check(augmented.Title=="BUY · Orb of Blight"&&augmented.Why.Contains("Windrun")&&augmented.Why.Contains("30"),
       "An ability augment need not pin a weak recipe with other drawbacks");
     lines.Last().Text="ALL STATS: -4";
     Check(read().Single().Title==augmented.Title&&read().Single().Why.Contains("All stats"),
       "A wanted ability bonus remains worthwhile with a visible Eldritch penalty");
     lines[lines.Count-2].Text="ELDRITCH";
     Check(!read().Any(m=>m.Title.StartsWith("BUY")),"A curse alone can wait for a clean roll");
     const string ability="windrunner_windrun_AbilityCooldown";
     var bonuses=new[]{new Pick(ability,.33,"Windrun")};
     var mixed=Drawback.Rank(bonuses,
        new Dictionary<string,Readout>{{ability,Line("Windrun",300,400)}},
        new List<Readout>{Line("ALL STATS: -4",300,501)},run,n=>n,false,bonuses).Single();
     Check(mixed.Score==.33&&mixed.Why.Contains("All stats"),"Text-only mixed bonuses disclose the penalty without lowering priority");
     run.Stage=12;
     lines.RemoveRange(3,lines.Count-3);
     gold.Text="2,965";
     lines.AddRange(new[]{
       Line("Crystalys",775,160),Line("roTAL: 2,000 e",777,332),
       Line("Sange",1581,160),Line("TOIAL: -t.550 e",1579,333)
     });
     Check(read().Single().Title=="SAVE"&&read().Single().Why.Contains("Eul's"),"Protect the Eul's reserve before the final boss");
     run.Owned.Add(FinalBoss.Euls);
     Check(read().Single().Title=="BUY · Crystalys","Read a clipped TOTAL next to an obscured price");
     run.Owned.Remove(FinalBoss.Euls);
     gold.Text="1,000";
     Check(read().Single().Title=="SAVE","A partial total cannot authorize a purchase");
     lines.Add(Line("UP NEXT: GRAND FINALE",1178,85));
     var last=reader.Evaluate(lines,plane,run.Clone(),profile);
     Check(last.State.Stage==13&&last.Marks.Single().Title=="DONE","Grand Finale never saves for a future shop");
     roll.Text="Re-roll Shop FREE (1)";
     Check(read().Single().Title=="FREE REROLL","Spend a remaining free refresh before the Grand Finale");
     roll.Text="Re-roll Shop FREE (0)";
     lines.AddRange(new[]{Line("AUGMENTS",1978,156),Line("Shackleshot",1894,210),Line("1 ,ooo",1972,335)});
     Check(read().Single().Title=="DONE","Do not spend the last gold on an unlearned skill");
     run.Ranks[0]=1;
     Check(read().Single().Title=="BUY · Shackleshot","Read split letter zeros in a standalone augment price");
     lines[lines.Count-2].Text="FOCUS FIRE";lines.Add(Line("DAMAGE REDUCTION:",1919,242));
     gold.Text="602";
     Check(!read().Any(t=>t.Title.StartsWith("PIN")),"No future augment pin in Grand Finale");
     lines.RemoveAll(l=>l.Text.Contains("GRAND FINALE"));run.Stage=9;
     run.Ranks[3]=2;run.Owned.Add("item_greater_crit");
     Check(read().Any(t=>t.Title=="PIN · Focus Fire"&&t.Why.Contains("398")&&t.Box.Contains(2161,173)),
       "Preserve a reachable boss augment before rolling the side panel");
     lines.Add(Line("ALL STATS: -4",1930,293));
     Check(read().Any(t=>t.Title=="PIN · Focus Fire"),"A paired drawback cannot veto a valuable pin");
     lines.RemoveAt(lines.Count-1);
     lines.Last().Text="COMMON";
     Check(!read().Any(m=>m.Title.StartsWith("PIN")),"A routine upgrade does not tie up the side panel");
     lines.Last().Text="RARE";
     Check(!read().Any(m=>m.Title.StartsWith("PIN")),"A learned skill and rarity alone cannot justify a pin");
     run.Ranks[3]=0;
     Check(!read().Any(m=>m.Title.StartsWith("PIN")),"Rarity alone cannot justify saving a bonus for an unlearned skill");
     gold.Text="1,050";run.Stage=6;
     lines.RemoveRange(3,lines.Count-3);
     lines.AddRange(new[]{
       Line("Dragon Lance",775,160),Line("TOTAL: 1,550",775,332),Line("Blade of Alacrity",800,392),Line("1,000",733,419),
       Line("Belt of Strength",792,613),Line("550",733,638),Line("ALL STATS: -4",674,720),
       Line("Force Staff",1581,160),Line("TOTAL: 2,700",1579,333)
     });
     using(var g=Graphics.FromImage(image))g.FillEllipse(Brushes.MediumPurple,857,192,36,36);
     plane=new Plane(image);
     var reject=read();
     Check(reject.Any(t=>t.Title=="UNPIN · Dragon Lance")&&!reject.Any(t=>t.Title.StartsWith("BUY")),
       "A pin without any owned components still needs a reason to keep it");
     gold.Text="1,550";
     var spare=read();
     Check(spare.Any(t=>t.Title=="BUY · Blade of Alacrity")&&!spare.Any(t=>t.Title.StartsWith("UNPIN")),
       "Buy the clean Blade and wait for another Belt · "+string.Join(", ",spare.Select(m=>m.Title+" / "+m.Why)));
     run.Owned.Add("item_blade_of_alacrity");
     lines[4].Text="TOTAL: 550";lines[6].Text="OWNED";
     Check(read().Any(t=>t.Title=="UNPIN · Dragon Lance"&&t.Why.Contains("clean")),
       "After buying the clean piece, release the cursed roll so the remaining part can change");
     log("Shop · pre-boss targets, rare augment pins, mixed benefits and pure Eldritch parts");
     log("Shop · clipped reroll and totals, surcharge, split prices and two separately priced Mithril Hammers");
   }
 }
 static void CheckAbilityShop(Plane plane,Profile profile,Action<string> log){
    const string hero="npc_dota_hero_legion_commander";
    var r=new Run{Hero=hero,Stage=2,Spent=3,Lives=2};
    r.Ranks[0]=r.Ranks[2]=r.Ranks[3]=1;
    int count=0;
    var common=new List<Readout>{Line("COMMON",1986,287)};
    foreach(string id in DB.Heroes){
       var test=new Run{Hero=id};
       var coach=new Coach(test);
       foreach(string ability in DB.Skills[id]){
          Check(Vision.SkillOffer(coach,ability,common,"Rare").Score==0,
             "No unlearned skill purchase for "+ability);
          int i=Array.IndexOf(DB.Skills[id],ability);
          test.Ranks[i]=1;
          if(ability!="windrunner_focusfire_dc")
             Check(Vision.SkillOffer(coach,ability,common,null).Score<.23,
                "The name alone cannot justify buying "+ability);
          count++;
       }
    }
    log(count+" ability checks across all heroes · unlearned bonuses skipped and routine rank-one boosts discounted");
    var eye=new Vision();eye.Arm(hero);
    var skill=Line("Press The Attack",1894,210);
    var detail=Line("HP REGEN: +12",1900,243);
    var rarity=Line("RARE",1986,287);
    var side=Line("500",1972,335);
    var lines=new List<Readout>{
       Line("Re-roll Shop",1250,1171),Line("1,000",1053,1170),
       Line("Desolator",372,160),Line("TOTAL: 4,000",372,332),
       Line("Dragon Lance",775,160),Line("TOTAL: 1,550",775,332),
       Line("AUGMENTS",1978,156),skill,detail,rarity,side
    };
    Func<Mark> read=()=>eye.Evaluate(lines,plane,r.Clone(),profile).Marks.First();
    Check(read().Title=="SAVE","Reject an affordable rare upgrade to unlearned W");
    r.Ranks[1]=1;r.Spent++;
    rarity.Text="COMMON";
    var regen=new Coach(r).S.scrolls.Single(s=>s.augment=="legion_commander_press_the_attack_hp_regen");
    var regenOffer=Vision.SkillOffer(new Coach(r),DB.Skills[hero][1],new List<Readout>{detail},null);
    Check(regenOffer.Why.StartsWith(Math.Round(100*regen.take_rate)+"% bought"),"Match HP regen to its own offers");
    log("Press the Attack · HP regen · "+regen.bought+" of "+regen.offered+" offers bought · "+regenOffer.Why);
    Check(read().Title=="SAVE","Save over routine Press the Attack regen even after learning W");
    skill.Text="Gladiators, Unite!";detail.Text="BONUS DAMAGE: +10";
    var boost=read();
    Check(boost.Title=="SAVE","Popularity alone cannot justify a standalone purchase");
    lines.AddRange(new[]{Line("Shawl",1581,160),Line("Shawl",1581,389),Line("464",1578,414)});
    Check(read().Title=="BUY · Shawl","Buy the affordable early video target first");
    lines.RemoveRange(lines.Count-3,3);
    side.Text="1,600";rarity.Text="RARE";
    Check(!eye.Evaluate(lines,plane,r.Clone(),profile).Marks.Any(m=>m.Title.StartsWith("PIN · ")),
       "Rarity and one point alone do not justify a pin");
    r.Ranks[3]=0;
    Check(!eye.Evaluate(lines,plane,r.Clone(),profile).Marks.Any(m=>m.Title.StartsWith("PIN · ")),
       "Do not reserve the same augment without its skill");
    lines.Clear();
    var plain=Line("Gladiators, Unite! · Bonus Damage",1176,306);
    lines.AddRange(new[]{Line("Funhouse Shop",1050,119),Line("1,000",1053,1170),plain,Line("500",1176,355)});
    Func<bool> paid=()=>eye.Evaluate(lines,plane,r.Clone(),profile).Marks.Any(m=>m.Box==plain.Box);
    Check(!paid(),"No text-only shop purchase for the unlearned ultimate");
    r.Ranks[3]=1;
    Check(!paid(),"Text-only shops also protect the equipment budget");
    r.Stage=12;
    Check(!paid(),"The Stage 3 finale is too early to spend surplus on a routine scroll");
    r.Stage=13;
    Check(paid(),"Surplus final gold can pay for a learned ultimate");
    r.Stage=2;
    plain.Text="Press The Attack · Hp Regen";
    Check(!paid(),"Text-only shop also saves over routine regen");
    log("Shop · learned skills, Tier 4+ modifier offers, Legion regen versus damage, early Shawl and rare pins");
 }
}
}
