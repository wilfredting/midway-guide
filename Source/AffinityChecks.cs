using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckAugmentAffinity(Action<string> log){
   int linked=0,modifiers=0,direct=0;
   var rare=new List<Readout>{Line("RARE",0,0)};
   var common=new List<Readout>{Line("COMMON",0,0)};
   foreach(var hero in DB.Heroes){
     var run=new Run{Hero=hero,Stage=6,Spent=DB.Skills[hero].Length};
     for(int i=0;i<run.Spent;i++)run.Ranks[i]=1;
     var coach=new Coach(run);
     var baseGuide=coach.Augments().ToDictionary(p=>p.Id);
     Check(!baseGuide.Keys.Any(id=>id.StartsWith("relic_")),hero+" no upgrades for absent souvenirs");
     var skills=Coach.AugmentSpells(hero).ToArray();
     var offers=skills.ToDictionary(skill=>skill,skill=>Vision.SkillOffer(coach,skill,rare,"Rare"));
     int before=modifiers;
     foreach(var pair in DB.Links.Where(p=>p.Value.Any(skills.Contains))){
       string relic=pair.Key;
       run.AddRelic(relic);
       var guide=coach.Augments();
       foreach(var p in guide){
         if(p.Id.StartsWith("relic_")){
            Check(p.Id.StartsWith("relic_"+relic+"_")&&p.Source==relic&&p.Why.Contains(DB.Name(relic)),
                "Direct souvenir bonus belongs to "+relic);
            direct++;
            continue;
         }
         var skill=Coach.AugmentSlot(Coach.AugmentSkill(p.Id,hero));
         if(skill==null||!pair.Value.Contains(skill)){
           Check(p.Score==baseGuide[p.Id].Score&&p.Source==null,"No unrelated boost for "+relic+" and "+p.Id);
           continue;
         }
         Check(p.Score>baseGuide[p.Id].Score&&p.Source==relic&&p.Why.Contains(DB.Name(relic)),
             relic+" improves "+p.Id+" in the guide");
         modifiers++;
       }
       foreach(var skill in skills.Where(id=>pair.Value.Contains(Coach.AugmentSlot(id)))){
         var offer=Vision.SkillOffer(coach,skill,rare,"Rare");
         Check(offer.Score>offers[skill].Score&&offer.Source==relic&&offer.Why.Contains(DB.Name(relic)),
             relic+" improves a learned "+skill+" scroll");
         if(skill!="windrunner_focusfire_dc")
            Check(Vision.SkillOffer(coach,skill,common,null).Score<.23,
                "A routine scroll still needs evidence for "+skill);
         run.Projected=(1<<run.Spent)-1;
         Check(Vision.SkillOffer(coach,skill,rare,"Rare").Score==0,"Projected "+skill+" cannot justify a scroll");
         run.Projected=0;
         linked++;
       }
       var title=new List<Readout>{Line(DB.Name(relic),0,0),rare[0]};
       Check(Vision.SouvenirBonus(run,title)!=null,"Direct shop offer matches "+relic);
       run.RemoveGear(relic);
       Check(Vision.SouvenirBonus(run,title)==null,"Removing "+relic+" revokes its shop bonus");
     }
     Check(modifiers>before,"No linked augment checked for "+hero);
   }
   var gyro=new Run{Hero="npc_dota_hero_gyrocopter",Stage=6,Spent=3};
   gyro.AddRelic("napalm_array");
   gyro.Ranks[0]=gyro.Ranks[1]=gyro.Ranks[2]=1;
   var g=new Coach(gyro);
   var flak=g.Augments().First(p=>p.Id.StartsWith("gyrocopter_flak_cannon_"));
   Check(flak.Source=="napalm_array"&&g.Augments().Any(p=>p.Id=="relic_napalm_array_damage"),"Napalm benefits Flak and its own damage");
   gyro.Ranks[2]=0;
   Check(g.Augments().Single(p=>p.Id==flak.Id).Why.StartsWith("Hold")&&
     Vision.SkillOffer(g,"gyrocopter_flak_cannon",rare,"Rare").Score==0,"Owning Napalm never confirms Flak");
   Check(Coach.AugmentSkill("largo_catchy_lick_damage","npc_dota_hero_largo")=="largo_dc_catchy_lick"&&
     Coach.AugmentSkill("troll_warlord_whirling_axes_range_radius","npc_dota_hero_troll_warlord")=="troll_warlord_whirling_axes_ranged",
     "Short skill names map to actual rank slots");
   const string hood="npc_dota_hero_hoodwink",kez="npc_dota_hero_kez";
   Check(Coach.AugName("hoodwink_bushwack_total_damage",hood)=="Bushwhack · Total Damage"&&
      Coach.AugmentSkill("hoodwink_bushwhack_level",hood)=="hoodwink_bushwhack","Both Bushwhack spellings");
   Check(Coach.AugName("kez_talon_toss_bounces",kez)=="Talon Toss · Bounces"&&
      Coach.AugmentSlot("kez_shodo_sai")=="kez_kazurai_katana"&&Coach.AugmentSlot("kez_falcon_rush")=="kez_echo_slash",
      "Alternate stance labels retain their own names while using shared rank slots");

   var mage=new Run{Hero="npc_dota_hero_invoker",Stage=6,Spent=1};
   mage.AddRelic("frostbound_compass");
   mage.Ranks[0]=1;
   Check(Coach.AugmentRank(mage,"invoker_cold_snap_dc")==1&&Coach.AugmentRank(mage,"invoker_ice_wall")==0,
      "Cold Snap needs Quas alone, Ice Wall needs Exort too");
   mage.Ranks[2]=1;
   Check(Coach.AugmentRank(mage,"invoker_sun_strike_dc")==1&&Coach.AugmentRank(mage,"invoker_ice_wall")==1&&
      Coach.AugmentRank(mage,"invoker_alacrity")==0&&Coach.AugmentRank(mage,"invoker_deafening_blast")==0,
      "Do not infer Wex from Quas and Exort");
   using(var image=new Bitmap(2560,1440)){
      var plane=new Plane(image);
      var title=Line("Ice Wall",1894,210);
      var price=Line("500",1972,335);
      var lines=new List<Readout>{Line("Re-roll Shop",1250,1171),Line("1,000",1053,1170),
         Line("Desolator",372,160),Line("TOTAL: 4,000",372,332),
         Line("Dragon Lance",775,160),Line("TOTAL: 1,550",775,332),
         Line("AUGMENTS",1978,156),title,Line("RARE",1986,287),price};
      Func<Mark> read=()=>{
         var eye=new Vision(true);eye.Arm(mage.Hero,true);
         return eye.Evaluate(lines,plane,mage.Clone(),new Profile()).Marks.First();
      };
      var offer=read();
      Check(offer.Title=="BUY · Ice Wall"&&offer.Why.Contains(DB.Name("frostbound_compass")),
         "Shop identifies the held souvenir for Ice Wall · "+offer.Title+" "+offer.Why);
      mage.Projected=4;
      Check(!read().Title.StartsWith("BUY"),"No Ice Wall scroll for a projected orb");
      mage.Projected=0;
      price.Text="1,600";
      Check(!read().Title.StartsWith("BUY"),"The linked scroll still has to fit the wallet");
   }
   log("Augment affinity · "+DB.Heroes.Count+" heroes · "+linked+" skill links · "+modifiers+" matched modifiers · "+direct+" direct upgrades");
 }
}
}
