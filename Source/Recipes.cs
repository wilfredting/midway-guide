using System;
using System.Collections.Generic;
using System.Linq;

namespace Midway {
public partial class Desk {
 // Browsing never simulates buying a part. Keep the original tab and page.
 readonly Stack<string> recipes=new Stack<string>();
 internal string RecipeItem{get{return recipes.Count==0?null:recipes.Peek();}}
 bool HasParts(string id){
    return RecipePaths.Craftable(id,(preview??R).Hero);
 }
 IEnumerable<string> RecipeList(){
    return DB.Data.Guides.Products.Where(HasParts).OrderBy(RecipePaths.Label);
 }
 void FindRecipe(){
    OpenMenu(RecipeList(),RecipePaths.Label,id=>{recipes.Clear();recipes.Push(id);});
 }
 void OpenRecipe(string id){
    if(HasParts(id)&&id!=RecipeItem)recipes.Push(id);
 }
 void RecipePage(Run run){
    string id=RecipeItem;
    if(!HasParts(id)){recipes.Clear();Invalidate();return;}
    var parts=RecipePaths.Best(id,run.Owned,run.Hero).GroupBy(x=>x).ToArray();
    Button("‹  Back",49,344,86,34,()=>recipes.Pop());
    Tag("ITEM COMPONENTS",151,350,250,mint);
    Button("Find item",622,344,129,34,FindRecipe,true);
    ImageAt(id,51,392,61,46,6);
    T(RecipePaths.Label(id),126,387,393,33,21,white,true);
    int list=DB.Cost(id),left=BuildPlan.Remaining(run,id);
    T(list>0?"List price   "+list.ToString("N0")+" gold":"Check price in shop",127,419,362,22,13,sub);
    bool held=run.Owned.Contains(id);
    T(held?"Owned":left>0?"Est. "+left.ToString("N0")+" gold left":"Check recipe",488,394,261,36,17,held?mint:gold,true,2);
    int y=454;
    foreach(var group in parts){
       string part=group.Key;
       int need=group.Count(),have=Math.Min(need,run.Owned.Count(t=>t==part)),cost=DB.Cost(part);
       bool ready=have==need;
       Box(48,y,704,41,ready?Ink.C("183A38"):bg,6);
       ImageAt(part,58,y+6,39,29,4);
       T(RecipePaths.Label(part)+(need>1?"  × "+need:""),111,y,275,41,14,white,true);
       T(ready?"Owned":have>0?have+" of "+need+" owned":"Missing",390,y,115,41,13,ready?mint:sub,true);
       T(cost>0?cost.ToString("N0")+(need>1?" each":" gold"):"Check price",504,y,131,41,13,gold,false,2);
       if(HasParts(part))Button("Parts  ›",656,y+5,86,31,()=>OpenRecipe(part));
       y+=46;
    }
    string recipe;
    int fee=DB.Recipe.TryGetValue(id,out recipe)?DB.Cost(recipe):-1;
    bool listed=parts.Any(p=>p.Key.StartsWith("item_recipe_"));
    T(fee>0?"Recipe   "+fee.ToString("N0")+" gold":listed?"Recipe included above":fee==0?"No recipe fee":"Check the recipe fee in the shop",54,y,414,30,14,white,true);
    var next=RecipeList().Intersect(RecipePaths.Parents(id)).ToArray();
    if(next.Length>0)Button(next.Length==1?"Builds into "+RecipePaths.Label(next[0]):"Builds into  ·  "+next.Length+" items",450,y,300,31,
       ()=>{if(next.Length==1)OpenRecipe(next[0]);else OpenMenu(next,RecipePaths.Label,OpenRecipe);});
    T("Estimates use direct parts you own. Discounts and augments can change the shop total.",53,684,693,29,13,sub);
 }
}
}
