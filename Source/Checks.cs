using System;
using System.Drawing;
using System.Drawing.Text;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace Midway {
public static partial class Program {
 static void Check(bool flag,string name){if(!flag)throw new Exception("Check failed: "+name);}
 static Readout Line(string text,int x,int y){return new Readout(text,new Rectangle(x,y,200,32));}
 static partial void Verify(Action<string> log){
    var profile=new Profile{Owned=DB.Free.Concat(new[]{DB.Sniper}).ToList()};
    CheckStrategies(log);
    var r=new Run();var c=new Coach(r);
    Check(profile.Clears.Count==1&&!profile.Credit(DB.Sniper,5,true),"Sniper repeat");
    Check(!profile.Credit(DB.Free[0],4,true)&&!profile.Credit(DB.Free[0],5,false),"No early credit");
    Check(profile.Credit(DB.Free[0],5,true)&&profile.Clears.Count==2&&!profile.Credit(DB.Free[0],6,true),"One clear per hero");
    profile.Clears.Remove(DB.Free[0]);profile.Save();Check(Profile.Load().Clears.SequenceEqual(profile.Clears),"Profile round trip");
    log("Courier progress · repeats, lower difficulties, 1/31 and persistence");
    foreach(var id in DB.Heroes)for(int d=1;d<=6;d++){
      var ch=new Coach(new Run{Hero=id,Diff=d});
      Check(ch.Items().Count>0&&ch.Relics().Count>0&&ch.Augments().Count>0&&ch.NextSkill()!=null,"Advice "+id+"/"+d);
      Check(ch.Rank(DB.Heroes,true,profile.Clears).Concat(ch.Rank(DB.Heroes,false,profile.Clears))
         .All(p=>!profile.Clears.Contains(p.Id)),"Both draft rankings exclude all clears");
    }
    log("186 hero and difficulty combinations have item, skill, souvenir and augment recommendations");
    Check(c.NextSkill()=="sniper_shrapnel","Sniper opening");
    r.Relics.Add("training_scope");Check(c.NextSkill()=="sniper_assassinate_dc","Training Scope pivot");
    log("Training Scope switches first skill to "+DB.Name(c.NextSkill()));
    r.Relics.Clear();r.Owned.Add("item_dragon_lance");r.Owned.Add("item_dc_enchanted_quiver");
    Check(c.Items().Any(i=>i.Id=="item_recipe_dc_ballista"),"Ballista recipe");
    log("Antique recipe and two owned parts");r.Owned.Clear();
    var list=new List<Pick>{new Pick("item_satanic",.68,"test")};
    var costs=new Dictionary<string,int>{{"item_satanic",5000}};r.Gold=1200;r.Stage=5;
    Check(c.Shop(list,costs,125,true).Id=="save","No speculative full-price pin");
    costs["item_satanic"]=4000;r.Gold=3600;
    Check(c.Shop(list,costs,125,true).Id=="save","Discount alone never warrants a pin");
    Check(c.Shop(list,costs,125,false).Id=="save","Save");
    costs["item_satanic"]=5000;r.Stage=11;Check(c.Shop(list,costs,125,false).Id=="save","No speculative paid roll");
    Check(c.Shop(list,costs,0,false).Id=="save","Bank free roll away from a boss");
    r.Stage=12;Check(c.Shop(list,costs,0,false).Id=="reroll","Free pre-boss roll with a target");
    r.Gold=5100;Check(c.Shop(list,costs,125,false).Id=="save","Keep Eul's reserve before the boss");
    r.Owned.Add(FinalBoss.Euls);
    Check(c.Shop(list,costs,125,false).Id=="item_satanic","Buy once Eul's is covered");r.Owned.Clear();
    log("Shop decisions · buy, save, pin and reroll");r.Gold=-1;r.Stage=1;
    using(var desk=new Desk()){
       for(int i=0;i<=4;i++)using(var pic=new Bitmap(1192,788)){
          using(var canvas=Graphics.FromImage(pic)){desk.Tab=i;desk.Draw(canvas,pic.Size);}
          pic.Save(Path.Combine(DB.Root,"tab"+i+".png"));
       }
       for(int i=0;i<=5;i++)using(var pic=new Bitmap(1192,788))using(var canvas=Graphics.FromImage(pic)){
          desk.Tab=1;desk.Detail=i;desk.Draw(canvas,pic.Size);
       }
       var saved=desk.P;var live=desk.R;desk.ToggleReplay();
       desk.R.Owned.Add("item_heart");desk.P.Clears.Clear();
       using(var pic=new Bitmap(1192,788)){
         using(var canvas=Graphics.FromImage(pic)){desk.Tab=3;desk.Draw(canvas,pic.Size);}
         pic.Save(Path.Combine(DB.Root,"replay.png"));
       }
       desk.ToggleReplay();
       Check(desk.P==saved&&desk.R==live&&saved.Clears.Contains(DB.Sniper)&&!desk.R.Owned.Contains("item_heart"),"Replay session isolation");
    }
    CheckPlanPage(log);
      log("Rendered all five pages and seven guide sections");
    using(var pixels=new Bitmap(2560,1440,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
       using(var g=Graphics.FromImage(pixels))g.Clear(Ink.Bg);
       var marks=new List<Mark>{new Mark(new Rectangle(800,700,64,64),"First","With alignment offset"),
         new Mark(new Rectangle(1370,700,64,64),"Second","",true)};
       Desk.Stamp(pixels,marks,20,0);
       string file=Path.Combine(DB.Root,"Screenshots",Desk.SaveShot(pixels));
       using(var saved=new Bitmap(file)){
         Check(saved.Size==pixels.Size&&saved.GetPixel(0,0).ToArgb()==Ink.Bg.ToArgb(),"Opaque screenshot at original size");
         Check(saved.GetPixel(815,732).ToArgb()==Ink.Mint.ToArgb()&&saved.GetPixel(1385,732).ToArgb()==Ink.Gold.ToArgb(),"Both overlay colors and offset in saved PNG");
       }
    }
    log("Screenshot PNG verified at 2560 x 1440 with both highlights and the alignment offset");
    Task.Run(()=>{
       CheckVendorChoices(log);
       CheckAdaptation(log,profile);
       CheckUpgrades(log,profile);
       CheckScreens(log,profile);
       CheckShopExtras(log,profile);
       CheckShopPrices(log);
       CheckShopStability(log);
       CheckRecycle(log);
       CheckHudAdvice(log,profile);
       CheckInventory(log);
       CheckMedals(log,profile);
       using(var image=new Bitmap(2560,1440)){
        var reader=new Vision();
        Action<string[]> paint=titles=>{using(var g=Graphics.FromImage(image)){
          g.Clear(Ink.Bg);g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
          g.DrawString("MIDWAY OF MADNESS",Ink.Face(43,true),Brushes.White,983,60);
          for(int i=0;i<titles.Length;i++)g.DrawString(titles[i],Ink.Face(32,true),Brushes.White,650+(i%3)*495,320+(i/3)*280);
        }};
        paint(new[]{"Choose Your Hero","Puppet King","100 Cogs","Ally: Oracle"});
        if(Art.Portrait.Count==31){
          using(var g=Graphics.FromImage(image)){
             g.InterpolationMode=InterpolationMode.HighQualityBicubic;
             for(int i=0;i<31;i++){string id=DB.Heroes[i];g.DrawImage(Art.Portrait[id],85+i*75,1152,65,107);}
          }
          var draft=reader.Read(image,r.Clone(),profile);
          log(draft.Summary+" · "+string.Join(" / ",draft.Marks.Select(x=>x.Title)));
          Check(draft.Marks.Count>=1&&draft.State.Team.Contains("npc_dota_hero_oracle"),"Visual draft and ally");
          Check(draft.Marks.All(m=>m.Box.Y>1100&&m.Box.Y<1180),"Draft location");
          using(var g=Graphics.FromImage(image))Ink.DrawMarks(g,draft.Display(false,true),image.Size,0,0);
          image.Save(Path.Combine(DB.Root,"draft.png"));
        }
        reader.Arm(DB.Sniper);
        paint(new[]{"Choose your free souvenir","Playing as Sniper","Crumpy","Training Scope","Drum Magazine","Flak Bombs"});
        var rev=reader.Read(image,r.Clone(),profile);
        log(rev.Summary);Check(rev.Marks.Count==1&&rev.Marks[0].Title=="Training Scope","Souvenir OCR");
        using(var g=Graphics.FromImage(image))Ink.DrawMarks(g,rev.Marks,image.Size,0,0);
        image.Save(Path.Combine(DB.Root,"choice.png"));
        paint(new[]{"Re-roll Shop","Gold: 5500","Backstage","Power Treads","Satanic","Daedalus"});
        var shop=reader.Read(image,r.Clone(),profile);log(shop.Summary);
        Check(shop.Marks.Count==1&&shop.Mode=="Shop"&&shop.Marks[0].Title=="CHECK","Shop recognition without assuming a hidden price");
        paint(new[]{"Re-roll Shop","Backstage"});
        Check(reader.Read(image,r.Clone(),profile).Marks.Count==0,"Clear stale marks");
        paint(new[]{"Victory?","Puppet King","Gold Earned"});var result=reader.Read(image,r.Clone(),profile);Check(result.Clear==null,"First form");
        paint(new[]{"Victory","Puppet King","Gold Earned"});
        var discarded=reader.ForFrame();
        discarded.Read(image,r.Clone(),profile);
        Check(reader.Read(image,r.Clone(),profile).Clear==null,"A discarded frame cannot provide the first victory confirmation");
        var confirmed=reader.Read(image,r.Clone(),profile);log(confirmed.Summary);
        Check(confirmed.Clear==DB.Sniper,"Victory");
        var blank=new Plane(image);
        var words=new List<Readout>{Line("Choose your hero",810,730),Line("Midway of Madness",810,50),Line("Sniper",630,1190),Line("Oracle",980,1190),Line("99 Cogs",1200,250)};
        var a=reader.Evaluate(words,blank,r.Clone(),profile);
        Check(a.Marks.Count==0&&a.Summary.Contains("1 more Cog for Oracle"),"99 Cogs never falls back to cleared Sniper");
        words[4].Text="100 Cogs";a=reader.Evaluate(words,blank,r.Clone(),profile);
        Check(a.Marks.Count==1&&a.Marks[0].Crown&&a.Marks[0].Title.Contains("Oracle"),"100 Cogs");
        words.Add(Line("x99 available",1300,320));
        a=reader.Evaluate(words,blank,r.Clone(),profile);
        Check(a.Balance==99&&a.Marks.Count==0,"The available balance outranks the hero unlock price");
        words.RemoveAt(words.Count-1);
        words[3].Text="Spirit Breaker";a=reader.Evaluate(words,blank,r.Clone(),profile);
        Check(a.Marks.Single().Title.StartsWith("Spirit Breaker")&&a.Marks[0].Crown,"Skip a stronger cleared hero in both lists");
        log("Courier-only draft · affordability at 99/100 · stale marks · victory confirmation");
        reader.Arm(DB.Sniper);
        paint(new[]{"Zappy","Spell Amplification Augment","Take the Gold","Magic Resistance Augment"});
        var npc=reader.Read(image,r.Clone(),profile);
        log(npc.Summary);Check(npc.Mode=="Vendor"&&npc.Marks.Count>0,"Vendor");
        paint(new[]{"Strange Exchange","Resources","350 Cogs","Extra Life","Power","Shop"});
        var perk=reader.Read(image,r.Clone(),profile);log(perk.Summary);
        Check(perk.Marks.Single().Title=="UPGRADES"&&perk.Marks[0].Why=="Power 3 → Shop 4 → Power 7","Exchange opening when priority perks are missing");
        paint(new[]{"Strange Exchange","Resources","Extra Life","Starting Augment","Extra Limited Offer","Shop"});
        Check(reader.Read(image,r.Clone(),profile).Marks.Single().Title=="Extra Limited Offer","Exchange prioritizes Shop 4 over Power 4 and Extra Life");
        if(Art.Abilities.ContainsKey("sniper_shrapnel")){
          var state=new Run();
          paint(new[]{"Backstage"});
          using(var g=Graphics.FromImage(image)){
             int n=0;
             foreach(var id in DB.Skills[DB.Sniper])g.DrawImage(Art.Icons[id],1072+86*n++,1307,68,68);
             g.FillRectangle(Brushes.Gold,1082,1261,49,29);
             g.DrawImage(Art.Icons["item_greater_crit"],1535,1290,77,56);
             g.DrawImage(Art.Icons["item_dark_carnival_relic_training_scope"],2065,1350,58,58);
          }
          var hud1=reader.Read(image,state,profile);
          var hud2=reader.Read(image,hud1.State,profile);
          log("HUD skill marks "+hud1.Marks.Count+", items "+string.Join(",",hud2.State.Owned)+", souvenirs "+string.Join(",",hud2.State.Relics));
          Check(hud1.Marks.Count==1&&hud1.Marks[0].Quiet,"Skill level");
          Check(hud2.State.Owned.Contains("item_greater_crit")&&hud2.State.Relics.Contains("training_scope"),"Visual equipment");
          Check(hud2.Marks.Single().Title=="Level Shrapnel","Choose the visible plus while Assassinate is unavailable");
          var newVision=new Vision();var state2=new Run{Hero=DB.Free.First()};
          newVision.Read(image,state2,profile);var follow=newVision.Read(image,state2,profile);
          Check(follow.State.Hero==DB.Sniper&&follow.Unlocked.Count==0,"HUD recognition cannot grant a draft unlock");
          log("Automatic hero identification from HUD");
        }
       }
    }).Wait();
 }
}
}
