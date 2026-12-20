using System;
using System.Drawing;
namespace Midway {
public static partial class Ink {
 static void DrawUpgradePlan(Graphics g,UpgradePlan plan,Size view,int dx,int dy){
   // One line per board row. Keep the grid, point counter and refund controls visible.
   float scale=view.Height/1440f;
   float left=view.Width/2f+425*scale+dx;
   float xScale=Math.Min(scale,(view.Width-left-10)/460f);
   if(xScale<=0)return;
   var state=g.Save();
   try{
     g.TranslateTransform(left,dy);g.ScaleTransform(xScale,scale);
     Box(g,0,164,460,914,Bg,16,Line,2);
     Text(g,"Upgrade plan",22,176,250,42,27,Paper,true);
     Text(g,UpgradePlan.Points(plan.Total),267,176,170,42,21,Dim,true,2);
     var tone=plan.Refund>0?Gold:plan.Current==null?Dim:Mint;
     string status=plan.Advice;
     if(plan.Spare>0&&plan.Current!=null)status+="  ·  "+plan.Spare+" unspent";
     Text(g,status,22,216,422,34,19,tone,true);
     Box(g,0,262,460,44,Layer,0);
     Text(g,"ROW",22,262,164,44,16,Dim,true);
     Text(g,"NOW",193,262,71,44,16,Dim,true,1);
     Text(g,"TARGET",270,262,86,44,16,Paper,true,1);
     Text(g,"COST",365,262,76,44,16,Dim,true,1);
     for(int row=0;row<8;row++){
       int y=306+row*96,target=plan.Target[row],delta=plan.Change[row];
       int cost=Upgrades.RowCost(row,target);
       string now=plan.Current==null?"–":plan.Current[row].ToString();
       Color accent=delta>0?Mint:delta<0?Gold:target==0?Faint:Paper;
       if(delta!=0){
         Box(g,2,y+1,456,94,delta>0?C("102A2B"):C("2A241F"),0);
         Box(g,2,y+11,4,74,accent,2);
       }
       if(row>0)Box(g,18,y,424,1,Line,0);
       int top=y+(target==0&&delta==0?27:11);
       Text(g,Upgrades.Rows[row],22,top,171,40,22,accent,true);
       Text(g,now,193,top,71,40,21,Dim,false,1);
       Text(g,target.ToString(),270,top,86,40,24,accent,true,1);
       Text(g,cost.ToString(),365,top,76,40,21,Dim,false,1);
       string info=plan.Temporary[row]??Upgrades.Perk(row,target);
       if(delta<0)info=(target==0?"Clear row":"Return to level "+target)+"  ·  Refund "+UpgradePlan.Points(-delta);
       if(delta>0)info="Add "+UpgradePlan.Points(delta)+"  ·  "+info;
       if(info!="")Text(g,info,22,y+49,424,33,18,delta==0?Dim:accent);
     }
     if(plan.Cogs>=0&&plan.Current!=null){
       bool buy=plan.CanIncrease;
       Color accent=buy?Mint:Dim;
       Box(g,0,1090,460,92,Bg,14,buy?Mint:Line,2);
       string heading=buy?"INCREASE   ·   +1 point":"Save "+plan.Shortfall+" more Cogs";
       Text(g,heading,22,1097,420,38,22,accent,true);
       string detail=buy?plan.Price+" Cogs   ·   "+(plan.Cogs-plan.Price)+" left after purchase":
         plan.Price+" for the next point   +   "+UpgradePlan.Reserve+" in reserve";
       Text(g,detail,22,1133,420,36,18,Dim);
     }
   }finally{g.Restore(state);}
 }
}
}
