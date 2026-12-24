# Midway Guide video reviews

## Updated hero sheets and Encore practice

The [new video](https://www.youtube.com/watch?v=MWS-WJSN5g0) covers boss practice first. The [31 hero sheets](https://www.youtube.com/watch?v=MWS-WJSN5g0&t=615s) follow. The chapter times in the [strategy table](../Source/Data/strategy.tsv) point to each hero’s first screen. Pause on the next two screens for items, vendors and souvenirs.

| Decision | What changed in Midway Guide |
|---|---|
| [Opening souvenir](https://www.youtube.com/watch?v=MWS-WJSN5g0&t=630s) | Favor up to three leading positive starters per hero. Examples include Raging Rotor for Axe, Voodoo Staff for Void Spirit and Ball of Light for Largo. Hover at the door to see the chapter and rank. A skill unlock, build fit or printed cost can still change the pick. |
| [Shopping for Stage 3-1](https://www.youtube.com/watch?v=MWS-WJSN5g0&t=742s) | Use the ownership comparison to plan the last stages. A first shop appearance only establishes availability. For [Lina](https://www.youtube.com/watch?v=MWS-WJSN5g0&t=792s), prioritize Spell Prism and consider Wand of the Brine. Delay Dragon Lance and Hydra’s Breath through the 3-1 shop. A later attack build can use them. Maelstrom stays discouraged. |
| [Vendor comparisons](https://www.youtube.com/watch?v=MWS-WJSN5g0&t=815s) | The creator now accounts for difficulty, round and prior team deaths. Keeno favors cooldown reduction on Mars and Lina, area on Axe. A learned skill with a matching souvenir or socket can change that decision. Even or sparse results fall back to the build and Tier 4+ history. A skipped choice alone cannot trigger a recommendation. |
| [Common vendor picks](https://www.youtube.com/watch?v=MWS-WJSN5g0&t=835s) | Prefer Doozy’s amplifier, Pogo’s upgrader, affordable duplication at Ditto and Eggmund’s egg with spare lives. Pogo now includes Largo and Muerta. Some Asmodeal trades looked better after adjustment. The guide still protects maximum lives and recommends Leave. |
| [Encore wheels](https://www.youtube.com/watch?v=MWS-WJSN5g0&t=512s) | Once the planned escape is owned, the last shop reminds the player to dodge the wheels. Combat stays quiet. The [practice drill](../START%20HERE.md#practicing-the-final-boss) explains movement speed, the transformed phase, realistic gold and replaying a build in Danger Room. |

### How much weight the new evidence gets

The [larger sample](https://www.youtube.com/watch?v=MWS-WJSN5g0&t=675s) adds Puppet King and Insanity games for item and souvenir comparisons. Some quick losses are missing. Longer runs also have more time to afford expensive gear. These are comparisons against a hero’s average, and they cannot predict an individual player’s outcome. The [largest starter changes](https://www.youtube.com/watch?v=MWS-WJSN5g0&t=980s) often came from small earlier samples. For example, Nothl Spear on Mars and Slyrak’s Heart on Hoodwink both moved below average. Neither gets a starter bonus.

The creator used a separate sample for [3-1 ownership and vendors](https://www.youtube.com/watch?v=MWS-WJSN5g0&t=775s). Skill builds continue to use the larger hero scan. The guide keeps its existing skill orders and souvenir adjustments. It stores selected recommendations from the sheets. All displayed percentages, counts and vendor ALT comparisons still use local data. The video adds no records to those totals.

At the door, [Coach.Relics](../Source/Coach.cs) gives the first three selected starters 0.06, 0.04 and 0.02 score units respectively. The popularity term falls from 0.23 to 0.02 times pick rate. These are local ranking weights. In the Hoodwink example below, Gummy Vitamin now beats Bandit’s Net and Lightning General’s Hat at equal cost. After the opening, free rewards use final ownership evidence and current build fit. Paid offers use purchase records. Neither inherits starter rank or door popularity.

## Earlier analysis and baseline

I reviewed the [35-minute video](https://www.youtube.com/watch?v=VjzXnWd2TuE) using its complete transcript and selected on-screen charts and hero sheets. I checked the guide’s strategy data for all 31 heroes. I did not transcribe every cell of every hero sheet. The numerical examples below distinguish the creator’s estimates from a replay of the guide with its December 20 Tier 4+ data.

The following sections preserve the earlier review and its measurements. The opening comparison and the item and vendor priorities have since changed as described above.

## What changed in the guide

| Situation | What the player sees |
|---|---|
| Free opening reward | **Door** shows the result for starting with the souvenir. **End** shows the result for finishing with it. Both are differences from the hero average. The pick rate and hover counts show popularity separately. |
| Positive augment with a red row | The benefit retains its grade and purchase priority. **≈0** describes the average change in win rate. The game still applies the displayed stat loss. |
| Fully Eldritch component | The badge reflects the stat table below. The guide can buy a useful clean part first. With time left, it can release a pin once the only remaining priced component is cursed. |
| Team lives | The late-game target now names **Encore**. The goal is to preserve spare lives through the first phase of the final fight. |

## Why the Hoodwink recommendation looked wrong

The [souvenir sheet explanation at 3:12](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=192s) separates starting picks and successful pairs. On [Hoodwink’s sheet at 5:02](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=302s), Gummy Vitamin appears among the leading starters. Bandit’s Net appears in a pair with Yurnero’s Katana. That pair alone gives little guidance for a first pick with an empty build.

Here is what the guide’s own [bundled data](../Source/Data/tier4.gz) shows for the three cards in the screenshot. Hoodwink’s baseline is 29.50%. The Net’s end-of-run difference in this data is −2.84 pp. The original screenshot showed −2.90%.

| Door prize | Picked / offered | Pick rate | Win rate if picked first | Door difference | End difference |
|---|---:|---:|---:|---:|---:|
| Gummy Vitamin | 356 / 3,245 | 11.0% | 27.51% | −1.98 pp | −0.57 pp |
| Bandit’s Net | 6,778 / 9,918 | 68.3% | 25.53% | −3.96 pp | −2.84 pp |
| Lightning General’s Hat | 256 / 2,684 | 9.5% | 24.92% | −4.57 pp | −0.28 pp |

**Gummy Vitamin had the best observed opening result. Bandit’s Net was the most popular.** Each pick rate uses the times that card appeared, across many different sets of three. The figures cannot establish which card would have won this run.

The previous formula discounted small samples, doubled the opening difference and added 0.23 times the pick rate. In this example the popularity term added 0.157 to the Net’s score and 0.025 to Gummy’s. After the three visible costs, the Net won by about 0.0016 guide score units. That margin has no interpretation as a win probability.

**Sensitivity check across all heroes.** I started each hero at round one with Boots, no souvenirs and no visible costs. I kept offers with a recorded win rate and at least 100 opening picks. For the 810 qualifying hero and souvenir combinations I compared the highest score for each hero with the highest score after subtracting just the popularity term. The leader changed for **8 of 31 heroes** — Bex & Bogg, Keeper of the Light, Kez, Muerta, Snapfire, Spirit Breaker, Troll Warlord and Venomancer. Hoodwink’s top choice across its whole pool stayed the same, while the winner among these three cards changed. This measures sensitivity to the formula. It cannot tell us how often those cards appear together or how many extra games a change would win.

## Eldritch estimates

The [paired comparison at 21:23](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1283s) finds no detectable effect on the success of a positive augment. The [chart at 21:58](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1318s) shows −0.01 percentage points (pp) when paired and −0.85 pp for a fully Eldritch item. The guide treats the paired estimate as negligible for ranking. For a confirmed pure penalty with an unreadable stat, it uses the full-item average and shows **?**.

The [stat chart at 22:00](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1320s) groups penalties by stat. The first six numbers were printed on screen. I estimated the last five from their positions along the axis.

| Penalty on a fully Eldritch item | Win-rate change | Badge |
|---|---:|---|
| All stats | −1.86 pp | SEVERE |
| Strength | −1.26 pp | HIGH |
| Spell amplification | −1.12 pp | HIGH |
| Movement speed | −1.08 pp | HIGH |
| Max health | −0.93 pp | MED |
| Item gold cost | −0.86 pp | MED |
| Attack speed | ≈−0.82 pp | LOW |
| Agility | ≈−0.49 pp | LOW |
| Intelligence | ≈−0.43 pp | LOW |
| Attack damage | ≈−0.38 pp | LOW |
| Max mana | ≈−0.19 pp | LOW |

[Eldritch.cs](../Source/Eldritch.cs) applies each estimate once per affected item across all heroes. A −3 Strength roll and a −6 Strength roll use the same estimate. There is no published multiplier here for magnitude, hero, remaining lives or stage. **NONE** covers a zero loss or a missing mana pool with Berserker’s Blood. The label thresholds are display choices. Door-prize costs use the same values as a proxy because the study does not isolate those offers.

In the supplied shop, the pure −3 Strength on Void Stone reads **HIGH**. The −12 Agility under the Scurry bonus reads **≈0**. Scurry still has to justify its price and fit the build. The [clean-component strategy at 22:15](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1335s) suggests that a fresh offer often arrives within two or three shops or rolls. The guide makes no guarantee and retains exceptions for urgent upgrades and limited inventory space.

## Proposals from the earlier review

| Priority | Evidence and behavior at the time | Proposed change and check |
|---|---|---|
| 1. Opening picks | [Starting results at 3:12](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=192s). The new panel explains the score, but popularity can still outweigh outcomes. [Coach.Relics](../Source/Coach.cs) even keeps the opening popularity term in later free rewards. | Compare the current rule against using popularity only for close, uncertain openings. Remove opening popularity from later rewards in the experiment. Test on held-out offers with the same hero, stage and build. Keep paid and final-set samples separate. |
| 2. Reroll targets | [Costs and timing at 26:57](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1617s). Early rolls also raise future prices. [PaidSearch](../Source/ShopBudget.cs) checks pre-boss timing, price, reserves and a named item. The alternate reroll can still suggest a generic search between bosses in Stage 3. [Free rolls](../Source/ShopPlan.cs) generally wait until the Stage 3 boss or final shop. | Share the target check between primary and alternate suggestions. Require a missing, affordable item or usable augment, show its name and retain the visible price. Test earlier pre-boss free rolls separately. Verify that a routine mid-stage shop never invites the player to risk a useful buy on unspecified gear. |
| 3. First offer versus deadline | [Item columns at 2:11](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=131s) and [comparable runs at 7:25](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=445s). [HeroStrategy.Timing](../Source/HeroStrategy.cs) uses rounds 1–4 for early priority. The [strategy table](../Source/Data/strategy.tsv) has 43 early entries, 116 by 3-1, four deferrals and 26 avoids. | Record the first confirmed offer of each item. Distinguish buying on sight, owning by 3-1, delaying and avoiding. A shop first observed in Stage 2 has unknown earlier history. Repeated scans, a hover or an unreadable price must never count as a pass. |
| 4. Pinned slots | [Exceptions at 6:30](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=390s) and [fewer draws at 18:49](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1129s). [ReviewPin](../Source/ShopPlan.cs) can retain a routine recipe with owned parts. | Explain what the pin preserves and what the next shop gives up. Review a routine pin after a confirmed change in gear or budget. Preserve exceptional augments and the late personal escape rule. Test a held component, a completed upgrade and a stale inventory reading separately. |
| 5. Team risk | [Objective comparisons at 29:53](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1793s). The guide tracks lives, with little advice about optional objectives. | Put a short tip on the plan before the room. On Harlequin and Puppet King, going from one star to two is a poor trade for a team death. A third star or second boss is worth more. On Insanity, favor survival more strongly. Keep combat quiet and never infer a death budget from unreadable hearts. |
| 6. Hero progress and collections | [Stage benchmarks at 1:13](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=73s) and [collection trackers at 34:21](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=2061s). The app has a Courier checklist and recipe paths. | Add optional filters for missing antiques and souvenirs. For a stage comparison, wait for actual hero-by-stage distributions before showing medians or percentile ranges. Keep achievement goals separate from the default win plan. |

## What already fits the video

- **Heroes and difficulty.** The [pooling discussion at 5:43](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=343s) supports sharing Tier 4+ strategy samples. The [difficulty analysis from 7:53](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=473s) also shows why raw lobby win rates reflect player experience, hero selection and upgrade points. Keep [GuidePool](../Source/GuidePool.cs) and avoid predicting a player’s odds from the difficulty average.
- **Hoodwink.** The [item sheet at 4:59](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=299s) flags Shard negatively in both columns. The guide’s D fits that example. Its level-two Bushwhack with Bandit’s Net is a local adaptation to the owned souvenir. Both displayed skill sequences take Scurry second. The guide applies the same skill-priority rule across heroes.
- **Luck.** The [mechanics at 17:23](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1043s) distinguish Luck from the increasing chance after seeing nonlegendary rolls. The [observed Fortune 4 rates at 20:45](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1245s) rose from 3.3% to 4.1% on items and 3.0% to 4.4% on standalone augments. Explaining that distinction is safer than a live odds counter that misses covered or skipped rolls.
- **Upgrades.** The [recommended order at 23:31](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1411s) matches [Upgrades.cs](../Source/Upgrades.cs). Power 3 → Shop 4 → Power 7 → Resources 2 → Fortune 4 → Spells 4 → Attack 8 costs 3, 9, 18, 20, 26, 32 and 50 cumulative points on the local board. I checked every budget from 0 through 80. None spent on Survival, Fortune above 4 or Shop above 4. Shop 4 gives another limited offer slot. Each hero still needs its own Shard grade.
- **Survival.** The [team buffer at 31:24](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1884s) is three spare lives across the team at each of the first two bosses and five going into Encore. The earlier purchase prompt is a planning aid. The [caveat at 32:07](https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1927s) matters because stronger players also tend to die less.
