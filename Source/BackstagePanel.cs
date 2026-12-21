using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
// The icon row includes owned gear and alternatives that may be absent
// from the hotkey's list of uncompleted goals.
internal sealed class PanelItems {
 internal readonly string Hero;
 internal readonly string[] Ids;
 internal readonly Rectangle[] Tiles;
 readonly List<string> inventory;
 readonly Vision.ShopScan shop;
 internal RecipeDiagram.Step Recipe;
 internal bool[] Have;
 internal string Selected{get{return Recipe==null?null:Recipe.Output;}}
 internal static PanelItems Visible(IEnumerable<Mark> marks){
    return marks.Where(m=>!m.HideSide&&m.Panel!=null).Select(m=>m.Items).FirstOrDefault();
 }
 internal PanelItems(Reading read){
    var plan=read.Backstage.Loadout;
    Hero=read.Backstage.Hero;
    Ids=plan.EndgameItems.Concat(plan.Alternates).ToArray();
    Tiles=new Rectangle[Ids.Length];
    shop=read.OriginalShop??read.Shop;
    inventory=Requirements.Inventory(read.State,shop);
 }
 void Select(string id){
    Recipe=null;Have=null;
    if(id==null||!Ids.Contains(id))return;
    var bag=inventory.ToList();
    Recipe=new RecipeDiagram.Step(id,RecipePaths.Best(id,bag,Hero,shop),null);
    Have=Recipe.Inputs.Select(bag.Remove).ToArray();
 }
 internal void Restore(PanelItems previous){
    if(previous!=null&&previous.Hero==Hero)Select(previous.Selected);
 }
 internal bool Click(Point point){
    int index=Array.FindIndex(Tiles,box=>box.Contains(point));
    if(index<0)return false;
    Select(Ids[index]==Selected?null:Ids[index]);
    return true;
 }
}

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
 static void DrawPanelRecipe(Graphics g,PanelItems items,float left,float top,float width,float s){
    var recipe=items.Recipe;
    Box(g,left,top,width,52*s,Layer,4*s);
    Text(g,RecipePaths.Label(recipe.Output),left+5*s,top+1*s,width-10*s,17*s,11*s,Paper,true,1);
    if(recipe.Inputs.Length==0){
       Text(g,"No crafting recipe",left+5*s,top+20*s,width-10*s,24*s,11*s,Dim);
       return;
    }
    int count=recipe.Inputs.Length+(recipe.Fee>0?1:0);
    float gap=Math.Min(14*s,width/(count*4)),tile=Math.Min(34*s,(width-10*s-(count-1)*gap)/count);
    float x=left+(width-count*tile-(count-1)*gap)/2,y=top+21*s;
    for(int i=0;i<count;i++,x+=tile+gap){
       bool fee=i==recipe.Inputs.Length,have=!fee&&items.Have[i];
       var id=fee?"recipe":recipe.Inputs[i];
       bool scroll=fee||id.StartsWith("item_recipe_");
       if(i!=0)Text(g,"+",x-gap,y,gap,25*s,13*s,Dim,true,1);
       Box(g,x,y,tile,25*s,Bg,3*s,have?Mint:Line,1.3f*s);
       Bitmap icon;
       if(Art.Icons.TryGetValue(scroll?"recipe":id,out icon))
          g.DrawImage(icon,x+s,y+s,tile-2*s,23*s);
       else Text(g,DB.Name(id),x,y,tile,25*s,9*s,Paper,true,1);
       int price=fee?recipe.Fee:scroll?DB.Cost(id):0;
       if(price>0){
          Box(g,x,y+13*s,tile,12*s,Dark,s);
          Text(g,"~"+price,x-2*s,y+12*s,tile+4*s,13*s,Math.Min(9*s,tile*.29f),Gold,true,1);
       }
       if(have){
          Box(g,x+tile-10*s,y+15*s,12*s,12*s,Bg,6*s);
          Text(g,"✓",x+tile-11*s,y+14*s,14*s,14*s,10*s,Mint,true,1,"Segoe UI Symbol");
       }
    }
 }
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
       section("WISHLIST");
       foreach(string id in p.Wishlist){
          bool key=p.KeySouvenirs.Contains(id);
          line((key?"★ ":"")+DB.Name(id),key?Gold:Paper,false);
       }
    }
    section("AUGMENT TARGETS");
    foreach(string id in p.AugmentTargets)line(Coach.AugName(id,p.Hero),Dim,false);
    var items=mark.Items;
    // Reserve room below the icons so opening a recipe never moves the targets.
    float extra=items==null?0:58*s;
    float focusHeight=mark.HideFocus?0:40*s;
    float room=view.Height*.778f-158*s-focusHeight-extra;
    float lineH=Math.Min(19*s,Math.Min(605*s,room)/Math.Max(1,rows.Count));
    float height=148*s+focusHeight+lineH*rows.Count;
    float y=Math.Min(view.Height*.426f,view.Height*.778f-height-extra);
    if(items!=null&&items.Recipe!=null)height+=extra;
    Box(g,x,y,w,height,Bg,8*s,Line,1.2f*s);
    Text(g,p.Boss.ToUpperInvariant(),left,y+6*s,inside-64*s,16*s,10*s,Mint,true);
    Text(g,mark.Title,left,y+6*s,inside,16*s,9*s,Faint,true,2);
    Text(g,p.Direction,left,y+24*s,inside,22*s,16*s,Paper,true);
    Text(g,p.Reason,left,y+46*s,inside,17*s,10.5f*s,Dim);
    if(!mark.HideFocus){
       Text(g,p.Focus,left,y+65*s,inside,19*s,13*s,Paper,true);
       Text(g,p.Budget,left,y+85*s,inside,17*s,11*s,Gold);
    }
    float gearY=y+70*s+focusHeight;
    float step=inside/8.3f;int i=0;
    foreach(var id in items==null?p.Loadout.EndgameItems.Concat(p.Loadout.Alternates):items.Ids){
       float at=left+(i+(i>=6?.3f:0))*step;
       bool key=p.Loadout.CoreItems.Contains(id);
       bool selected=items!=null&&items.Selected==id;
       if(items!=null)items.Tiles[i]=Rectangle.Round(new RectangleF(at,gearY,step-2*s,21*s));
       Box(g,at,gearY,step-2*s,21*s,Layer,3*s,selected?Paper:p.Owned.Contains(id)?Mint:key?Gold:Line,selected?2*s:s);
       Bitmap img;
       if(Art.Icons.TryGetValue(id,out img))g.DrawImage(img,at+s,gearY+s,step-4*s,19*s);
       else Text(g,DB.Name(id).Substring(0,2),at,gearY,step-2*s,21*s,10*s,Dim,true,1);
       if(key)Text(g,"★",at-3*s,gearY-9*s,15*s,16*s,12*s,Gold,true,1,"Segoe UI Symbol");
       if(selected)Box(g,at+2*s,gearY+22*s,step-6*s,2*s,Mint,s);
       i++;
    }
    if(items!=null&&items.Recipe!=null){
       DrawPanelRecipe(g,items,left,gearY+27*s,inside,s);
       gearY+=extra;
    }
    Text(g,p.Escape,left,gearY+24*s,inside,18*s,(narrow?10:11)*s,Dim);
    y=gearY+46*s;
    foreach(var row in rows){
       float size=Math.Min((narrow?10.5f:11.5f)*s,lineH*.8f);
       if(g.MeasureString(row.Item1,Face(size,row.Item3)).Width>inside)size*=.87f;
       Text(g,row.Item1,left,y,inside,lineH,size,row.Item2,row.Item3);
       y+=lineH;
    }
    string hint=recipe!=null&&recipe.Cycle?"Click item  ·  Ctrl + Alt + F5 cycles":"Click an item for its recipe";
    Text(g,hint,left,y+4*s,inside,18*s,10*s,Faint,true);
 }
}
}
