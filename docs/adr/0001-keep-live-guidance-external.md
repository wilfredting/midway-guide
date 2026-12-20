# Keep live guidance outside the Dota client

The player wants automatic advice during short decisions while retaining control of every action. Interpret visible game content locally and draw a click-through highlight in a separate window, with no client memory access, injection or simulated inputs. This leaves some information unknown when the game hides it, and [Valve’s published warning](https://www.dota2.com/newsentry/3677788723152833273) gives no assurance that screen recognition is permitted.

## Optional Game State Integration in 2.8

The guide can accept [Dota Game State Integration](https://github.com/antonpup/Dota2GSI/blob/master/README.md) messages through an authenticated local listener after the player opts in. It manages its own configuration file. Game data stays on this PC. Recent local-player data can fill in HUD readings, while the visible Midway interface determines which decisions are available. A team-wide spectator payload cannot identify the local player. Replays and screenshot tests ignore live updates.
