using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public partial class Vision {
 // OCR can split a thousands separator in the gold counter, e.g. "4, 109".
 static string NormalizePrice(string s){return Regex.Replace(s,@"(?<=\d)\s*,\s*(?=\d{3}(?!\d))",",");}
 static int Price(string s){
   // A sale or surcharge shows the former price first. The coin icon is sometimes read as 'e'.
   var m=Regex.Match(NormalizePrice(s),@"(?<![\d,])(\d{1,3}(?:,\d{3})|\d{1,5})\s*[eE•.*]*\s*$");
   return m.Success?int.Parse(m.Groups[1].Value.Replace(",","")):-1;
 }
 static readonly Regex TotalLabel=new Regex(@"^[tr]o[ti]al\s*[:;]",RegexOptions.IgnoreCase);
 static int RecipePrice(string text){
   // Reduced HUD sizes often turn the colon in TOTAL into a semicolon.
   // Only accept the entire amount following a recognized label.
   var label=TotalLabel.Match(text);
   if(!label.Success)return -1;
   string amount=NormalizePrice(text.Substring(label.Length).Trim());
   return Regex.IsMatch(amount,@"^(\d{1,3},\d{3}|\d{1,5})\s*[eE•.*]*$")?Price(amount):-1;
 }
 // The wallet has one amount, sometimes split as "1 1 ,096". Do not
 // apply this rule to a sale, which can contain two independent prices.
 internal static int WalletAmount(string raw){
   string value=Regex.Replace(raw.Trim(),@"^[eE•]\s*","");
   if(!Regex.IsMatch(value,@"^(?:\d{1,5}|\d(?:\s*\d)?\s*,\s*\d\s*\d\s*\d)$"))return -1;
   return int.Parse(Regex.Replace(value,@"[,\s]",""));
 }
 internal static int Balance(List<Readout> lines,int w,int h,bool shopping){
   var hud=lines.Where(l=>l.X>w*.918&&l.Y>h*.936);
   var footer=lines.Where(l=>l.X>w*.395&&l.X<w*.484&&l.Y>h*.799&&l.Y<h*.852);
   Func<IEnumerable<Readout>,int> amount=ls=>{
     var nums=ls.Select(l=>WalletAmount(l.Text)).Where(n=>n>=0).Distinct().ToList();
     return nums.Count>1?-2:nums.Count==1?nums[0]:-1;
   };
   int right=amount(hud),middle=shopping?amount(footer):-1;
   if(right==-2||middle==-2||right>=0&&middle>=0&&right!=middle)return -1;
   return middle>=0?middle:right;
 }
 static List<Found> Icons(Plane plane,IEnumerable<Pattern> pool,int x,int y,int radius,int height,int iw,int ih,int step,double min){
   return plane.Search(pool,new Rectangle(x-radius,y,2*radius,height),iw,ih,step,false,min);
 }
 static string ShopSkill(string hero,List<Readout> details){
   var names=new HashSet<string>(details.Select(l=>DB.Key(l.Text)));
   return Coach.AugmentSpells(hero).FirstOrDefault(k=>names.Contains(DB.Key(DB.Name(k)))||
      k=="troll_warlord_whirling_axes_ranged"&&names.Contains("whirlingaxes"));
 }
 internal static Pick SouvenirBonus(Run run,List<Readout> details){
   var tiers=new[]{"Common","Uncommon","Rare","Legendary"};
   int tier=Array.FindIndex(tiers,t=>details.Any(l=>DB.Key(l.Text)==DB.Key(t)));
   if(tier<0)return null;
   var owned=run.Relics.Where(id=>Find(details,DB.Name(id))!=null).ToArray();
   if(owned.Length==0){
     // The replay panel sometimes clips the first word of a long title.
     owned=run.Relics.Where(id=>details.Any(l=>{
        var key=DB.Key(l.Text);
        return key.Length>=7&&DB.Key(DB.Name(id)).EndsWith(key,StringComparison.Ordinal);
     })).ToArray();
   }
   if(owned.Length!=1)return null;
   string relic=owned[0];
   double value=new[]{.34,.47,.69,.96}[tier];
   return new Pick(relic,value,tiers[tier]+" "+DB.Name(relic)){Source=relic};
 }
 class Offer {
   public Pick Pick;public int Cost;public Rectangle Icon;
   internal List<Readout> Details;
   public string Toward;
   public Mark Equip;
   public bool HasAugment,Souvenir,Finishes,RoutineBoost;
   public double Modifier;
   public Offer(Pick p,int cost,Rectangle icon){Pick=p;Cost=cost;Icon=icon;}
 }
 // A recipe can show the same part twice with different prices and effects.
 // The icon matcher keeps only its best hit per item, so use separate title
 // rows to recover any additional copies without duplicating a single offer.
 static IEnumerable<Rectangle> ComponentSlots(string[] parts,string part,List<Found> matches,
       List<Readout> lines,int cx,int top,int height,Func<int,int> z){
   int count=parts.Count(p=>p==part);
   var boxes=matches.Where(m=>m.Id==part).Select(m=>m.Box).ToList();
   if(boxes.Count<count){
     string name=DB.Key(DB.Name(part));
     foreach(var text in lines.Where(l=>Math.Abs(l.X-cx)<z(120)&&l.Y>top+z(25)&&l.Y<height*.76&&DB.Key(l.Text)==name)){
       var box=new Rectangle(cx-z(123),text.Y-z(13),z(63),z(46));
       if(boxes.Any(b=>b.IntersectsWith(box)))continue;
       boxes.Add(box);
       if(boxes.Count==count)break;
     }
   }
   return boxes.OrderBy(b=>b.Top);
 }
 internal static bool GridTotal(Readout l,int height){
   return l.Y>height*.19&&l.Y<height*.29&&TotalLabel.IsMatch(l.Text);
 }
 // A remembered item can prevent a duplicate buy. Releasing a pin also
 // needs a visible copy or the specific upgrade that consumed the part.
 static string VisibleDuplicate(string id,List<Found> bag){
    if(bag.Any(t=>t.Id==id))return "Already in inventory";
    var upgrade=bag.FirstOrDefault(t=>Coach.BuiltInto(new[]{t.Id}).Contains(id));
    return upgrade==null?null:"Part of "+DB.Name(upgrade.Id);
 }
 internal bool Grid(Reading a,ShopScan scan,int h,Coach coach,List<Found> bag,Func<int,int> z){
   if(scan==null)return false;
   var r=a.State;a.Mode="Shop";
   a.Shop=scan;
   if(ShopCursor.HasValue){
      var pt=ShopCursor.Value;
      var hover=scan.Recipes.Concat(scan.Singles).Concat(scan.Specials)
         .Concat(scan.Recipes.SelectMany(t=>t.Parts)).Concat(scan.InspectOnly)
         .FirstOrDefault(t=>t.Area.Contains(pt)&&!t.Conflict);
      a.HoverSlot=hover;
      if(hover!=null)a.HoverItem=hover.Id;
   }
   if(scan.Popup!=null){
      // In a replay the viewer's cursor and the recorded player's tooltip can disagree.
      if(a.HoverItem!=scan.Popup.Id)a.HoverSlot=null;
      a.HoverItem=scan.Popup.Id;
   }
   if(r.Gold<0){
      a.Mode="Shop · checking gold";
      a.Marks.Add(new Mark(Rectangle.Empty,"CHECK GOLD","Waiting for a clear balance"));
      return true;
   }
   r.Budget=new ShopBudget(r,scan);
   var held=new HashSet<string>(bag.Select(x=>x.Id).Concat(r.Owned));
   var used=Coach.BuiltInto(held);
   var options=new List<Offer>();var routes=new List<ShopRoute>();
   int hearts=scan.Hearts;
   int occupied=seenInventory!=null&&seenInventory.Complete?bag.Count:Math.Max(bag.Count,r.Owned.Count);
   var equipped=bag.Where(b=>b.Box.Top+b.Box.Height/2<h*.961).ToList();
   var packed=bag.Except(equipped).ToList();
   bool six=equipped.Count>=6||seenInventory!=null&&seenInventory.Active==6;
   if(seenInventory!=null)occupied=Math.Max(occupied,seenInventory.Active+seenInventory.Pack);
   bool full=occupied>=9||occupied>=8&&seenInventory!=null&&!seenInventory.Complete;
   Mark unclear=null,conditionalSwap=null;
   // Use fresh observations for this decision without committing them
   // to the run until the next scan agrees.
   var preview=r.Clone();
   foreach(var id in held.Except(r.Owned))preview.Owned.Add(id);
   var planner=new Coach(preview);
   var stock=planner.Items(scan).ToDictionary(p=>p.Id);
   var needs=new Requirements(planner.Loadout,preview,scan);
   var inventory=Requirements.Inventory(preview,scan);
   var boss=new FinalBoss(preview);
   var plan=new BuildPlan(preview);
   bool committed=plan.Committed;
   Func<string,bool> onPlan=id=>needs.OnPlan(id,preview.Stage);
   Func<string,bool> detour=id=>committed&&!onPlan(id)&&id!="item_aghanims_shard";
   var outgoing=six&&seenInventory!=null&&seenInventory.Complete&&seenInventory.Confirmed.SequenceEqual(bag.Select(t=>t.Id).OrderBy(id=>id))?
       Replaceable(r,scan,equipped,stock):null;
   foreach(var recipe in scan.Recipes){
     if(recipe.Conflict)continue;
     int cost=recipe.Price;string id=recipe.Id;var box=recipe.Icon;
     bool deferred=boss.Skipped(id)||FinalBoss.Deferred(id,r.Stage);
     // A teammate may cover the finished aura, but its parts can carry
     // individually worthwhile upgrades for our own souvenirs.
     bool covered=r.AvoidDuplicate(id)||(held.Contains(id)||used.Contains(id)&&DB.Parts.ContainsKey(id))&&
        needs.ActiveGoal(id)==null;
     Pick parent;bool recommended=stock.TryGetValue(id,out parent);
     if(!recommended)parent=new Pick(id,.18,"Available upgrade");
     var parts=RecipePaths.Best(id,preview.Owned,preview.Hero,scan);
     var route=new ShopRoute{
        Id=id,Cost=cost,Base=parent.Score,Parts=parts.Distinct().Count(inventory.Contains),
        Pin=recipe.Pin,Pinned=recipe.Pinned
     };
     route.Consolidates=six&&parts.Where(MajorPart).Distinct().Count(k=>bag.Any(b=>b.Id==k))>=2;
     route.PartsReady=parts.Length>0&&parts.GroupBy(k=>k).All(g=>inventory.Count(k=>k==g.Key)>=g.Count());
     var conflict=needs.Conflict(id,inventory);
     if(covered){
        route.Release=r.AvoidDuplicate(id)?"Ally supplies this aura":VisibleDuplicate(id,bag);
        if(route.Release==null)continue;
     }
     else if(planner.Loadout.OtherBoots(id))route.Release="Keep boots for "+DB.Name(planner.Loadout.Boots);
     else if(r.FinalShop&&cost>r.Gold)route.Release="Last shop · "+(cost-r.Gold).ToString("N0")+" gold short";
     else if(r.Stage>=7&&Coach.Starter(id))route.Release="Past the early game";
     // A shared ingredient may become available later. Keep a fitting pin,
     // but do not suggest spending its reserved copy, even on a pinned item.
     else if(conflict!=null&&(!route.Pinned||plan.Excludes(id)))route.Release=conflict;
     else if(plan.Excludes(id)&&(!recommended||parent.Goal==null))route.Release="Keep the spellcasting build";
     else if(!plan.Casting&&Coach.Carry(r.Hero)&&Coach.UtilityItem(id)&&!FinalBoss.IsEscape(id)&&!r.Pins.Contains(id))route.Release="Prioritize boss damage";
     if(!deferred&&cost>0&&(recommended||route.Pinned||route.Consolidates))routes.Add(route);
     var rows=new List<Offer>();
     foreach(var partRow in recipe.Parts.Where(entry=>!entry.Disabled)){
       string part=partRow.Id;
       if(FinalBoss.Deferred(part,r.Stage)||deferred&&!onPlan(part))continue;
       Pick basePick;double value=stock.TryGetValue(part,out basePick)?basePick.Score:.17;
       if(recommended&&route.Release==null&&(!committed||onPlan(id)))value=Math.Max(value,parent.Score*.77);
       // A part can serve a different chapter goal from its display column.
       string goal=basePick==null?null:basePick.Goal;
       var pick=new Pick(part,value,goal!=null?basePick.Why:"Builds toward "+DB.Name(id)){Goal=goal};
       rows.Add(new Offer(pick,partRow.Price,partRow.Icon){Details=partRow.Details});
     }
     var available=new List<Offer>();
     double net=0;
     foreach(var row in rows){
       var details=row.Details;
       var loss=Drawback.Read(details);
       bool cursed=details.Any(l=>DB.Key(l.Text)=="eldritch");
       details=details.Where(l=>Drawback.Parse(l.Text)==null).ToList();
       var skill=ShopSkill(r.Hero,details);
       string part=row.Pick.Id;
       string rarity=Rarity(details);
       var upgrade=SouvenirBonus(r,details);
       string generic=GenericAugment(details);
       // Identify paired rolls before checking whether the benefit is usable.
       bool curseOnly=cursed||loss!=null&&rarity==null&&skill==null&&upgrade==null&&generic==null;
       bool secondary=plan.Secondary(skill);
       bool decorated=rarity!=null||loss!=null||skill!=null||generic!=null;
       bool forCrit=needs.ActiveGoal(part)==SocketRules.Daedalus||SocketRules.Reserved(part)||SocketRules.Reserved(id);
       bool reserved=forCrit&&decorated&&(generic!=SocketRules.BaseStats||cursed);
       // A whole recipe includes its paid modifiers. Reject it too, while
       // leaving the other clean components available for their own goals.
       bool overpriced=Surcharge(part,row.Cost)&&(secondary||skill!=null&&Coach.AugmentRank(r,skill)==0||
          (committed||rarity!=null)&&!WorthPremium(planner,details,rarity));
       if(reserved||overpriced){
          string reason=reserved?"Save Daedalus sockets for Item Base Stats":
             "Skip "+(row.Cost-DB.Cost(part)).ToString("N0")+" extra for "+DB.Name(skill??part);
          if(route.Release==null)route.Release=reason;
          if(row.Cost<=r.Gold&&route.Skipped==null)route.Skipped=reason;
          continue;
       }
       // The part can still be worth buying for the build on its own.
       if(secondary||Coach.AugmentRank(r,skill)==0)skill=null;
       double delta=0;
       string premium=PremiumBonus(r,skill,upgrade,details);
       if(upgrade!=null){
          row.Pick.Score=Math.Max(row.Pick.Score,upgrade.Score);
          if(row.Pick.Goal==null)row.Pick.Why=upgrade.Why;
       }else if(covered)continue;
       else if(skill!=null){
          string source;
          delta+=AbilityValue(coach,skill,details,false,out source);
          if(row.Pick.Goal==null)row.Pick.Why=DB.Name(skill)+(source==null?" augment":" · "+DB.Name(source));
       }
       row.HasAugment=upgrade!=null||skill!=null;
       row.RoutineBoost=row.HasAugment&&premium==null&&LowRarity(details);
       if(skill!=null&&premium!=null&&upgrade==null)delta+=.10;
       // With a positive rarity the red strip is paired, even if we
       // cannot use that particular bonus. Count a full penalty only once.
       double penalty=curseOnly?(loss==null?Drawback.FullAverage/100:loss.Cost(r)):0;
       delta-=penalty;
       if(loss!=null)row.Pick.Why=(row.HasAugment?row.Pick.Why:DB.Name(id))+" · "+loss.Label;
       else if(cursed)row.Pick.Why="Check Eldritch drawback";
       int copies=Math.Max(bag.Count(b=>b.Id==row.Pick.Id),r.Owned.Count(k=>k==row.Pick.Id));
       if(copies>=parts.Count(k=>k==row.Pick.Id)&&!needs.Missing.ContainsKey(row.Pick.Id))continue;
       // A readable recipe total includes its curse even when the
       // component's own price is obscured.
       if(penalty>0)route.PureLoss=true;
       if(row.Cost>0||curseOnly)net+=delta;
       if(row.Cost<=0)continue;
       if(upgrade!=null)route.Bonus=Math.Max(route.Bonus,upgrade.Score+delta);
       if(!full&&!curseOnly&&row.Cost>r.Gold&&(!six||upgrade!=null&&route.Parts>0)){
         if(premium!=null&&!plan.Excludes(id)&&PinModifier(skill,details))route.Protect(row.Cost,premium);
       }
       if(full||row.Cost>r.Gold)continue;
       if(penalty>0&&!r.FinalShop)continue;
       row.Souvenir=upgrade!=null;
       row.Modifier=delta;
       available.Add(row);
     }
     // Keep clean parts available when the finished recipe can wait.
     route.Value=parent.Score+net+(route.Consolidates?.30:0);
     if(route.Consolidates)route.Base=Math.Max(route.Base,.3);
     bool improve=outgoing!=null&&!full&&r.Stage>=9&&parent.Goal==id&&route.Value>=.65&&!route.PureLoss&&
        cost>DB.Cost(outgoing.Id)*2;
     if(!improve&&six&&route.Parts==0&&route.Release==null&&cost>0&&
          route.Bonus<.47&&PlanEquip(id,equipped,stock)==null&&(!boss.Active||EscapeSwap(id,equipped)==null))
        route.Release="No equipment slot or swap";
     if(boss.Active&&!boss.HasEuls&&FinalBoss.IsEscape(id)&&cost>r.Gold&&cost-r.Gold<=900&&
        !r.FinalShop&&r.Lives>=2&&!r.NeedsTeamLife)
        route.Protect(cost,"Need an escape for the final boss");
     // After buying the clean parts, keeping this roll would also keep
     // the curse. Leave room for a new offer while there are shops left.
     if(route.Pinned&&route.PureLoss&&route.Release==null&&route.Parts>0&&rows.Count==1&&rows[0].Cost>0&&
        r.Stage<=10&&!route.Consolidates&&route.PinPrice==0&&!FinalBoss.IsEscape(id))
        route.Release="Look for a clean component";
     if(route.Pinned&&!route.PureLoss&&parent.Goal==id&&cost>r.Gold&&cost-r.Gold<=900)
        route.Protect(cost,"Keep current goal");
     route.Release=ReviewPin(route,r);
     // Preserve an invested pin. In the final shop an immediately usable
     // upgrade of existing gear can beat waiting for a missing goal.
     bool invested=route.Parts>0&&(route.Pinned||r.FinalShop&&cost>0&&cost<=r.Gold);
     if(detour(id)&&!invested&&route.Bonus<.47&&!route.Consolidates&&route.Release==null)
        route.Release="Outside the current build";
     bool pursue=recommended&&route.Release==null&&route.Value>=.23&&(parent.Score>=.23||route.Pinned&&route.Parts>0);
     foreach(var row in available){
       if(route.Pinned&&route.Release!=null&&!row.Souvenir)continue;
       if(planner.Loadout.OtherBoots(row.Pick.Id))continue;
       string active=needs.ActiveGoal(row.Pick.Id);
       if(!pursue&&!row.Souvenir&&detour(row.Pick.Id))continue;
       if(active!=null&&(row.Pick.Goal==null||!onPlan(row.Pick.Goal))&&!row.Souvenir){
          row.Pick.Goal=active;row.Pick.Why="Builds toward "+DB.Name(active);
       }
       bool separate=row.Pick.Goal!=null&&row.Pick.Goal!=id;
       if(!separate&&!r.Pins.Contains(active)&&(plan.Excludes(row.Pick.Id)||plan.Excludes(id))&&!row.Souvenir)continue;
       if(!pursue&&!separate&&!row.HasAugment||needs.Conflict(row.Pick.Id,inventory)!=null)continue;
       // Price the equipment on its own merits. Ordinary bonuses may
       // break a tie on a planned item, but do not start a detour.
       if(row.RoutineBoost&&!pursue&&!separate)continue;
       if(pursue||separate)row.RoutineBoost=false;
       // A loose component occupies the backpack. Only reserve one for a
       // useful souvenir bonus on a committed build before the last shop.
       if(six&&boss.Active&&row.Pick.Id==FinalBoss.Euls){
          row.Equip=EscapeSwap(row.Pick.Id,equipped);
          if(row.Equip==null)continue;
       }else if(six){
          if(r.FinalShop||!pursue||!route.Pinned||!row.Souvenir||row.Modifier<0)continue;
          row.Pick.Why="Hold for "+(id=="item_monkey_king_bar"?"MKB":DB.Name(id))+" · "+row.Pick.Why;
       }
       if(!row.Souvenir){
          if(!pursue&&!separate)row.Pick.Score=Math.Min(.14,row.Pick.Score);
          else if(route.Pinned){
             row.Pick.Score+=.06;
             if(row.Pick.Why.EndsWith(" augment"))row.Pick.Why=row.Pick.Why.Replace(" augment"," · "+DB.Name(id));
          }
       }
       row.Pick.Score+=row.Modifier;
       if(occupied>=8&&!row.Souvenir&&!(route.Pinned&&pursue)&&row.Pick.Score<.60)continue;
       if(pursue&&!separate)row.Toward=id;
       options.Add(row);
     }
     // Before the final shops, buy clean pieces and let the remaining
     // cursed part come around again. Do not force a finished-item buy.
     if(deferred||route.Release!=null||cost>r.Gold||full&&route.Parts==0||conflict!=null)continue;
     Mark swap=null;
     if(six&&!equipped.Any(t=>parts.Contains(t.Id))){
       if(full||!recommended||!improve&&r.FinalShop&&!(boss.Active&&FinalBoss.IsEscape(id)))continue;
       swap=improve?new Mark(outgoing.Box,"EQUIP · "+DB.Name(id),"Backpack "+DB.Name(outgoing.Id)){Gear=true}:
          PlanEquip(id,equipped,stock)??(boss.Active?EscapeSwap(id,equipped):null);
       if(swap==null)continue;
       if(cost<=0&&recipe.HasIcon&&route.Pinned){
          unclear=new Mark(box,"CHECK · "+DB.Name(id),"Verify total before buying · "+r.Gold.ToString("N0")+" gold");
          conditionalSwap=new Mark(swap.Box,"IF AFFORDABLE · "+DB.Name(id),swap.Why){Gear=true};
       }
     }
     if(cost<=0||route.PureLoss&&r.Stage<=10&&!route.Consolidates&&swap==null)continue;
     var p=new Pick(id,route.Value+(recommended?.06:0),parent.Why){Goal=parent.Goal};
     // A clean upgrade of the starting boots also completes the components
     // of the planned boots when the other major piece is already owned.
     // Count that progress once, after normal slot, price and conflict checks.
     var boots=planner.Loadout.Boots;
     if(boots!=null&&p.Goal==boots&&id!=boots&&parts.Contains("item_boots")&&held.Contains("item_boots")&&
        cost<=r.Gold-r.Budget.Life&&cost<=DB.Cost(id)-DB.Cost("item_boots")&&!route.PureLoss&&net>=0){
        var finalParts=RecipePaths.Best(boots,preview.Owned,preview.Hero,scan).ToList();
        if(finalParts.Remove(id)&&finalParts.Count>0&&finalParts.GroupBy(k=>k).All(g=>inventory.Count(k=>k==g.Key)>=g.Count())){
           p.Score+=.06;
           p.Why=DB.Name(finalParts[0])+" owned · "+DB.Name(boots);
        }
     }
     if(route.Pinned)p.Score+=.07;
     if(swap!=null){p.Score+=.17;p.Why="Equip in place of "+DB.Name(equipped.First(t=>t.Box==swap.Box).Id);}
     if(route.Consolidates)p.Why="Combine owned gear · free a slot";
     options.Add(new Offer(p,cost,box){Equip=swap,Finishes=equipped.Any(t=>parts.Contains(t.Id))});
   }
   foreach(var single in scan.Singles.Where(entry=>!entry.Disabled)){
     string id=single.Id;int price=single.Price;
     if(boss.Skipped(id)||FinalBoss.Deferred(id,r.Stage))continue;
     Pick item;stock.TryGetValue(id,out item);
     var swap=six&&!full&&boss.Active?EscapeSwap(id,equipped):null;
     var conflict=needs.Conflict(id,inventory);
     bool duplicate=(held.Contains(id)||used.Contains(id))&&!needs.Missing.ContainsKey(id);
     string reason=duplicate?VisibleDuplicate(id,bag):null;
     if(duplicate&&reason==null)continue;
     string skip=plan.Excludes(id)&&item==null?"Keep the spellcasting build":
         conflict!=null?conflict:
         detour(id)?"Outside the current build":
         committed&&Surcharge(id,price)&&!WorthPremium(planner,single.Details,Rarity(single.Details))?"Unverified premium":
         duplicate?reason:
         (six||full)&&swap==null&&id!="item_aghanims_shard"?"No open equipment slot":null;
     bool locked=single.Pinned;
     if(locked&&(price>0||skip!=null)){
        var pin=new ShopRoute{Id=id,Cost=price,Pinned=locked,Release=skip,Base=item==null?0:item.Score,
           Value=item==null?0:item.Score,Pin=single.Pin};
        pin.Release=ReviewPin(pin,r);routes.Add(pin);
        if(pin.Release!=null)continue;
     }
     if(skip==null&&item!=null&&price>0&&price<=r.Gold)
       options.Add(new Offer(item,price,single.Icon){Equip=swap});
   }
   var relics=coach.PaidRelics().Where(p=>!priorRelics.Contains(p.Id))
       .GroupBy(p=>p.Id).ToDictionary(g=>g.Key,g=>g.First());
   var boost=scan.Augment;
   if(boost!=null&&!boost.Disabled){
     var panel=boost.Details;
     var loss=Drawback.Read(panel);
     panel=panel.Where(l=>Drawback.Parse(l.Text)==null).ToList();
     var skill=ShopSkill(r.Hero,panel);
     int price=boost.Price;
     var upgrade=SouvenirBonus(r,panel);
     string premium=PremiumBonus(r,skill,upgrade,panel);
     string rule=GenericAugment(panel);
     var host=ShopHost(a,rule);
     if(rule!=null&&host==null)a.SocketNote=rule==SocketRules.BaseStats?"Item Base Stats · no verified open socket":
        rule=="support_adjacent"?"Adjacent Amplifier · check for space beside a bonus":
        "Augment Amplifier · verify a bonus and a free socket on the same item";
     if(host!=null&&upgrade==null&&skill==null&&WorthPremium(planner,panel,Rarity(panel))){
        var modifier=planner.Augments().FirstOrDefault(p=>p.Id==rule);
        if(modifier!=null)upgrade=new Pick("item_dark_carnival_affix_"+rule,modifier.Score,"Socket on "+DB.Name(host));
     }
     if(upgrade==null&&skill!=null)upgrade=SkillOffer(coach,skill,panel,premium);
     else if(upgrade!=null&&premium==null)upgrade.Score*=.65;
     if(upgrade!=null&&price>0){
       if(loss!=null)upgrade.Why+=" · "+loss.Label;
       var pin=new ShopRoute{
          Id=upgrade.Id,Cost=price,Base=upgrade.Score,Value=upgrade.Score,Side=true,
          Pin=boost.Pin,Pinned=boost.Pinned
       };
       if(price>r.Gold&&Standalone(r,upgrade,panel)&&PinModifier(skill,panel))pin.Protect(price,premium);
       if(skill!=null&&upgrade.Id==skill&&Coach.AugmentRank(r,skill)==0)pin.Release="Skill rank unconfirmed";
       else pin.Release=ReviewPin(pin,r);
       if(price>r.Gold||pin.Pinned)routes.Add(pin);
       if(price<=r.Gold&&pin.Release==null){
           bool routine=host==null&&(!Standalone(r,upgrade,panel)||r.FinalShop&&premium==null);
           string grade=routine&&skill!=null&&upgrade.Id==skill&&plan.AttackSkill(skill)&&
              held.Any(k=>!SocketRules.Reserved(k))?LateAttackGrade(coach,upgrade,price,panel,boss):null;
           if(grade!=null)upgrade.Why=grade+" · attack build"+(loss==null?"":" · "+loss.Label);
           options.Add(new Offer(upgrade,price,boost.Icon){RoutineBoost=routine&&grade==null});
       }
     }
   }
   var life=scan.Life;
   if(life!=null&&(hearts==0||r.Stage>=9&&hearts==1||r.FinalShop&&hearts==2||r.NeedsTeamLife&&hearts>=1&&hearts<3)){
     int price=life.Price;
     if(price>0&&price<=r.Gold)options.Add(new Offer(new Pick("Extra life",hearts==0?1.2:r.NeedsTeamLife?.90:!r.FinalShop?.48:hearts==1?.76:.50,r.NeedsTeamLife?r.TeamLives+" team lives · prepare for boss":r.FinalShop?"Last shop · restore a heart":"Recover a spare life"),price,
         life.Icon));
   }
   Mark cleanser=null;
   foreach(var entry in scan.Specials.Where(e=>!e.Disabled)){
       string id=entry.Id;
       int price=entry.Price;
       if(price<=0||price>r.Gold)continue;
       if(r.FinalShop&&id=="augmentcleanser"){
          cleanser=new Mark(entry.Icon,"CHECK · Augment Cleanser",
             price.ToString("N0")+" gold · only for an Eldritch penalty");
          continue;
       }
       Pick p;
       var swap=six&&!full&&boss.Active?EscapeSwap(id,equipped):null;
       if(entry.Relic){
          if(price>r.Gold-r.Budget.Life||!relics.TryGetValue(id,out p)||BuildPlan.Delay(r,r.Gold,price)!=null)continue;
       }else if(detour(id)||committed&&Surcharge(id,price)||(held.Contains(id)||used.Contains(id))&&!needs.Missing.ContainsKey(id)||r.AvoidDuplicate(id)||
          needs.Conflict(id,inventory)!=null||(six||full)&&swap==null&&id!="item_aghanims_shard"||!stock.TryGetValue(id,out p))continue;
       options.Add(new Offer(new Pick(id,p.Score+(entry.Relic?0:.044),p.Why){Goal=p.Goal},price,entry.Icon){Equip=swap});
   }
   var roll=scan.FreeRoll;
   var commitment=routes.Where(p=>p.Consolidates&&p.Release==null&&p.Cost>r.Gold&&
       p.Cost-r.Gold<=(r.Stage>=12?900:Math.Max(900,r.Stage*375))&&p.Value>=.35)
        .OrderByDescending(p=>p.Value).FirstOrDefault();
   if(six&&!r.FinalShop&&r.Lives!=0&&routes.Any(p=>p.Pinned&&p.Release==null&&p.Parts>0&&
      p.Value>=.35&&p.Cost>r.Gold&&p.Cost-r.Gold<=r.Stage*375)){
      // Preserve the pinned upgrade when we would spend the remaining
      // wallet on a minor side purchase instead.
      options.RemoveAll(o=>o.Toward==null&&o.Equip==null&&o.Pick.Score<.4);
   }
   if(commitment!=null&&commitment.Pinned&&!r.FinalShop&&r.Lives!=0){
      // Keep both substantial components for a near-term upgrade. Spending
      // on an unrelated augment would push that completion further away.
      options.RemoveAll(o=>o.Pick.Score<.9);
      routes.RemoveAll(p=>!p.Pinned&&p!=commitment);
      roll=null;
   }
   // A personal escape only helps in an active slot. Confirm the
   // backpack item before surfacing a swap, including in the last shop.
   var escape=packed.FirstOrDefault(t=>FinalBoss.IsEscape(t.Id)&&r.Owned.Contains(t.Id));
   if(r.Stage>=FinalBoss.StartStage&&escape!=null&&!equipped.Any(t=>FinalBoss.IsEscape(t.Id))&&
      r.Lives!=0&&!options.Any(o=>o.Pick.Id==FinalBoss.Wind)&&seenInventory!=null&&seenInventory.Complete){
      a.Marks.Add(six?PackPlan(equipped,packed,stock):new Mark(escape.Box,"EQUIP · "+DB.Name(escape.Id),"Move into an active slot for the final boss"){Gear=true});
      return true;
   }
   if(unclear!=null&&r.Lives!=0&&commitment==null&&!options.Any(o=>o.Pick.Score>=.75)){
      a.Marks.Add(unclear);a.Marks.Add(conditionalSwap);ShowReleases(a,routes);
      return true;
   }
   if(outgoing!=null&&!options.Any(o=>o.Pick.Id=="Extra life"||o.Pick.Score>=.6)){
      var sale=Replacement(r,scan,routes,stock,outgoing,full);
      if(sale!=null){a.Marks.Add(sale);return true;}
   }
   PlanShop(a,options,routes,scan,roll,z,stock,six,boss);
   if(six&&r.Lives!=0&&!a.Marks.Any(m=>m.Title.StartsWith("BUY · ")&&m.ItemId!="Extra life")){
      var advice=PackPlan(equipped,packed,stock);
      if(advice!=null){
         if(advice.Title.StartsWith("EQUIP")&&(a.Marks[0].Title=="SAVE"||a.Marks[0].Title=="DONE"))a.Marks.Insert(0,advice);
         else a.Marks.Add(advice);
      }
   }
   if(cleanser!=null&&a.Marks[0].Title=="DONE")a.Marks[0]=cleanser;
   return true;
 }
 internal static Rectangle SpecialIcon(int column,int y,Func<int,int> z,bool souvenir){
   int half=z(souvenir?25:18);
   return new Rectangle(column-z(94)-z(25),y-half,z(50),half*2);
 }
}
}
