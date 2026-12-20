using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace Midway {
public static partial class Program {
 // Feed the same item search, rarity and texture matcher a single socket.
 // The real panel below also checks OCR, row offsets, neighboring sockets
 // and the partially obscured rare icon.
 static Mark SingleUpgrade(Run run,string texture,Brush rim,bool pair=false){
    using(var image=new Bitmap(740,300)){
       using(var g=Graphics.FromImage(image))
       using(var circle=new GraphicsPath()){
          g.Clear(Color.Black);
          g.DrawImage(Art.Icons["item_phase_boots"],60,207,60,44);
          g.FillEllipse(rim,130,211,36,36);
          circle.AddEllipse(134,215,28,28);g.SetClip(circle);
          var art=Art.Icons[texture];int width=Math.Min(art.Width,art.Height);
          g.DrawImage(art,new Rectangle(134,215,28,28),(art.Width-width)/2,(art.Height-width)/2,width,width,GraphicsUnit.Pixel);
       }
       if(pair)using(var duplicate=image.Clone(new Rectangle(60,207,112,44),image.PixelFormat))
          using(var g=Graphics.FromImage(image))g.DrawImageUnscaled(duplicate,364,207);
       var a=new Reading{State=run};
       var lines=new List<Readout>{Line("Choose an augment to upgrade",434,165)};
       Vision.UpgradeGemAdvice(a,new Plane(image),lines,n=>n);
       return a.Marks.Single();
    }
 }
 static void CheckGemUpgrade(string file,Action<string> log){
    const string gyro="npc_dota_hero_gyrocopter",flak="gyrocopter_flak_cannon";
    var reader=new Reader();
    using(var original=new Bitmap(file))
    foreach(int height in new[]{1440,1080,900,720})
    using(var image=new Bitmap(original,height*16/9,height)){
       var eye=new Vision();eye.Arm(gyro);
       var plane=new Plane(image);var lines=reader.Scan(image);
       var first=eye.Evaluate(lines,plane,new Run{Hero=gyro},new Profile());
       var next=eye.ForFrame().Evaluate(lines,plane,first.State.Clone(),new Profile());
       foreach(var a in new[]{first,next}){
          var mark=a.Marks.Single();
          Check(a.Mode=="Augment Upgrader"&&mark.Title=="UPGRADE · Phase Boots"&&
             mark.Box.Contains(2246*height/1440,995*height/1440)&&mark.Why.StartsWith("Rare · Flak"),
             "Rare rightmost Phase Boots gem at "+height+"p · "+a.Summary+" "+mark.Why);
       }
       Check(next.Marks.Single().Why.Contains("Flak / Napalm"),"Show both sources of the shared icon at "+height+"p");
    }
    int tested=0;
    foreach(var hero in DB.Heroes){
       var run=new Run{Hero=hero,Ranks=Enumerable.Repeat(1,7).ToArray()};
       foreach(var skill in Coach.AugmentSpells(hero)){
          var mark=SingleUpgrade(run,skill,Brushes.LimeGreen);
          Check(mark.Box.Contains(148,229)&&mark.Why.Contains("Common · "+DB.Name(skill)+" ·"),"Upgrade "+skill+" · "+mark.Why);
          tested++;
       }
    }
    var r=new Run{Hero=gyro};r.AddRelic("napalm_array");
    int i=Array.IndexOf(DB.Skills[gyro],flak);
    Check(SingleUpgrade(r,flak,Brushes.Orchid).Box.IsEmpty,"Shared souvenir art cannot enable an unlearned spell");
    r.Ranks[i]=1;r.Projected=1<<i;
    Check(SingleUpgrade(r,flak,Brushes.Orchid).Box.IsEmpty,"Projected ranks cannot enable an upgrade");
    r.Projected=0;
    Check(SingleUpgrade(r,flak,Brushes.Gold).Box.IsEmpty,"Skip legendary");
    Check(SingleUpgrade(r,flak,Brushes.Red).Box.IsEmpty,"No positive rim");
    Check(SingleUpgrade(r,"item_phase_boots",Brushes.Orchid).Box.IsEmpty,"Skip unknown gear art");
    var snap=new Run{Hero="npc_dota_hero_snapfire",Ranks=Enumerable.Repeat(1,7).ToArray()};
    Check(SingleUpgrade(snap,"crystal_maiden_crystal_nova",Brushes.LimeGreen).Box.IsEmpty,
       "A different hero's spell cannot stand in for Mortimer's Kisses");
    var invoker=new Run{Hero="npc_dota_hero_invoker",Ranks=Enumerable.Repeat(1,7).ToArray()};
    invoker.Projected=1<<Array.IndexOf(DB.Skills[invoker.Hero],"invoker_wex");
    Check(SingleUpgrade(invoker,"invoker_deafening_blast",Brushes.Orchid).Box.IsEmpty,
       "Invoked spell requires all three confirmed orbs");
    const string relic="bristleback";
    Check(SingleUpgrade(r,Vision.RelicPrefix+relic,Brushes.Orchid).Box.IsEmpty,"Skip unowned souvenir");
    r.AddRelic(relic);
    Check(SingleUpgrade(r,Vision.RelicPrefix+relic,Brushes.Orchid).Why.Contains(DB.Name(relic)),"Upgrade confirmed souvenir");
    log("Augment Upgrader · "+tested+" skills, ownership, learned ranks, rarity and Flak / Napalm at 1440/1080/900/720p");
 }
}
}
