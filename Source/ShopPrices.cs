using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public partial class Vision {
 // Only discard a former price at a recognizable price-change arrow or
 // between two full amounts. A trailing fragment alone is not a quote.
 internal static int ShopAmount(string text,string item=null,bool augment=false){
   string amount=Regex.Replace(text.Trim(),@"\s*[eE•.*]+\s*$","");
   if(!augment){
     var change=Regex.Match(amount,@"^[\d,IlOo.+\-\s]*[vVaA▲▼]\s*(.+)$");
     if(change.Success)amount=change.Groups[1].Value;
     else{
        var pair=Regex.Match(NormalizePrice(amount),@"^(?:\d{1,2},\d{3}|\d{3,5})\s+(\d{1,2},\d{3}|\d{3,5})$");
        if(pair.Success)amount=pair.Groups[1].Value;
     }
   }
   // Windows OCR splits "1,148" into "I , 148" and sometimes "I , 1 4 8".
   // Require exactly three digits after a comma. Never drop a damaged prefix.
   int list=item==null?-1:DB.Cost(item);
   bool zeros=Regex.IsMatch(amount,@"^\d{1,2}\s*,\s*[0oO]{3}$")&&Regex.IsMatch(amount,"[oO]");
   if(zeros)amount=amount.Replace('o','0').Replace('O','0');
   amount=Regex.Replace(amount,@"^[Il](?=\s*,)","1");
   if(!Regex.IsMatch(amount,@"^(?:\d{1,2}\s*,\s*\d\s*\d\s*\d|\d{1,5}|\d\s+\d\s*\d|\d\d\s+\d)$"))return -1;
   int price=int.Parse(Regex.Replace(amount,@"[\s,]",""));
   if(zeros&&!augment&&price!=list)return -1;
   return price<list*.35?-1:price;
 }

 internal static int ShopPrice(Plane screen,IEnumerable<Readout> strip,int gold,string item=null,bool augment=false){
   // Split OCR boxes can leave a readable crossed-out amount on the left.
   // Never fall back to that amount when the adjusted one is damaged.
   var quote=strip.Where(l=>Regex.IsMatch(l.Text,@"\d")).OrderByDescending(l=>l.Box.Right).FirstOrDefault();
   if(quote==null)return -1;
   int price=ShopAmount(quote.Text,item,augment);
   if(price<=0||screen.PriceConflict(quote.Box,price,price<=gold))return -1;
   return price;
 }
}
public partial class Plane {
 // The dark green OWNED caption often disappears in OCR. Require both
 // the caption and the check at the opposite end of a dimmed row.
 internal bool OwnedComponent(int cx,int mid,Func<int,int> z){
   Func<int,int,int,int,int> green=(x1,y1,x2,y2)=>{
      int count=0;
      for(int y=Math.Max(0,mid+z(y1));y<Math.Min(H,mid+z(y2));y++)
      for(int x=Math.Max(0,cx+z(x1));x<Math.Min(W,cx+z(x2));x++){
         int c=pixels[y*W+x],g=(c>>8)&255;
         if(g>=20&&g>((c>>16)&255)+14&&g>(c&255)+14)count++;
      }
      return count;
   };
   return green(-55,1,3,17)>=z(10)*z(8)&&green(99,-11,121,12)>=z(4)*z(4);
 }
 // Sold rows keep their label and price but the whole strip is dimmed.
 // Sample the printed title only, away from the icon and overlay frame.
 internal bool DimmedOffer(Rectangle title){
   int gray=0,white=0;
   for(int y=Math.Max(0,title.Top);y<Math.Min(H,title.Bottom);y++)
   for(int x=Math.Max(0,title.Left);x<Math.Min(W,title.Right);x++){
      int p=pixels[y*W+x],r=(p>>16)&255,g=(p>>8)&255,b=p&255;
      if(Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b))>24)continue;
      if(g>145)white++;
      else if(g>=46&&g<110)gray++;
   }
   return gray>=Math.Max(6,title.Width*title.Height/40)&&white<Math.Max(3,gray/20);
 }
 // Unaffordable digits are bright red. A surcharge arrow is orange-red
 // even on an affordable offer, and a coin next to red text stays gold.
 internal bool PriceConflict(Rectangle box,int price,bool affordable,bool recipe=false){
   double scale=H/1440.0;
   int red=0,start=-1,last=-1,stroke=-1,previous=-1;
   int digits=price.ToString().Length;
   double width=(digits*12.5+3+(digits>=4?6:0))*scale*(recipe?1.18:1);
   // Include a leading glyph and comma just outside the OCR box. Gold
   // recipe totals do not change color, so check their digit span too.
   int left=Math.Max(0,box.Left-(int)Math.Round(20*scale));
   int top=Math.Max(0,box.Top),bottom=Math.Min(H,box.Bottom);
   int right=Math.Min(W,box.Right),minInk=Math.Max(1,(int)Math.Round(2*scale));
   for(int x=left;x<right;x++){
     int ink=0;
     for(int y=top;y<bottom;y++){
       int c=pixels[y*W+x],r=(c>>16)&255,g=(c>>8)&255,b=c&255;
       if(r>135&&r>2.85*g&&r>3*b){ink++;if(x>=box.Left)red++;}
       else if(r>140&&g>110&&r>1.1*g&&g>1.45*b)ink++;
     }
     if(ink<minInk)continue;
     if(start<0||x-last-1>Math.Ceiling(5*scale)){
        if(last-start+1>width)return true;
        start=x;
     }
     if(stroke<0||x>last+1){stroke=x;previous=last;}
     last=x;
   }
   // At small scales the gap before the coin can close to a few
   // pixels. Its unbroken gold stripe is wider than a single digit.
   bool coin=stroke>start&&last-stroke+1>20*scale&&last-stroke+1<34*scale;
   int end=coin?previous:last;
   return end-start+1>width||affordable&&red>=Math.Max(3,16*scale*scale);
 }
}
}
