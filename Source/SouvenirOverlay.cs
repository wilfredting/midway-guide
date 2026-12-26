using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
// One visible offer. The wishlist and recommendations never create a label.
internal sealed class SouvenirLabel {
 internal readonly SouvenirEvidence Evidence;
 internal readonly SouvenirRoles Roles;
 internal readonly string DoorDelta,Picked,Warning;
 internal readonly Rectangle Popup,ShopRows;
 internal readonly bool Paid;
 internal readonly List<string> Details=new List<string>();
 internal SouvenirLabel(Coach coach,string id,Reading read,Vision.Shelf offer){
    Evidence=new SouvenirEvidence(coach,id);
    Roles=SouvenirRoles.For(id);
    Paid=offer!=null;
    if(read.Popup!=null)Popup=read.Popup.Box;
    if(Paid)ShopRows=read.Shop.Specials.Select(t=>t.Area).Where(b=>!b.IsEmpty)
       .DefaultIfEmpty(offer.Icon).Aggregate(Rectangle.Union);
    bool hover=read.HoverItem==id&&(!Paid||read.HoverSlot==null||read.HoverSlot==offer);
    bool door=read.DoorPrize&&!Paid;
    var opening=new SouvenirEvidence.Rate();
    if(hover){
       Details.Add(Roles.Full);
       Details.Add("Tier 4+ · End "+Evidence.Overall.Replace("%"," pp"));
    }
    if(door){
       var row=coach.DoorPrizes.FirstOrDefault(t=>t.option==id);
       int n=row==null?0:row.picked;
       opening=new SouvenirEvidence.Rate(row,coach.S.wr,n);
       DoorDelta=opening.Value;
       if(n>0&&row.offered>0)Picked=Math.Round(100*row.pick_rate)+"% picked";
       if(hover){
          Details.Add("Door "+opening.Text.Replace("%"," pp")+(Picked==null?"":" · "+Picked));
          if(row!=null&&row.offered>0)Details.Add(n.ToString("N0")+" picks in "+row.offered.ToString("N0")+" offers");
          string starter=coach.Strategy.StarterNote(id);
          if(starter!=null)Details.Add(starter);
       }
    }
    Warning=Evidence.End.Known||opening.Known?
       SouvenirEvidence.Rate.Limits(Evidence.End.Limited||opening.Limited).TrimStart(' ','·'):"";
    if(!hover)return;
    if(Paid)Details.Add("Bought · "+Evidence.Purchase);
    if(!door||coach.R.Relics.Count>0)Details.Add(Evidence.Fit);
    string pair=CombinationResults.Compare(coach.R,id);
    if(pair==null)return;
    Details.Add(pair);
    Details.AddRange(CombinationResults.Caption.Split('\n'));
 }
}

public static partial class Ink {
 // The blank strip below a shop title ends above the gold quote. Reward
 // cards have a wider empty space on either side of the circular medal.
 internal static RectangleF SouvenirBox(SouvenirLabel label,Rectangle icon,float s){
    float middle=icon.Top+icon.Height/2f;
    if(label.Paid)return new RectangleF(icon.Right+7*s,middle+9*s,175*s,19*s);
    int height=label.DoorDelta==null?59:label.Picked==null?51:65;
    if(label.Warning.Length>0)height+=15;
    return new RectangleF(icon.Right+12*s,middle-height*s/2,Math.Min(94*s,icon.Width*1.65f),height*s);
 }
 static void DrawSouvenir(Graphics g,Mark mark,Rectangle icon,List<RectangleF> used,Size view,float s){
    var label=mark.Souvenir;var e=label.Evidence;
    var box=SouvenirBox(label,icon,s);
    var popup=label.Popup;popup.Offset(icon.X-mark.Box.X,icon.Y-mark.Box.Y);
    var bounds=new RectangleF(0,0,view.Width,view.Height);
    Func<RectangleF,bool> clear=b=>bounds.Contains(b)&&!b.IntersectsWith(popup)&&!used.Any(b.IntersectsWith);
    if(!clear(box)&&!label.Paid)box.X=icon.Left-12*s-box.Width;
    if(!clear(box))return;
    used.Add(box);
    string end=e.End.Value;
    Color tint=end.StartsWith("+")?Mint:end.StartsWith("-")?Red:Paper;
    Box(g,box.X,box.Y,box.Width,box.Height,Bg,5*s,mark.Gold?Gold:Line,s);
    float x=box.X+3*s,y=box.Y+2*s,w=box.Width-6*s;
    Action<string,float,float,float,float,float,Color,bool> cell=(text,left,top,width,height,size,color,bold)=>{
       float font=size*s;
       float measured=g.MeasureString(text,Face(font,bold)).Width;
       if(measured>width)font=Math.Max(7,(float)Math.Floor(2*font*width/measured)/2);
       Text(g,text,left,top,width,height*s,font,color,bold,1);
    };
    if(label.Paid){
       // There is a second clear strip above the native shop title.
       var role=new RectangleF(box.Left,box.Top-36*s,box.Width,17*s);
       if(clear(role)){
          used.Add(role);
          Box(g,role.X,role.Y,role.Width,role.Height,Bg,4*s,Line,s);
          cell(label.Roles.Full,x,role.Y,w,17,11,C("81C8FF"),true);
       }
       float number=59*s;
       cell(end,x,box.Y,number,19,13,tint,true);
       cell(e.Rating+(label.Warning.Length>0?" · "+label.Warning:""),x+number,box.Y,w-number,19,12,Dim,false);
    }else{
       cell(label.Roles.Compact,x,y,w,15,11,C("81C8FF"),true);
       y+=15*s;
       if(label.DoorDelta!=null){
          cell("End "+end,x,y,w,16,12,tint,true);
          cell("Door "+label.DoorDelta,x,y+16*s,w,16,12,Paper,true);
          if(label.Picked!=null)cell(label.Picked,x,y+32*s,w,14,11,Dim,false);
       }else{
          cell(end,x,y,w,23,16,tint,true);
          cell(e.Rating,x,y+23*s,w,17,12,Dim,false);
       }
       if(label.Warning.Length>0)cell(label.Warning,x,box.Bottom-17*s,w,15,11,Gold,false);
    }
    if(label.Details.Count==0)return;
    // Float above the reward banner or beside the hovered shop row.
    // In a wide shop the open space is below the limited offers.
    var rows=label.ShopRows;rows.Offset(icon.X-mark.Box.X,icon.Y-mark.Box.Y);
    float line=17,header=29;
    var detail=new RectangleF(rows.Right+6*s,icon.Top,282*s,(header+line*label.Details.Count)*s);
    if(!label.Paid){
       detail.X=Math.Max(4*s,Math.Min(view.Width-detail.Width-4*s,icon.Left+(icon.Width-detail.Width)/2));
       detail.Y=icon.Top-12*s-detail.Height;
       foreach(var r in used.OrderByDescending(r=>r.Top))
          if(detail.IntersectsWith(r))detail.Y=r.Top-detail.Height-5*s;
    }else if(!clear(detail)){
       detail.X=rows.Left;
       detail.Y=rows.Bottom+4*s;
       detail.Width=rows.Width;
       float bottom=used.Where(r=>r.Top>=detail.Y&&r.Right>detail.Left&&r.Left<detail.Right)
          .Select(r=>r.Top-4*s).DefaultIfEmpty(view.Height*.66f).Min();
       header=24;
       line=Math.Min(line,((Math.Min(bottom,view.Height*.66f)-detail.Y)/s-header)/label.Details.Count);
       if(line<13)return;
       detail.Height=(header+line*label.Details.Count)*s;
    }
    if(!clear(detail))return;
    used.Add(detail);
    Box(g,detail.X,detail.Y,detail.Width,detail.Height,Bg,6*s,Line,s);
    cell(DB.Name(mark.ItemId),detail.X+6*s,detail.Y+2*s,detail.Width-12*s,21,14,mark.Gold?Gold:Paper,true);
    for(int i=0;i<label.Details.Count;i++)
       cell(label.Details[i],detail.X+5*s,detail.Y+(header-5+line*i)*s,detail.Width-10*s,line,Math.Min(12,line*.8f),i<2?Paper:Dim,false);
 }
}
}
