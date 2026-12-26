using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
// A panel click works backwards from the selected gear, unlike the hover
// diagram which follows a component into every possible upgrade.
internal sealed class PanelRecipe {
 internal sealed class Row {
    internal RecipeDiagram.Step Step;
    internal bool[] Have;
    internal bool Owned;
 }
 internal readonly string Id;
 internal readonly List<Row> Steps=new List<Row>();
 internal PanelRecipe(string id,IEnumerable<string> inventory,string hero,Vision.ShopScan shop=null){
    Id=id;
    var bag=inventory.ToList();
    Expand(id,bag.Remove(id),bag,hero,shop,new HashSet<string>());
 }
 void Expand(string id,bool owned,List<string> bag,string hero,Vision.ShopScan shop,HashSet<string> path){
    if(!path.Add(id))return;
    // Show how a finished part was made, but leave loose components for
    // unfinished branches. Each actual copy can satisfy only one input.
    if(owned)bag=new List<string>();
    var inputs=RecipePaths.Best(id,bag,hero,shop);
    if(inputs.Length>0){
       var have=inputs.Select(bag.Remove).ToArray();
       for(int i=0;i<inputs.Length;i++)
          Expand(inputs[i],have[i],bag,hero,shop,path);
       Steps.Add(new Row{Step=new RecipeDiagram.Step(id,inputs,null),Have=have,Owned=owned});
    }
    path.Remove(id);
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
 const int PanelStepHeight=31;
 static void PanelPart(Graphics g,string id,int price,bool have,float x,float y,float tile,float s){
    Box(g,x,y,tile,25*s,Bg,3*s,have?Mint:Line,1.3f*s);
    RecipeIcon(g,id,price,x+s,y+s,tile-2*s,s);
    // Dagon and Necronomicon reuse the same artwork for several levels.
    if(DB.Names.ContainsKey(id+"L")||DB.Names.ContainsKey(id+"_2L")){
       string level=DB.Names.ContainsKey(id+"L")?id.Substring(id.LastIndexOf('_')+1):"1";
       Box(g,x,y,11*s,12*s,Bg,2*s);
       Text(g,level,x,y,11*s,12*s,9*s,Paper,true,1);
    }
    if(have){
       Box(g,x+tile-10*s,y+15*s,12*s,12*s,Bg,6*s);
       Text(g,"✓",x+tile-11*s,y+14*s,14*s,14*s,10*s,Mint,true,1,"Segoe UI Symbol");
    }
 }
 static void DrawPanelRecipe(Graphics g,PanelRecipe recipe,float left,float top,float width,float height,float s){
    Box(g,left,top,width,height-6*s,Layer,4*s);

    if(recipe.Steps.Count==0){
       Text(g,"No crafting recipe",left+5*s,top+4*s,width-10*s,24*s,11*s,Dim);
       return;
    }
    // Align each result in the same column, including both branches of
    // recipes like Phase Boots + Armlet → Sabatons of Mordiggian.
    int widest=recipe.Steps.Max(row=>row.Step.Inputs.Length+(row.Step.Fee>0?1:0));
    float gap=Math.Min(Gap*s,width/(widest*4)),arrow=Arrow*s;
    float tile=Math.Min(34*s,(width-10*s-(widest-1)*gap-arrow)/(widest+1));
    float result=left+(width+(widest-1)*(tile+gap)+arrow)/2;
    float y=top+4*s;
    foreach(var row in recipe.Steps){
       var step=row.Step;
       int count=step.Inputs.Length+(step.Fee>0?1:0);
       float x=result-arrow-count*tile-(count-1)*gap;
       for(int i=0;i<count;i++,x+=tile+gap){
          bool fee=i==step.Inputs.Length;
          if(i!=0)Text(g,"+",x-gap-2*s,y,gap+4*s,25*s,13*s,Dim,true,1);
          PanelPart(g,fee?"recipe":step.Inputs[i],fee?step.Fee:0,!fee&&row.Have[i],x,y,tile,s);
       }
       Text(g,"→",result-arrow-2*s,y,arrow+4*s,25*s,16*s,Paper,true,1,"Segoe UI Symbol");
       PanelPart(g,step.Output,0,row.Owned,result,y,tile,s);
       y+=PanelStepHeight*s;
    }
 }
 static void DrawBackstage(Graphics g,Mark mark,Size view,float s){
    s=Math.Min(s,view.Height/860f);
    var p=mark.Panel;var recipe=mark.Parts;
    bool narrow=recipe!=null&&recipe.Narrow;
    float inset=(narrow?6:10)*s,x=inset,w=Math.Min((narrow?202:282)*s,view.Width*.15f);
    // In a four-column shop the first component starts 729 units left
    // of center. Leave the gutter beside it clear for its upgrade icons.
    if(narrow)w=Math.Min(w,Math.Max(160*s,view.Width/2f-780*view.Height/1080f-x));
    float left=x+inset,inside=w-2*inset;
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
    var items=mark.Items;
    var build=items==null?null:items.Recipe;
    var gear=p.Loadout.EndgameItems;
    bool open=items!=null&&items.Open;
    float gap=(narrow?3:7)*s,step=(inside+gap)/gear.Length;
    float tile=step-gap,gearHeight=tile*.72f;
    float focusHeight=mark.HideFocus?0:40*s;
    float recipeHeight=build==null?0:(9+Math.Max(1,build.Steps.Count)*PanelStepHeight)*s;
    bool pinned=build!=null&&p.Loadout.Pins[items.Slot]!=null;
    string title=build==null?"":RecipePaths.Label(build.Id);
    float titleWidth=inside-(pinned?91:51)*s;
    bool stacked=build!=null&&g.MeasureString(title,Face(12*s,true)).Width>titleWidth;
    float titleHeight=(stacked?40:23)*s;
    float extra=build==null?0:titleHeight+recipeHeight+57*s;
    // Anchor the six across recipe changes. Leave room above the minimap
    // for the longest recipe, or six rows of search results.
    float y=Math.Max(8*s,view.Height*.778f-712*s);
    float fixedHeight=95*s+gearHeight+focusHeight+extra;
    int wishes=items!=null&&items.HideWishlist?0:p.Wishlist.Length;
    int targets=items!=null&&items.HideAugments?0:p.AugmentTargets.Length;
    float lines=rows.Count+1.5f*wishes+targets;
    float lineH=Math.Min(22*s,(view.Height*.778f-y-fixedHeight-105*s)/Math.Max(1,lines));
    int results=open?Math.Min(PanelItems.PageSize,items.Options.Length):0;
    bool onlyBoots=open&&items.Slot==ItemPins.BootsSlot&&items.Query==""&&!items.Options.Any(o=>o.Enabled);
    float lower=open?(Math.Max(1,results)*27+13+(onlyBoots?23:0))*s:105*s+lines*lineH;
    Box(g,x,y,w,fixedHeight+lower,Bg,8*s,Line,1.2f*s);
    Text(g,p.Boss.ToUpperInvariant(),left,y+6*s,inside-64*s,16*s,10*s,Mint,true);
    Text(g,narrow?mark.Title.Replace(" + ","+"):mark.Title,left,y+6*s,inside,16*s,9*s,Faint,true,2);
    Text(g,p.Direction,left,y+24*s,inside,22*s,16*s,Paper,true);
    Text(g,p.Reason,left,y+46*s,inside,17*s,10.5f*s,Dim);
    if(!mark.HideFocus){
       Text(g,p.Focus,left,y+65*s,inside,19*s,13*s,Paper,true);
       Text(g,p.Budget,left,y+85*s,inside,17*s,11*s,Gold);
    }
    y+=65*s+focusHeight;
    Text(g,"FINAL ITEMS",left,y,inside,21*s,10*s,Mint,true);
    if(items!=null){
       items.ResetAll=p.Loadout.Pins.Any?PanelButton(g,"Reset all",left+inside,y,57*s,s):Rectangle.Empty;
       items.Pin=items.Search=items.Wishlist=items.Augments=Rectangle.Empty;
       items.Rows=new Rectangle[results];
    }
    y+=24*s;
    for(int i=0;i<gear.Length;i++){
       var id=gear[i];
       float at=left+i*step;
       bool selected=items!=null&&items.Slot==i;
       if(items!=null)items.Tiles[i]=Rectangle.Round(new RectangleF(at,y,tile,gearHeight));
       Box(g,at,y,tile,gearHeight,Layer,3*s,selected?Paper:p.Owned.Contains(id)?Mint:Line,selected?2*s:s);
       PanelIcon(g,id,at+s,y+s,tile-2*s,gearHeight-2*s,s);
       if(p.Loadout.Pins[i]!=null)DrawPin(g,at+tile-8*s,y-4*s,s);
       if(selected)Box(g,at+2*s,y+gearHeight+s,tile-4*s,2*s,Mint,s);
    }
    y+=gearHeight+6*s;
    if(build!=null){
       float at=y+titleHeight-22*s;
       Text(g,title,left,y,stacked?inside:titleWidth,21*s,12*s,Paper,true);
       if(pinned)Text(g,"Pinned",stacked?left:left+inside-90*s,at,43*s,21*s,10*s,C("81C8FF"),true);
       items.Pin=PanelButton(g,pinned?"Reset":"Pin",left+inside,at,46*s,s);
       y+=titleHeight;
       DrawPanelRecipe(g,build,left,y,inside,recipeHeight,s);
       y+=recipeHeight;
       DrawItemSearch(g,items,left,y,inside,s,narrow,onlyBoots);
       if(open)return;
       y+=57*s;
    }
    Text(g,p.Escape,left,y,inside,20*s,(narrow?10:11)*s,Dim);
    y+=23*s;
    foreach(var row in rows){
       float size=Math.Min((narrow?10.5f:11.5f)*s,lineH*.8f);
       if(g.MeasureString(row.Item1,Face(size,row.Item3)).Width>inside)size*=.87f;
       Text(g,row.Item1,left,y,inside,lineH,size,row.Item2,row.Item3);
       y+=lineH;
    }
    if(items!=null){
       items.Wishlist=PanelSection(g,"WISHLIST",items.HideWishlist,left,y,inside,s);
       y+=26*s;
       foreach(string id in p.Wishlist.Take(wishes)){
          PanelTarget(g,Vision.RelicPrefix+id,DB.Name(id),p.KeySouvenirs.Contains(id),left,y,inside,1.5f*lineH,s,SouvenirRoles.For(id));
          y+=1.5f*lineH;
       }
       items.Augments=PanelSection(g,"AUGMENT TARGETS",items.HideAugments,left,y,inside,s);
       y+=26*s;
       foreach(string id in p.AugmentTargets.Take(targets)){
          PanelTarget(g,p.AugmentIcon(id),Coach.AugName(id,p.Hero),p.KeyAugments.Contains(id),left,y,inside,lineH,s);
          y+=lineH;
       }
    }
    string hint=recipe!=null&&recipe.Cycle?"Ctrl + Alt + F5 cycles recipes":"Click an item to pin or inspect";
    Text(g,hint,left,y+4*s,inside,18*s,10*s,Faint,true);
 }
}
}
