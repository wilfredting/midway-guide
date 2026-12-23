using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public partial class Vision {
 // Screen-space observations. None of these lists is filtered by build,
 // available slots, affordability, strategy, or the previous highlight.
 internal sealed class Shelf {
    internal string Id;
    internal int Price,ColumnX;
    internal Rectangle Icon,Pin,Area;
    internal bool Disabled,HasIcon,Pinned,Relic,Owned,Conflict;
    internal List<Readout> Details=new List<Readout>();
    internal List<Shelf> Parts=new List<Shelf>();
    // The game's thumbnails beside a recipe are never offers.
    internal List<Found> Revealed;
    internal Found Antique;
    internal Shelf(string id,int price,Rectangle icon,Rectangle area){
       Id=id;Price=price;Icon=icon;Area=area;
    }
 }
 internal sealed class ShopScan {
    internal List<Shelf> Recipes=new List<Shelf>(),Singles=new List<Shelf>(),Specials=new List<Shelf>();
    // Visible artwork whose column price is covered. Never purchase evidence.
    internal readonly List<Shelf> InspectOnly=new List<Shelf>();
    internal readonly List<AugmentCard> Cards=new List<AugmentCard>();
    internal ItemPopup Popup;
    internal Shelf Augment,Life;
    internal IEnumerable<Shelf> Slots{
       get{
          return Recipes.Concat(Singles).Concat(Specials).Concat(Recipes.SelectMany(t=>t.Parts))
             .Concat(new[]{Augment,Life}.Where(t=>t!=null));
       }
    }
    internal int UnknownPins;
    internal int PinCount{get{return UnknownPins+Slots.Count(t=>t.Pinned);}}
    internal bool Visible(Mark m){
       if(m==null||m.Box.IsEmpty)return true;
       if(m.RollQuote.HasValue)return Footer!=null&&(m.RollQuote.Value==0?FreeRoll!=null:RollPrice==m.RollQuote.Value);
       if(m.ShopPin)return Slots.Any(t=>!t.Conflict&&t.Pin.IntersectsWith(m.Box)&&t.Price>0);
       if(m.PurchasePrice<=0)return true;
       return Slots.Any(t=>!t.Conflict&&!t.Disabled&&t.Price==m.PurchasePrice&&
          t.Icon.IntersectsWith(m.Box)&&(t==Augment||t.Id==m.ItemId||DB.Name(t.Id)==m.PurchaseName));
    }
    internal Readout FreeRoll,Footer;
    internal bool WideGrid;
    internal int Hearts=-1,RollPrice=-1,Resale=-1;
    internal string SaleItem;
    internal bool SaleSocketsClear;
    internal Dictionary<string,int> Gems=new Dictionary<string,int>();
 }
 static Rectangle RowArea(Rectangle icon,Func<int,int> z){
    return new Rectangle(icon.Left-z(6),icon.Top-z(6),z(262),icon.Height+z(14));
 }
 static Shelf ComponentRow(Plane plane,List<Readout> lines,int gold,Func<int,int> z,int cx,string part,Rectangle component){
    int mid=component.Y+component.Height/2;
    var price=ShopPrice(plane,lines.Where(l=>Math.Abs(l.X-cx)<z(102)&&Math.Abs(l.Y-mid-z(9))<=z(8)),gold,part);
    var title=lines.FirstOrDefault(t=>Math.Abs(t.X-cx)<z(124)&&Math.Abs(t.Y-mid+z(10))<z(10)&&DB.Key(t.Text)==DB.Key(DB.Name(part)));
    bool owned=lines.Any(t=>Math.Abs(t.X-cx)<z(120)&&Math.Abs(t.Y-mid-z(9))<=z(10)&&DB.Key(t.Text)=="owned");
    bool dim=title!=null&&plane.DimmedOffer(title.Box);
    if(!owned&&dim&&price<0)owned=plane.OwnedComponent(cx,mid,z);
    return new Shelf(part,price,component,RowArea(component,z)){ColumnX=cx,Owned=owned,Disabled=owned||dim};
 }
 static Dictionary<string,string> EquipmentNames(Pattern[] goods){
   var names=goods.GroupBy(p=>DB.Key(DB.Name(p.Id))).ToDictionary(g=>g.Key,g=>g.First().Id);
   // At small sizes the apostrophe and M in Aghanim's merge into a W.
   if(names.ContainsKey("aghanimsshard"))names["aghaniwsshard"]=names["aghanimsshard"];
   return names;
 }
 internal static ShopScan ScanShop(Plane plane,List<Readout> lines,int gold,Func<int,int> z){
   int w=plane.W,h=plane.H;
   var totals=lines.Where(l=>GridTotal(l,h)).ToList();
   if(totals.Count<2&&!CompactShop(plane,lines))return null;
   var scan=new ShopScan{WideGrid=!CompactShop(plane,lines)};
   var goods=EquipmentArt();
   var names=EquipmentNames(goods);
   scan.Popup=ItemPopup.Find(plane,lines,names,z);
   if(scan.Popup!=null){
      lines=scan.Popup.Outside(lines);
      totals=scan.Popup.Outside(totals);
   }
   var life=lines.FirstOrDefault(l=>l.X>w*.72&&l.Y>h*.55&&DB.Key(l.Text)=="lives");
   int hearts=life==null?-1:plane.ShopHearts(life.X,life.Y,z);
   if(life!=null&&hearts<0&&plane.MaxShopHearts(life.X,life.Y,z)&&
      lines.Any(t=>Math.Abs(t.X-life.X)<z(65)&&Math.Abs(t.Y-life.Y-z(105))<z(10)&&DB.Key(t.Text).StartsWith("atma")))hearts=3;
   scan.Hearts=hearts;
   var headings=lines.Where(l=>l.Y>h*.095&&l.Y<h*.152&&names.ContainsKey(DB.Key(l.Text))).ToList();
   int step=Math.Max(2,z(2));
   foreach(var total in totals){
     int cost=RecipePrice(total.Text);
     // Ignore a column while its visible prices disagree during a refresh.
     var column=totals.Where(t=>Math.Abs(t.X-total.X)<z(72)).ToList();
     if(total!=column[0])continue;
     bool conflict=column.Any(t=>RecipePrice(t.Text)!=cost);
     if(conflict)cost=-1;
     if(cost>0&&plane.PriceConflict(total.Box,cost,cost<=gold,true))cost=-1;
     var head=headings.OrderBy(t=>Math.Abs(t.X-total.X)).FirstOrDefault(t=>Math.Abs(t.X-total.X)<z(62));
     string id=head==null?null:names[DB.Key(head.Text)];
     int cx=head==null?total.X:head.X;
     var pool=id==null?goods:new[]{Art.Items[id]};
     var icon=Icons(plane,pool,cx,total.Y-z(90),z(65),z(81),z(79),z(58),step,.87).FirstOrDefault();
     if(icon==null&&id==null)continue;
     if(icon!=null){id=icon.Id;cx=icon.Box.Left+icon.Box.Width/2;}
     id=EquipmentId(id);
     var box=icon!=null?icon.Box:new Rectangle(cx-z(39),total.Y-z(77),z(79),z(58));
     var recipe=new Shelf(id,cost,box,new Rectangle(cx-z(132),total.Y-z(160),z(264),z(178))){
       Conflict=conflict,HasIcon=icon!=null,Pin=new Rectangle(cx-z(14),total.Y-z(117),z(28),z(28)),
       Pinned=plane.PurplePin(cx,total.Y-z(103),z(14))
     };
     scan.Recipes.Add(recipe);
     var parts=RecipePaths.Choices(id).SelectMany(p=>p).GroupBy(x=>x)
        .SelectMany(g=>Enumerable.Repeat(g.Key,RecipePaths.Choices(id).Max(p=>p.Count(k=>k==g.Key)))).ToArray();
     var matches=Icons(plane,parts.Where(Art.Items.ContainsKey).Select(i=>Art.Items[i]),cx-z(92),total.Y+z(20),z(44),z(543),z(63),z(46),step,.865);
     if(scan.Popup!=null)matches.RemoveAll(m=>scan.Popup.Box.IntersectsWith(m.Box));
     foreach(var part in parts.Distinct())
     foreach(var component in ComponentSlots(parts,part,matches,lines,cx,total.Y,h,z))
       recipe.Parts.Add(ComponentRow(plane,lines,gold,z,cx,part,component));
     var rows=recipe.Parts;
     foreach(var row in rows){
       int top=row.Icon.Bottom;
       int end=rows.Where(t=>t.Icon.Top>top).Select(t=>t.Icon.Top).DefaultIfEmpty(top+z(129)).Min();
       var details=lines.Where(l=>Math.Abs(l.X-cx)<z(127)&&l.Y>top+z(3)&&l.Y<end-z(5)&&l.Y<=top+z(129)).ToList();
       row.Details=details;
       foreach(var line in details)row.Area=Rectangle.Union(row.Area,line.Box);
     }
   }
   // Standalone components such as a Shard can have no TOTAL line.
   foreach(var head in headings.Where(t=>t.X<w*.735&&!totals.Any(q=>Math.Abs(t.X-q.X)<z(72)))){
     var id=names[DB.Key(head.Text)];
     if(Math.Abs(head.Y-z(132))<=z(12)){
        int cx=w/2+z(scan.WideGrid?-606:-455);
        while(cx<head.X-z(135))cx+=z(302);
        if(Math.Abs(head.X-cx)<z(55)){
           var parts=RecipePaths.Choices(EquipmentId(id)).SelectMany(p=>p).Distinct()
              .Where(Art.Items.ContainsKey).Select(k=>Art.Items[k]);
           foreach(var part in Icons(plane,parts,cx-z(92),z(281),z(44),z(543),z(63),z(46),step,.88)){
              if(scan.Popup!=null&&scan.Popup.Box.IntersectsWith(part.Box))continue;
              if(scan.InspectOnly.Any(s=>s.Icon.IntersectsWith(part.Box)))continue;
              var visible=ComponentRow(plane,lines,gold,z,cx,part.Id,part.Box);
              visible.HasIcon=true;
              scan.InspectOnly.Add(visible);
           }
        }
     }
     var row=lines.FirstOrDefault(l=>{
        string key;
        return Math.Abs(l.X-head.X)<z(105)&&l.Y>h*.263&&l.Y<h*.335&&names.TryGetValue(DB.Key(l.Text),out key)&&key==id;
     });
     if(row==null)continue;
     var price=ShopPrice(plane,lines.Where(l=>Math.Abs(head.X-l.X)<z(103)&&Math.Abs(l.Y-row.Y-z(19))<z(7)),gold,id);
     int y=z(158);
     var icon=new Rectangle(head.X-z(123),row.Y-z(13),z(63),z(46));
     scan.Singles.Add(new Shelf(EquipmentId(id),price,icon,RowArea(icon,z)){
        Pin=new Rectangle(head.X-z(14),y-z(14),z(28),z(28)),Pinned=plane.PurplePin(head.X,y,z(14)),
        Disabled=plane.DimmedOffer(row.Box)
     });
   }
   var special=lines.FirstOrDefault(l=>DB.Key(l.Text)=="limitedtimeoffer"&&l.Y<z(370));
   var boost=lines.FirstOrDefault(l=>DB.Key(l.Text)=="augments"&&l.X>w*.72);
   // The side panel slides with the number of shop columns. The old
   // highlight can repeat "Limited time offer" off-center on top of it.
   int sideX=life!=null?life.X:boost!=null?boost.X+z(9):special!=null?special.X:w/2+z(607);
   if(boost!=null){
     var panel=lines.Where(l=>Math.Abs(l.X-sideX)<z(133)&&l.Y>boost.Y+z(16)&&l.Y<(special==null?z(304):special.Y-z(16))).ToList();
     var price=ShopPrice(plane,panel.Where(l=>Math.Abs(l.X-sideX)<z(55)&&l.Y>boost.Y+z(105)),gold,augment:true);
     int cx=boost.X+z(62);
     var caption=panel.Where(t=>t.Text.Count(char.IsLetter)>=3).OrderBy(t=>t.Y).FirstOrDefault();
     scan.Augment=new Shelf(caption==null?null:caption.Text,price,new Rectangle(sideX+z(74),boost.Y+z(30),z(50),z(50)),
        new Rectangle(sideX-z(136),boost.Y+z(16),z(272),(special==null?z(315):special.Y)-boost.Y-z(26))){
        Pin=new Rectangle(cx-z(14),boost.Y-z(14),z(28),z(28)),Pinned=plane.PurplePin(cx,boost.Y,z(14)),Details=panel,
        Disabled=caption!=null&&plane.DimmedOffer(caption.Box)
     };
   }
   if(life!=null){
     int price=ShopPrice(plane,lines.Where(l=>Math.Abs(l.X-life.X)<z(60)&&l.Y>life.Y+z(60)&&l.Y<life.Y+z(132)),gold);
      scan.Life=new Shelf("Extra life",price,new Rectangle(life.X+z(28),life.Y+z(36),z(42),z(42)),
          new Rectangle(life.X-z(135),life.Y-z(16),z(270),z(144))){Disabled=hearts>=3};
   }
   if(special!=null||boost!=null){
     var relics=DB.Names.Keys.Concat(DB.Costs.Keys).Where(k=>k.StartsWith(RelicPrefix))
       .Select(k=>k.Substring(RelicPrefix.Length)).GroupBy(k=>DB.Key(DB.Name(k))).ToDictionary(g=>g.Key,g=>g.First());
     foreach(var t in lines.Where(l=>l.Y>(special!=null?special.Y+z(15):z(330))&&l.Y<z(530)&&Math.Abs(l.X-sideX)<z(100))){
       string id,key=DB.Key(t.Text);
       bool souvenir=relics.TryGetValue(key,out id);
       if(!souvenir&&!names.TryGetValue(key,out id)){
          if(key=="augmentcleanser"||key=="augmentupgrader")id=key;
          else continue;
       }
       if(!souvenir&&id.StartsWith("item_"))id=EquipmentId(id);
       var price=ShopPrice(plane,lines.Where(l=>Math.Abs(l.X-sideX)<z(86)&&Math.Abs(l.Y-t.Y-z(souvenir?49:42))<z(10)),gold,souvenir||!id.StartsWith("item_")?null:id);
       var icon=SpecialIcon(sideX,t.Y,z,souvenir);
       scan.Specials.Add(new Shelf(id,price,icon,new Rectangle(sideX-z(134),t.Y-z(39),z(268),z(113))){
          Relic=souvenir,Disabled=plane.DimmedOffer(t.Box)
       });
     }
   }
   // A saved highlight can cover the first letters of "Re-roll". Require the
   // footer button and a positive free count, even if OCR clips its left edge.
   var roll=lines.FirstOrDefault(l=>l.Y>h*.79&&l.Y<h*.855&&Math.Abs(l.X-w/2)<z(201)&&
       Regex.IsMatch(l.Text,@"(?:roll\s+)?shop\s*free\s*\(\s*[1-9]\d*\s*\)",RegexOptions.IgnoreCase));
   scan.FreeRoll=roll;
   scan.Footer=roll??lines.FirstOrDefault(t=>t.Y>h*.79&&t.Y<h*.855&&Math.Abs(t.X-w/2)<z(201)&&DB.Key(t.Text).Contains("rollshop"));
   if(roll==null&&scan.Footer!=null){
      var prices=lines.Where(l=>Math.Abs(l.Y-scan.Footer.Y)<z(13)&&Math.Abs(l.X-w/2)<z(201)&&DB.Key(l.Text).Contains("rollshop"))
         // The circular arrows can be recognized as C' immediately before the label.
         .Select(l=>Regex.Match(l.Text,@"^\s*(?:c['’]?\s+)?re[\s-]*roll\s+shop\s+(\d{2,4})\s*$",RegexOptions.IgnoreCase))
         .Select(m=>m.Success?ShopAmount(m.Groups[1].Value):-1).Distinct().ToArray();
      if(prices.Length==1&&prices[0]>0)scan.RollPrice=prices[0];
   }
   // A purple pin can remain visible above a missing title or total. It
   // occupies a slot, even when we cannot assign it a price or a name.
   int shift=scan.WideGrid?0:201;
   Action<int,int> countUnknown=(dx,dy)=>{
      int x=w/2+(int)Math.Round(dx*h/1440.0),y=(int)Math.Round(dy*h/1440.0);
      if(plane.PurplePin(x,y,z(14))&&!scan.Slots.Any(t=>t.Pinned&&
         Math.Abs(t.Pin.Left+t.Pin.Width/2-x)<z(72)&&Math.Abs(t.Pin.Top+t.Pin.Height/2-y)<z(30)))
         scan.UnknownPins++;
   };
   for(int i=0;i<(scan.WideGrid?4:3);i++)countUnknown(-808+shift+403*i,210);
   countUnknown(881-shift,173);
   ReadAugments(scan,lines,w,z);
   return scan;
 }
}
}
