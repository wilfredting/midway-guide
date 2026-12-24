using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public partial class Vision {
 static readonly Dictionary<string,string> VendorNames=new Dictionary<string,string>{
    {"tubby","tubby"},{"fortuna","ogremagi"},{"doozy","doozy"},{"eggmund","eggkeeper"},
    {"keeno","tonko"},{"bashy","bashy"},{"splashy","splashy"},{"zappy","zappy"},
    {"asmodeal","lifebroker"},{"shifty","augmentsmith"},{"smitty","augmenttuner"},
    {"recycleseus","scrappy"},{"ditto","ditto"},{"crumpy","souvenirdealer"},{"pogo","scrolldealer"}
 };
 // The flame overlaps Asmodeal's name and subtitle. The life trade is
 // unique to this dialog and remains legible while the heading animates.
 internal static bool LifeTrade(string text){
    return Regex.IsMatch(text,@"\b(?:trade|lose)\s+(?:[1il]|one)\s+max\s+life\b|\bfaustian flea market\b",RegexOptions.IgnoreCase);
 }
 static List<Readout> VendorTitles(List<Readout> panel,string group,Func<int,int> z){
    // The old highlight above a card can repeat its exact title. Restrict the
    // search to the card headings, then join adjacent lines in the same column.
    var titles=panel.Where(l=>l.Y>z(370)&&l.Y<z(545)).ToList();
    foreach(var end in titles.Where(l=>DB.Key(l.Text)=="augment").ToArray()){
       var first=titles.FirstOrDefault(l=>end.Y-l.Y>=z(12)&&end.Y-l.Y<=z(29)&&
          Math.Abs(l.X-end.X)<=z(60));
       if(first==null)continue;
       string title=first.Text+" "+end.Text;
       // At small HUD scales OCR can drop the first word of a wrapped title.
       // Only recover a unique suffix for the NPC whose name was actually read.
       if(group!=null&&DB.Key(first.Text).Length>=8){
          var fits=DB.NPC.Where(p=>p.Key.StartsWith(group+".")&&DB.Key(p.Value).EndsWith(DB.Key(title))).ToArray();
          if(fits.Length==1)title=fits[0].Value;
       }
       titles.Add(new Readout(title,new Rectangle(end.Box.X,first.Box.Y,end.Box.Width,first.Box.Height)));
    }
    return titles;
 }
 static void ObserveCards(VisionFacts facts,Plane screen,List<Readout> labels,Func<int,int> z,bool reward){
    var panel=labels.Where(l=>l.X>screen.W*.19&&l.X<screen.W*.89&&l.Y>z(220)&&l.Y<z(730)).ToList();
    var vendor=panel.FirstOrDefault(l=>l.X<screen.W*.52&&l.Y<z(400)&&VendorNames.ContainsKey(DB.Key(l.Text)));
    var trade=vendor==null?panel.FirstOrDefault(l=>LifeTrade(l.Text)):null;
    if(vendor==null&&trade==null&&Find(panel,"Leave")!=null)
       trade=Find(panel,"Hexed Bargain Augment")??Find(panel,"Unwavering Condition");
    if(vendor==null&&trade==null&&!reward)return;
    var group=vendor!=null?VendorNames[DB.Key(vendor.Text)]:trade!=null?"lifebroker":null;
    facts.Screen=group==null?"Reward":"Vendor";
    if(vendor!=null)facts.Put("Vendor",vendor.Text,vendor.Box,"Dialog heading");
    else if(trade!=null)facts.Put("Vendor","Asmodeal",trade.Box,"Maximum life trade");
    var titles=VendorTitles(panel,group,z);
    var names=DB.NPC.Where(p=>group!=null&&p.Key.StartsWith(group+".")).Select(p=>p.Value);
    if(reward)names=names.Concat(DB.Names.Where(p=>p.Key.StartsWith(RelicPrefix)).Select(p=>p.Value));
    int i=0;
    foreach(var card in names.Distinct().Select(n=>Find(titles,n)).Where(t=>t!=null).Distinct().OrderBy(t=>t.X)){
       string key="Card "+(++i);
       facts.Put(key,card.Text,card.Box,"Printed title");
       var prices=panel.Where(t=>Math.Abs(t.X-card.X)<z(80)&&t.Y>z(633)&&t.Y<z(710)&&ShopAmount(t.Text)>0).ToArray();
       if(prices.Length==1)facts.Put(key+" cost",ShopAmount(prices[0].Text).ToString(),prices[0].Box,"Printed card cost");
    }
 }
 static bool VendorAdvice(Reading read,Plane screen,List<Readout> labels,Coach coach,int gold,Func<int,int> z){
    // Ignore the left-hand objectives and bottom chat, which can name another NPC.
    var panel=labels.Where(l=>l.X>screen.W*.19&&l.X<screen.W*.89&&l.Y>z(220)&&l.Y<z(730)).ToList();
    var name=panel.Where(l=>l.X<screen.W*.52&&l.Y<z(400)).Select(l=>DB.Key(l.Text)).FirstOrDefault(VendorNames.ContainsKey);
    var group=name==null?null:VendorNames[name];
    var titles=VendorTitles(panel,group,z);
    var leave=Find(titles,"Leave");
    // The medal row stays fixed even when a wrapped title pushes the text lower.
    Func<Readout,Rectangle> icon=card=>Math.Abs(card.Y-z(457))<=z(24)?
       new Rectangle(card.X-z(28),z(365),z(56),z(56)):card.Box;
    var vendor=read.Facts.Get("Vendor");
    if(group=="lifebroker"||vendor!=null&&vendor.Value=="Asmodeal"){
       string reason=Find(titles,"Unwavering Condition")!=null?"Keep max life · avoid 1,800 HP cap":"Keep your maximum lives";
       read.ShoppingBreak=true;
       read.Mode="Asmodeal";read.Marks.Add(new Mark(leave==null?Rectangle.Empty:icon(leave),"LEAVE",reason));return true;
    }
    if(titles.Count==0)return false;
    if(group==null){
       // "Take the Gold" is shared by five NPCs. A shared label alone
       // cannot establish which hero-specific recommendation to use.
       var owners=DB.NPC.Where(p=>p.Value!="Take the Gold"&&p.Value!="Leave"&&p.Value!="Gold"&&Find(titles,p.Value)!=null)
          .Select(p=>p.Key.Split('.')[0]).ToArray();
       if(owners.Distinct().Count()!=1||owners.Length==1&&leave==null&&Find(titles,"Take the Gold")==null)return false;
       group=owners[0];
    }
    var vendors=coach.Vendors().Where(p=>p.Id!="augmentsmith.fill"&&p.Id.StartsWith(group+".")).ToList();
    var choices=Locate(vendors,titles,p=>p.Label);
    if(choices.Count==0)return false;
    var visible=vendors.Where(p=>choices.ContainsKey(p.Id)).ToList();
    if(visible[0].VendorSkip)return false;
    var best=visible[0];var cardTitle=choices[best.Id];
    read.Facts.Screen="Vendor";
    read.Mode="Vendor";
    if(best.Id=="ditto.duplicate"){
       // Ditto prints one price without sale arrows. Its wider font is
       // different from the shop's, so don't apply the shop digit widths.
       var strip=panel.Where(l=>Math.Abs(l.X-cardTitle.X)<z(64)&&l.Y>z(635)&&l.Y<z(710)&&Regex.IsMatch(l.Text,@"\d")).ToArray();
       int cost=strip.Length==1?ShopAmount(strip[0].Text):-1;
       if(cost<=0||gold<0){
          read.Marks.Add(new Mark(Rectangle.Empty,"CHECK DITTO","Check gold and duplication cost"));return true;
       }
       var hold=BuildPlan.Delay(read.State,gold,cost);
       if(cost<=gold&&hold!=null){
          read.Marks.Add(new Mark(leave==null?Rectangle.Empty:icon(leave),"LEAVE",hold));return true;
       }
       if(cost>gold){
          read.Marks.Add(new Mark(leave==null?Rectangle.Empty:icon(leave),"LEAVE","Need "+(cost-gold).ToString("N0")+" more gold"));return true;
       }
    }
    var main=new Mark(icon(cardTitle),best.Label,best.Why);
    var alt=coach.HistoricalAlternative(visible);
    if(alt!=null){
       var box=icon(choices[alt.Id]);
       if(!box.IntersectsWith(main.Box))
          main.Alternative=new Mark(box,"ALT · "+alt.Label,"Tier 4+ · "+(alt.Dialog.wr.Value*100).ToString("0.0")+
             "% wins · "+alt.Dialog.picked.ToString("N0")+" picks"){Tint=Ink.C("D6A6FF")};
    }
    read.Marks.Add(main);return true;
 }
}
public static partial class Program {
 static void CheckVendorDialog(Action<string> log){
    using(var image=new Bitmap(1920,1080)){
       var screen=new Plane(image);
       var run=new Run{Hero="npc_dota_hero_oracle",Gold=9999};
       var eye=new Vision(true);eye.Arm(run.Hero,true);
       var lines=new List<Readout>{Line("Talk to Asmodeal",10,250),Line("Ditto",610,340),
           Line("Duplicate Augment",892,435),Line("Leave",1149,435),Line("1,600",870,657),Line("Leave",1149,297)};
       Func<Reading> read=()=>eye.Evaluate(lines,screen,run.Clone(),new Profile());
       Check(read().Marks.Single().Title=="CHECK DITTO","Ditto ignores a previous wallet");
       lines.Add(Line("1,599",1700,1030));
       var poor=read();
       Check(poor.Mode=="Vendor"&&poor.Marks.Single().Title=="LEAVE"&&poor.Marks[0].Box.Contains(1249,393),"Ditto requires enough gold and ignores a stale overlay");
       lines.Last().Text="1,600";
       Check(read().Marks.Single().Title==DB.Name("ditto.duplicate"),"Ditto is affordable at the quoted price");
       run.Lives=0;
       var reserved=read().Marks.Single();
       Check(reserved.Title=="LEAVE"&&reserved.Why.Contains("life"),"Ditto protects the last life");
       run.Lives=2;run.Stage=11;lines.Last().Text="3,000";
       Check(read().Marks.Single().Title=="LEAVE","Keep escape budget before finale");
       run.Owned.Add(FinalBoss.Euls);
       Check(read().Marks.Single().Title==DB.Name("ditto.duplicate"),"Escape covered");
       run.Stage=1;run.Lives=-1;lines.Last().Text="1,600";
       lines[4].Text="?";
       Check(read().Marks.Single().Title=="CHECK DITTO","Ditto requires a readable cost");
       lines[1].Text="Asmodeal";lines[2].Text="Unwavering Condition";
       var trade=read();
       Check(trade.Mode=="Asmodeal"&&trade.Marks.Single().Title=="LEAVE"&&trade.Marks[0].Why.Contains("1,800"),"Guard a real Asmodeal offer");
       lines.Clear();lines.Add(Line("Take the Gold",1277,435));lines.Add(Line("Cooldown Reduction",764,448));lines.Add(Line("Augment",765,468));
       Check(read().Marks.Single().Title==DB.Name("tonko.cooldown_reduction"),"Wrapped Keeno title identifies the NPC without its heading");
       lines.RemoveRange(1,2);
       Check(read().Mode!="Vendor","A shared reward cannot identify a vendor");
    }
    log("NPC dialogs · wrapped titles, stale overlay, unrelated objective, Ditto price and wallet, Asmodeal");
 }
}
}
