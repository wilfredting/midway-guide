using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
// Pre-match advice is shared across heroes. Each row is a connected path.
// Names and row order come from the Midway board and its English tooltips.
internal static class Upgrades {
 internal static readonly string[] Rows={"Power","Resources","Attack","Spells","Survival","Shop","Discounts","Fortune"};
 static readonly string[][] Names={
   new[]{"Attributes","Attributes","All Attributes","Starting Augment","Attributes","Starting Augment Upgrade","All Attributes","Starting Augment Upgrade"},
   new[]{"Vitality","Energy","Potent Potions","Extra Life","Potent Potions","Energy","Vitality","Extra Max Life"},
   new[]{"Attack Damage","Attack Speed","Attack Damage","Attack Range","Attack Speed","Attack Damage","Greater Attack Speed","Lifesteal"},
   new[]{"Cast Range","Spell Amplification","Cast Range","Cooldown Reduction","Spell Amplification","Area of Effect","Spell Amplification","Spell Lifesteal"},
   new[]{"Magic Resistance","Swiftness","Armor","Evasion","Swiftness","Magic Resistance","Swiftness","Greater Swiftness"},
   new[]{"Starting Gold","Cheaper Rerolls","Starting Gold","Extra Limited Offer","Free Reroll","Starting Gold","Free Reroll","Extra Shop Slot"},
   new[]{"Bigger Discounts","Cheaper Augments","Bigger Discounts","Cheaper Lives","Cheaper Augments","Bigger Discounts","Cheaper Augments","More Discounts"},
   new[]{"Lucky Charm","Lucky Charm","Lucky Charm","Legendary Augments","Lucky Charm","Lucky Charm","Lucky Charm","Extra Augments"}
 };
 static readonly int[] Costs={1,1,1,3,2,2,2,6};
 internal static int Cost(int row,int col){return row==3&&col==5?4:Costs[col];}
 internal static int Spent(int[] levels){
   int sum=0;
   for(int r=0;r<Rows.Length;r++)sum+=RowCost(r,levels[r]);
   return sum;
 }
 internal class Step {
   internal int Row,Col;
   internal string Name{get{return Names[Row][Col];}}
   internal int Price{get{return Cost(Row,Col);}}
 }
 internal static string[] ExchangePerks{get;private set;}
 static readonly List<Step> Route=BuildRoute();
 static List<Step> BuildRoute(){
   var route=new List<Step>();var levels=new int[8];
   Action<int,int> through=(row,n)=>{
     while(levels[row]<n)route.Add(new Step{Row=row,Col=levels[row]++});
   };
   // thewondercow, VjzXnWd2TuE at 23:31. Price the milestones from the
   // actual board. The first six take 32 points, then Lifesteal takes 18.
   through(0,3);through(5,4);through(0,7);through(1,2);
   through(7,4);through(3,4);through(2,8);
   ExchangePerks=route.Select(s=>s.Name).Distinct().ToArray();
   // Guide preferences beyond the video sequence. Leave Survival and the
   // higher Shop and Fortune levels for budgets beyond the normal cap.
   through(0,8);through(3,8);through(1,8);through(6,8);
   through(5,8);through(4,8);through(7,8);
   return route;
 }
 // Compute the same target regardless of the order in which points were spent.
 // A skipped prerequisite blocks its descendants, but not cheaper other rows.
 internal static int[] Target(int total){
   var levels=new int[Rows.Length];
   foreach(var step in Route){
     if(levels[step.Row]!=step.Col||step.Price>total)continue;
     levels[step.Row]++;total-=step.Price;
   }
   return levels;
 }
 // When a milestone is just out of reach, point out which cheaper levels
 // will be refunded to pay for it. For example, Attack 2 funds Spells 4.
 internal static string[] Temporary(int total,int[] target){
   var hints=new string[Rows.Length];
   int cap=0;
   foreach(var step in Route){
     cap+=step.Price;
     if(cap<=total)continue;
     var next=Target(cap);
     for(int row=0;row<Rows.Length;row++)
       if(next[row]<target[row])hints[row]="At "+cap+" points, move to "+Rows[step.Row]+" "+(step.Col+1);
     break;
   }
   return hints;
 }
 internal static int RowCost(int row,int level){
   int points=0;
   for(int col=0;col<level;col++)points+=Cost(row,col);
   return points;
 }
 internal static string Perk(int row,int level){return level==0?"":Names[row][level-1];}
 internal static List<Pick> Milestones(){
   int sum=0;
   var items=new List<Pick>();
   for(int i=0;i<Route.Count;i++){
     var step=Route[i];sum+=step.Price;
     if(i+1==Route.Count||Route[i+1].Row!=step.Row)
       items.Add(new Pick(Rows[step.Row]+" "+(step.Col+1),0,step.Name+"   ·   "+sum+" points total"));
   }
   return items;
 }
}

public partial class Plane {
 // Sample the filled disk rather than the small white number below it.
 internal int UpgradeDisk(int x,int y,int radius){
   int gold=0,purple=0,dark=0,n=0;
   if(x-radius<0||x+radius>=W||y-radius<0||y+radius>=H)return -1;
   for(int j=-radius;j<=radius;j++)for(int i=-radius;i<=radius;i++){
     if(i*i+j*j>radius*radius)continue;
     int p=pixels[(y+j)*W+x+i],r=p>>16&255,g=p>>8&255,b=p&255;
     n++;
     if(r>=76&&r-b>22&&g-b>12&&r>=g&&r-g<55)gold++;
     if(b>130&&b-r>20&&b-g>25)purple++;
     if(r<50&&g<50&&b<56)dark++;
   }
   if(gold*100>42*n&&dark*5<n)return 2;
   if(purple*100>7*n&&gold*5<n)return 1;
   return dark*100>52*n&&purple*100<5*n&&gold*5<n?0:-1;
 }
}
internal class UpgradePlan {
 internal readonly int Total;
 internal readonly int[] Target;
 internal readonly string[] Temporary;
 internal int[] Current;
 internal int[] Change=new int[8];
 internal int Refund,Spend;
 internal int Cogs=-1;
 internal const int Reserve=100;
 // The installed board charges 20 for the first point and 2 more per level.
 internal int Price{get{return 20+2*Total;}}
 internal int Shortfall{get{return Price+Reserve-Cogs;}}
 internal bool CanIncrease{get{return Cogs>=0&&Total<146&&Shortfall<=0;}}
 internal int Spare{get{return Total-Upgrades.Spent(Target);}}
 internal UpgradePlan(int total){
   Total=total;
   Target=Upgrades.Target(total);
   Temporary=Upgrades.Temporary(total,Target);
 }
 internal void Compare(int[] levels){
   Current=levels;
   Refund=Spend=0;
   for(int r=0;r<8;r++){
     Change[r]=Upgrades.RowCost(r,Target[r])-Upgrades.RowCost(r,Current[r]);
     if(Change[r]<0)Refund-=Change[r];else Spend+=Change[r];
   }
 }
 internal static string Points(int n){return n+(n==1?" point":" points");}
 internal string Advice{
   get{
     if(Current==null)return "Move the cursor off the board";
     if(Refund>0)return "Refund "+Points(Refund)+" first";
     if(Spend>0)return "Spend "+Points(Spend);
     return "Targets reached";
   }
 }
}

public partial class Vision {
 static readonly int[] BoardX={975,1065,1155,1253,1353,1443,1533,1632};
 static void CheckCogs(UpgradePlan plan,Reading a,List<Readout> lines,Plane screen){
   a.Balance=-1; // Only trust the live dashboard footer here, never saved Cogs or hero prices.
   double s=screen.H/1440.0;
   var bottom=lines.Where(l=>Math.Abs(l.Y-1215*s)<24*s).OrderBy(l=>l.X).ToList();
   var balances=bottom.Where(l=>l.X>screen.W/2+235*s)
       .Select(l=>Regex.Match(l.Text.ToLowerInvariant().Replace("()","0"),@"[x×*]\s*([0-9,lo ]{1,8})\s*available\b"))
       .Where(m=>m.Success&&m.Groups[1].Value.Any(char.IsDigit))
       .Select(m=>Number(m.Groups[1].Value.Replace(" ","").Replace('l','1').Replace('o','0'),@"^([0-9][\d,]*)$",-1))
       .Where(n=>n>=0&&n<100000).Distinct().ToArray();
   if(balances.Length!=1)return;
   a.Balance=balances[0];
   if(plan.Total>=146||!bottom.Any(l=>l.X>screen.W/2&&Regex.IsMatch(l.Text,@"^increase\b",RegexOptions.IgnoreCase)))return;
   var prices=bottom.Where(l=>l.X>screen.W/2+70*s&&l.X<screen.W/2+235*s)
       .Select(l=>Number(l.Text.ToLowerInvariant(),@"(?:^|[x×*]|\bincrease\s*[@o]?)\s*(\d{1,3})\b",-1));
   if(prices.Any(n=>n>=0&&n!=plan.Price))return;
   plan.Cogs=a.Balance;

 }
 static bool UpgradeBoard(Reading a,Plane screen,List<Readout> lines,bool observeOnly=false){
   double s=screen.H/1440.0;
   Func<int,int> z=v=>(int)Math.Round(v*s);
   int center=screen.W/2;
   var footer=lines.Where(l=>Math.Abs(l.Y-z(1117))<z(22)&&Math.Abs(l.X-center)<z(290))
       .OrderBy(l=>l.X).Select(l=>l.Text.ToLowerInvariant());
   string counter=string.Join(" ",footer);
   if(!counter.Contains("upgrade points remaining"))return false;
   a.Mode="Upgrades · checking board";
   // At lower resolutions the purple counter can be split as "I I" or "O".
   var m=Regex.Match(counter,@"(?:([0-9ilo|](?:\s*[0-9ilo|]){0,2})\s+)?\bof\s+(\d{1,3})\s+upgrade points remaining");
   if(!m.Success)return true;
   int total=int.Parse(m.Groups[2].Value);
   if(total>146)return true;
   int left=-1;
   if(m.Groups[1].Success)left=int.Parse(Regex.Replace(Regex.Replace(m.Groups[1].Value,@"\s",""),"[il|]","1").Replace('o','0'));
   int max=Number(string.Join(" ",lines.Where(l=>Math.Abs(l.Y-z(1215))<z(24)).Select(l=>l.Text.ToLowerInvariant())),
     @"(?:increase maximum upgrade points|max upgrade points reached)\s*:?\s*(\d{1,3})\b",-1);
   if(max>=0&&max!=total)return true;

   var plan=new UpgradePlan(total);
   CheckCogs(plan,a,lines,screen);
   a.Facts.Put("Cogs",a.Balance<0?null:a.Balance.ToString(),new Rectangle(center-z(445),z(1150),z(890),z(130)),"Dashboard footer");
   var counterBox=new Rectangle(center-z(290),z(1095),z(580),z(46));
   a.Facts.Put("Total points",total.ToString(),counterBox,"Upgrade point counter");
   var panel=new Mark(Rectangle.Empty,plan.Advice,quiet:true){Board=plan};
   a.Marks.Add(panel);
   var levels=new int[8];var colors=new int[8,8];var centers=new Point[8,8];
   for(int row=0;row<8;row++){
     for(int col=0;col<8;col++){
       var pt=new Point(center+z(BoardX[col]-1280),z(354+row*96));
       centers[row,col]=pt;
       int color=screen.UpgradeDisk(pt.X,pt.Y,z(col==3||col==7?37:30));
       if(color<0)return true;
       colors[row,col]=color;
       if(color==2){
         if(levels[row]!=col)return true;
         levels[row]++;
       }
     }
   }
   int remaining=total-Upgrades.Spent(levels);
   if(remaining<0||left>=0&&remaining!=left)return true;
   // Dota lights each reachable node including its unbought prerequisites.
   for(int row=0;row<8;row++){
     int needed=0;
     for(int col=levels[row];col<8;col++){
       needed+=Upgrades.Cost(row,col);
       if((colors[row,col]==1)!=(needed<=remaining))return true;
     }
   }
   a.Mode="Upgrades · "+remaining+" of "+total+" points";
   a.Facts.Put("Remaining points",remaining.ToString(),counterBox,"Points and level costs agree");
   for(int row=0;row<8;row++)
      a.Facts.Put(Upgrades.Rows[row]+" level",levels[row].ToString(),
         new Rectangle(centers[row,0].X-z(44),centers[row,0].Y-z(44),centers[row,7].X-centers[row,0].X+z(88),z(88)),"Upgrade row");
   if(observeOnly)return true;
   plan.Compare(levels);
   panel.Title=plan.Advice;
   for(int row=0;row<8;row++){
     int goal=plan.Target[row],delta=plan.Change[row];
     // Level zero has no icon. Give the refund amount in the panel only.
     if(delta==0||goal==0)continue;
     var pt=centers[row,goal-1];int r=z(goal==4||goal==8?44:38);
     string name=Upgrades.Rows[row]+" "+goal+" · "+Upgrades.Perk(row,goal);
     string action=(delta<0?"Refund ":"Add ")+UpgradePlan.Points(Math.Abs(delta));
     a.Marks.Add(new Mark(new Rectangle(pt.X-r,pt.Y-r,2*r,2*r),name,action,delta<0,quiet:true){Estimate=delta>remaining});
   }
   if(plan.CanIncrease){
     int x=center+z(182),y=z(1214),half=z(22);
     a.Marks.Add(new Mark(new Rectangle(x-half,y-half,half*2,half*2),"INCREASE · +1 point",
       plan.Price+" Cogs · "+(plan.Cogs-plan.Price)+" left",quiet:true));
   }
   return true;
 }
}
}
