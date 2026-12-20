# Midway Guide 4.0 review

Two independent reviews compared the Vision Preview baseline `e4eac42` with `43e3cc3`. These are the original findings in their reported order, with the follow-up for each. The local [design](../DESIGN.md), [glossary](../GLOSSARY.md) and [shared plan decision](adr/0002-share-a-build-plan-across-decisions.md) supplied the requirements.

The [release report](../Guide%20data/4.0-report.txt) covers offline checks. The sale tooltip, spending transitions and backpack swap use simulated screens. Real matches are still needed to measure the live recognition and latency targets. An unreadable modifier can still require inspection.

## Standards

### Documented requirements

1. **Replacement.cs, lines 14–15, 36 and 53.** A zero gem detection could authorize a sale. An obscured icon is unknown under decisions 24, 31 and 35. The guide now asks for a check until two matching observations include the item, resale price and an explicit indication that all sockets are empty. Existing socket evidence protects the item.
2. **ShopBudget.cs, lines 16 and 23–29.** Offer IDs alone missed prices, side offers and augments. A wallet change alone could consume a paid roll under decisions 30 and 34. The stability check now includes components, prices, pins, availability and details. Counting a roll requires a matching spend and changed offers.
3. **ShopBudget.cs, lines 45–50 and RunPlan.cs, lines 51–59.** A paid search lost its target and estimated cost between the action and panel. Decisions 25 and 30 require both to describe the same goal. The search now carries its target and estimate through to the panel.
4. **Vision.cs, lines 23–24 and RunPlan.cs, line 18.** The panel could say to reroll while the overlay highlighted an unpin. The shared plan decision and decision 25 require one primary action. Both displays now use the same selected action.
5. **ShopPlan.cs, lines 173–175.** The guide used 800 to quote an exact life shortfall even with a different price visible. Decisions 29 and 33 distinguish estimates and actual offers. A readable price now takes precedence. The test checks 680 minus 500.
6. **RunPlan.cs, lines 43–47.** The intended build could exclude an earned video exception such as Mjollnir. Decisions 21 and 23 require the plan to reflect approved exceptions. Promoted items now enter the final build candidates.
7. **VisionFacts.cs, lines 74–80 and BuildPlan.cs, line 71.** Grouping by item type discarded duplicate copies and their investment. Decisions 26 and 35 require individual slots. Each socket now records its physical host, position, tier weight and identifiable effect. A changed duplicate layout drops uncertain associations.
8. **HeroReading.cs, lines 71–75.** Following another hero could inherit a pin, contrary to the shared plan decision. Switching hero now clears the pin, wallet history, socket evidence, team hearts and prior action.
9. **PlanningChecks.cs, lines 14–21.** Reprocessing one screenshot could certify its own heart counts under decision 33. Separate Oracle and Gyrocopter captures now check stable and changing counts. The single finale capture leaves allies provisional. A separate disabled shop row verifies the player's maximum lives.
10. **START HERE.md and VISION.md.** Old release labels and team-planning descriptions conflicted with the installed version. Both now identify 4.0 and describe the current workflow.

### Judgement calls

11. **Data Clumps.** Pin name, stage and price travelled separately. A single pinned offer now carries them.
12. **Primitive Obsession.** The desktop split an already formatted final-build string and release ordering depended on matching display text. The desktop now uses a list and the deferred reroll has an explicit flag.
13. **Duplicated Code.** Paid and free roll targets used duplicate geometry and the guide computed the same delay twice. Button placement is shared and the delay is evaluated once.
14. **Mysterious Name.** The method named `Exception` now describes when it applies a video exception.
15. **Speculative Generality.** The unused sale rectangle was removed. The recognition record still holds the price evidence area.

## Spec

1. **Shifty.cs, lines 88–99.** A vendor could borrow the escape item or use reserved gold. The shared plan requires decisions to preserve stronger combinations. The loan excludes Eul’s and Wind Waker and the price goes through the reserve check.
2. **Vision.Display and ShopReading.cs.** Decision 25 calls for “one primary recommendation.” A deferred reroll disagreed with the desktop and a backpack escape could be hidden behind SAVE or DONE at the last shop. The two views now agree, and a confirmed backpack Eul’s prompts EQUIP before the finale.
3. **ShopBudget.cs.** Decision 30 says “Recheck the price, wallet and offers after each roll.” The revised snapshot checks the full offer set and pauses paid advice through the refresh.
4. **RunPlan.cs.** Decisions 25 and 29 call for a “relevant gold shortfall” and “a life at zero spare lives.” Search estimates and current life offers now reach the displayed budget.
5. **Overlay.cs, lines 255–267.** Decision 21 requires a fresh plan “after a meaningful change.” Wallet, rank, team lives, personal lives and action changes now invalidate the desktop display.
6. **GemUpgrade.cs, lines 132–144.** Under decision 24, “A choice that depends on that stat should prompt inspection.” Equal-ranked matching icons could select the first blindly. A tie now asks for a modifier check.
7. **Replacement.cs, lines 13–15.** Decision 31 requires comparison of “attached augments, future recipes, resale value and replacement cost.” No detected marker could be mistaken for empty sockets. The revised sale rule requires positive evidence and actual proceeds before the next purchase.
8. **VisionFacts.cs and BuildPlan.cs.** Decisions 26–27 include “attached augments, replacement costs and remaining stages.” The original scoring assigned socket value to the host's category and could count Mystic Staff beside Wind Waker. Confirmed effects can now strengthen linked souvenir paths, late replacements account for cost and inventory pressure, and the final list filters ingredients.

The spec review identified no unrelated scope changes.

**Review totals** — Standards had 15 findings, with uncertain gear sales the greatest risk. Spec had 8 findings, with lending the planned escape or spending reserved gold the greatest risk.
