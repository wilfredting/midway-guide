# Vision in Midway Guide 4.6.1

Open **Midway Guide 4.6.1.exe** and focus Dota 2. The guide uses your existing checklist and preferences. Start with English at 2560 × 1440 borderless. No API key is required.

During the draft, the guide skips heroes already checked on the **Courier** page. **Draft room → Outline courier clears in red** toggles red borders on those cards in the guide and in Dota.

Shop icons show each final item that still needs the offered gear. Inventory and backpack components show their assigned final item in the upper left. A small gold star marks a completed item from your six. Key souvenirs and augment targets keep their stars. Click a side-panel item to see each crafting step, starting with the earliest ingredients. Use **Replace with** below the steps to pin a choice to that slot for this run. **Reset** restores the selected slot and **Reset all** releases every choice. Mint checks show parts you own. Scrolls show the estimated fee for each step. The only purchase prompt appears when you have no spare lives. Open **Run guide → Plan** for other spending advice. Souvenir comparisons appear beside the icons in the shop and on reward cards.

## The final boss

**Run guide** reserves the final slot from the start. The shop begins looking for its ingredients at Stage 3-1. Secure Eul’s Scepter of Divinity before the Grand Finale and upgrade to Wind Waker when possible. The guide treats one Wind Waker as satisfying both goals. If you pin Eul’s in slot 6, the guide stops at Eul’s and skips the Wind Waker upgrade.

- From Stage 3-1 the guide prioritizes affordable Wind Waker, then Eul’s, including Eul’s offered under Wind Waker. A spare life at zero takes priority.
- The guide can protect a visible recipe and pin a close offer. From 3-3, if you have already saved enough for Eul’s, it also protects the estimated remaining cost from unrelated purchases before the last shop. The estimate uses list prices and known components. Purchases require a current quote.
- The last shop can spend on other useful gear if neither item is available. Full slots, unclear prices, missing inventory evidence and the shop roll can prevent a purchase. Check that your escape item is equipped.

## Checking a reading

**Vision** shows the last accepted scan. Select a row to inspect the source. The four counts describe evidence, not measured accuracy. An unclear item can leave one slot unknown. A shared ability icon can identify several effects. The guide keeps previously confirmed information separate from visible facts. Scan time covers capture and processing of one frame.

**Ctrl + Alt + F7** requests a report on the next full scan while Dota is in front. Leave the problem visible for a moment. This works with recording off. The guide must be running and unpaused in live mode. Replay test skips diagnostic capture. If Windows has assigned the shortcut elsewhere, Vision shows that the hotkey is unavailable. Ctrl + Alt + F9 or its F10 fallback still takes an ordinary screenshot.

1. Open **Vision → Latest saved**. Use the arrows to move through saved observations. Choose **Whole image** or **Show marks** to compare the screen with the guide’s advice.
2. Choose **Correct & approve** on a field to save its expected value as a build check. Use plain digits for numbers, the displayed names for items and `?` for an unknown value. Approval keeps a separate copy of the whole image pair. This corrects the test expectation only. Edit the live build under **Run guide**.
3. Choose **Replay recording** to reread saved images in the session using the recorded pre-scan context. The comparison counts changes to previously confirmed fields. A difference merits review. A repeatable error can still match. Replay leaves the live game, profile and checklist alone.

## Calibration and storage

Calibration starts off. **Start calibration** asks before recording. Use it for a test run, then stop recording. Captures can include visible chat and player names. The guide saves changed readings and advice, transitions and periodic samples every five seconds on an unchanged screen. A busy writer can miss samples. The Vision footer counts dropped saves.

Each local ZIP in `Guide data/Diagnostics` contains `clean.png`, `marked.png` and `facts.json` with the evidence, reason, previous observations and advice. No raw game data connection payload or API key is stored. Diagnostics stay on the PC. The default limit is 5 GB. Choose 1–50 GB in Vision. Cleanup retires the oldest recordings first.

**Delete diagnostics** clears unprotected recordings. Regular screenshots and approved examples remain. Keep `Guide data/Approved` private. Every build checks these approved cases after the original regression suite. A mismatch blocks publication. To retire an incorrect expectation, move its ZIP out of that folder.

## Verification limits

The release test suite covers the original 41 screenshots, synthetic all-hero boss purchases, individual shop and socket observations, and local recording, replay and cleanup. These tests do not label every pixel or field. Some vendors and obscured tooltips still need direct inspection. Replay reads screenshots without a live local game feed, so a field assisted by that feed can differ.

Live recognition rate and time from a stable menu to a correct recommendation still need measurement. The [acceptance targets](DESIGN.md#vision-acceptance-targets) remain goals. The adaptive planner is available in **Run guide → Plan**.
