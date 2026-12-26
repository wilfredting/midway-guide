using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Midway {
// Input belongs to the current shopping break. Only an explicit selection
// or reset reaches the run, and a fresh scan supplies its own inventory.
internal sealed class PanelItems {
 internal readonly Reading Read;
 internal readonly string Hero;
 internal readonly string[] Ids;
 internal readonly Rectangle[] Tiles;
 internal Rectangle Search,Pin,ResetAll,Wishlist,Augments;
 internal Rectangle[] Rows=new Rectangle[0];
 internal Rectangle[] HitBoxes{get{
    return Tiles.Concat(new[]{Search,Pin,ResetAll,Wishlist,Augments}).Concat(Rows).Where(r=>!r.IsEmpty).ToArray();
 }}
 readonly Vision.ShopScan shop;
 readonly EndgamePlan plan;
 internal PanelRecipe Recipe;
 internal string Selected{get{return Recipe==null?null:Recipe.Id;}}
 internal int Slot=-1;
 internal bool Editing,Open,HideWishlist,HideAugments;
 internal string Query="";
 internal ItemOption[] Options=new ItemOption[0];
 internal int Cursor=-1,First;
 internal const int PageSize=6;
 internal static PanelItems Visible(IEnumerable<Mark> marks){
    return marks.Where(m=>!m.HideSide&&m.Panel!=null).Select(m=>m.Items).FirstOrDefault();
 }
 internal PanelItems(Reading read){
    Read=read;
    plan=read.Backstage.Loadout;
    Hero=plan.Hero;Ids=plan.EndgameItems;
    Tiles=new Rectangle[Ids.Length];
    shop=read.OriginalShop??read.Shop;
 }
 void Select(int slot){
    Close();
    Slot=slot;
    Recipe=slot<0?null:new PanelRecipe(Ids[slot],Requirements.Inventory(Read.State,shop),Hero,shop);
 }
 internal void Restore(PanelItems previous){
    if(previous==null||previous.Hero!=Hero||previous.Read.State.Session!=Read.State.Session)return;
    HideWishlist=previous.HideWishlist;HideAugments=previous.HideAugments;
    if(previous.Slot<0||previous.Slot>=Ids.Length)return;
    Select(previous.Slot);
    if(!previous.Editing||previous.Selected!=Selected)return;
    Filter(previous.Query);
    Open=previous.Open;
    if(previous.Cursor>=0){
       string id=previous.Options[previous.Cursor].Id;
       int found=Array.FindIndex(Options,o=>o.Id==id&&o.Enabled);
       if(found>=0)Cursor=found;
    }
    Scroll(previous.First);
 }
 internal void Close(){
    Editing=Open=false;First=0;Cursor=-1;Query="";Rows=new Rectangle[0];
 }
 internal void Filter(string query){
    if(Slot<0)return;
    Editing=Open=true;Query=query;
    Options=plan.Options(Slot,query);
    Cursor=Array.FindIndex(Options,o=>o.Enabled);
    First=0;
 }
 internal void Scroll(int delta){
    First=Math.Max(0,Math.Min(First+delta,Options.Length-PageSize));
 }
 internal void Type(char c){
    if(Editing&&!Char.IsControl(c)&&Query.Length<48)Filter(Query+c);
 }
 internal void Key(Keys key){
    if(!Editing)return;
    if(key==Keys.Escape||key==Keys.Tab){Close();return;}
    if(key==Keys.Back){if(Query.Length>0)Filter(Query.Substring(0,Query.Length-1));return;}
    if(key==Keys.Delete){Filter("");return;}
    if(!Open){
       if(key==Keys.Down||key==Keys.Up)Filter(Query);
       return;
    }
    if(key==Keys.Enter){if(Cursor>=First&&Cursor<First+PageSize)Choose(Cursor);return;}
    int count=Options.TakeWhile(o=>o.Enabled).Count();
    if(count==0)return;
    int step=key==Keys.Up?-1:key==Keys.Down?1:key==Keys.PageUp?-PageSize:key==Keys.PageDown?PageSize:0;
    if(key==Keys.Home)Cursor=0;
    else if(key==Keys.End)Cursor=count-1;
    else if(step!=0)Cursor=Math.Max(0,Math.Min(count-1,Cursor+step));
    else return;
    First=Math.Min(Cursor,Math.Max(First,Cursor-PageSize+1));
 }
 void Refresh(){
    Close();
    Read.RefreshPlan();
 }
 void Choose(int index){
    if(index<Options.Length&&Options[index].Enabled&&plan.Choose(Read.State,Slot,Options[index].Id))Refresh();
 }
 internal bool Click(Point point){
    int index=Array.FindIndex(Tiles,box=>box.Contains(point));
    if(index>=0)Select(index==Slot?-1:index);
    else if(Pin.Contains(point)){
       if(plan.TogglePin(Read.State,Slot))Refresh();
    }else if(ResetAll.Contains(point)){
       Read.State.ResetItems();
       Refresh();
    }else if(Search.Contains(point)){
       if(Open)Open=false;else Filter(Query);
    }else if(Wishlist.Contains(point)){Close();HideWishlist=!HideWishlist;}
    else if(Augments.Contains(point)){Close();HideAugments=!HideAugments;}
    else if(Open&&(index=Array.FindIndex(Rows,box=>box.Contains(point)))>=0)Choose(First+index);
    else return false;
    return true;
 }
}
}
