using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;

namespace Midway {
public static partial class Program {
 static void CheckRecipeAudit(Action<string> log){
    var pool=DB.Data.Guides;
    int combinations=0;
    var audit=new List<string>{"Hero,Result,Ingredients,Additional recipe fee,Hero ID,Result ID,Ingredient IDs"};
    Func<string,string> quote=value=>"\""+value.Replace("\"","\"\"")+"\"";
    foreach(var hero in DB.Heroes.OrderBy(DB.Name)){
       var plan=new Coach(new Run{Hero=hero,Stage=1,Gold=900,Lives=2}).Forecast();
       foreach(string id in plan.Loadout.Ranked.Concat(plan.Loadout.EndgameItems).Concat(plan.Loadout.Alternates))
          Check(RecipePaths.Craftable(id,hero),hero+" · unavailable plan target "+id);
       foreach(string id in pool.Equipment.OrderBy(RecipePaths.Label)){
          var chart=new RecipeDiagram(id,plan,Rectangle.Empty);
          var rows=chart.Rows.ToArray();
          if(!pool.Obtainable(id,hero))Check(rows.Length==0,hero+" · unexpected chart "+id);
          foreach(var row in rows){
             Check(RecipePaths.Craftable(row.Output,hero),hero+" · invalid upgrade "+row.Output+" from "+id);
             Check(row.Inputs.All(part=>part.StartsWith("item_recipe_")||pool.Obtainable(part,hero)),
                hero+" · unavailable input for "+row.Output);
          }
          if(!RecipePaths.Craftable(id,hero))continue;
          combinations++;
          foreach(string[] route in RecipePaths.Choices(id)){
             var step=rows.FirstOrDefault(row=>row.Output==id&&row.Inputs.SequenceEqual(route));
             Check(step!=null,hero+" · missing recipe "+id);
             foreach(string part in route.Where(x=>!x.StartsWith("item_recipe_")))
                Check(RecipePaths.Parents(part,hero).Contains(id),hero+" · missing upgrade "+part+" to "+id);
             audit.Add(string.Join(",",quote(DB.Name(hero)),quote(RecipePaths.Label(id)),quote(string.Join(" + ",route.Select(RecipePaths.Label))),
                step.Fee.ToString(),hero,id,quote(string.Join(";",route))));
          }
       }
    }
    const string snap="npc_dota_hero_snapfire";
    Check(new HashSet<string>(RecipePaths.Parents("item_reaver",snap)).SetEquals(new[]{
       "item_satanic","item_dc_apex","item_dc_havoc_hammer","item_dc_giants_ring"}),"Snapfire · Reaver paths");
    Check(!RecipePaths.Craftable("item_overwhelming_blink",snap)&&pool.Obtainable("item_overwhelming_blink",snap)&&
       !RecipePaths.Craftable("item_wraith_band",snap)&&RecipePaths.Craftable("item_wraith_band","npc_dota_hero_sniper"),
       "Finished offers do not unlock recipes");
    Check(DB.Heroes.Count==31&&pool.Products.Count==121&&combinations==2088&&audit.Count==2298,
       "Recheck the build 7045 item pools after recipe changes");
    File.WriteAllLines(Path.Combine(DB.Root,"recipe-audit.csv"),audit,Encoding.UTF8);
    log("Recipe audit · "+DB.Heroes.Count+" heroes · "+pool.Products.Count+" products · "+combinations+
       " hero and result pairs · "+(audit.Count-1)+" recipes including alternatives");
 }
}
}
