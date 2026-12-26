# Midway Guide

A Windows companion for Dota 2’s Midway of Madness. It reads visible game information and shows suggestions for builds, shopping, souvenirs and augments. You make every purchase and gameplay decision.

**[Download the latest Windows x64 release](https://github.com/wilfredting/midway-guide/releases/latest)** · [Player guide](START%20HERE.md) · [How screen recognition works](VISION.md)

## Getting started

1. Download the Windows ZIP from **Releases** and extract it into a writable folder. Open the versioned **Midway Guide** executable. No installer is required.
2. Set Dota 2 to English and borderless mode. Start at 2560 × 1440 for the best-tested layout. Windows English OCR and a local Dota 2 installation are needed for full recognition.
3. Check your **Courier** progress. Draft recommendations always skip cleared heroes. **Draft room → Outline courier clears in red** toggles red borders in the guide and the in-game draft. A gray teammate portrait means the pick is still open.
4. Open **Run guide → Plan** for spending advice. Click any **Final build** item to pin it for this run. Click again to reset it. In Backstage, click a **Final items** tile to see its recipe, then choose **Pin** to keep the recommendation or **Replace with** to pin an alternative. Slot 1 holds boots and slot 6 holds Wind Waker or Eul’s. Use **Reset** for one slot or **Reset all** for all six.
5. Shop icons show which final items still need each offer. In your inventory and backpack, look in the upper left for the final item a component helps build or a small gold star for a finished item. Hover to see all upgrade paths and grades for equipped augments. A purchase prompt appears only when you have no spare lives.
6. Compare souvenir roles and stats on reward cards, in the shop or in **Run guide → Souvenirs**. Some souvenirs suit several roles. Hover over an offer for the full role names and how it fits your current souvenirs.

**Core items** — Frontline and Team sustain builds prioritize Ristul’s Devotion unless a teammate already has it. Largo also prioritizes Aghanim’s Scepter. Your pinned items take precedence.

When upgrading from 4.1 or earlier, close the old instance and copy the new executable beside your existing **Guide data** folder. Keep that folder private. It contains settings, progress and any screenshots or diagnostics you save.

## Updates

From 4.2.0 onward, click **Check for updates** in the footer. The guide also checks GitHub on startup when **Overlay → Auto-check** is on. The button changes to **Update to** followed by the new version when a stable release is available.

After you confirm, the guide downloads the Windows executable, checks its size, SHA-256 digest and Windows product version, then saves it beside your current copy. You can restart immediately or finish your run first. Use the new versioned executable for future launches. Existing shortcuts still point to their original file.

## What the guide uses

- The planner runs locally. **Overlay → Auto-check** also controls startup updates of aggregate data from [DC Build Brain](https://github.com/madonchik123/dc-build-brain). **Refresh stats** only refreshes this data.
- Optional AI review sends selected build facts to the OpenAI API when enabled. It requires a separately billed API key. The Windows app saves keys in Credential Manager.
- The guide reads artwork from your installed game. The tested locations are the Steam library on drive D and the default Steam folder under Program Files (x86). Changed game builds, language or hidden UI can cause recognition errors.
- This is an unofficial community tool. Valve has not endorsed it. Review the [design and limitations](DESIGN.md) before using the overlay.

## Build from source

On 64-bit Windows with .NET Framework 4.8 and Windows PowerShell, run this from the repository root.

```powershell
powershell.exe -NoProfile -File .\Source\build.ps1 -Developer
```

The command compiles a developer executable under `build\` and runs the offline strategy checks. It requires no API key or private captures. See `build\report.txt` for the results.

The [public test fixtures](Source/Fixtures) cover ability bars, inventory, shop offers, vendor choices, the Courier achievement and the victory summary. With Dota 2 and English OCR installed, run the developer executable with `--test --screen-regions .\Source\Fixtures` from the repository root. Add `--gsi-test` to test local connection recovery with a simulated Dota installation. The normal release build runs these checks and verifies 41 private screenshots against the committed hashes. Full screenshots can contain player names or chat and stay outside version control. See [release checks](START%20HERE.md#screenshot-regression-tests).

For maintainers, [GuideVersion.cs](Source/GuideVersion.cs) defines the version. Run `powershell.exe -NoProfile -File .\Source\package.ps1` with the full test fixtures available. Upload the three files in `Release\vX.Y.Z\` to a stable GitHub release tagged `vX.Y.Z`. Keep the executable name unchanged so the updater can identify it. Publish only after the uploads finish.

To regenerate the bundled statistical summary, run the developer executable with `--test --pool-feed PATH_TO_META_JSON` using a locally downloaded feed. It writes `tier4.gz` beside that executable. The summary contains pooled estimates and Tier 4+ sample counts. Keep the upstream JSON outside the repository.

## License and credits

Midway Guide’s original code and documentation use the [MIT License](LICENSE). Keep the copyright and permission notice with copies and substantial portions of the software. The license excludes third-party material. See [data sources and third-party notices](THIRD-PARTY-NOTICES.md).

The strategy tables draw on thewondercow’s [updated hero sheets](https://www.youtube.com/watch?v=MWS-WJSN5g0&t=615s) and [earlier strategy guide](https://www.youtube.com/watch?v=VjzXnWd2TuE). Displayed Tier 4+ results come from [DC Build Brain](https://github.com/madonchik123/dc-build-brain). See the [final boss practice drill](START%20HERE.md#practicing-the-final-boss) for help with the wheels. Recipe and availability tables reflect the tested Dota client builds. Dota 2 and its artwork belong to Valve. The separate [Shuffle Memory](https://github.com/wilfredting/shuffle-memory) app handles Mystery Shuffle.
