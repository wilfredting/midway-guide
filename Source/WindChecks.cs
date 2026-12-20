using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckMedals(Action<string> log,Profile profile){
    var run=new Run();
    var details=new List<Readout>{Line("LADDISH CUTLASS",710,680),Line("LEGENDARY",770,805)};
    Check(Vision.SouvenirBonus(run,details)==null,"Require the matching souvenir");
    run.Relics.Add("claddish_cutlass");
    var legendary=Vision.SouvenirBonus(run,details);
    details[1]=Line("RARE",770,805);
    Check(legendary.Score>Vision.SouvenirBonus(run,details).Score,"Legendary beats rare for the same souvenir");
    if(!Art.Items.ContainsKey(Vision.RelicPrefix+"sunbreeze_twine"))return;
    var state=new Run{Hero="npc_dota_hero_windrunner"};var eye=new Vision();eye.Arm(state.Hero,true);
    Func<int,int> z=v=>(int)Math.Round(v*4.0/3);
    using(var frame=new Bitmap(2560,1440)){
       Func<string[],Plane> paint=ids=>{
          using(var g=Graphics.FromImage(frame)){
             g.Clear(Color.Black);
             // A whole icon near the HUD is still not an equipped souvenir.
             g.DrawImage(Art.Icons[Vision.RelicPrefix+"meteoric_lodestone"],2091,1371,59,59);
             g.DrawImage(Art.Icons[Vision.RelicPrefix+"training_scope"],2019,1275,59,59);
             for(int i=0;i<ids.Length;i++)if(ids[i]!=null){
                int center=frame.Width-z(350+22*(ids.Length-1-2*i));
                g.DrawImage(Art.Icons[Vision.RelicPrefix+ids[i]],center-29,1350,59,59);
             }
          }
          return new Plane(frame);
       };
       Action<Plane> twice=p=>{eye.ReadSouvenirs(state,p,z);eye.ReadSouvenirs(state,p,z);};
       twice(paint(new string[0]));
       Check(state.Relics.Count==0,"Reject souvenir-like shapes away from the slot");
       var pair=paint(new[]{"sunbreeze_twine","bladed_fletchettes"});
       eye.ForFrame().ReadSouvenirs(state.Clone(),pair,z);
       eye.ReadSouvenirs(state,pair,z);
       Check(state.Relics.Count==0,"Discarded match cannot confirm souvenirs");
       eye.ReadSouvenirs(state,pair,z);
       Check(state.Relics.SetEquals(new[]{"sunbreeze_twine","bladed_fletchettes"}),"Two adjacent souvenirs");
       twice(paint(new[]{null,"bladed_fletchettes","training_scope"}));
       Check(!state.Relics.Contains("training_scope"),"A Sniper-only medal cannot belong to Windranger");
       twice(paint(new[]{null,"bladed_fletchettes","behemoths_sinew"}));
       Check(state.Relics.SetEquals(new[]{"sunbreeze_twine","bladed_fletchettes","behemoths_sinew"}),"A covered medal survives the addition of another");
       state.Relics.Remove("behemoths_sinew");
       twice(paint(new[]{"sunbreeze_twine","bladed_fletchettes","behemoths_sinew"}));
       Check(!state.Relics.Contains("behemoths_sinew"),"Keep a manual souvenir correction");
       eye.Reset();eye.Arm(DB.Sniper,true);state=new Run();
       var lines=new List<Readout>{Line("Backstage",1120,20),Line("Defeat Boss",95,211),Line("UP NEXT: STAGE 2: FINALE",1175,91)};
       for(int i=0;i<2;i++)eye.Evaluate(lines,pair,state,profile);
       Check(state.Relics.Count==0&&state.Stage==8,"Unknown hero cannot change gear. Boss objective is not a result");
       lines.Add(Line("Defeat",1150,420));
       Check(eye.Evaluate(lines,pair,state,profile).Mode.StartsWith("Run ended"),"Actual defeat still ends run");
       log("Souvenir positions, covered and adjacent medals, manual correction, uncertain hero, objective and defeat");
    }
 }
 // Opt-in local fixtures only. Exercise automatic identity, per-frame snapshots
 // and purchases in chronological order using the same reader as live play.
 static void CheckWindFrames(string folder,Action<string> log,string[] clips=null){
    var names=new[]{"19-38-41-211","19-42-59-724","19-43-56-617","19-45-34-953","19-46-37-057","19-53-10-473","19-59-25-192","20-03-12-190","20-10-19-255","20-14-11-885"};
    int[] gold={104,179,282,1040,404,2965,1495,602,1490,1303},stage={1,3,3,4,4,6,8,9,11,13},spent={1,5,5,7,7,10,14,14,15,15};
    var actions=new[]{"SLOT NOW · Boots of Speed","SAVE","Level Focus Fire","BUY · Vitality Booster","Level Powershot",
       "BUY · Crystalys","BUY · Quarterstaff","SAVE","SCRAP · Ring of Protection","THEN FREE REROLL"};
    int[] x={1330,0,1350,1155,1176,874,1160,0,1217,1271},y={994,0,1228,516,1228,281,738,0,795,1189};
    string last="hydras_breath sange_and_yasha treads_of_ermacor octarine_core greater_crit demon_edge ring_of_protection ";
    string early="boots belt_of_strength wraith_band point_booster";
    string upgraded="power_treads belt_of_strength wraith_band point_booster";
    var items=new[]{"boots",early,early,upgraded,upgraded+" ring_of_protection",
       "power_treads belt_of_strength wraith_band ring_of_protection octarine_core bracer dragon_lance",
       "dragon_lance belt_of_strength treads_of_ermacor octarine_core greater_crit ring_of_protection",
       "dragon_lance sange treads_of_ermacor octarine_core greater_crit demon_edge ring_of_protection orb_of_frost",
       last+"orb_of_frost",last+"quarterstaff kaya"};
    var reader=new Reader();var live=new Vision();var run=new Run();var profile=new Profile();
    // Seven attached screenshots can also be supplied explicitly to the CLI.
    var indices=clips==null?Enumerable.Range(0,names.Length).ToArray():new[]{1,2,3,6,7,8,9};
    for(int n=0;n<indices.Length;n++){
       int i=indices[n];
       string file=clips!=null?clips[n]:Path.Combine(folder,"Midway 2026-12-18 "+names[i]+".png");
       using(var bmp=new Bitmap(file)){
          var lines=reader.Scan(bmp);var plane=new Plane(bmp);Reading a=null;
          for(int j=0;j<3;j++){
             var copy=live.ForFrame();
             a=copy.Evaluate(lines,plane,run.Clone(),profile);
             run=a.State;live=copy;
          }
          var expected=new HashSet<string>{"sunbreeze_twine"};
          if(i>=5)expected.Add("bladed_fletchettes");
          if(i>=7)expected.Add("caustic_finale");
          string at=names[i]+" ";
          log(at+a.Summary+" · "+run.Gold+" gold · "+string.Join(", ",run.Relics.Concat(run.Owned).Select(DB.Name)));
          Check(run.Hero=="npc_dota_hero_windrunner"&&run.Relics.SetEquals(expected),at+"hero and souvenirs");
          Check(run.Owned.OrderBy(k=>k).SequenceEqual(items[i].Split(' ').Select(k=>"item_"+k).OrderBy(k=>k)),at+"equipment");
          Check(run.Gold==gold[i]&&run.Stage==stage[i]&&run.Spent==spent[i],at+"wallet, stage and spent points");
          Check(a.Marks.Count>0&&a.Marks[0].Title==actions[i]&&
             (x[i]==0?a.Marks[0].Box.IsEmpty:a.Marks[0].Box.Contains(x[i],y[i])),at+"action and icon");
          Check(!a.Marks.Any(m=>m.Title.Contains("Pavise")||m.Title.Contains("Bracer")),at+"avoid off-plan utility");
          Func<string,int,int,bool> marked=(title,cx,cy)=>a.Marks.Any(m=>m.Title==title&&m.Box.Contains(cx,cy));
          if(i==1||i==3)Check(marked("UNPIN · Dragon Lance",875,210)&&a.Marks.Count==2&&run.Lives==2,at+"avoid −4 all stats");
          if(i==6||i==7)Check(marked("UNPIN · Eye of Skadi",875,210)&&run.Lives==i-5,at+"release distant detour");
          if(i==7)Check(!a.Marks.Any(m=>m.Title.StartsWith("PIN"))&&a.Marks[0].Why.Contains("Monkey King Bar"),at+"keep damage build without another pin · "+a.Marks[0].Why);
          if(i==9){
             Check(marked("UNPIN · Monkey King Bar",1278,210)&&a.Marks.Count==2&&run.Lives==2,at+"last shop, full backpack");
             var roll=lines.First(l=>DB.Key(l.Text).Contains("shopfree1"));
             roll.Text="Re-roll Shop 190";
             var after=live.ForFrame().Evaluate(lines,plane,run.Clone(),profile);
             Check(after.Marks[0].Title=="BUY · Extra Life"&&after.Marks[0].Why.Contains("800")&&
                !after.Marks.Any(m=>m.Title.StartsWith("PIN")||m.Title=="SAVE"),at+"use last gold after the free reroll");
             // If the same discount remains after restoring a life, there
             // is still enough for a possible cleanse. Never assume a target.
             foreach(var l in lines.Where(l=>l.Y>1150&&DB.Key(l.Text).EndsWith("1303")))l.Text="503";
             var lastCoins=live.ForFrame().Evaluate(lines,plane,run.Clone(),profile);
             Check(lastCoins.Marks[0].Title=="CHECK · Augment Cleanser"&&lastCoins.Marks[0].Box.Contains(1964,600),
                at+"check the remaining 494-gold consumable without suggesting another gear slot");
          }
       }
    }
 }
}
}
