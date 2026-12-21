using System;
using System.Collections.Generic;
using System.Linq;

namespace Midway {
// Same eligibility and ranking in the desk and on visible Dota cards.
// A positive padlock reading takes precedence over a saved ownership flag.
internal sealed class DraftChoices {
 readonly HashSet<string> owned;
 internal readonly Pick TeamFit,Uncleared;
 internal readonly string Blocked;
 internal bool Shared{get{return Uncleared!=null&&Uncleared.Id==TeamFit.Id;}}
 internal bool Unlocked(string hero){return owned.Contains(hero);}
 internal DraftChoices(Coach coach,Profile profile,int cogs,IEnumerable<string> cards,
   IEnumerable<string> locked,IEnumerable<string> visibleOwned=null){
   owned=new HashSet<string>(profile.Owned);
   if(visibleOwned!=null)owned.UnionWith(visibleOwned);
   owned.ExceptWith(locked);
   var candidates=cards.Except(coach.R.Team).ToArray();
   var eligible=candidates.Where(id=>cogs>=100||Unlocked(id)).ToArray();
   TeamFit=coach.Rank(eligible,false,profile.Clears).FirstOrDefault();
   Uncleared=coach.Rank(eligible,true,profile.Clears).FirstOrDefault();
   if(Uncleared!=null)return;
   var remaining=DB.Heroes.Except(profile.Clears).ToArray();
   var next=coach.Rank(candidates,true,profile.Clears).FirstOrDefault();
   Blocked=remaining.Length==0?"All 31 heroes cleared":
     !remaining.Except(coach.R.Team).Any()?"All remaining heroes taken":
     next!=null&&cogs<100?(100-cogs)+(cogs==99?" more Cog for ":" more Cogs for ")+next.Label:
     "No uncleared hero in view";
 }
 internal string Why(Pick pick,int difficulty){
   if(difficulty<5)return (pick==Uncleared?"Uncleared":"Team fit")+" · Tier 5+ for credit";
   if(Uncleared==null)return Blocked;
   return (pick.Id==Uncleared.Id?"Courier pick · ":"Team fit · ")+pick.Why;
 }
}
}
