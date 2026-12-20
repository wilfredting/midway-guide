# Midway Guide 4.1 review

Two independent reviews compared `fc6b41a` with `f7a1911`. Both excluded the separate Mystery Shuffle changes and inspected source without running the app. File and line references describe that first implementation. The follow-up notes describe the fixes and the [release checks](../Guide%20data/4.1-report.txt). The Snapfire shops use simulated readings from the reported sequence. No live Dota session or paid API call was used for validation.

## Standards

### Documented requirements

1. **Reserved components.** `RecipePaths.cs:83–89`, `ShopReading.cs:156–157` and `BackstagePanel.cs:37–45` violated decisions 48, 65 and 68. A starred Force Staff could use the Staff of Wizardry reserved for Eul’s. A pinned purchase could bypass the conflict and inspection independently checked off the full bag. The fix allocates by goal priority, checks pinned purchases too and distinguishes a temporary conflict from a reason to drop a useful pin.
2. **Second copies.** `ShopReading.cs:200–201,288,350` and `RecipePaths.cs:61–76` filtered a second Void Stone as already owned despite an outstanding need for Spell Prism under decisions 47 and 48. The purchase filters now consult outstanding demand for components, singles and specials.
3. **Hover stability.** `ShopStability.cs:165–182` and `Vision.cs:132–138` omitted SAVE and reroll, rebuilt the panel from an obscured scan and tested visibility only for items with recipes. Decision 65 now uses the original shop for the plan and the current scan to verify marks.
4. **Exceptional pins.** `ShopPlan.cs:31–37,252–258` and `ShopReading.cs:152,305–323` treated Rare on a rank-two ability as sufficient. Pin counts omitted unknown costs. Decisions 66 and 70 now require evidence of the specific benefit and count visible pins independently of scored routes.
5. **Duplicate offers.** `RecipePaths.cs:33–43` used a single discounted Bracer twice. Decisions 62 and 65 now consume each quote once per route. The regression compares two Bracers at different prices with two Null Talismans.
6. **Missing evidence.** `Vision.cs:360–362,411–416` and `Coach.cs:215–222` could omit a free reward absent from the statistical shortlist. Under ADR 0003 and decisions 32, 53 and 58, the reader now checks the souvenir catalog in confirmed reward dialogs and labels missing results “No data.”
7. **Stale replies.** `StrategyReview.cs:22–25,65–76` omitted ranks and sockets from the definition of an unchanged build in decision 74. Changes to either now invalidate a reply.
8. **Local prices.** `StrategyReview.cs:52` sent list prices despite the privacy statement in `START HERE.md:17`. No actual shop quotes, wallets, screenshots or player identities were found. The payload now excludes list prices as well.
9. **Unavailable model.** `StrategyChecks.cs:46–69` skipped missing-key and timeout behavior. Offline tests now exercise both, check a malformed reply and compare the local item choice while waiting and after failure.
10. **Release references.** `START HERE.md:19`, `VISION.md:1,3,33` and `DESIGN.md:246` mixed 4.0 guidance and the older model policy with 4.1. The links, first observation behavior, pin and hover guidance and optional review description have been updated.

### Judgement calls

11. **Repeated inventory reconciliation.** `BackstagePanel.cs:37–40` and `RecipePaths.cs:55–59` independently counted owned parts. Both now use `Requirements.Inventory`.
12. **Repeated slot validation.** `EndgamePlan.cs:57–59,72–75` duplicated boot, parent and shared major ingredient checks. A single rule now validates local and model plans.
13. **Ambiguous names.** `EndgamePlan.cs:63,86` called all six items Core and the core subset Stars. The planner now uses `EndgameItems` and `CoreItems`.
14. **Ambiguous item identity.** `Guide.cs:25` inferred a recipe ID from text, which could select the wrong Trident. The Recipes button now uses the selected ID directly.

## Spec

### Incorrect behavior

1. **High risk of spending a reserved ingredient twice.** [Design lines 152 and 177](../DESIGN.md#L152) say “Count each copy once” and “Warn before a purchase would consume a copy needed for another core goal.” `RecipePaths.cs:83–89` exempted starred destinations and `ShopReading.cs:200–201,288` rejected a second Void Stone. The tests now cover a single reserved stone, inspection of both paths and a spare stone.
2. **High risk of unnecessary pins.** [Line 175](../DESIGN.md#L175) says “A core star, small shortfall, discount or rarity label alone never qualifies.” `ShopReading.cs:210,295,310–326` and `ShopPlan.cs:31–37,252–265` allowed a sale or rarity to qualify. `Vision.cs:494` and `Coach.cs:506` mistook a reroll button for a pin. The fix removes these triggers and preserves the late personal escape exception.
3. **High risk of exceeding the pin budget.** [Line 184](../DESIGN.md#L184) says “Count existing pins.” `ShopPlan.cs:248–259` counted filtered routes and `ShopReading.cs:139–152,284–296,305–323` dropped unreadable items. The guide now checks visible pin positions independently, blocks new commitments when costs are unknown and checks combined affordability.
4. **High risk of stale marks.** [Line 207](../DESIGN.md#L207) says “If a target is hidden, suppress the obscured mark until the shop is readable again.” `ShopStability.cs:169–182` skipped leaves, souvenirs and pins. `ShopReading.cs:104–108` and `BackstagePanel.cs:33–36` lost the hovered copy. The fix verifies the visible slot, retains the plan and shows the exact hovered price.

### Partial requirements

5. [Line 173](../DESIGN.md#L173) allows “exceptional synergy, a meaningful ability breakpoint or surplus endgame gold.” `ShopPlan.cs:117–120` treated Stage 12 as surplus and `Vision.cs:472–475` skipped non-skill purchases. Both paths now hold routine scrolls until the final shop and favor equipment.
6. [Line 162](../DESIGN.md#L162) says “Account for balance changes.” `SouvenirEvidence.cs:24–48` aged only the aggregate feed. The panel now dates the separate final-set sample and flags old results or an unverified game build. The build check cannot detect every balance change.
7. [Lines 202 and 213](../DESIGN.md#L202) say “Use the player’s shop sequence as an acceptance test” and “Test that paid offer separately from the captured Mask of Madness shop.” `CasterChecks.cs:22–68` omitted the Stage 2-3 shop, tooltip list price and Scatterblast modifier. The tests now include them and move the pointer over a separate paid Autocannon offer.

### Additional scope

8. [Line 187](../DESIGN.md#L187) specifies “a confirmed new souvenir, a completed major item or a new stage.” `StrategyReview.cs:39–40` added a potentially billable request on first observation. The first scan now establishes a baseline without a request.

**Standards** had 14 findings, with spending the escape component the highest risk. **Spec** had 8 findings, with double allocation of reserved parts among the high-risk issues.
