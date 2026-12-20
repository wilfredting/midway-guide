using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public partial class Vision {
 internal Point? ShopCursor;
 ShopAdvice shopAdvice;
 internal void ResetShopAdvice(){shopAdvice=null;ShopCursor=null;}

 // A saved decision belongs to one set of shop offers. Instances are never
 // mutated after capture, including when ForFrame discards a pending scan.
 sealed class ShopAdvice {
   internal string State,Roll,Mode,Layout;
   internal string[] Seen;
   internal Mark[] Marks;
   internal string[] Names=new string[4];
   internal int[] Costs={-1,-1,-1,-1};
   internal bool[] Pinned=new bool[4];
   internal bool? AugmentPin;
   internal bool Compact;
   internal ShopBudget Budget;
   internal ShopScan Scan;
   internal PinnedOffer Pin;
 }
 // Three recipe columns shift the heading grid and side offers inward by
 // half a column. A Shard has no total, and a tooltip can hide another.
 static bool CompactShop(Plane screen,List<Readout> lines){
   double s=screen.H/1440.0;
   var columns=Enumerable.Range(0,3).Select(i=>screen.W/2+(-607+403*i)*s).ToArray();
   int totals=columns.Count(x=>lines.Any(t=>GridTotal(t,screen.H)&&Math.Abs(t.X-x)<75*s));
   if(totals!=1)return totals>=2;
   if(!lines.Any(t=>Math.Abs(t.Y-1188*s)<38*s&&DB.Key(t.Text).Contains("rollshop")))return false;
   var names=new HashSet<string>(EquipmentArt().Select(t=>DB.Key(DB.Name(t.Id))));
   return columns.Count(x=>lines.Any(t=>Math.Abs(t.Y-176*s)<18*s&&Math.Abs(t.X-x)<75*s&&
      names.Contains(DB.Key(t.Text))))>=2;
 }
 ShopAdvice CaptureShop(Reading read,Plane screen,List<Readout> lines,HashSet<string> names){
   var r=read.State;
   if(Balance(lines,screen.W,screen.H,true)!=r.Gold)return null;
   double s=screen.H/1440.0;
   var footer=lines.Where(t=>Math.Abs(t.Y-1188*s)<38*s&&Math.Abs(t.X-screen.W/2)<260*s);
   var roll=footer.Select(t=>Regex.Match(DB.Key(t.Text),@"shop(free\d+|\d+)$"))
     .Where(m=>m.Success).Select(m=>m.Groups[1].Value).Distinct().ToArray();
   // At low reroll costs Windows often reads the label and price separately.
   if(roll.Length==0){
      var caption=footer.FirstOrDefault(t=>DB.Key(t.Text)=="rerollshop");
      if(caption!=null)
         roll=footer.Where(t=>t.Box.Left>=caption.Box.Right&&t.Box.Left-caption.Box.Right<40*s&&
             Math.Abs(t.Y-caption.Y)<12*s&&Regex.IsMatch(t.Text,@"^\d{2,4}$"))
            .Select(t=>t.Text).Distinct().ToArray();
   }
   if(roll.Length!=1)return null;
   var a=new ShopAdvice{
     State=string.Join("|",screen.W,screen.H,r.Hero,r.Diff,r.Stage,r.Gold,r.Lives,r.Spent,r.Projected,string.Join(",",r.Ranks),
       PlanNote.Context(r)),
     Budget=r.Budget,Pin=r.Pin,Scan=read.Shop,
     Layout=seenInventory==null?null:seenInventory.Layout,Roll=roll[0],Mode=read.Mode,Marks=read.Marks.ToArray(),Seen=priorIcons??new string[0]
   };
   a.Compact=CompactShop(screen,lines);
   int shift=a.Compact?201:0;
   for(int i=0;i<(a.Compact?3:4);i++){
     int x=screen.W/2+(int)Math.Round((-808+shift+403*i)*s);
     var top=lines.Where(t=>Math.Abs(t.X-x)<75*s&&Math.Abs(t.Y-176*s)<18*s)
       .Select(t=>DB.Key(t.Text)).Where(names.Contains).Distinct().ToArray();
     var price=lines.Where(t=>Math.Abs(t.X-x)<75*s&&Math.Abs(t.Y-348*s)<25*s&&
         TotalLabel.IsMatch(t.Text))
       .Select(t=>RecipePrice(t.Text)).Where(n=>n>=0).Distinct().ToArray();
     if(top.Length>1||price.Length>1)return null;
     if(top.Length==1)a.Names[i]=top[0];
     if(price.Length==1)a.Costs[i]=price[0];
     a.Pinned[i]=screen.PurplePin(x,(int)Math.Round(210*s),(int)Math.Round(18*s));
   }
   if(lines.Any(l=>Math.Abs(l.X-screen.W/2-(798-shift)*s)<100*s&&Math.Abs(l.Y-173*s)<22*s&&DB.Key(l.Text)=="augments"))
     a.AugmentPin=screen.PurplePin(screen.W/2+(int)Math.Round((881-shift)*s),(int)Math.Round(173*s),(int)Math.Round(18*s));
   return a;
 }
 // Look at the old purchase itself, even if this frame ranks another offer
 // first. A tooltip can hide its label or price. A different readable value
 // on that row, however, invalidates the held decision.
 static bool PurchaseChanged(Mark mark,Plane screen,List<Readout> lines,HashSet<string> names){
   double s=screen.H/1440.0;
   int x=mark.Box.Left+mark.Box.Width/2,y=mark.Box.Top+mark.Box.Height/2;
   bool side=x>screen.W/2+(CompactShop(screen,lines)?399:600)*s;
   bool recipe=!side&&y<370*s,augment=side&&y<400*s,life=side&&y>800*s;
   // ShopReading places a different icon relative to each kind of row.
   double column=x+(recipe?0:augment?-132:life?-65:side?125:122)*s;
   double titleY=recipe?176*s:y+(augment?-20:life?-76:side?0:-13)*s;
   double priceY=recipe?348*s:y+(augment?116:life?51:side?60:12)*s;
   double tolerance=(augment?46:life?50:side?19:recipe?25:12)*s;
   string label=DB.Key(mark.PurchaseName);
   int expected=mark.PurchasePrice;
   var row=lines.Where(l=>Math.Abs(l.X-column)<(recipe?82:175)*s).ToList();
   foreach(var l in row){
     var key=DB.Key(l.Text);
     if(key=="owned"&&Math.Abs(l.Y-y)<42*s)return true;
     if(side&&key==label&&Math.Abs(l.Y-titleY)<20*s&&screen.DimmedOffer(l.Box))return true;
     if(Math.Abs(l.Y-titleY)<20*s&&key!=label&&names.Contains(key))return true;
   }
   // When OCR splits a sale into two amounts, the adjusted price is on
   // the right. Ignore unrelated numeric text outside the price strip.
   var prices=row.Where(l=>Math.Abs(l.Y-priceY)<=tolerance&&
       Math.Abs(l.X-column)<(augment||life?80:side?116:138)*s)
     .OrderByDescending(l=>l.X);
   foreach(var l in prices){
     if(recipe&&!TotalLabel.IsMatch(l.Text))continue;
     int value=recipe?RecipePrice(l.Text):ShopAmount(l.Text,augment:augment);
     if(!recipe&&value<0)value=ShopAmount(l.Text,augment:true);
     if(value>0)return value!=expected||screen.PriceConflict(l.Box,value,true,recipe);
   }
   return false;
 }
 static bool SameShop(ShopAdvice before,ShopAdvice now,Plane screen,List<Readout> lines,HashSet<string> names){
   if(before.Compact!=now.Compact||before.State!=now.State||before.Roll!=now.Roll||before.Layout!=null&&now.Layout!=null&&before.Layout!=now.Layout)return false;
   if(before.AugmentPin.HasValue&&now.AugmentPin.HasValue&&before.AugmentPin!=now.AugmentPin)return false;
   // Inventory persistence needs two scans. Stop holding the old BUY on
   // the first sighting of a new item or a second copy. An obscured icon
   // disappearing for a frame is not evidence of a purchase.
   if(now.Seen.GroupBy(id=>id).Any(g=>g.Count()>before.Seen.Count(id=>id==g.Key)))return false;
   int agree=0;
   for(int i=0;i<4;i++){
     bool name=before.Names[i]!=null&&now.Names[i]!=null;
     bool cost=before.Costs[i]>=0&&now.Costs[i]>=0;
     if(name&&before.Names[i]!=now.Names[i]||cost&&before.Costs[i]!=now.Costs[i])return false;
     if(name||cost)agree++;
     // A tooltip can hide both the heading and the pin of a neighboring
     // recipe. A visible pin changing color invalidates the whole plan.
     if(before.Pinned[i]!=now.Pinned[i]&&(name||cost||now.Pinned[i]))return false;
   }
   if(agree<2)return false;
   foreach(var mark in before.Marks.Where(m=>m.PurchasePrice>0)){
     if(PurchaseChanged(mark,screen,lines,names))return false;
     if(now.Marks.Any(m=>m.PurchaseName==mark.PurchaseName&&mark.Box.IntersectsWith(m.Box)&&
        m.PurchasePrice!=mark.PurchasePrice))return false;
   }
   return true;
 }
 bool Hovering(Mark mark,Plane screen,List<Readout> lines){
   if(mark.Box.IsEmpty)return false;
   double s=screen.H/1440.0;
   int x=mark.Box.Left+mark.Box.Width/2,y=mark.Box.Top+mark.Box.Height/2;
   if(ShopCursor.HasValue){
     var p=ShopCursor.Value;
     // Recipe titles, component names and limited-offer text all open
     // the same tooltip as their respective icons.
     int shift=CompactShop(screen,lines)?201:0;
     if(x>screen.W/2+(600-shift)*s){
       if(Math.Abs(p.X-screen.W/2-(809-shift)*s)<180*s&&Math.Abs(p.Y-y)<80*s)return true;
     }else if(y<370*s){
       if(Math.Abs(p.X-x)<176*s&&p.Y>140*s&&p.Y<370*s)return true;
     }else if(p.X>x-50*s&&p.X<x+285*s&&Math.Abs(p.Y-y)<42*s)return true;
   }
   string key=DB.Key(mark.PurchaseName??mark.Title.Split('·').Last());
   return key.Length>0&&lines.Any(t=>DB.Key(t.Text)==key&&Math.Abs(t.Y-176*s)>18*s&&
     lines.Any(l=>Math.Abs(l.X-t.X)<235*s&&l.Y>t.Y&&l.Y<t.Y+340*s&&
       Regex.IsMatch(l.Text,@"^(ability|passive|active|builds into)\s*:",RegexOptions.IgnoreCase)));
 }
 static bool ItemTooltip(Plane screen,List<Readout> lines,HashSet<string> names){
   double s=screen.H/1440.0;
   return lines.Any(l=>Regex.IsMatch(l.Text,@"^(ability|passive|active|builds into)\s*:",RegexOptions.IgnoreCase)&&
      lines.Any(t=>t.Y<l.Y&&t.Y>l.Y-340*s&&Math.Abs(t.X-l.X)<235*s&&
          Math.Abs(t.Y-176*s)>18*s&&names.Contains(DB.Key(t.Text))));
 }
 internal void StabilizeShop(Reading read,Plane screen,List<Readout> lines){
   var previous=shopAdvice;
   shopAdvice=null;
   if(!read.Mode.StartsWith("Shop",StringComparison.Ordinal)||read.State.Gold<0)return;
   var names=new HashSet<string>(DB.Names.Where(k=>k.Key.StartsWith("item_",StringComparison.Ordinal))
     .Select(k=>DB.Key(k.Value)));
   string[] skills;
   if(DB.Skills.TryGetValue(read.State.Hero,out skills))names.UnionWith(skills.Select(k=>DB.Key(DB.Name(k))));
   var visible=read.Popup==null?lines:read.Popup.Outside(lines);
   var current=CaptureShop(read,screen,visible,names);
   if(current==null)return;
   if(previous!=null&&SameShop(previous,current,screen,visible,names)&&
      (read.Shop!=null&&read.Shop.Popup!=null||previous.Marks.Any(m=>Hovering(m,screen,lines))||ItemTooltip(screen,lines,names))){
     read.State.Pin=previous.Pin;
     read.State.Budget=previous.Budget;
     read.Mode=previous.Mode;
     read.Marks=previous.Marks.ToList();
     read.OriginalShop=previous.Scan;
     read.Obscured=read.Shop!=null&&!read.Shop.Visible(read.Primary);
     shopAdvice=previous;
     return;
   }
   if(current.Marks.Any(m=>m.ShopPin||m.PurchasePrice>0||m.Title=="SAVE"||m.Title.Contains("REROLL")))shopAdvice=current;
 }
}
public static partial class Program {
 static void CheckShopStability(Action<string> log){
   using(var image=new Bitmap(2560,1440)){
     var screen=new Plane(image);
     var run=new Run{Hero="npc_dota_hero_windrunner",Stage=6,Gold=2965};
     var wallet=Line("2,965",1027,1173);
     var roll=Line("Re-roll Shop FREE (2)",1296,1173);
     var price=Line("TOTAL: 3,750",1177,332);
     var lines=new List<Readout>{wallet,roll,price,
       Line("Crystalys",775,160),Line("roTAL: 2,000 e",777,332),
       Line("Desolator",1178,160),Line("Sange",1581,160),Line("TOTAL: 1,550",1580,332)};
     var reader=new Vision();
     var buy=new Mark(new Rectangle(822,243,105,77),"BUY · Crystalys","2,000 gold · Builds toward Daedalus"){PurchaseName="Crystalys",PurchasePrice=2000};
     var pin=new Mark(new Rectangle(1260,192,37,37),"PIN · Desolator","785 more gold to finish",true){ShopPin=true};
     var other=new Mark(new Rectangle(1628,243,105,77),"BUY · Sange","1,550 gold · Builds toward Trident"){PurchaseName="Sange",PurchasePrice=1550};
     Func<Mark[],Reading> show=marks=>{
       var read=new Reading{Mode="Shop",State=run.Clone(),Marks=marks.ToList()};
       reader.StabilizeShop(read,screen,lines);
       return read;
     };
     Action remember=()=>{
       reader.ResetShopAdvice();
       show(new[]{buy,pin});
       reader.ShopCursor=new Point(875,275);
     };
     Func<bool> stable=()=>show(new[]{other}).Marks.SequenceEqual(new[]{buy,pin});
     remember();
     lines.Add(Line("CRYSTALYS",395,62));
     lines.Add(Line("ABILITY: Passive",299,141));
     reader.ShopCursor=null;
     Check(stable()&&stable(),"Crystalys tooltip holds the original purchase and pins across scans");
     lines.RemoveRange(8,2);
     Check(!stable(),"Reconsider immediately after the pointer and tooltip leave");
     remember();
     reader.ShopCursor=new Point(1900,601);
     lines.Add(Line("Aether Lens",1270,418));
     lines.Add(Line("ABILITY: Passive",1220,496));
     Check(stable(),"An unrelated tooltip hiding another offer must not rerank the shop");
     wallet.Text="2,964";run.Gold=2964;
     Check(!stable(),"Wallet changes override an unrelated tooltip");
     wallet.Text="2,965";run.Gold=2965;
     lines.RemoveRange(8,2);
     remember();
     lines.RemoveRange(3,2);
     Check(stable()&&stable(),"Occluded recipe can keep its original highlight");
     reader.ShopCursor=new Point(914,176);
     Check(stable(),"Hovering the adjacent recipe title keeps the same choice");
     reader.ShopCursor=new Point(1278,210);
     Check(stable(),"Hovering a suggested pin keeps the purchase in place");
     using(var g=Graphics.FromImage(image))g.FillEllipse(Brushes.MediumPurple,1259,191,38,38);
     var unpinned=screen;screen=new Plane(image);
     Check(!stable(),"A newly selected pin clears stale suggestions");
     remember();screen=unpinned;
     Check(!stable(),"An unpinned recipe no longer retains old advice");
     remember();roll.Text="Re-roll Shop FREE (1)";
     Check(!stable(),"A same-gold free reroll invalidates the old shop");
     roll.Text="Re-roll Shop";roll.Box=new Rectangle(1297,1178,120,24);
     var separate=new Readout("47",new Rectangle(1430,1179,22,23));lines.Add(separate);
     remember();Check(stable(),"A split reroll price keeps the shop stable on hover");
     separate.Text="94";Check(!stable(),"A changed split reroll price releases the hold");
     lines.Remove(separate);roll.Text="Re-roll Shop FREE (1)";
     remember();price.Text="TOTAL: 3,500";
     Check(!stable(),"A changed visible offer invalidates the old shop");
     remember();run.Gold=965;wallet.Text="965";
     Check(!stable(),"Purchase releases the highlight immediately");
     run.Gold=2965;wallet.Text="2,965";
     remember();run.Owned.Add("item_hyperstone");
     Check(!stable(),"Inventory changes release a held recommendation");
     run.Ranks[1]=1;run.Spent=1;
     remember();run.Ranks[1]=0;run.Ranks[3]=1;
     Check(!stable(),"A corrected ability allocation releases a held purchase even at the same point total");
     remember();run.Stage++;
     Check(!stable(),"No advice across a stage change");
     remember();run.Hero=DB.Sniper;
     Check(!stable(),"No advice across a hero change");
     remember();
     reader.StabilizeShop(new Reading{State=run,Mode="Following Sniper"},screen,lines);
     Check(!stable(),"Closing the shop clears its prior choices");
     remember();wallet.Text="?";
     Check(!stable(),"Unknown wallet cannot hold a recommendation");
     wallet.Text="2,965";
     var part=new Mark(new Rectangle(1516,612,84,61),"BUY · Fluffy Hat","250 gold · Builds toward Pavise"){PurchaseName="Fluffy Hat",PurchasePrice=250};
     reader.ResetShopAdvice();show(new[]{part});
     reader.ShopCursor=new Point(1680,635);
     Check(show(new[]{other}).Marks.Single()==part,"Hovering a component name holds its icon");
     lines.Add(Line("OWNED",1550,638));
     Check(show(new[]{other}).Marks.Single()==other,"A newly owned component clears pending advice");
     log("Shop hover · tooltip, cursor, pins, purchases, free reroll, stage, hero and closed HUD");
     lines.RemoveAt(lines.Count-1);
     run.Hero="npc_dota_hero_windrunner";
     Action<Mark> hover=mark=>{
       reader.ResetShopAdvice();
       show(new[]{mark});
       reader.ShopCursor=new Point(mark.Box.Left+mark.Box.Width/2,mark.Box.Top+mark.Box.Height/2);
     };
     var special=new Mark(new Rectangle(1931,477,67,48),"BUY · Blink Dagger","1,778 gold · Limited time offer"){PurchaseName="Blink Dagger",PurchasePrice=1778};
     var sideTitle=Line("Blink Dagger",1992,485);
     var sidePrice=Line("2,250  1,778",1992,541);
     lines.Add(sideTitle);lines.Add(sidePrice);
     hover(special);
     Check(show(new[]{other}).Marks.Single()==special,"Use the adjusted price on the highlighted side offer");
     lines.Remove(sidePrice);
     Check(show(new[]{other}).Marks.Single()==special,"A tooltip can hide the price without changing the item");
     sidePrice.Text="3,200";lines.Add(sidePrice);
     Check(show(new[]{other}).Marks.Single()==other,"Reject a side offer above the wallet even if the new winner is elsewhere");
     sidePrice.Text="1,778";hover(special);sideTitle.Text="Force Staff";
     Check(show(new[]{other}).Marks.Single()==other,"Replacement side offer at the same price clears an old purchase");
     lines.Remove(sideTitle);lines.Remove(sidePrice);
     hover(part);lines.Add(Line("450",1540,638));
     Check(show(new[]{other}).Marks.Single()==other,"Visible component price changes invalidate hovered advice");
     lines.RemoveAt(lines.Count-1);
     var augment=new Mark(new Rectangle(2187,213,67,67),"BUY · Windrun","500 gold · Ability augment"){PurchaseName="Windrun",PurchasePrice=500};
     hover(augment);lines.Add(Line("1 ,ooo",1972,335));
     Check(show(new[]{other}).Marks.Single()==other,"Even a split augment price can contradict a held purchase");
     lines.RemoveAt(lines.Count-1);
     hover(augment);lines.Add(Line("Shackleshot",1894,210));
     Check(show(new[]{other}).Marks.Single()==other,"Augment change releases the old skill");
     lines.RemoveAt(lines.Count-1);
     var life=new Mark(new Rectangle(2126,1019,56,56),"BUY · Extra Life","800 gold · Recover a spare life"){PurchaseName="Extra Life",PurchasePrice=800};
     hover(life);lines.Add(Line("680",1972,1095));
     Check(show(new[]{other}).Marks.Single()==other,"A changed life price clears held advice");
     lines.RemoveAt(lines.Count-1);
     var header=Line("AUGMENTS",1978,157);
     var sidePin=new Mark(new Rectangle(2143,155,36,36),"PIN · Focus Fire",gold:true){ShopPin=true};
     lines.Add(header);hover(sidePin);
     using(var g=Graphics.FromImage(image)){
       g.Clear(Color.Black);
       g.FillEllipse(Brushes.MediumPurple,2142,154,38,38);
     }
     screen=new Plane(image);lines.Remove(header);
     Check(show(new[]{other}).Marks.Single()==sidePin,"Hidden Augments header cannot signal a pin change");
     lines.Add(header);
     Check(show(new[]{other}).Marks.Single()==other,"Visible purple augment pin clears stale advice");
     hover(sidePin);screen=unpinned;
     Check(show(new[]{other}).Marks.Single()==other,"Visible augment unpin clears stale advice");
     lines.Remove(header);
     log("Shop hover · replacement offers, price changes and hidden prices on individual rows");
     var wide=lines;
     var compactPrice=Line("2,880",1790,543);
     lines=new List<Readout>{wallet,roll,Line("TOTAL; 1,400",573,332),Line("TOTAL; 1,277",976,332),
        Line("TOTAL; 1,950",1379,332),Line("Blink Dagger",1791,485),compactPrice};
     var compact=new Mark(new Rectangle(1730,477,67,48),"BUY · Blink Dagger","2,880 gold · Limited time offer"){PurchaseName="Blink Dagger",PurchasePrice=2880};
     hover(compact);
     reader.ShopCursor=new Point(1990,501);
     Check(show(new[]{other}).Marks.Single()==compact,"Three-column shop holds a hovered side offer");
     compactPrice.Text="3,100";
     Check(show(new[]{other}).Marks.Single()==other,"Three-column shop releases a changed side price");
     lines=wide;
     if(!Art.Icons.ContainsKey("item_demon_edge"))return;
     var blade=new Mark(new Rectangle(1118,392,84,61),"BUY · Demon Edge","2,200 gold · Builds toward Monkey King Bar"){PurchaseName="Demon Edge",PurchasePrice=2200};
     var fresh=new Run{Hero=run.Hero};
     Action<int> inventory=copies=>{
       using(var g=Graphics.FromImage(image)){
         g.Clear(Color.Black);
         g.FillRectangle(Brushes.Gray,1471,1248,1,135);
         g.FillRectangle(Brushes.Gray,1736,1248,1,135);
         for(int i=0;i<copies;i++)g.DrawImage(Art.Icons["item_demon_edge"],1477+88*i,1257,81,60);
       }
       reader.ReadInventory(fresh,new Plane(image),n=>(int)Math.Round(n*4.0/3));
     };
     inventory(0);hover(blade);inventory(1);
     Check(fresh.Owned.Count==0&&show(new[]{other}).Marks.Single()==other,
       "First observed Demon Edge clears BUY before the second inventory scan");
     hover(blade);inventory(0);
     Check(show(new[]{other}).Marks.Single()==blade,"Missing icon alone does not release a hovered offer");
     inventory(2);
     Check(show(new[]{other}).Marks.Single()==other,"A second visible copy clears prior advice");
     log("Shop hover · first observed purchase, obscured icon and added duplicate");
   }
 }
}
}
