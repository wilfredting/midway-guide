using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;

namespace Midway {
public static partial class Ink {
 // One source icon, then each step's additional ingredients and result.
 const int Tile=30,Gap=12,Arrow=20,RowHeight=35,Pad=9;
 // Shared by the hover chart and the narrower, step-by-step panel.
 static void RecipeIcon(Graphics g,string id,int price,float x,float y,float width,float s){
    bool scroll=id=="recipe"||id.StartsWith("item_recipe_");
    Bitmap icon;
    if(Art.Icons.TryGetValue(scroll?"recipe":id,out icon))
       g.DrawImage(icon,x,y,width,23*s);
    else{
       var initials=string.Concat(DB.Name(id).Split(' ').Where(word=>word.Length>0).Take(3).Select(word=>word[0]));
       Text(g,initials,x,y,width,23*s,10*s,Paper,true,1);
    }
    if(!scroll)return;
    if(price<=0)price=DB.Cost(id);
    if(price>0){
       Box(g,x,y+12*s,width,12*s,Dark,s);
       Text(g,"~"+price,x-2*s,y+11*s,width+4*s,13*s,Math.Min(9*s,width*.31f),Gold,true,1);
    }
 }
 static int PathWidth(RecipeDiagram.Step[] path){
    return Tile+path.Sum(step=>(step.Inputs.Length-1+(step.Fee>0?1:0))*(Tile+Gap)+Arrow+Tile);
 }
 internal sealed class Chart {
    internal RectangleF Box;
    internal int Height;
    internal int[] Widths;
    internal float Scale;
 }
 // Try space directly above the item first. If occupied, slide along
 // the same row or to the next clear row, staying inside this zone.
 static IEnumerable<RectangleF> Positions(RectangleF box,RectangleF zone,List<RectangleF> avoid,float gap){
    yield return box;
    if(!avoid.Any(box.IntersectsWith))yield break;
    var rows=new HashSet<float>{box.Top,zone.Top,zone.Bottom-box.Height};
    foreach(var a in avoid){
       rows.Add(a.Bottom+gap);
       rows.Add(a.Top-gap-box.Height);
    }
    foreach(float y in rows){
       if(y<zone.Top||y+box.Height>zone.Bottom+.01f)continue;
       var row=new RectangleF(box.X,y,box.Width,box.Height);
       if(!avoid.Any(row.IntersectsWith)){yield return row;continue;}
       foreach(var a in avoid){
          if(a.Bottom<=y||a.Top>=row.Bottom)continue;
          float left=a.Left-gap-row.Width,right=a.Right+gap;
          if(left>=zone.Left&&left+row.Width<=zone.Right)yield return new RectangleF(left,y,row.Width,row.Height);
          if(right>=zone.Left&&right+row.Width<=zone.Right)yield return new RectangleF(right,y,row.Width,row.Height);
       }
    }
 }
 internal static Chart Arrange(RecipeDiagram chart,Size view,float scale,List<RectangleF> avoid,bool warning){
    if(chart.Paths.Count==0)return null;
    var tip=chart.Popup;
    if(chart.Offers.Length>0){
       avoid=avoid.Concat(chart.Offers).ToList();
       // The Backstage heading and the player-view controls sit above the shop.
       avoid.Add(new RectangleF(view.Width/2-160*scale,0,320*scale,86*scale));
       avoid.Add(new RectangleF(view.Width-272*scale,0,272*scale,338*scale));
    }
    // Keep the wallet, reroll button, inventory and the plan panel readable.
    var area=RectangleF.FromLTRB(view.Width*.16f,8*scale,view.Width-8*scale,view.Height*.795f);
    Chart best=null;float score=float.MinValue;
    float gap=6*scale;
    var zones=new[]{
       RectangleF.FromLTRB(area.Left,area.Top,area.Right,tip.Top-gap),
       RectangleF.FromLTRB(area.Left,tip.Bottom+gap,area.Right,area.Bottom),
       RectangleF.FromLTRB(tip.Right+gap,area.Top,area.Right,area.Bottom),
       RectangleF.FromLTRB(area.Left,area.Top,tip.Left-gap,area.Bottom)
    };
    int n=chart.Paths.Count;
    for(int cols=1;cols<=Math.Min(4,n);cols++){
       int high=(n+cols-1)/cols;
       var widths=chart.Paths.Select((path,i)=>new{col=i/high,w=PathWidth(path)})
          .GroupBy(t=>t.col).Select(g=>g.Max(t=>t.w)).ToArray();
       int w=widths.Sum()+Pad*2*widths.Length,h=Pad*2+high*RowHeight+(warning?20:0);
       for(int i=0;i<zones.Length;i++){
          var z=RectangleF.Intersect(zones[i],area);
          float fit=Math.Min(scale,Math.Min(z.Width/w,z.Height/h));
          if(fit<=0)continue;
          // A slightly smaller chart can fit between the last offer and
          // the tooltip. Fall back to the sides or below for tall dialogs.
          for(float s=fit;s>0;s-=scale*.125f){
             float baseScore=s/scale-.015f*cols+(i==0?.36f:0);
             if(baseScore<=score)break;
             float middle=tip.Left+(tip.Width-w*s)/2;
             float x=i==3?z.Right-w*s:i==2?z.Left:Math.Max(z.Left,Math.Min(z.Right-w*s,middle));
             float y=i==0?z.Bottom-h*s:i==1?z.Top:Math.Max(z.Top,Math.Min(z.Bottom-h*s,tip.Top));
             foreach(var option in Positions(new RectangleF(x,y,w*s,h*s),z,avoid,gap)){
                float distance=Math.Abs(option.Y-y)/view.Height+Math.Abs(option.X-x)/view.Width;
                float rank=baseScore-distance*.2f;
                foreach(var a in avoid)if(option.IntersectsWith(a))rank-=.4f;
                if(rank<=score)continue;
                score=rank;best=new Chart{Box=option,Scale=s,Height=high,Widths=widths};
             }
             if(i!=0||s<=scale*.76f)break;
          }
       }
    }
    return best;
 }
 static void DrawRecipes(Graphics g,Mark mark,List<Mark> marks,List<RectangleF> used,Size view,float scale){
    var chart=mark.Diagram;
    string warning=mark.Parts==null?null:mark.Parts.Warning;
    var avoid=used.Concat(marks.Where(m=>!m.Box.IsEmpty).Select(m=>(RectangleF)m.Box)).ToList();
    var layout=Arrange(chart,view,scale,avoid,warning!=null);
    if(layout==null)return;
    var b=layout.Box;float s=layout.Scale;
    Box(g,b.X,b.Y,b.Width,b.Height,Bg,7*s,Line,1.3f*s);
    float left=b.Left+Pad*s,top=b.Top+Pad*s;
    if(warning!=null){
       Text(g,warning,left,top,b.Width-2*Pad*s,16*s,11*s,Red,true);
       top+=20*s;
    }
    for(int i=0;i<chart.Paths.Count;i++){
       if(i>0&&i%layout.Height==0){
          left+=(layout.Widths[i/layout.Height-1]+2*Pad)*s;
          using(var pen=new Pen(Line,s))g.DrawLine(pen,left-Pad*s,top,left-Pad*s,b.Bottom-Pad*s);
       }
       var path=chart.Paths[i];
       float x=left,y=top+(i%layout.Height)*RowHeight*s;
       // The shared background groups each intermediate recipe with its
       // result. The next plus sign combines that result with more parts.
       if(path.Length>1)
          Box(g,x-4*s,y+2*s,(PathWidth(path.Take(path.Length-1).ToArray())+8)*s,31*s,Raised,4*s);
       Action<string> op=sign=>{
          float width=(sign=="+"?Gap:Arrow)*s;
          Text(g,sign,x-2*s,y,width+4*s,RowHeight*s,(sign=="+"?12:16)*s,sign=="+"?Dim:Paper,true,1,"Segoe UI Symbol");
          x+=width;
       };
       Action<string,int> tile=(id,price)=>{
          bool star=chart.CoreParts.Contains(id),blue=chart.Blue(id);
          var color=blue?C("68B7FF"):star?Gold:id==chart.Id?Mint:Line;
          Box(g,x-s,y+5*s,(Tile+2)*s,25*s,Layer,3*s,color,(blue||star?2:1)*s);
          RecipeIcon(g,id,price,x,y+6*s,Tile*s,s);
          if(star){
             Box(g,x-5*s,y-s,12*s,12*s,Bg,6*s);
             Text(g,"★",x-7*s,y-4*s,16*s,16*s,12*s,Gold,true,1,"Segoe UI Symbol");
          }
          if(id==chart.Id)Box(g,x+7*s,y+31*s,16*s,2*s,Mint,s);
          x+=Tile*s;
       };
       tile(path[0].Inputs[0],0);
       foreach(var step in path){
          foreach(var part in step.Inputs.Skip(1)){op("+");tile(part,0);}
          if(step.Fee>0){op("+");tile("recipe",step.Fee);}
          op("→");tile(step.Output,0);
       }
    }
 }
}
}
