using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;

namespace Midway {
// Each line is a complete path. The output of one step supplies the first
// ingredient of the next. Keep sibling paths even when they converge.
internal sealed class RecipeDiagram {
 internal sealed class Step {
    internal string Output;
    internal string[] Inputs;
    internal int Fee;
    internal Step(string id,string[] parts,string from){
       Output=id;
       var list=parts.ToList();
       if(from!=null&&list.Remove(from))list.Insert(0,from);
       Inputs=list.ToArray();
       string fee;
       if(DB.Recipe.TryGetValue(id,out fee)&&!list.Contains(fee))Fee=Math.Max(0,DB.Cost(fee));
    }
 }
 internal readonly string Id;
 readonly string hero;
 internal readonly Rectangle Popup;
 internal readonly HashSet<string> Goals,Core,CoreParts=new HashSet<string>(),GoalParts=new HashSet<string>();
 internal readonly List<Step[]> Paths=new List<Step[]>();
 internal IEnumerable<Step> Rows{get{return Paths.SelectMany(p=>p);}}
 internal RecipeDiagram(string id,RunPlan plan,Rectangle popup){
    Id=id;Popup=popup;hero=plan.Hero;
    Core=new HashSet<string>(plan.Loadout.CoreItems);
    Goals=new HashSet<string>(plan.Loadout.ShoppingItems.Concat(plan.Loadout.Alternates));
    foreach(string key in Goals)Include(key,Core.Contains(key)?CoreParts:GoalParts);
    if(!DB.Data.Guides.Obtainable(id,hero))return;
    var roots=RecipePaths.Choices(id).Where(p=>RecipePaths.Craftable(id,hero)&&p.Length>0)
       .Select(p=>new Step(id,p,null)).ToArray();
    var path=new List<Step>();
    if(roots.Length==0)Walk(id,path,new HashSet<string>());
    foreach(var start in roots){
       path.Add(start);
       Walk(id,path,new HashSet<string>());
       path.Clear();
    }
    var ordered=Paths.OrderBy(steps=>steps.Min(t=>Priority(t.Output))).ToList();
    Paths.Clear();Paths.AddRange(ordered);
 }
 // A shared part can carry both a blue route outline and a core star.
 internal bool Blue(string id){return GoalParts.Contains(id)&&!Core.Contains(id);}
 void Include(string id,HashSet<string> parts){
    if(!parts.Add(id)||!RecipePaths.Craftable(id,hero))return;
    foreach(var part in RecipePaths.Choices(id).SelectMany(p=>p))Include(part,parts);
 }
 int Priority(string id){
    return Core.Contains(id)?0:CoreParts.Contains(id)?1:Goals.Contains(id)?2:GoalParts.Contains(id)?3:4;
 }
 void Walk(string id,List<Step> path,HashSet<string> chain){
    chain.Add(id);
    var steps=RecipePaths.Parents(id,hero).Where(k=>!chain.Contains(k))
       .OrderBy(Priority).ThenByDescending(k=>k.StartsWith("item_dc_",StringComparison.Ordinal))
       .SelectMany(k=>RecipePaths.Choices(k).Where(p=>p.Contains(id)).Select(p=>new Step(k,p,id)))
       // The regular and Midway editions can offer the same named recipe.
       .GroupBy(step=>DB.Name(step.Output)+"|"+string.Join("|",step.Inputs.Select(DB.Name).OrderBy(k=>k)))
       .Select(group=>group.First()).ToArray();
    if(steps.Length==0&&path.Count>0)Paths.Add(path.ToArray());
    foreach(var step in steps){
       path.Add(step);
       Walk(step.Output,path,chain);
       path.RemoveAt(path.Count-1);
    }
    chain.Remove(id);
 }
}
}
