using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;

namespace Midway {
public static partial class Program {
 static void CheckAntiqueHint(Reading result,int h){
    var marks=result.Display(false,true);
    var hint=result.Shop.Recipes.Single(r=>r.Antique!=null).Antique;
    Check(hint.Id=="item_dc_khanda"&&hint.Box.Left>=1200*h/1440&&hint.Box.Right<=1255*h/1440&&
       hint.Box.Top<282*h/1440&&hint.Box.Bottom>282*h/1440&&
       result.Shop.Recipes.Any(r=>r.Revealed!=null&&r.Revealed.Any(f=>f.Id=="item_dc_arcanists_armor")),
       h+"p · distinguish the hidden Khanda from the revealed armor");
    var orb=result.Shop.Recipes.SelectMany(r=>r.Parts).Single(t=>t.Id=="item_ultimate_orb");
    var upgrade=marks.Single(m=>m.ItemId==orb.Id&&m.Upgrade!=null);
    Check(upgrade.Upgrade=="item_dc_spell_prism"&&upgrade.Box.Right<orb.Icon.Left&&
       upgrade.Box.Top>=orb.Icon.Top&&upgrade.Box.Bottom<=orb.Icon.Bottom&&
       !marks.Any(m=>m.Upgrade==hint.Id)&&result.Display(true,true).Count==0,
       h+"p · show the planned Spell Prism next to Ultimate Orb and keep the off-plan Khanda hidden");
 }
 static void CheckShopSouvenirs(Reading result,int h,bool sold){
    var shown=result.Display(false,true);
    Check(shown.Single(m=>!m.Badge).HideFocus&&result.Display(true,true).Count==0,
       h+"p · no life purchase or other shop prompt while Oracle has a spare heart");
    var labels=shown.Where(m=>m.Souvenir!=null).ToList();
    Check(labels.Count==(sold?1:2)&&labels.Any(m=>m.ItemId=="whirling_death")&&
       labels.Any(m=>m.ItemId=="shopkeepers_favor")!=sold,h+"p · compare only the available souvenirs");
    foreach(var mark in labels){
       var offer=result.Shop.Specials.Single(t=>t.Id==mark.ItemId);
       var box=Ink.SouvenirBox(mark.Souvenir,mark.Box,Math.Max(.72f,h/1080f));
       Check(mark.Souvenir.Paid&&mark.Box==offer.Icon&&box.Left>offer.Icon.Right&&
          box.Right<offer.Area.Right&&box.Top>offer.Icon.Top+offer.Icon.Height/2&&
          box.Bottom<offer.Icon.Bottom+16*h/1440f,h+"p · place stats between the title and price of "+mark.ItemId);
    }
 }
 static void CheckOracleFrames(string[] files,Action<string> log){
   const string hero="npc_dota_hero_oracle";
   var eye=new Vision();var run=new Run();
   var profile=new Profile();var reader=new Reader();
   var wallet=new[]{361,1401,186,3671,5763,11096,11096,8456,10097,7217,4260,3260,7281,6431};
   var stage=new[]{1,3,3,5,8,9,9,9,10,10,11,11,13,13};
   var actions=new[]{
      "Level Fate's Edict","Cooldown Reduction Augment","Level Fate's Edict","BUY · Aghanim's Shard",
      "Duplicate Augment","BUY · Ultimate Orb","BUY · Ultimate Orb","BUY · Extra Life",
      "BUY · Voodoo Mask","BUY · Voodoo Mask","BUY · Extra Life","SLOT NOW · Vambrace","Take the Gold","BUY · Apex"
   };
   var prices=new[]{0,0,0,1400,0,2640,2640,800,900,900,800,0,0,5858};
   var xs=new[]{1142,1152,1142,1357,1322,551,551,1953,1357,1357,1953,1428,1836,1075};
   var ys=new[]{1226,525,1226,421,525,421,421,1046,421,421,1046,1080,525,281};
   for(int i=0;i<files.Length;i++)
   using(var shot=new Bitmap(files[i])){
      var lines=reader.Scan(shot);var screen=new Plane(shot);
      var at="Oracle "+(i+1)+" · ";
      for(int pass=0;pass<2;pass++){
        eye=eye.ForFrame();
        var result=eye.Evaluate(lines,screen,run.Clone(),profile);
        run=result.State;
        if(i==0&&pass==0)continue;
        var mark=result.Marks.FirstOrDefault();
        if(pass==1)log(at+result.Summary+" · "+run.Gold+" gold · "+(mark==null?"":mark.Why));
        Check(run.Hero==hero&&run.Stage==stage[i]&&run.Gold==wallet[i],
              at+"hero, stage or wallet "+run.Hero+" "+run.Stage+" "+run.Gold);
        Check(mark!=null&&mark.Title==actions[i]&&mark.Box.Contains(xs[i],ys[i]),at+result.Summary+" · expected "+actions[i]);
        if(prices[i]>0)Check(mark.Why.StartsWith(prices[i].ToString("N0")+" gold"),at+"exact price");
        if(i==1||i==3||i==4||i==5||i==6)Check(mark.Why.Contains("Video 14:11"),at+"Oracle strategy");
        if(i==12)Check(mark.Why.StartsWith("Tier 4+"),at+"Use local evidence for a neutral vendor comparison");
        if(i==5||i==6)Check(mark.Why.Contains("Spell Prism"),at+"Orb serves the active recipe");
        if(i==8||i==9)Check(mark.BuildId=="item_ristuls_devotion"&&run.Lives==1&&
           run.Gold-mark.PurchasePrice>=run.Budget.Life+result.Backstage.Loadout.Escape.Estimate&&
           result.Display(false,true).Any(m=>m.ItemId=="item_voodoo_mask"&&m.Upgrade==mark.BuildId),
           at+"Voodoo Mask from Veil builds Ristul's with gold for a life and Eul's");
        if(i==11)Check(mark.Why.Contains("Rare"),at+"beneficial augment on Vambrace");
        if(i==13)Check(mark.Why.Contains("Vambrace"),at+"complete the equipped component");
        if(pass==1&&i==6)CheckAntiqueHint(result,shot.Height);
        if(pass==1&&(i==8||i==9))CheckShopSouvenirs(result,shot.Height,i==9);
      }
      if(i==9){
         Check(run.Relics.Contains("shopkeepers_favor"),at+"purchased Favor is visible in the souvenir strip");
         var title=Vision.Find(lines,"Shopkeeper's Favor");
         Check(title!=null&&screen.DimmedOffer(title.Box),at+"reject sold souvenir even if the price can still be read");
      }
      if(i==13){
         // The old guide label covers the Augments header but leaves the
         // skill and price visible. Restore it to test the competing offer.
         var restored=new List<Readout>(lines){new Readout("AUGMENTS",new Rectangle(1816,161,120,24))};
         var fresh=new Vision();fresh.Arm(hero,true);
         var decision=fresh.Evaluate(restored,screen,run.Clone(),profile);
         Check(decision.Marks.First().Title=="BUY · Apex","Prioritize Apex even with the Fortune's End scroll visible");
         var spare=restored.Select(l=>Vision.WalletAmount(l.Text)==6431?new Readout("573",l.Box):l).ToList();
         var last=fresh.Evaluate(spare,screen,run.Clone(),profile);
         Check(last.Marks.First().Title=="BUY · Fortune's End"&&last.Marks.First().Why.StartsWith("500 gold"),
            "Common scroll remains an option with only spare gold · "+last.Summary);
      }
      if(i==10){
         // A spare slot makes Pipe a direct stage purchase. Even though the
         // old label covers the header, the lower sale is independently priced.
           var free=run.Clone();free.Owned.Clear();free.Owned.Add("item_dc_spell_prism");
         var fresh=new Vision();fresh.Arm(hero,true);
         using(var empty=new Bitmap(shot.Width,shot.Height)){
            var clean=new Plane(empty);
              var observed=fresh.Evaluate(lines,clean,free.Clone(),profile);
              Check(observed.Facts.Fields.Any(f=>f.Key.StartsWith("Limited ")&&f.Value=="Pipe of Insight")&&
                 !observed.Marks.Any(m=>m.PurchaseName=="Pipe of Insight"),"Pipe stays visible while saving for Eul's");
              free.Owned.Add(FinalBoss.Euls);
              var pipe=fresh.Evaluate(lines,clean,free,profile).Marks.First();
            Check(pipe.Title=="BUY · Pipe of Insight"&&pipe.Why.StartsWith("3,017")&&pipe.Box.Contains(1763,619),
               "Stage 3-3 · with six slots open to test the covered offer heading · "+pipe.Title+" "+pipe.Why);
            free.AllyAuras.Add("item_pipe");
            Check(!fresh.Evaluate(lines,clean,free,profile).Marks.Any(m=>m.Title=="BUY · Pipe of Insight"),"Skip an ally's Pipe");
         }
      }
   }
   CheckOracleHud(files,wallet,stage,actions,log);
   CheckVendorDialog(log);
   CheckAmplifiers(log);
 }
}
}
