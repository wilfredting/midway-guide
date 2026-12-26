using System;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Ink {
 static Rectangle PanelRow(float x,float y,float width,float height){
    // Adjacent rows must share the very same pixel boundary after scaling.
    return Rectangle.FromLTRB((int)Math.Round(x),(int)Math.Round(y),(int)Math.Round(x+width),(int)Math.Round(y+height));
 }
 static Rectangle PanelButton(Graphics g,string label,float right,float y,float width,float s){
    Box(g,right-width,y,width,19*s,Raised,4*s,Line,s);
    Text(g,label,right-width,y,width,19*s,10*s,Paper,true,1);
    return Rectangle.Round(new RectangleF(right-width,y,width,19*s));
 }
 static Rectangle PanelSection(Graphics g,string name,bool closed,float x,float y,float width,float s){
    Box(g,x,y+2*s,width,22*s,Layer,3*s);
    Text(g,name,x+5*s,y,width-20*s,26*s,10*s,Mint,true);
    Text(g,closed?"+":"−",x,y,width-5*s,26*s,13*s,Mint,true,2);
    return PanelRow(x,y,width,26*s);
 }
 static void PanelIcon(Graphics g,string id,float x,float y,float w,float h,float s){
    Bitmap img;
    if(Art.Icons.TryGetValue(id,out img))g.DrawImage(img,x,y,w,h);
    else{
       Box(g,x,y,w,h,Raised,2*s);
       var initials=string.Concat(DB.Name(id).Split(' ').Where(t=>t.Length>0).Take(2).Select(t=>t[0]));
       Text(g,initials,x,y,w,h,9*s,Dim,true,1);
    }
 }
 internal static void DrawPin(Graphics g,float x,float y,float s){
    Box(g,x-s,y-s,14*s,14*s,C("81C8FF"),7*s,Bg,s);
    var state=g.Save();
    g.TranslateTransform(x+6*s,y+6*s);g.ScaleTransform(s,s);g.RotateTransform(36);
    using(var brush=new SolidBrush(Bg)){
       g.FillRectangle(brush,-3,-4,6,1.5f);
       g.FillPolygon(brush,new[]{new PointF(-2,-3),new PointF(2,-3),new PointF(2,0),
          new PointF(4,2),new PointF(-4,2),new PointF(-2,0)});
       g.FillRectangle(brush,-.75f,1,1.5f,4.5f);
    }
    g.Restore(state);
 }
 static void PanelTarget(Graphics g,string icon,string name,bool key,float x,float y,float width,float h,float s,SouvenirRoles roles=null){
    float side=Math.Min((roles==null?17:23)*s,h-2*s);
    PanelIcon(g,icon,x+2*s,y+(h-side)/2,side,side,s);
    float space=width-side-(key?24:9)*s;
    float title=roles==null?h:h*.53f;
    float size=Math.Min(11.5f*s,title*.78f);
    if(g.MeasureString(name,Face(size,key)).Width>space)size=Math.Min(size,10*s);
    Text(g,name,x+side+7*s,y,space,title,size,key?Gold:Paper,key);
    if(roles!=null){
       float font=Math.Min(10.5f*s,(h-title)*.78f);
       string label=g.MeasureString(roles.Full,Face(font)).Width<=space?roles.Full:roles.Compact;
       Text(g,label,x+side+7*s,y+title-s,space,h-title,font,C("81C8FF"));
    }
    if(key)Text(g,"★",x+width-16*s,y,16*s,h,12*s,Gold,true,1,"Segoe UI Symbol");
 }
 static void DrawItemSearch(Graphics g,PanelItems items,float x,float y,float width,float s,bool narrow,bool onlyBoots){
    Text(g,"REPLACE WITH",x,y,width,17*s,10*s,Mint,true);
    if(!narrow)Text(g,"Pins this slot for the run",x,y,width,17*s,10*s,Dim,false,2);
    y+=19*s;
    items.Search=Rectangle.Round(new RectangleF(x,y,width,29*s));
    Box(g,x,y,width,29*s,Layer,4*s,items.Editing?Mint:Line,1.2f*s);
    string hint=items.Slot==ItemPins.BootsSlot?"Search boots…":items.Slot==ItemPins.EscapeSlot?"Search escape items…":"Search items…";
    string query=items.Query;
    if(items.Editing){
       while(query.Length>0&&g.MeasureString(query,Face(12*s)).Width>width-34*s)query=query.Substring(1);
       float cursor=x+7*s+(query.Length==0?0:g.MeasureString(query,Face(12*s)).Width);
       Box(g,cursor,y+7*s,s,15*s,Mint);
    }
    Text(g,query==""?hint:query,x+9*s,y,width-29*s,29*s,12*s,query==""?Dim:Paper);
    Text(g,items.Open?"▴":"▾",x+width-22*s,y,20*s,28*s,14*s,Paper,false,1,"Segoe UI Symbol");
    if(!items.Open)return;
    y+=33*s;
    if(onlyBoots){
       Text(g,"Only one pair for this hero",x,y,width,23*s,10*s,Dim,true,1);
       y+=23*s;
    }
    if(items.Options.Length==0)Text(g,"No matching items",x,y,width,27*s,11*s,Dim,false,1);
    for(int i=0;i<items.Rows.Length;i++){
       int index=items.First+i;
       var o=items.Options[index];
       float top=y+i*27*s;
       var row=PanelRow(x,top,width,27*s);
       items.Rows[i]=row;
       Box(g,x,top,width,27*s,index==items.Cursor?Raised:Layer,2*s);
       if(index==items.Cursor)Box(g,x,top+2*s,2*s,23*s,Mint,s);
       PanelIcon(g,o.Id,x+5*s,top+5*s,23*s,17*s,s);
       float badge=(o.Enabled?20:o.Status=="IN PLAN"?49:73)*s;
       float space=width-40*s-(narrow&&!o.Enabled?0:badge);
       Text(g,RecipePaths.Label(o.Id),x+32*s,top,space,(narrow&&!o.Enabled?14:27)*s,
          (narrow?10.5f:11.5f)*s,o.Enabled?Paper:Dim,o.Enabled);
       Color color=o.Grade=="S"?Gold:o.Grade=="A"?Mint:o.Grade=="B"?C("81C8FF"):o.Grade=="D"?Red:Dim;
       bool stacked=narrow&&!o.Enabled;
       Text(g,o.Grade??o.Status,x+width-badge-6*s,top+(stacked?13:0)*s,badge,(stacked?13:27)*s,
          (o.Enabled?13:9)*s,color,true,2);
    }
    if(items.Options.Length>items.Rows.Length){
       float unit=27*s*items.Rows.Length/items.Options.Length;
       Box(g,x+width-3*s,y+unit*items.First,2*s,unit*items.Rows.Length,Faint,s);
    }
 }
}
}
