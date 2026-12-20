using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
internal static class SocketRules {
 internal const string BaseStats="item_stat_bonus",Daedalus="item_greater_crit";
 internal static bool Reserved(string id){return id==Daedalus||id=="item_lesser_crit";}
 internal static string Generic(string text){
   if(text.Contains("itembasestat")||text.Contains("itembasebonus")||text.Contains("itemstatbonus"))return BaseStats;
   if(text.Contains("adjacentamplifier"))return "support_adjacent";
   if(text.Contains("augmentamplifier")||text.Contains("augmentpower"))return "support_all";
   return null;
 }
 // Items with at least one apply_active_bonus value in Midway's
 // scripts/npc/npc_items_levels_override.txt. Exclude the obsolete
 // Wraith Pact, which shares its icon with passive Ristul's Devotion.
 // Replay host popularity alone cannot establish compatibility.
 static readonly HashSet<string> Active=new HashSet<string>((
   "blink overwhelming_blink swift_blink arcane_blink quelling_blade moon_shard ghost phase_boots caduceus "+
   "mekansm pipe orchid bloodthorn cyclone wind_waker force_staff hurricane_pike dagon dagon_2 dagon_3 "+
   "dagon_4 dagon_5 necronomicon necronomicon_2 necronomicon_3 necronomicon_4 black_king_bar shivas_guard "+
   "bloodstone meteor_hammer starforge crimson_guard crellas_crozier bfury manta armlet satanic mjollnir "+
   "gungir mask_of_madness diffusal_blade disperser ethereal_blade soul_ring arcane_boots ancient_janggo "+
   "boots_of_bearing solar_crest pavise veil_of_discord guardian_greaves rod_of_atos abyssal_blade "+
   "shadow_amulet glimmer_cape harpoon berserkers_sabatons dc_mistwoods_striders dc_crusaders_sabatons "+
   "dc_ironwood_tree dc_tesla_coil dc_demolitionists_boots watchers_gaze wand_of_the_brine dc_arcanists_armor "+
   "dc_vindicators_axe slippers_of_the_abyss dc_trickster_cloak dc_havoc_hammer dc_minotaur_horn dc_force_boots "+
   "dc_tranquil_boots dc_boots_of_bearing dc_devils_will dc_vermillion_robe").Split(' ').Select(s=>"item_"+s));
 internal static bool Supports(string augment,string item){
   if(Reserved(item))return augment==BaseStats;
   if(augment=="item_active_bonus")return Active.Contains(item);
   // Extra charges need a reusable cooldown. Exclude toggles and consumption.
   if(augment=="item_extra_charge")return item=="item_refresher"||Active.Contains(item)&&
       item!="item_armlet"&&item!="item_berserkers_sabatons"&&item!="item_moon_shard";
   return true;
 }
 // Host lists contain ranks but no pairing counts. For a general augment
 // with few observations, trust gear that survives into a winning build
 // over a pairing that might have been observed only once. Use the same
 // n/(n+150) shrinkage as Coach.Evidence. Active bonuses keep their own
 // host order because their value depends on the particular active.
 internal static string Preferred(Stats hero,Row augment,IEnumerable<string> eligible){
   eligible=eligible.Where(id=>Supports(augment==null?null:augment.augment,id));
   if(augment!=null&&augment.augment==BaseStats&&eligible.Contains(Daedalus))return Daedalus;
   var hosts=augment==null||augment.hosts==null?new string[0]:augment.hosts;
   int n=augment==null?0:augment.n;
   bool active=augment!=null&&(augment.augment=="item_active_bonus"||augment.augment=="item_extra_charge");
   return eligible.OrderByDescending(id=>{
      int index=Array.IndexOf(hosts,id);
      double pair=index<0?0:1.0/(index+1);
      if(active)return pair;
      var core=hero.build_path.FirstOrDefault(x=>x.item==id);
      var item=hero.items.FirstOrDefault(x=>x.item==id);
      double retained=core!=null?core.share:item!=null?item.rate:0;
      return (n*pair+150*retained)/(n+150.0);
   }).ThenByDescending(id=>hero.build_path.Any(x=>x.item==id))
     .ThenByDescending(id=>hero.items.Where(x=>x.item==id).Select(x=>x.rate).DefaultIfEmpty().Max())
     .ThenByDescending(DB.Cost).FirstOrDefault();
 }
}
public partial class Plane {
 // A beneficial augment has a bright rarity rim surrounding visible art.
 // An Eldritch eye, a dimmed icon, a gray hole or a sliver of the next
 // socket is insufficient evidence for an amplifier.
 internal int AugmentTier(int cx,int cy,Func<int,int> z,bool requireBrightCenter=true){
   int radius=z(18),inner=z(14);
   if(cx-radius<0||cx+radius>=W||cy-radius<0||cy+radius>=H)return 0;
   var rims=new int[5,4];
   int total=0,detail=0,center=0;
   for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++){
     int d=x*x+y*y;
     if(d>radius*radius)continue;
     int p=pixels[(cy+y)*W+cx+x],r=p>>16&255,g=p>>8&255,b=p&255;
     if(d<inner*inner){
       if(4*d<=inner*inner){center++;if(Math.Max(r,Math.Max(g,b))>=90)detail++;}
       continue;
     }
     total++;
     if(Math.Max(r,Math.Max(g,b))<148)continue;
     int tier=g>r+28&&g>b+28?1:                         // common green
        b>g+22&&g>r+12?2:                             // uncommon blue
        r>g+24&&b>g+24?(b>r+18?4:3):                  // rare pink or violet
        r>170&&g>110&&g>b+35&&r>g-10?4:              // gold or orange
        b>175&&g>r+35&&b>=g-8?4:0;                   // cyan
     if(tier>0)rims[tier,(x>=0?1:0)+(y>=0?2:0)]++;
   }
   // The Upgrader can verify dark centers such as Magnetic Field
   // independently by matching the ability texture.
   if(requireBrightCenter&&detail*5<center)return 0;
   for(int tier=4;tier>=1;tier--){
     int count=0,quarters=0;
     for(int i=0;i<4;i++){
       count+=rims[tier,i];
       if(rims[tier,i]*50>=total)quarters++;
     }
     if(quarters>=3&&count*10>=total)return tier;
   }
   return 0;
 }
 // The placement dialog uses a low-contrast gray gear on a dark tile.
 // Require a black center and a lighter rim all around it. Occupied
 // sockets contain the augment's artwork and must never be suggested.
 internal bool EmptyGear(int cx,int cy,Func<int,int> z){
   int radius=z(20);
   if(cx-radius<0||cx+radius>=W||cy-radius<0||cy+radius>=H)return false;
   int dark=0,total=0,edges=0;
   var bright=new int[4];
   for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++){
     int d=x*x+y*y;
     if(d>radius*radius)continue;
     int p=pixels[(cy+y)*W+cx+x],r=p>>16&255,g=p>>8&255,b=p&255;
     if(4*d<=radius*radius){
       total++;
       if(r<18&&g<18&&b<18)dark++;
     }else if(16*d>=9*radius*radius){
       edges++;
       if(g>41&&g<145&&Math.Abs(r-g)<12&&Math.Abs(b-g)<12)
         bright[(x>=0?1:0)+(y>=0?2:0)]++;
     }
   }
   return dark*100>=total*97&&bright.Sum()*100>=edges*16&&bright.Count(n=>n*40>=edges)>=3;
 }
}
public partial class Vision {
 sealed class SocketTarget {
   internal Found Slot;
   internal int Weight;
   internal string Why;
 }
 // The nine placement cells are anchored to the instruction text. They
 // can appear before the main HUD has confirmed a newly acquired item.
 internal static List<Found> PlacementSockets(Plane plane,Readout title,Func<int,int> z){
   return PlacementChoices(plane,title,z,null).Select(t=>t.Slot).ToList();
 }
 static IEnumerable<SocketTarget> PlacementChoices(Plane plane,Readout title,Func<int,int> z,string amplifier,Reading observation=null){
   if(title==null)yield break;
   var items=EquipmentArt();
   var targets=observation==null?null:UpgradeArt(observation.State);
   for(int row=0;row<3;row++)for(int col=0;col<3;col++){
     int x=title.X+z(-423+304*col),y=title.Y+z(46+64*row);
     var area=new Rectangle(x-z(36),y-z(27),z(72),z(54));
     var icon=plane.Search(items,area,z(60),z(44),1,false,.935).FirstOrDefault();
     // At small HUD sizes the frame border can consume a full sample
     // column. Retry just the interior at the same confidence threshold.
     if(icon==null&&plane.H<1080&&z(60)>1)
        icon=plane.Search(items,area,z(60)-1,z(44),1,false,.935).FirstOrDefault();
     if(icon==null)continue;
     int mid=icon.Box.Top+icon.Box.Height/2;
     // Score each physical item separately, even with duplicate copies.
     // Adjacent Amplifier only reaches the immediately neighboring slots.
     var powers=amplifier==null?null:Enumerable.Range(0,6)
       .Select(i=>plane.AugmentTier(icon.Box.Right+z(28+32*i),mid,z)).ToArray();
     // The neighboring gears overlap. Their centers advance 32 HUD units,
     // regardless of which slots already have artwork. Keep the mark
     // narrower than that pitch and stop before the next inventory cell.
     for(int slot=0;slot<6;slot++){
       int cx=icon.Box.Right+z(28+32*slot);
       bool empty=plane.EmptyGear(cx,mid,z);
       if(observation!=null){
          int index=1+row*3+col;
          if(slot==0)observation.Facts.Put("Host "+index,DB.Name(EquipmentId(icon.Id)),icon.Box,"Item artwork");
          int tier=empty?0:plane.AugmentTier(cx,mid,z,false);
          ObserveSocket(observation.Facts,index,slot,new Rectangle(cx-z(15),mid-z(15),z(30),z(30)),
             tier,tier==0?null:MatchUpgrade(plane,cx,mid,z,targets),empty);
       }
       if(!empty)continue;
       var target=new SocketTarget{
         Slot=new Found(EquipmentId(icon.Id),new Rectangle(cx-z(15),mid-z(15),z(30),z(30)),icon.Fit)
       };
       if(powers!=null){
         var boosts=powers.Where((power,i)=>power>0&&i!=slot&&(amplifier=="support_all"||Math.Abs(i-slot)==1)).ToArray();
         if(boosts.Length==0)continue;
         target.Weight=boosts.Sum();
         target.Why=boosts.Length>1?"Amplifies "+boosts.Length+" beneficial augments":
           "Amplifies "+new[]{"","a Common","an Uncommon","a Rare","a high-tier"}[boosts[0]]+" augment";
       }
       yield return target;
     }
   }
 }
 static Dictionary<string,Rectangle> ViewerSockets(Plane plane,List<Readout> lines,string[] held,Func<int,int> z){
   var open=new Dictionary<string,Rectangle>();
   int w=plane.W,h=plane.H;
   var area=new Rectangle(w/2-z(660),z(128),z(1320),z(755));
   // Inventory viewer: a vertical stack of sockets below the centered item title.
   foreach(string item in held){
      var name=Find(lines.Where(t=>t.Y<h*.60).ToList(),DB.Name(item));
      if(name==null)continue;
      var empty=lines.Where(t=>DB.Key(t.Text)=="empty"&&Math.Abs(t.X-name.X)<z(55)&&t.Y>name.Y+z(15)&&t.Y<name.Y+z(275))
           .OrderBy(t=>t.Y).FirstOrDefault();
      if(empty!=null)open[item]=new Rectangle(empty.X-z(24),empty.Y-z(24),z(48),z(48));
   }
   // Placement grid: empty gears appear to the right of the item, on the same row.
   if(Art.Socket!=null){
     var icons=plane.Search(held.Select(id=>Art.Items[id]),area,z(60),z(44),Math.Max(3,z(3)),false,.922);
     foreach(var icon in icons){
       if(open.ContainsKey(icon.Id)||plane.Mean(icon.Box.X,icon.Box.Y,icon.Box.Width,icon.Box.Height)<38)continue;
       var strip=new Rectangle(icon.Box.Right,icon.Box.Y-z(9),z(225),z(62));
       var gear=plane.Search(new[]{Art.Socket},strip,z(48),z(48),Math.Max(2,z(2)),false,.935).FirstOrDefault();
       if(gear!=null)open[icon.Id]=gear.Box;
     }
   }
   return open;
 }
 static void SocketAdvice(Reading a,Plane plane,List<Readout> lines,Coach coach,List<Found> bag,Func<int,int> z){
   a.Mode="Socket";
   var title=lines.Where(l=>DB.Key(l.Text).Contains("chooseasockettoapply")).OrderByDescending(l=>l.Box.Width).FirstOrDefault();
   // An old guide label can cover the right end of the instruction on a
   // saved screenshot. The left end still locates the center of the grid.
   if(title!=null&&title.Box.Width>=z(190)&&title.Box.Width<z(280)&&!DB.Key(title.Text).Contains("augmentto"))
      title=new Readout(title.Text,new Rectangle(title.Box.Left,title.Box.Top,z(294),title.Box.Height));
   bool grid=title!=null&&title.Y>plane.H/2;
   // A shop or another tooltip may be visible around the dialog. Only the
   // card directly above its prompt identifies the augment being placed.
   var panel=title==null?lines:lines.Where(t=>Math.Abs(t.X-title.X)<z(133)&&t.Y<title.Y-z(10)&&t.Y>title.Y-z(180)).ToList();
   string text=string.Join("",panel.OrderBy(t=>t.Y).ThenBy(t=>t.X).Select(t=>DB.Key(t.Text)));
   List<SocketTarget> visible=null;
   if(grid){
      a.Facts.Put("Socket card",panel.Count==0?null:string.Join("  ",panel.OrderBy(l=>l.Y).Select(l=>l.Text)),
          new Rectangle(title.X-z(134),title.Y-z(180),z(268),z(178)),"Printed effects · OCR",VisionFacts.Unsure);
      visible=PlacementChoices(plane,title,z,null,a).ToList();
   }
   if(coach==null)return;
   if(text.Contains("augmentpower")||text.Contains("amplifier")||Find(panel,"Augment Amplifier")!=null||Find(panel,"Adjacent Amplifier")!=null){
      string amplifier=text.Contains("adjacent")||Find(panel,"Adjacent Amplifier")!=null?"support_adjacent":"support_all";
      // Multiple positives can outweigh a single higher rarity. Use hero
      // retention data only when two verified placements tie.
      var choices=PlacementChoices(plane,grid?title:null,z,amplifier).Where(c=>SocketRules.Supports(amplifier,c.Slot.Id)).ToList();
      if(choices.Count==0){
         a.Marks.Add(new Mark(Rectangle.Empty,"HOLD","No open socket with a confirmed augment to boost"));
         return;
      }
      int top=choices.Max(c=>c.Weight);
      var strongest=choices.Where(c=>c.Weight==top).ToArray();
      var row=coach.S.augments.FirstOrDefault(x=>x.augment==amplifier);
      var host=SocketRules.Preferred(coach.S,row,strongest.Select(c=>c.Slot.Id));
      var choice=strongest.First(c=>c.Slot.Id==host);
      a.Marks.Add(new Mark(choice.Slot.Box,"SLOT NOW · "+DB.Name(host),choice.Why));
      return;
   }
   string rule=text.Contains("itemactive")||text.Contains("activeabilit")||text.Contains("abilitybonuses")||
      Find(panel,"Item Active Ability")!=null?"item_active_bonus":
      text.Contains("extracharge")||text.Contains("itemcharge")||Find(panel,"Item Extra Charge")!=null?"item_extra_charge":SocketRules.Generic(text);
   var skills=Coach.AugmentSpells(a.State.Hero);
   var skill=skills.FirstOrDefault(k=>Find(panel,DB.Name(k))!=null);
   var relic=a.State.Relics.FirstOrDefault(id=>Find(panel,DB.Name(id))!=null);
   if(rule==null&&relic==null&&skill!=null&&Coach.AugmentRank(a.State,skill)==0){
      a.Marks.Add(new Mark(Rectangle.Empty,"HOLD","Wait for a point in "+DB.Name(skill)));
      return;
   }
   if(grid&&rule==null&&skill==null&&relic==null&&!panel.Any(t=>t.Y<title.Y-z(70)&&t.Text.Count(char.IsLetter)>=5)){
      a.Marks.Add(new Mark(Rectangle.Empty,"HOLD","Could not read the selected augment"));
      return;
   }
   var selected=coach.S.augments.Where(x=>x.hosts!=null&&!x.augment.StartsWith("eldritch_")).FirstOrDefault(x=>
     rule!=null?x.augment==rule:relic!=null?x.augment.StartsWith("relic_"+relic+"_"):
     skill!=null?Coach.AugmentSkill(x.augment,a.State.Hero)==skill:Find(panel,Coach.AugName(x.augment,a.State.Hero))!=null);
   var hosts=selected==null?new string[0]:selected.hosts;
   var open=(visible==null?PlacementSockets(plane,title,z):visible.Select(v=>v.Slot).ToList()).GroupBy(slot=>slot.Id).ToDictionary(g=>g.Key,g=>g.First().Box);
   if(!grid&&open.Count==0){
      var held=bag.Select(b=>b.Id).Union(a.State.Owned).Where(Art.Items.ContainsKey).ToArray();
      open=ViewerSockets(plane,lines,held,z);
   }
   var eligible=open.Keys.Where(id=>SocketRules.Supports(rule,id)).ToArray();
   if(eligible.Length==0){
      a.Marks.Add(new Mark(Rectangle.Empty,"HOLD",open.Keys.Any(SocketRules.Reserved)&&rule!=SocketRules.BaseStats?
         "Save Daedalus sockets for Item Base Stats":rule==null||rule==SocketRules.BaseStats?"No empty socket confirmed":"Needs an active item with an open socket"));
      return;
   }
   var best=SocketRules.Preferred(coach.S,selected??new Row{augment=rule},eligible);
   string reason=rule==SocketRules.BaseStats?"Item Base Stats · empty socket":
      rule=="item_active_bonus"?(best=="item_phase_boots"?"Boosts Phase speed and duration":"Boosts this item's active ability"):
      rule=="item_extra_charge"?"Extra charge for this item's active":
      relic!=null?DB.Name(relic)+" · empty socket":
      skill!=null?DB.Name(skill)+" · "+(DB.Skills[a.State.Hero].Contains(skill)?"rank "+Coach.AugmentRank(a.State,skill):"skill learned")+" · empty socket":
      hosts.Contains(best)?"Empty socket · common pairing":open.Count==1?"Only confirmed empty socket":"Empty socket · favor gear you will keep";
   a.Marks.Add(new Mark(open[best],"SLOT NOW · "+DB.Name(best),reason));
 }
}
}
