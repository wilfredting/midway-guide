using System;
using System.Drawing;

namespace Midway {
public static partial class Program {
 static void CheckShopPrices(Action<string> log){
   const string shard="item_aghanims_shard";
   Check(Vision.WalletAmount("1 1 ,096")==11096&&Vision.WalletAmount("e 10,097")==10097&&
      Vision.WalletAmount("1,09")<0&&Vision.WalletAmount("500 900")<0&&Vision.WalletAmount("e6,Å31")<0,
      "Recover one split wallet only when its thousands group is complete");
   var counters=new System.Collections.Generic.List<Readout>{
      new Readout("1 1 ,096",new Rectangle(1100,1172,102,36)),new Readout("11,096",new Rectangle(2420,1378,102,35))};
   Check(Vision.Balance(counters,2560,1440,true)==11096,"Match split shop footer to HUD");
   counters[0].Text="1,096";
   Check(Vision.Balance(counters,2560,1440,true)<0,"A disagreement between readable balances blocks a purchase");
   log("Wallet · separated digits, damaged thousands, matching and conflicting balances");
   Check(Vision.ShopAmount("v I , 148",shard)==1148&&Vision.ShopAmount("4+42 v 1,148",shard)==1148,
      "Shard discount keeps the thousands digit in either shop panel");
   Check(Vision.ShopAmount("4-442 v I , 3 5 3")==1353&&Vision.ShopAmount("644 v 51 3 e")==513&&
      Vision.ShopAmount("A 95 3")==953,"Recover split sale and surcharge digits");
   Check(Vision.ShopAmount("148",shard)<0&&Vision.ShopAmount("v , 148")<0&&
      Vision.ShopAmount("X , 148")<0&&Vision.ShopAmount("1, 48")<0&&Vision.ShopAmount("DAMAGE: 148")<0,
      "No clipped number, orphaned comma or stat can authorize a purchase");
   Check(Vision.ShopAmount("A 2,318")==2318&&Vision.ShopAmount("2,250  1,778")==1778&&
      Vision.ShopAmount("1 ,ooo",augment:true)==1000,"Preserve complete adjusted and augment prices");
   foreach(int height in new[]{720,1080,1440}){
     double s=height/1440.0;
     Func<int,int> z=n=>(int)Math.Round(n*s);
     using(var image=new Bitmap(220,height))
     using(var g=Graphics.FromImage(image))
     using(var red=new SolidBrush(Color.FromArgb(255,75,62)))
     using(var arrow=new SolidBrush(Color.FromArgb(204,85,65))){
       g.FillRectangle(red,z(40),20,z(27),z(15));
       g.FillRectangle(arrow,z(40),50,z(14),z(12));
       g.FillRectangle(Brushes.Gold,z(60),50,z(33),z(15));
       g.FillRectangle(Brushes.Gold,z(40),80,z(51),z(15));
       var screen=new Plane(image);
       var blocked=new Readout("500",new Rectangle(z(40),20,z(28),z(15)));
       var marked=new Readout("300 A 550",new Rectangle(z(5),50,z(90),z(15)));
       var clipped=new Readout("648",new Rectangle(z(58),80,z(34),z(15)));
       Check(Vision.ShopPrice(screen,new[]{blocked},600)<0&&Vision.ShopPrice(screen,new[]{blocked},400)==500,
          "Reject red BUY but keep an over-budget price available for a pin");
       Check(Vision.ShopPrice(screen,new[]{marked},550)==550,"Orange surcharge arrow does not block gold digits");
       Check(Vision.ShopPrice(screen,new[]{clipped},700)<0,"Reject extra gold digits beyond the OCR box");
       var old=new Readout("300",new Rectangle(5,120,32,15));
       var current=new Readout("5?0",new Rectangle(63,120,32,15));
       Check(Vision.ShopPrice(screen,new[]{old,current},400)<0,"Unreadable adjustment cannot fall back to a crossed-out price");
     }
     using(var row=new Bitmap(z(360),z(80)))
     using(var g=Graphics.FromImage(row))
     using(var ink=new SolidBrush(Color.FromArgb(2,46,6))){
        Func<int,int> scale=n=>(int)Math.Round(n*height/1080.0);
        Func<bool> owned=()=>new Plane(row).OwnedComponent(z(180),z(40),scale);
        g.FillRectangle(ink,z(112),z(45),z(65),z(12));
        Check(!owned(),"A green caption without the check mark cannot establish ownership");
        g.FillRectangle(ink,z(318),z(36),z(16),z(6));
        Check(owned(),"Recover a dimmed component with both green ownership markers");
     }
   }
   log("Prices · split thousands, crossed-out prices, missing digits and red affordability at 720p, 1080p and 1440p");
 }
}
}
