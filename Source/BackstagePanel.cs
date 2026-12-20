using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
// Ephemeral presentation data. Inspecting gear never changes a purchase,
// saved plan, wallet, or the evidence used by the following scan.
internal sealed class RecipePreview {
 internal sealed class Part {
    internal string Id;
    internal bool Have,Now;
    internal int Quote,Depth;
 }
 internal string Id;
 internal bool Inspect,Cycle,Narrow;
 string owner;
 internal int Price;
 internal string Warning;
 internal readonly List<Part> Rows=new List<Part>();
 internal static RecipePreview For(Reading read,string selected,bool cycle){
    var scan=read.OriginalShop??read.Shop;
    if(scan==null)return null;
    var goals=read.Backstage.BuildGoals;
    var first=read.Primary;
    string focus=goals.FirstOrDefault();
    var hover=read.HoverItem;
    string id=hover!=null&&!scan.Specials.Any(s=>s.Relic&&s.Id==hover)?hover:
       selected!=null&&goals.Contains(selected)?selected:focus;
    if(id==null)return null;
    var preview=new RecipePreview{Id=id,owner=read.State.Hero,Inspect=id!=focus||hover==id,Cycle=cycle&&goals.Length>0,Narrow=scan.WideGrid};
    var all=scan.Recipes.Where(t=>!t.Conflict).SelectMany(t=>new[]{t}.Concat(t.Parts))
       .Concat(scan.Singles).Concat(scan.Specials).ToList();
    var direct=all.Where(t=>t.Id==id&&!t.Conflict&&!t.Disabled&&t.Price>0).OrderBy(t=>t.Price).FirstOrDefault();
    if(read.HoverSlot!=null&&read.HoverSlot.Id==id)direct=read.HoverSlot;
    preview.Price=direct==null||direct.Conflict?0:direct.Price;
    var bag=Requirements.Inventory(read.State,scan);
    var loadout=read.Backstage.Loadout;
    var needs=new Requirements(loadout,read.State,scan);
    preview.Warning=needs.Conflict(id,bag);
    bag=needs.Available(id,bag);
    preview.Expand(id,bag,scan,all,first,new HashSet<string>(),0);
    return preview;
 }
 void Expand(string parent,List<string> bag,Vision.ShopScan scan,List<Vision.Shelf> offers,Mark first,HashSet<string> visited,int depth){
    if(!RecipePaths.InPool(parent,owner,scan)||!visited.Add(parent))return;
    foreach(var id in RecipePaths.Best(parent,bag,owner,scan)){
       var row=new Part{Id=id,Depth=depth,Have=bag.Remove(id)};
       var offer=offers.Where(t=>t.Id==id&&!t.Conflict&&!t.Disabled&&t.Price>0).OrderBy(t=>t.Price).FirstOrDefault();
       if(!row.Have){
          row.Now=first!=null&&first.ItemId==id&&first.PurchasePrice>0&&!Rows.Any(t=>t.Now);
          if(row.Now)row.Quote=first.PurchasePrice;
          else if(offer!=null)row.Quote=offer.Price;
          if(offer!=null)offers.Remove(offer);
       }
       Rows.Add(row);
       if(!row.Have)Expand(id,bag,scan,offers,first,visited,depth+1);
    }
    visited.Remove(parent);
 }
}

public static partial class Ink {
 static void DrawBackstage(Graphics g,Mark mark,Size view,float s){
    var p=mark.Panel;var recipe=mark.Parts;
    bool narrow=recipe!=null&&recipe.Narrow;
    float x=10*s,w=Math.Min((narrow?202:282)*s,view.Width*.15f);
    float left=x+10*s,inside=w-20*s;
    var rows=new List<Tuple<string,Color,bool>>();
    Action<string,Color,bool> line=(t,c,b)=>{
       var font=Face((narrow?10.5f:11.5f)*s,b);
       while(g.MeasureString(t,font).Width>inside){
          int at=t.LastIndexOf(' ');
          while(at>0&&g.MeasureString(t.Substring(0,at),font).Width>inside)at=t.LastIndexOf(' ',at-1);
          if(at<=0)break;
          rows.Add(Tuple.Create(t.Substring(0,at),c,b));
          t=t.Substring(at+1);
       }
       rows.Add(Tuple.Create(t,c,b));
    };
    Action<string> section=t=>line(t,Mint,true);
    if(p.Loadout.Change!=null){
       section(p.Loadout.Change);
       line(p.Loadout.Reason,Paper,false);
       if(p.Loadout.Lower.Length>0)line("Lower priority · "+p.Loadout.Lower,Dim,false);
    }
    if(mark.Notes!=null)foreach(string note in mark.Notes)
       line(note,note.StartsWith("★")?Gold:Paper,note.StartsWith("★"));
    if(p.Wishlist.Length>0){
       section(p.WishlistHeader);
       foreach(string id in p.Wishlist){
          bool key=p.KeySouvenirs.Contains(id);
          string name=(key?"★ ":"")+DB.Name(id),stats=p.WishlistRates[id];
          if(g.MeasureString(name+"   "+stats,Face((narrow?10.5f:11.5f)*s)).Width<=inside)
             line(name+"   "+stats,key?Gold:Paper,false);
          else{
             line(name,key?Gold:Paper,false);
             line(stats,Dim,false);
          }
       }
    }
    section("AUGMENT TARGETS");
    foreach(string id in p.AugmentTargets)line(Coach.AugName(id,p.Hero),Dim,false);
    float lineH=Math.Min(19*s,605*s/Math.Max(1,rows.Count));
    float height=188*s+lineH*rows.Count;
    float y=Math.Min(view.Height*.426f,view.Height*.778f-height);
    Box(g,x,y,w,height,Bg,8*s,Line,1.2f*s);
    Text(g,p.Boss.ToUpperInvariant(),left,y+6*s,inside-64*s,16*s,10*s,Mint,true);
    Text(g,mark.Title,left,y+6*s,inside,16*s,9*s,Faint,true,2);
    Text(g,p.Direction,left,y+24*s,inside,22*s,16*s,Paper,true);
    Text(g,p.Reason,left,y+46*s,inside,17*s,10.5f*s,Dim);
    Text(g,p.Focus,left,y+65*s,inside,19*s,13*s,Paper,true);
    Text(g,p.Budget,left,y+85*s,inside,17*s,11*s,Gold);
    float step=inside/8.3f;int i=0;
    foreach(var id in p.Loadout.EndgameItems.Concat(p.Loadout.Alternates)){
       float at=left+(i+(i>=6?.3f:0))*step;
       bool key=p.Loadout.CoreItems.Contains(id);
       Box(g,at,y+110*s,step-2*s,21*s,Layer,3*s,p.Owned.Contains(id)?Mint:key?Gold:Line,s);
       Bitmap img;
       if(Art.Icons.TryGetValue(id,out img))g.DrawImage(img,at+s,y+111*s,step-4*s,19*s);
       else Text(g,DB.Name(id).Substring(0,2),at,y+110*s,step-2*s,21*s,10*s,Dim,true,1);
       if(key)Text(g,"★",at-3*s,y+101*s,15*s,16*s,12*s,Gold,true,1,"Segoe UI Symbol");
       i++;
    }
    Text(g,p.Escape,left,y+134*s,inside,18*s,(narrow?10:11)*s,Dim);
    y+=156*s;
    foreach(var row in rows){
       float size=Math.Min((narrow?10.5f:11.5f)*s,lineH*.8f);
       if(g.MeasureString(row.Item1,Face(size,row.Item3)).Width>inside)size*=.87f;
       Text(g,row.Item1,left,y,inside,lineH,size,row.Item2,row.Item3);
       y+=lineH;
    }
    Text(g,recipe!=null&&recipe.Cycle?"Ctrl + Alt + F5  ·  Cycle goals":"★ Core",left,y+4*s,inside,18*s,10*s,Faint,true);
 }
}
}
