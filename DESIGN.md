# Midway of Madness guide

## What the player wants

Earn **Cosmic Chaos Baby Roshan** while playing solo queue. Rank team fit and courier priority only among heroes still missing from the courier checklist. After the draft, show how offers fit the build and keep detailed shopping advice on the Plan tab.

**Starting progress — 1/31 cleared, 30 remaining.** The player confirmed Sniper earned courier credit. Exclude him and every other credited hero from both rankings. Read hero availability separately during the draft.

| Draft situation | What the player sees |
| --- | --- |
| Sniper has the best team fit but already earned credit | Skip Sniper. Show his red border when the draft checkbox is on. |
| Every remaining hero is taken, unaffordable or absent | No recommended hero |
| The same uncleared hero leads both rankings | One green square with a crown |
| A top pick still costs 100 Cogs and the player has enough | Its usual outline plus “Unlock · 100 Cogs” |
| The player has fewer than 100 Cogs | Only playable uncleared heroes can earn a recommendation |

## Confirmed in round one

| Decision | Agreed direction | What depends on it |
| --- | --- | --- |
| 1. Goal | Prioritize consistent wins and forgiving builds. Pursue exceptional combinations when they become available. | How much to risk on rerolls or a difficult build |
| 2. Difficulty | Pool every available numeric difficulty of 4 or higher for all evaluations and displayed comparisons. Require Tier 5 or higher for courier credit. | Which runs to compare and how to count courier progress |
| 3. Team | Assume solo queue. Adapt to each confirmed pick and favor self-sufficient heroes. | What to recommend with an incomplete team |
| 4. Coverage | Guide Cogs and permanent upgrades, draft, skills, Souvenirs, Augments, sockets, shop purchases, saving, pinning, rerolls, Antique recipes, lives and vendor deals. Keep combat quiet. | Which screens need recognition |
| 5. Live guidance | Recognize visible choices locally. Use a green click-through square. The player makes every input. | [How the guide interacts with Dota](docs/adr/0001-keep-live-guidance-external.md) |
| 6. First setup | Windows, 2560 × 1440 borderless. Use English for recognition and labels. | Calibration and test cases |

## Courier requirement

Defeat Cogliacci on Puppet King or higher with each of the 31 heroes. The first qualifying win with a hero advances the courier counter. Unlocking every hero and collecting every Souvenir are separate achievements. [Shrine Codex lists the requirements](https://shrinecodex.com/midway-of-madness/achievements) and [Esports.gg identifies the courier reward](https://esports.gg/guides/dota-2/midway-of-madness-dota-2-all-rewards-and-their-requirements/).

The installed [English game text](https://github.com/SteamTracking/GameTracking-Dota2/blob/a6846078c37ce3f64bb79f5d2e8cae51a21718f1/game/dota/pak01_dir/resource/localization/dark_carnival_game_mode_english.txt#L823-L827) confirms the distinction. The all-hero achievement displays difficulty 5 despite a different number in its internal name.

## Confirmed in round two

| Decision | Player direction | What depends on it |
| --- | --- | --- |
| 7. Draft | Show team fit and courier priority among uncleared heroes. Update both when a teammate picks. | How to show a hero who leads both lists |
| 8. Harder heroes | When two uncleared heroes have similar chances, use a favorable team to clear the harder hero. | How team fit and a hero’s usual difficulty affect the ranking |
| 9. Existing progress | Draft room and the in-game draft can outline cleared heroes in red. | Both rankings exclude every clear even with outlines off. |
| 10. Cogs | Reserve 100 Cogs for one unlock while heroes remain locked. Recommend permanent upgrades with the rest. | When to suggest unlocking a hero during the draft |
| 11. Display | Outside the draft, outline one target and add a short reason. Show text alone for saving. Remove the square when a choice changes or cannot be identified. | What to show during rerolls, obstructed menus and unclear choices |
| 12. Strategy | Use the reviewed video priorities when applicable. Fall back to the combined Tier 4+ sample. Check the build, available gold, stage and team before acting. | How to handle sparse team combinations and balance changes |

[Players report](https://www.reddit.com/r/DotA2/comments/1ynbwca/please_add_indicator_in_the_midway_of_madness/) that hovering over the achievement reveals missing heroes and that heroes can be unlocked during the draft. Reading this tooltip automatically on the player’s setup remains untested. [Dota Antiques](https://dotaantiques.com/guide) lists a hero unlock at 100 Cogs.

## Confirmed in round three

| Decision | Agreed direction |
| --- | --- |
| 13. Courier credit | Start with Sniper cleared. The player’s other unlocks are unspecified. |
| 14. Draft labels | Use green for team fit, gold for courier priority and a single crowned green square for a shared winner. Red outlines indicate completed heroes. |
| 15. Affordable unlocks | Include heroes the player can afford to unlock now. Show the Cog cost on the recommended portrait. |
| 16. Build changes | Reassess the plan after each meaningful choice. Switch when the expected benefit outweighs the cost of replacing useful gear, delaying purchases or losing synergies. |

If a new Souvenir favors spell damage, compare the spells the player has already leveled, their sockets, owned items, remaining shops and current gold. Recommend the first useful step of the stronger plan. Reevaluate from what the player actually chooses.

## Confirmed in round four

| Decision | Agreed behavior | What to verify |
| --- | --- | --- |
| 17. Skill points during combat | When a point is available and the next ability is identifiable, show only a small outline on its level-up button. Keep explanations and other guidance out of combat. | The mark goes away when the player spends the point, even if they pick another ability. |
| 18. Courier tracking | Start with Sniper and add each confirmed qualifying win once. Allow manual corrections. Two matching scans of the Puppet King achievement tooltip replace the checklist when the portraits agree with the printed count. | Correct missing and extra checks together. Incomplete scans preserve saved progress. Hero unlocks stay separate. |
| 19. Setup and privacy | Launch a Windows app before playing. Provide an alignment preview and a hide/show hotkey. Recognize visible Dota content locally, discard frames after use and save no screenshots during ordinary play. | Hide marks when Dota loses focus, the game leaves Midway, or a screen is unreadable. Check alignment at 2560 × 1440 in English. |
| 20. Data updates | Check for updated guide data at launch, use a local copy throughout the run and flag outdated information after a balance change. Keep screenshots and player progress on the PC. | A failed update leaves the last working version intact. No connection is needed to make a decision during a run. |

English text recognition is installed. The release gate checks 41 archived screenshots and synthetic screens. Live alignment and recognition remain unverified. See [Start here](START%20HERE.md) for calibration and corrections.

## Adaptive planning for 4.0

Version 4.0 uses [one build plan](docs/adr/0002-share-a-build-plan-across-decisions.md) across decisions for all 31 heroes. The offline release checks exercise the examples below. Live accuracy and response time still require live measurements.

### Confirmed in planning round one

| Decision | Agreed behavior | Example or check |
| --- | --- | --- |
| 21. Planning through the run | From the start, connect the immediate action, goals before the next boss and intended final build. Reassess all three after a meaningful change. | If a player takes a different Souvenir, revisit the next skill, intermediate purchases and the final build together. |
| 22. Saving for a goal | Compare each purchase with the cost of delaying a stronger option. A player can save for a goal while leaving the shop slot open. Apply the exceptional offer rule in decision 66 before suggesting a pin. | With Napalm Array and 4,900 gold, distinguish a normal Daedalus from an exceptional offer for that same item. |
| 23. Video exceptions | Start from the hero’s video priorities and stage timing. A substantially stronger combination can override them. Require stronger evidence for an explicit warning and explain significant departures. This refines decision 12. | If a previously discouraged item becomes the best choice, identify the confirmed interaction and the benefit that justifies the change. |
| 24. Uncertain information | Continue planning with known facts. If every plausible reading supports the same action, give that action. Ask for a tooltip only when the hidden detail could change the choice. | A Legendary Flak Cannon icon alone cannot establish which stat it improves. A choice that depends on that stat should prompt inspection. |
| 25. Showing the plan | Show the build direction, item goals and next boss in a collapsible Backstage panel. Keep routine shop decisions and their explanations in the desktop guide. | Hide the panel during combat and retain only the existing skill-point cue. |

### Planning example — Gyrocopter with Napalm Array

At 4,900 gold, spending 4,800 on Octarine Core leaves 100. If Daedalus at 5,200 is the stronger target and it is safe to wait, the player can save toward it. A normal Daedalus can fit the plan and still leave the slot open for a fresh offer. Being 300 gold short alone never earns a pin.

If this particular Daedalus also carries an exceptional Item Base Stats roll, preserving it until the next shop may justify giving up a fresh offer. Explain the modifier when recommending **Pin Daedalus**. Once the pin is confirmed, show **Save 300 more gold**. If the player buys Octarine Core instead, revise the plan from the confirmed purchase and wallet. The final shop has no later purchase opportunity.

### Confirmed in planning round two

| Decision | Agreed behavior | Example or check |
| --- | --- | --- |
| 26. Switching builds | Change direction only for a substantial improvement after accounting for gear, learned skills, attached augments, replacement costs and remaining stages. Require a larger advantage later in the run. | A late spell souvenir alone gives little reason to replace a heavily invested attack build. |
| 27. Combined effects | Evaluate the joint effect of abilities, items, augments and souvenirs. Account for verified stacking rules, limits, diminishing returns and redundant bonuses. | Napalm Array scales with attack damage. Counting a critical strike multiplier on the trail would require separate evidence. |
| 28. Unavailable targets | Make the gold reserve flexible. Give visible and pinned offers more weight than an item that may never appear. Accept a viable alternative as the stage goal approaches. | A purchase rate among offers cannot predict the next shop. Avoid promising a specific future income or offer. |
| 29. Survival | Prioritize a life at zero spare lives. Track visible teammate hearts and consider team survival before bosses. Favor build progress when safe and immediate improvements in the final shop. | An unreadable teammate heart count stays unknown. Keep the player's confirmed count separate from the team total. |
| 30. Rerolls | Use expiring free rolls when beneficial. Allow paid rolls for a meaningful target within a budget that preserves the ability to purchase it and covers other commitments. Recheck the price, wallet and offers after each roll. | With 1,303 gold, an 800-gold life reserve and a 500-gold target, only 3 gold remains for rerolls. Skip a 190-gold roll. |
| 31. Selling gear | Recommend a specific replacement when its advantage justifies the sale. Compare remaining usefulness, attached augments, future recipes, resale value and replacement cost. Show what the player would lose before suggesting a sale. | Never count projected proceeds as current gold. Recheck inventory and gold after the player acts. |

### Implementation priority — vision reliability

Establish how accurately the guide reads each decision before tuning the planner. Test the facts the guide recognized separately from the action it recommended. A correct purchase highlight can conceal a misread wallet or an invented souvenir. A correct reading followed by a poor purchase calls for a change to the decision rules.

### Confirmed in planning round three

| Decision | Agreed behavior | Example or check |
| --- | --- | --- |
| 32. Independent recognition | [Separate recognition from strategy](docs/adr/0003-separate-recognition-from-strategy.md). Report all visible offers, including unaffordable, owned and discouraged choices, with their status. | Changing the hero strategy must leave the recognized shop unchanged for the same observations. |
| 33. Cross-checks | Combine English text recognition, dedicated digit reading, installed artwork, layout, color, consecutive frames and optional local Dota data where available. Cross-check important facts using independent evidence. | Distinguish a crossed-out list price from the current price. Reprocessing one image cannot confirm a second observation. |
| 34. Timing | Allow another 300–500 ms for confirmation when it prevents a wrong action. Withdraw stale highlights on a confirmed change immediately, even while checking the replacement. Keep combat skill prompts responsive. | A reroll that replaces one offer in the same position invalidates the old target. |
| 35. Run memory | Track individual item copies and their sockets, including rarity, effects and drawbacks as evidence becomes available. Distinguish confirmed, previously confirmed, uncertain and unknown facts. | Inspecting another unit cannot replace the player's build. A hidden rank, empty-looking covered slot or unreadable gold amount cannot establish zero. |
| 36. Diagnostic recording | Offer a local, opt-in mode for conflicting amounts, unrecognized icons, missing advice, unexpected gear changes, unclear augments and shop transitions. Save the clean image, a marked copy and the guide's reading of the incident. Bound storage and provide a delete control. | With diagnostics off, ordinary play saves no automatic screenshots. Preserve the existing manual screenshot control. This qualifies decision 19. |
| 37. Release requirements | Prioritize English 2560 × 1440 borderless, retain lower-resolution checks and grow the reference set. Report offline results and live validation separately. | Apply the targets below. Passing the existing 41 screenshots alone cannot establish live accuracy. |

### Vision acceptance targets

These targets apply to the planned version. Live performance remains unverified.

| Measure | Target |
| --- | --- |
| Correct critical fields on readable reference screenshots | 100% |
| False ownership confirmations in regression tests | 0 |
| Incorrect purchase prices in regression tests | 0 |
| Stale recommendations after confirmed purchases in regression tests | 0 |
| Incorrect hero changes while inspecting other units in regression tests | 0 |
| Successful recognition of stable, readable decision screens in live testing | At least 99% |
| Typical time from a stable menu to a recommendation | Under one second |

### Confirmed in planning round four

| Decision | Agreed behavior |
| --- | --- |
| 38. Calibration runs | Opt in to local recording of decisions, successful readings, transitions and periodic samples so that missed screens can be found. Replay images, readings and guidance offline. |
| 39. Vision inspector | Show what the guide read, the evidence and confidence for each field, and summary counts. Select a field to check its image region and correct the expected value. |
| 40. Corrections | Keep corrected examples separate from automatic learning. Explicitly approved examples survive cleanup and become required checks for future builds. |
| 41. Report a failure | Use Ctrl+Alt+F7 to save a clean and marked copy of the same observation with its facts, recent context and explanation. Keep the ordinary screenshot shortcuts. |
| 42. Storage | Start with a configurable 5 GB local allowance. Retire the oldest unprotected diagnostics first. Provide a delete control and never upload recordings. |
| 43. Delivery | Separate recognition and validate state in 3.4, add inspection and diagnostics in 3.5, then expand replay and coverage in 3.6. Validate vision before changing the planning policy for 4.0. |

### Final boss equipment

44. Every hero reserves slot 6 for Wind Waker by default. Choosing Eul’s ends the escape plan at that milestone. Start pursuing Eul’s Scepter of Divinity and Wind Waker at Stage 3-1. Prefer Wind Waker if affordable. A Wind Waker covers both goals. An ally’s item does not cover the player's goal. Retain the last-life priority and require a verified shop price before recommending a purchase.

## In-game build planning after 4.0

Decisions 45–74 define the 4.1 guide. The preceding sections describe earlier releases.

| Decision | Agreed behavior |
| --- | --- |
| 45. Final build | Plan six equipped items and up to two alternatives across all heroes. Only items with no further upgrade available to this hero qualify. Carry a video target’s priority to its sole eligible final upgrade once. Reserve one slot for a boots upgrade the hero can craft and keep any existing boots investment. Apply these rules to optional model reviews. Count Wind Waker and its Eul’s milestone as one slot. Keep decision 44 in force. |
| 46. Shop markings | Show the final items that still need each offer in six-slot order, once per destination. Include limited offers and whole items. Recalculate when the build changes. Reserve shop prompts for zero spare lives. Show the life offer or the shortfall even with the panel hidden. |
| 47. Components | Follow the chosen recipe down to its first ingredients, even under a different shop heading. Mark at most as many offers of each part as the player still needs, cheapest first and unreadable prices last. Skip unavailable offers. |
| 48. Shared parts | Count each copy once. If Eul’s and Spell Prism each need a Void Stone, allocate the first stone to the higher priority goal and keep the other need visible. A completed intermediate item covers its own ingredients. |
| 49. Replanning | After each confirmed new souvenir, reconsider direction, item goals, components, skill order, augment targets, reserves and next action together. Account for switching costs and retain useful investments. A shop offer alone cannot change which souvenirs the hero owns. |
| 50. Augments | Aim for six to eight specific modifiers that advance the build. Grade each readable augment in the shop, on socket cards and in item tooltips from S to D, using ? for uncertain reads. Keep equipped augments separate from shop offers. Check build fit before rewarding rarity. Include modifier premiums in both component and whole-recipe decisions. Reserve Crystalys and Daedalus sockets for Item Base Stats. |
| 51. Backstage | Show a collapsible side panel only during shopping breaks. Show only the six final items in the clickable row. Keep alternatives under Options on the Plan page. Keep the direction, priority augments and souvenirs, and final boss readiness. Omit the focus and budget rows in the shop. A combat dialog must leave the panel hidden. |
| 52. Strategic review | Allow an optional language model to review the plan after meaningful changes. Keep recognition, prices and immediate decisions local. The full guide must work without an API key. |
| 53. Souvenir comparisons | Place the signed difference from the same hero’s Tier 4+ baseline beside each shop or reward icon, using a % suffix. Explain synergy separately from measured results, including when the two signals disagree. |
| 54. Tier 4+ throughout | Use the same pooled Tier 4+ population for every evaluation and displayed comparison regardless of the selected difficulty. Weight rates by the corresponding sample sizes. Exclude lower tiers and the combined “all” bucket. The selected difficulty still determines courier eligibility. |
| 55. Synergy | Rate each offered souvenir against the souvenirs the player owns as Exceptional, Strong, Conditional, Neutral or Conflicting. Name the relevant partner and explain the benefit, condition or conflict. Keep uncertainty about an interaction visible. |
| 56. Combination evidence | Compare runs for the same hero holding the current souvenirs with and without the offered souvenir. Show the signed difference when comparable observations exist. Keep the mechanical assessment usable independently. Never infer the pair’s win rate from two individual rates. |
| 57. Key souvenirs | A verified exceptional interaction can justify a gold star even with a negative win rate difference. Two descriptions naming the same abilities are insufficient. Show the reason for an exception. |
| 58. Confidence | Show sample sizes, flag limited or outdated evidence and reduce its influence on recommendations. Account for balance changes. Missing statistics remain unknown. |
| 59. Wishlist | In Backstage, show up to three of the strongest souvenirs the hero could still acquire. Refresh the list after each confirmed build change. Reserve gold stars for key souvenirs. |

### Shop and build strategy

| Decision | Agreed behavior |
| --- | --- |
| 60. Replay analysis | Calculate Tier 4+ souvenir combination results offline from historical replays and distribute the summaries with the guide. Include wins, losses and sample sizes. Account for the extra chances to collect souvenirs in longer runs. Label final combinations separately from choices made at a particular stage. |
| 61. Core items | Reserve components internally for three priority items. Add the chosen escape path from Stage 3-1 onward. |
| 62. Recipe routes | Highlight the preferred route based on owned parts, costs and availability. Show other valid routes on inspection. Mark the required copies along the preferred route as described in decisions 47 and 48. |
| 63. Build fit | Recommend physical damage equipment on a spellcasting plan only for a verified interaction or a meaningful defensive benefit. Explain the benefit. If no useful purchase exists, consider saving or a budgeted reroll. Apply this to video priorities and components too. |
| 64. Standalone augments | Prioritize equipment progress over buying ordinary standalone augments. Allow exceptional synergy, a meaningful ability breakpoint or surplus endgame gold. Rarity alone is insufficient. For Amplifier purchases, verify both a positive augment and room on the same item. Check adjacency for Adjacent Amplifier. |
| 65. Inspection | Place upgrades above Dota’s tooltip when space allows. Skip automatic charts for items with no further upgrades in the hero’s Midway crafting pool. Keep destination icons on visible planned ingredients after the pointer moves away. A limited sale can supply a finished item without unlocking its recipe. Inspecting an item cannot change the plan, pin or recommended action. |
| 66. Pinning | Leave the slot open by default. Require an exceptional, build-relevant offer unless the late escape exception in decision 71 applies. In both cases the player must lack the gold to buy now, have a realistic chance to afford it soon and be able to wait safely. Require a pinnable slot and another shop. Explain why the offer is worth giving up a fresh option. A final item icon, small shortfall, discount or rarity label alone never qualifies. |
| 67. Keeping a pin | Maintain an existing commitment while it remains worthwhile. Recommend switching only after a material improvement or a confirmed change to the plan that invalidates the old choice. Explain what changed. A small score fluctuation, hover or uncertain reading cannot justify a switch. |
| 68. Reserved components | Warn before a purchase would consume a copy needed for another core goal. Identify the component and the affected goal. For example, advise preserving Boots of Speed for Force Boots if buying Phase Boots would use the only reserved pair. |
| 69. Optional model review | Allow the model to propose a revised six-item plan and alternatives using structured game facts and verified mechanics. The local planner validates proposals against the current run and continues guiding the player independently under decision 52. |

### Final decisions on pins, statistics and AI

| Decision | Agreed behavior |
| --- | --- |
| 70. Pin limit | Usually keep zero or one pin across the shop. Consider a second only in extraordinary circumstances when both offers justify the lost shop space and the player has a realistic way to pay for both. Count existing pins. Keep one immediate action on screen. |
| 71. Late escape exception | Approaching the Grand Finale, an ordinary Eul’s or a planned Wind Waker may earn a pin if the player owns neither, can reasonably afford it at the next shop and can safely wait. Prioritize the last life. Earlier stages use the strict rule. Owning Eul’s removes this exception for Wind Waker. Never pin in the final shop. |
| 72. Paid souvenir offers | Show the overall Tier 4+ difference from the hero baseline alongside synergy. On hover show the purchase sample’s difference separately. Keep both distinct from purchase frequency and results for combinations. |
| 73. Private strategic reviews | When the player enables [optional AI review](docs/adr/0004-keep-live-decisions-local.md), share only structured gameplay facts needed for planning. Exclude player identities, screenshots and recordings. Request a review for a confirmed new souvenir, a completed major item or a new stage. An ordinary shop refresh, hover or repeated frame does not trigger a review. |
| 74. Plan changes | Discard stale replies. Validate proposed changes against the latest confirmed build, verified mechanics and local constraints. When a review changes the plan, briefly explain the change, its reason and which goals lost priority in Backstage. Continue local guidance while waiting or if a review fails. |

### Choosing endgame items in Backstage

Keep boots in slot 1 and the personal escape in slot 6. Wind Waker is the default escape. Slots 2–5 hold the other four items. Keep stars off shop equipment. In inventory and backpack slots, place one final item icon on the upper left of each assigned component. Mark each completed item from the six with a small gold star. Leave spare copies unmarked. Key souvenirs retain their wishlist stars.

Show each souvenir’s icon beside its name in **Wishlist**. In **Augment targets**, show the icon of the affected ability or souvenir beside each target. General augments use their own icons. Both lists mark key entries with a gold star on the right and collapse independently. The guide treats the three highest-priority augment targets in the current plan as key.

Click one of the six final items to see its crafting steps and a closed **Replace with** field below them. Clicking another item switches recipes with the list closed. Clicking the same item again closes the recipe. Open the list by clicking the field or arrow, or by typing in the field. Only choosing a replacement changes the plan.

Show the icon and name on the left and a letter grade on the right. Order replacements from **S** (highest) through **A**, **B**, **C** and **D**, starting with the guide’s picks and then using the hero’s run data. When there are up to five replacements, assign S through D in order. For longer lists, assign S to the first, A to positions 2–3, B to 4–8, C to 9–16 and D to the rest. Typing filters the list without changing grades or slot restrictions. Hide conflicts with a costly component reserved for another goal.

Below the ranked choices, show items already in the six as **IN PLAN** and finished items unavailable to this hero as **UNAVAILABLE**. These labels replace the grade and apply equally to regular items, boots and Antiques. Both groups are searchable. Clicking a labelled row does nothing, and keyboard selection skips it.

| Selected item | Eligible replacements |
| --- | --- |
| Boots | Every other finished pair the hero can craft. If there is no other pair, explain why the list is empty. |
| Wind Waker | Eul’s Scepter of Divinity. Stop the escape plan at Eul’s and drop the remaining Wind Waker upgrade from shopping advice. |
| Eul’s Scepter of Divinity | Wind Waker |
| Other endgame item | All eligible finished items for that hero outside the boots and personal escape slots |

Choosing a replacement creates a **[pinned endgame item](GLOSSARY.md)**. Keep it in that position for the current hero and run through souvenir changes and automatic reviews. Update shop highlights immediately, including the parts still needed. A pin changes neither owned gear nor shop offers. Apply the usual build-fit and affordability checks before recommending a purchase, even when the player has explicitly pinned the route.

**Reset** beside a pinned item returns that slot to the current guide plan. **Reset all** releases every item pin. Both use the latest souvenirs. A new hero or run starts without item pins.

### Pin decisions in the shop

| Situation | In-game guidance |
| --- | --- |
| A needed Ring of Health appears under another recipe | Show Spell Prism beside the ring. Hover to see the path through Perseverance and Quickening Charm. The icon alone gives no reason to pin. |
| A player pins Dragon Lance and Sange moves slightly ahead on the next scan | Keep the existing pin. Explain a switch only when the new advantage is substantial or the old plan has become invalid. |
| A late shop offers ordinary Eul’s, another shop remains and the player lacks a personal escape | If buying now is safe and affordable, prefer buying. Otherwise consider a pin only when the next shop is realistically within reach and the player can wait. |
| The player owns Eul’s and sees ordinary Wind Waker | Prefer Wind Waker unless the player pinned Eul’s. Apply the standard pin rule because the minimum escape goal is met. |
| The Grand Finale is next | Spend from the verified balance or recommend a useful action for this fight. Never reserve a shop slot for a future visit. |

### Worked example — Snapfire with Dragon Shells

Use the player’s shop sequence as an acceptance test for a confirmed spellcasting plan. The guide exercises these checks with simulated shop readings. The screenshots alone cannot establish an optimal purchase in every shop.

| What the player sees | Expected guidance |
| --- | --- |
| Stage 2-1 · 2,846 gold · Pavise, Kaya and Aether Lens | A possible Solar Crest upgrade alone cannot justify recommending Pavise. Identify the build goal or concrete defensive need behind any green purchase. |
| Stage 2-2 · 4,757 gold · the player hovers over Aether Lens | Keep the same plan and action as before the hover. Inspect Lens at the visible sale price of 1,680 gold. The 2,100 in its tooltip is the list price. If a target is hidden, suppress the obscured mark until the shop is readable again. |
| Stage 2-3 · 5,443 gold · Eul’s and a discounted Blade of Alacrity | Defer Eul’s until Stage 3-1. Shared ingredients may still advance another active goal. A video preference for Dragon Lance cannot by itself justify buying the blade. Evaluate the visible drawbacks and reserves before choosing a purchase. |
| Stage 2 finale · 9,259 gold · Boots of Speed and Aether Lens owned | With Force Boots planned, warn that Phase Boots would consume the reserved boots. Mark Force Staff and its missing parts according to the priority of Force Boots. |
| Stage 3-1 · 11,455 gold · Crystalys and Vambrace | With both Bracers already owned, show both as covered on the applicable Vambrace route. A Daedalus timing in the video alone cannot make Crystalys the caster’s next purchase. |
| Stage 3-2 · 13,949 gold · Mask of Madness with Scatterblast modifiers | Evaluate the modifiers separately from the recipe. A useful spell modifier on a component cannot by itself justify finishing Mask of Madness. |

The player also reported buying Autocannon around this stage. Test that paid offer separately from the captured Mask of Madness shop. Seeing the offer allows inspection. Only a confirmed acquisition changes the wishlist and triggers replanning.

#### Autocannon inspection

In the December 20 snapshot, Snapfire won 8,166 of 25,665 Tier 4+ runs (31.82%). The [data source](https://github.com/madonchik123/dc-build-brain/blob/main/tools/aggregate.py) smooths estimates. The [guide](Source/GuidePool.cs) weights them by sample size across the available tiers.

| Tier 4+ sample | Estimated win rate | Difference from Snapfire | Sample size |
| --- | ---: | ---: | ---: |
| Autocannon in final build | 27.97% | −3.85% | 3,769 |
| Autocannon bought as a limited offer | 29.47% | −2.34% | 161 |
| Spread Shooter in final build | 40.08% | +8.27% | 9,026 |

Compute differences before rounding. The purchase sample and the final build sample can overlap. Neither isolates a Stage 3 purchase alongside Dragon Shells. Keep the first line visible when inspecting the paid offer and add the purchase line beneath it.

> **Autocannon · −3.85%**\
> Conditional with Dragon Shells · Needs enemies near you during Kisses\
> Bought · −2.34%

Autocannon fires Scatterblast during Mortimer Kisses if an enemy is within 565 base range. Dragon Shells adds knockback and a burn to Scatterblast. A player casting from safety may get few extra blasts. The two descriptions suggest a possible interaction but leave the effects of automatic casts unverified.

Leave Autocannon unstarred on this evidence. The guide can explain the possible interaction even when the combination win rate is unavailable.

### What the replay data could establish

[DC Build Brain publishes replay batches](https://github.com/madonchik123/dc-build-brain/releases/tag/dc-brain-rows). The [replay records](https://github.com/madonchik123/dc-build-brain/blob/main/parser/src/extract.rs#L487-L528) include hero, difficulty, result and final loadout. These fields could support a Tier 4+ win rate for runs ending with a given combination. The [round summaries](https://github.com/madonchik123/dc-build-brain/blob/main/parser/src/extract.rs#L78-L96) omit souvenirs. They cannot reliably establish which ones the hero held when an offer appeared.

The [offline analysis](docs/build-combinations.cjs) restricts both groups to Tier 4+ matches that reached at least round 13. The December 16–20 batches contain 15,118 such matches. Snapfire with Dragon Shells won 22 of 56 with Autocannon (39.3%) and 185 of 405 without it (45.7%). These final sets may contain other souvenirs and the first group is small. They cannot measure the effect of buying Autocannon in Stage 3.

The guide lowers the weight of souvenir evidence older than 14 days and removes statistical stars until refreshed. An installed Dota build outside 7044 and 7045 also lowers the weight and suppresses statistical stars. A release number is a conservative signal. Changes within the same build may go undetected. Each combination comparison shows its separate batch dates and freshness warning. The bundled combination results stay separate from online updates. Regenerate them with Node as described in the analysis script.

## Choosing the evidence for each recommendation

The examples use snapshots checked on December 19, 2026. The desktop build uses the DC Build Brain aggregate directly, with names, recipes and other facts from the installed game. The websites and video below informed the design. The app uses local data for immediate decisions. The player can enable [optional AI review](docs/adr/0004-keep-live-decisions-local.md) of longer-term equipment choices. Figures change as more runs arrive.

| Decision | Useful evidence | Limit |
| --- | --- | --- |
| Who fits the current draft? | [DC Build Brain](https://github.com/madonchik123/dc-build-brain) records wins and losses by difficulty and hero pairing. [DotaTrack](https://dotatrack.com/dark-carnival/tier-list/puppet-king) displays the same data, including 131,609 Puppet King runs in its December 18 update. | Pair results give partial evidence about a full team. The [collector](https://github.com/madonchik123/dc-build-brain/blob/main/tools/collect_ids.py) usually skips runs under ten minutes, missing some early losses. |
| What build can work with this Souvenir? | [MidwayMadness Run Advisor](https://midwaymadness.org/run-advisor) covers 31 heroes and 79 routes, while [Player Builds](https://midwaymadness.org/builds) shows successful combinations that can be filtered by difficulty. | Submitted wins establish feasibility. The advisor reconstructs chapter purchases from finished builds. |
| Which option should the player take now? | Compare visible offers against the hero’s actual items, ability levels, gold and stage. The [replay parser](https://github.com/madonchik123/dc-build-brain/blob/main/parser/src/extract.rs) records shop offers and purchases by round. | It groups rerolls within a round. The [aggregate skill order](https://github.com/madonchik123/dc-build-brain/blob/main/tools/aggregate.py) describes winners only. Neither establishes what would have happened with a different choice. |
| What changed after a patch? | Check current game descriptions and [MidwayMadness change notes](https://midwaymadness.org/changelog). [MidwayGuidebook](https://github.com/FinalWeaponX/MidwayGuidebook#reading-the-numbers) documents how it separates evidence for changed builds. | The date a summary was published does not establish that all its matches used the current balance rules. |

### Why Sniper’s two percentages differ

[MidwayMadness](https://midwaymadness.org/best-heroes) lists Sniper on 903 of 2,981 submitted winning teams across difficulties, a **30.3% pick rate among wins**. [DotaTrack](https://dotatrack.com/dark-carnival/sniper?d=5) reports a **30.2% win rate** across 35,446 sampled Puppet King runs with Sniper. The first asks how often winners played Sniper. The second asks how often Sniper’s team won. Neither predicts this player’s chance in a specific lobby.

### What the videos add

The [31 hero priorities](Source/Data/strategy.tsv) use chapter times from [thewondercow’s updated sheets](https://www.youtube.com/watch?v=MWS-WJSN5g0&t=615s). Selected opening souvenirs only affect the door prize. The item plan favors gear owned by Stage 3-1. A delay lasts through that shop. The vendor plan uses selected hero-specific Take and Skip results from the adjusted comparison. The app stores those decisions and uses its own local data for fallback choices and the separate ALT comparison. It does not run the creator’s model.

The ability lists retain the order derived from [the earlier analysis](https://www.youtube.com/watch?v=VjzXnWd2TuE) and common Tier 4+ openings. A matching souvenir can favor an alternate list. The guide preserves that list’s first basic skill and special skill positions. It gives the higher of the two remaining basic skill priorities to a souvenir match, using the current build to break ties. The overlay takes the first visible level-up button in priority order. Away from the HUD, the planner estimates availability using ranks and early unlocks.

The [video review](docs/video-review.md) records the evidence and decisions for both guides. [Eldritch scoring](Source/Eldritch.cs) uses pooled win-rate differences for pure penalties. Positive augments retain their grade and purchase priority when paired with a penalty. Badge cutoffs and the use of the same estimates for door prizes are guide decisions. The door panel separates opening outcomes, pick frequency and final ownership.

[Upgrade milestones](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1411s) use local board costs. The same ordered plan drives the pre-match board, Strange Exchange priorities and guide. Temporary directions between milestones and the path after 50 points are app decisions.

The creator covers [pinning and rerolls at 18:58 in the original analysis](https://www.youtube.com/watch?v=CyHEiwndAuc&t=1138s). A [community summary of pinning](https://midwayofmadnesss.wiki/guides/shop-pins-rerolls/) explains the cost of keeping a column. An unusually valuable discount or an exceptional augment may merit consideration under decision 66. The guide must still justify the value of this specific offer for the current build.

The 4.0 rules for a goal within 900 gold, a 20% discount, combining two major held items and the two-pin limit are guide choices. None of those conditions establishes exceptional value by itself.

### Earlier analysis

Thewondercow’s [December 7 replay study](https://www.youtube.com/watch?v=CyHEiwndAuc) covers 21,987 replays. The [shop chapter](https://www.youtube.com/watch?v=CyHEiwndAuc&t=785s) and [pinning and reroll chapter](https://www.youtube.com/watch?v=CyHEiwndAuc&t=1138s) suggest testing how earlier decisions affect what to do next. [Valve introduced Puppet King on December 9](https://steamcommunity.com/games/dota2/announcements/detail/689775938650508006), so the study cannot directly measure results on that difficulty.

Suppose a player needs one more piece for an Antique and has enough gold to reroll twice. Check the remaining shops, owned components, prior offers and whether spending the gold now would leave enough for the purchase. Compare saving, pinning and rerolling. Use free rerolls when the next fight is a boss and there is a specific target, or when spending the remaining budget before the Grand Finale.

The [creator’s explanation](https://www.reddit.com/r/DotA2/comments/1yfhtzc/the_hidden_math_that_lets_you_break_dotas_new/) describes how observed upgrade frequency differed from the multiplier in the [game configuration](https://raw.githubusercontent.com/SteamTracking/GameTracking-Dota2/master/game/dota/pak01_dir/scripts/dark_carnival_game_mode.vdata). A weight of 12 is insufficient evidence to promise twelve times the chance of seeing a particular item.

## Cases for testing the design

- **Sniper wins again.** Keep progress at 1/31. A qualifying win with a second distinct hero brings it to 2/31, even if the result screen appears twice.
- **One hero leads both lists.** Display one crowned green square. Verify that a teammate taking that hero replaces the recommendation.
- **An unlock becomes affordable.** A locked hero would complete the team. Exclude that hero at 99 Cogs and include them at 100 with the cost visible.
- **An ally changes the draft.** Two teammates have picked heroes that clear waves well. The third picks a strong boss killer. Revisit which role the team still needs before the player locks in.
- **An offer changes the plan.** A Souvenir makes an ability useful much earlier. Reconsider the next skill point and purchases together.
- **The player changes difficulty.** For the same data snapshot, Snapfire’s baseline, the Autocannon comparison and the statistical rankings stay the same on tiers 4 and 5. Only the tier 5 win qualifies for courier credit in this comparison.
- **The player acquires a wishlist souvenir.** Remove it from the wishlist, reevaluate the remaining candidates against the new build and refresh the shop markings. A covered HUD or a highlighted offer cannot establish ownership.
- **Only individual results are available.** Show each souvenir’s individual difference and the synergy explanation. Leave the combination result unknown. A shared ability name alone cannot earn an exceptional rating or a gold star.
- **The player ignores the square.** The player buys a different item. Use the actual purchase and remaining gold for the next decision.
- **Nothing is worth buying.** Show a short saving recommendation without outlining an item.
- **The shop changes.** A reroll puts a different item in the same position. Remove the old square before recommending the next action.
- **A core offer is ordinary.** Show its final item icon. Keep the slot open even if the player is just short of the price. With an exceptional modifier on the same offer, check affordability, safety and remaining shops before recommending a pin.
- **The player hovers over Aether Lens.** Inspect the recipe. If the tooltip hides another column, preserve the plan and withdraw any obscured target as necessary. The tooltip alone cannot cause a switch to Mithril Hammer or a pin change.
- **A recipe would spend reserved boots.** With one pair allocated to Force Boots, flag the conflict on Phase Boots. A spare, unallocated copy removes the conflict.
- **Two pins compete for the same gold.** Each offer looks affordable next shop on its own. Together they would exhaust the life reserve. Keep a single viable commitment and leave room for a fresh roll.
- **The player already has an escape.** Moving Eul’s to a different slot cannot trigger the late exception for ordinary Wind Waker. A teammate’s Eul’s cannot satisfy the player’s goal.
- **A paid offer lacks purchase data.** Keep the overall difference and synergy visible. Mark the purchase result unavailable. Never use purchase frequency as the purchase win rate.
- **An AI reply arrives after another souvenir.** The local plan has already adapted to the new souvenir. Ignore the old reply, including its explanation and proposed pins. A valid later revision names the new goal, displaced goal and reason.
- **The shop refreshes during a review.** Recheck visible offers and the wallet locally. Never apply advice for the previous shop to a replacement offer. The refresh alone cannot trigger another model request.
- **The model is unavailable.** Exercise the same decisions with no key, a timeout and an invalid response. The guide continues to show locally validated guidance. Check that optional review requests contain no player identifiers, images or recordings.

## Evidence and limits

[Valve’s event overview](https://www.dota2.com/cosmicchaos) describes the four-player format, variable encounters and persistent upgrades. [DotaTrack’s guide](https://dotatrack.com/dark-carnival/guide) describes difficulty rules and offer timing. [Dota Antiques](https://dotaantiques.com/guide) describes pinning, rerolls and Backstage deals.

[Valve’s Dota warning](https://www.dota2.com/newsentry/3677788723152833273) describes permanent bans for accessing client data during play. [Section 4 of the Steam Subscriber Agreement](https://store.steampowered.com/subscriber_agreement/?l=english#4) restricts unauthorized interaction and automation. Neither source explicitly approves a passive overlay that interprets visible pixels. Account risk remains uncertain.

See the [glossary](GLOSSARY.md) for the distinction between an offer, a recommendation and the player’s actual build.
