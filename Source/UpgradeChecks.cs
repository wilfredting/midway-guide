using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckBoardTargets(Reading reading,int height){
   var plan=reading.Marks[0].Board;
   Check(reading.Marks.Count==7&&plan.Target.SequenceEqual(new[]{7,2,2,3,0,4,0,4})&&
     plan.Current.SequenceEqual(new[]{4,4,0,0,0,5,0,0})&&plan.Refund==6&&plan.Spend==17&&
     plan.Temporary[2]=="At 32 points, move to Spells 4","31-point allocation, refunds and temporary Attack levels");
   int[] xs={1533,1065,1065,1155,1253,1253},ys={354,450,546,642,834,1026};
   int[] costs={6,-4,2,3,-2,6};
   for(int i=0;i<costs.Length;i++){
     var mark=reading.Marks[i+1];
     bool refund=costs[i]<0;
     Check(mark.Box.Contains(xs[i]*height/1440,ys[i]*height/1440)&&mark.Gold==refund&&!mark.Estimate&&
       mark.Why==(refund?"Refund ":"Add ")+Math.Abs(costs[i])+" points",
       "Board marker "+(i+1)+" position, action and color at "+height+"p");
   }
 }
 // Optional original 31-point / 135-Cog dashboard, supplied locally. Use the
 // same cold first scan as the live overlay, without arming or retrying it.
 static void CheckBoardFrame(string filename,Action<string> log){
   using(var original=new Bitmap(filename)){
     foreach(int height in new[]{1440,1080,900,720}){
       using(var frame=new Bitmap(original,16*height/9,height)){
         var result=new Vision().Read(frame,new Run(),new Profile{Cogs=999});
         Check(result.Mode=="Upgrades · 11 of 31 points"&&result.Balance==135&&result.Clear==null&&
           result.Marks[0].Board.Shortfall==47,"Dashboard first scan and live balance at "+height+"p");
         CheckBoardTargets(result,height);
         log(height+"p · original dashboard · 11 free points, 135 Cogs, refund 6 then spend 17 across six row changes");
       }
     }
   }
 }
 static void CheckUpgrades(Action<string> log,Profile profile){
   Check(Upgrades.Spent(Enumerable.Repeat(8,8).ToArray())==146,"Board total and four-point spell node");
   var milestones=Upgrades.Milestones().Take(7).ToArray();
   string[] names={"Power 3","Shop 4","Power 7","Resources 2","Fortune 4","Spells 4","Attack 8"};
   int[] prices={3,9,18,20,26,32,50};
   int[] rows={0,5,0,1,7,3,2},ranks={3,4,7,2,4,4,8},goal=new int[8];
   for(int i=0;i<prices.Length;i++){
     goal[rows[i]]=ranks[i];
     Check(milestones[i].Id==names[i]&&milestones[i].Why.EndsWith(" ·   "+prices[i]+" points total")&&
       Upgrades.Target(prices[i]).SequenceEqual(goal),"Run guide and board agree at "+names[i]);
   }
   var migration=new UpgradePlan(31);
   migration.Compare(new[]{4,4,0,0,0,8,1,0});
   Check(migration.Refund==17&&migration.Spend==17&&migration.Spare==0,"Fully funded migration from previous 31-point targets");
   log("Power 3 → Shop 4 → Power 7 → Resources 2 → Fortune 4 → Spells 4 → Attack 8 at 3, 9, 18, 20, 26, 32, 50 points");
   for(int total=0;total<=146;total++){
     var plan=new UpgradePlan(total);
     int[] levels=plan.Target;
     if(total<=80)Check(levels[4]==0&&levels[5]<=4&&levels[7]<=4&&plan.Spare==0,"Use all points without low-priority rows at "+total);
     Check(plan.Spare>=0&&levels.All(n=>n>=0&&n<=8),"Connected affordable targets");
     Check(!Enumerable.Range(0,8).Any(r=>levels[r]<8&&Upgrades.Cost(r,levels[r])<=plan.Spare),"No affordable node overlooked");
     plan.Compare(levels);
     Check(plan.Refund==0&&plan.Spend==0,"Target board needs no changes");
     for(int row=0;row<8;row++){
       int[] prior=new int[8];
       for(int col=0;col<8&&Upgrades.RowCost(row,col+1)<=total;col++)prior[row]++;
       plan.Compare(prior);
       Check(total-Upgrades.Spent(prior)+plan.Refund==plan.Spend+plan.Spare,
         "Target can be funded by existing points and per-row refunds");
     }
   }
   log("Point targets and refund balances for all 147 budgets across 8 upgrade rows");
   using(var bmp=new Bitmap(2560,1440)){
     var reader=new Vision();var run=new Run{Diff=5,Gold=378};
     var bought=new[]{4,4,0,0,0,5,0,0};int cap=31;
     var counter=Line("11",955,1100);
     var lines=new List<Readout>{Line("THE MIDWAY OF MADNESS",1180,207),Line("INSANITY",490,228),
       Line("Defeat Cogliacci",225,655),Line("x135 available",1526,1199),
       Line("of 31 upgrade points remaining",1158,1102),counter,Line("Increase maximum upgrade points: 31",930,1200),
       Line("INCREASE",1298,1199),Line("x82",1400,1199)};
     Action paint=()=>{
       int left=cap-Upgrades.Spent(bought);counter.Text=left.ToString();
       lines[4].Text="of "+cap+" upgrade points remaining";
       lines[6].Text="Increase maximum upgrade points: "+cap;
       using(var g=Graphics.FromImage(bmp)){
         g.Clear(Color.Black);
         for(int r=0;r<8;r++){
           int need=0;
           for(int c=0;c<8;c++){
             if(c>=bought[r])need+=Upgrades.Cost(r,c);
             int radius=c==3||c==7?37:30;
             int x=new[]{975,1065,1155,1253,1353,1443,1533,1632}[c];
             g.FillEllipse(c<bought[r]?Brushes.Goldenrod:need<=left?Brushes.MediumPurple:Brushes.Black,
               x-radius,354+r*96-radius,2*radius,2*radius);
           }
         }
       }
     };
     Func<Reading> read=()=>reader.Evaluate(lines,new Plane(bmp),run.Clone(),profile);
     paint();
     var a=read();
     Check(a.Mode=="Upgrades · 11 of 31 points"&&a.Balance==135&&a.Clear==null&&a.State.Diff==5&&a.State.Gold==378,
       "Read the 31-point board, ignoring Cogs and achievements");
     CheckBoardTargets(a,1440);
     Check(a.Marks[0].Board.Shortfall==47,"Keep the hero reserve while short of 182 Cogs");
     lines[3].Text="x181 available";
     Check(!read().Marks[0].Board.CanIncrease,"One Cog short cannot buy a point");
     lines[3].Text="x182 available";var exact=read();
     Check(exact.Marks[0].Board.CanIncrease&&exact.Marks.Last().Box.Contains(1462,1214)&&
       exact.Marks.Last().Title.StartsWith("INCREASE")&&exact.Marks.Last().Why.Contains("100 left"),
       "Highlight Increase at exactly 100 plus the next point price");
     lines[8].Text="x92";
     Check(read().Marks[0].Board.Cogs<0,"Unexpected price suppresses Increase");
     lines[8].Text="92";
     Check(read().Marks[0].Board.Cogs<0,"Missing multiplication sign cannot hide an unexpected price");
     lines[8].Text="82";lines[3].Text="x135 available";
     var full=new Profile{Owned=DB.Heroes.ToList()};
     var allUnlocked=reader.Evaluate(lines,new Plane(bmp),run.Clone(),full);
     Check(!allUnlocked.Marks[0].Board.CanIncrease,"The 100-Cog floor holds with all heroes unlocked");
     lines[8].Text="x82";lines[3].Text="available";
     Check(read().Marks[0].Board.Cogs<0,"Unknown Cog balance suppresses Increase");
     lines[3].Text="x21() available O";
     Check(read().Balance==210,"Low-resolution split zero in the Cog balance");
     lines[3].Text="x135 available";
     log("Upgrade point reserve at 135, 181 and 182 Cogs, missing balance and conflicting price");
     using(var overlay=new Bitmap(2560,1440)){
       using(var g=Graphics.FromImage(overlay))Ink.DrawMarks(g,a.Marks,overlay.Size,0,0);
       Check(overlay.GetPixel(1253,834).A==0&&overlay.GetPixel(1206,834).ToArgb()==Ink.Gold.ToArgb()&&
         overlay.GetPixel(1206,1026).ToArgb()==Ink.Mint.ToArgb()&&overlay.GetPixel(1715,834).A>0&&overlay.GetPixel(1486,1116).A==0,
         "Shop refund, Fortune purchase, aligned panel and unobstructed controls");
     }
     bought=new[]{5,2,2,3,0,4,0,4};paint();
     Check(read().Marks[1].Why=="Add 4 points","Keep final level marked after partial purchase");
     bought[0]=6;paint();a=read();
     Check(a.Marks.Count==2&&a.Marks[1].Box.Contains(1533,354),"One pending row");
     bought[0]=7;paint();
     Check(read().Marks.Single().Title=="Targets reached","No squares on a completed plan");
     cap=32;lines[8].Text="x84";paint();a=read();
     Check(a.Mode=="Upgrades · 1 of 32 points"&&a.Marks.Count==2&&a.Marks[0].Board.Change[2]==-2&&
       a.Marks[0].Board.Advice=="Refund 2 points first"&&a.Marks[1].Box.Contains(1253,642)&&
       a.Marks[1].Why=="Add 3 points"&&a.Marks[1].Estimate,"Move the temporary Attack budget to Spells 4 at 32");
     bought[2]=0;paint();a=read();
     Check(!a.Marks[1].Estimate&&a.Marks[0].Board.Advice=="Spend 3 points","Refund funds Spells 4");
     bought[3]=4;paint();Check(read().Marks.Single().Title=="Targets reached","32-point transition complete");
     cap=31;lines[8].Text="x82";bought=new[]{8,0,2,3,0,4,0,0};paint();
     a=read();
     Check(a.Marks[0].Board.Refund==6&&a.Marks[0].Board.Spend==8&&a.Marks[1].Gold&&
       a.Marks[1].Box.Contains(1533,354)&&a.Marks[1].Why=="Refund 6 points"&&
       !a.Marks[2].Estimate&&a.Marks[3].Estimate,"Select Power 7 to refund and dash only targets that need the refund");
     bought=new[]{7,2,2,3,2,4,0,0};paint();
     a=read();
     Check(a.Marks[0].Board.Change[4]==-2&&a.Marks.Count==2&&a.Marks.All(m=>!m.Gold&&!m.Box.Contains(1486,1116)),
       "A row targeting zero has refund instructions but no nonexistent level or reset marker");
     counter.Text="5";
     Check(read().Marks.Single().Board.Current==null,"Conflicting counter keeps only target levels");
     paint();using(var g=Graphics.FromImage(bmp))g.FillRectangle(Brushes.Black,940,320,69,69);
     Check(read().Marks.Single().Board.Current==null,"Obscured node suppresses spending and refunds");
     bought[4]=4;paint();counter.Text="O";
     Check(read().Marks[0].Board.Refund==6,"Recover points when the remaining balance is zero");
     Array.Clear(bought,0,8);paint();
     Check(read().Marks.Count==7,"Six targets on a fresh board");
     lines.Add(Line("x835 available",1526,1199));
     lines[4].Text="of 3I upgrade points remaining";
     Check(read().Balance==-1,"Unreadable board must not store conflicting currency");
     lines.RemoveAt(4);
     Check(read().Mode.StartsWith("Upgrades")&&read().Marks.Count==0&&read().Balance==-1,"No result or currency updates during menu transitions");
     log("Dashboard distribution, partial progress, earlier-level refunds, clear row and obscured nodes");
   }
 }
}
}
