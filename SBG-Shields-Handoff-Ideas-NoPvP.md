# Super Battle Golf — Ideas Handoff: solo play, no-PvP / co-op, obstacles

**Written:** 5 Dec 2026, from a claude.ai chat (25 Nov – 5 Dec 2026), on top of 0.7.42 (branch `claude/project-thread-4dz1ju`).
**Status:** research and suggestions only. Nothing here is built, and the user has not chosen any of it. **[user]** marks what the user asked or said; everything else is the assistant's, or a cited source's.
**Read with:** `SBG-Shields-Handoff-v6.md` (its §8.6 is the user's wishlist, which this overlaps) and `CHANGELOG.md` 0.7.41–0.7.42 (the game's networking update). Handoff v6 §10 still applies: never guess at game behaviour, read `decomp/`.
**Packaging:** the name matches `SBG-Shields-Handoff-*.md`, so `package.ps1` puts it in the `-priv` zip only, never in the Thunderstore package. The repo is public, so this file is public on GitHub.

Read §0 and §3 first.

---

## 0. What the user asked, in order

1. **[user, 25 Nov]** "is there a super battle golf mod that makes solo play/playing without hurting each other interesting?", then "if not, how would you realistically suggest one?"
2. **[user, 25 Nov]** "what about more obstacles in the course?"
3. **[user, 25 Nov]** "if this were a whole different game with no PVP, what mechanics would you implement"
4. **[user, 5 Dec]** Moving this into the Claude Code project; asked for the context to be readable from the repo, and noted that the project thread had already adapted the mod to the newest network change (0.7.41–0.7.42).

Never discussed: whether any of this becomes part of Super Battle Bros, a separate mod, or stays research. Ask before building.

---

## 1. Existing mods that already do parts of this

Read on 25 Nov 2026, Thunderstore unless noted. Versions are what the pages said then. Several were built for game versions before the networking update (§2), so check that they still work before relying on them or copying an approach.

| Mod | What's relevant | Notes |
|---|---|---|
| **SBG Archipelago** (Kaosys) | Archipelago randomizer. The swing is split into unlocks: you start with putts and a 60° shot at capped power, and find the other angles, power-cap raises, holes/courses, dive and jump as items. Goals: every hole, N holes, strokes under par over your best holes, all checks. Co-op shares a slot; versus is optional. | 0.9.0 beta. Needs an Archipelago server. The page never says outright that it works solo. |
| **RogueGolf** (Techn0m4ncer) | Roguelike: hole 1 is normal, then modifiers are voted on (or picked at random / hybrid) between holes. 66 modifiers, host sets the weights, effects stack for the run or last one hole. Boss holes: Dunk Golf (giant rim on the green, gravity ×0.35, balls ×10, Rocket Drivers), LAW OF ZEUS (repeated lightning on greens, players, balls and fairways), Formula 1 (carts), Musical Chairs (swaps positions). Golf Kart Warfare = traffic ×3. Solo-host controls, 9/12/18-hole runs, an F6 test menu with a Training Golfer dummy. | Private-lobby handshake; rejects public and vanilla sessions while loaded. The 1.0.0 page said "tested against 1.2.2-657". |
| **ChaosMod** (ModsForMe) | A random event every 20 s (adjustable), 30 s each, overlapping; every effect toggles. World effects: Pinball Bumpers (pop up around the green), Minefield, Meteor Shower (leaves rocks behind), Tornado, Earthquake, Ice Rink, Magnet Hole, Lightning Storm. Variable Holes (barely wider than the ball up to 15×), Wandering Hole (moves on the green every few seconds), Chaos Wind / Changing Winds. Presets: Mild, Spicy, Pure Chaos, Custom. | 1.37.1, built for game 1.3.1. Events and hole changes need every player on the mod. Its Discord is linked from the M4M logo on the game's main menu. |
| **HoleBuffs** (Perc_HoleBuffs) | Roguelike classes plus tiered cards between holes (Common, Uncommon, Legendary). Nine bonus rounds after every third hole, several with built geometry: Showdown (a ring 20 m above the hole), Arena (ramps and landings), Sumo Dive, Lightning Dodge (a walled circle), Frogger (traffic), Golf Cart Race, Coin Rush, Target Practice, Closest to the Pin. Cards leave hazards: Freeze Bomb ice patch for the rest of the hole; Groundskeeper turns the landing spot into fairway. | 0.48.0, all clients required. Solo not stated. |
| **Improved Team Mode** (Ragnohr10) | Up to 4 teams. Friendly fire toggle, off by default (teammates can't hurt each other). Points or Rounds scoring; works with Custom_Scoring. | 0.3.2, everyone must install. Doesn't say whether all players can share one team. |
| Team mode (Nexus, mod 1) | Blocks club swings, swing projectiles, dives and rocket back-blasts between teammates. | Last noted for game 1.1.0, probably stale. |
| **SBG MultiGoals** (Sapex) | Goals required per hole (1–100); Team Chaos / Team Competitive. | 1.8.x. Works with only the host modded. |
| Custom Scoring (Nexus) | Placement and stroke points set from an in-game menu. | |
| **IssaMod** (TeamScusemua) | 31 items. Relevant ones: a destructible brick wall you plant, a wind storm, low gravity, an ice world. | Source on GitHub. |

**Overlap with the user's wishlist (handoff v6 §8.6):** pre-match modifier vote ↔ RogueGolf's vote; tiered perks between holes ↔ HoleBuffs' cards; events at tee-off ↔ ChaosMod's events; coins ↔ HoleBuffs' Coin Rush; teams 3/4 ↔ Improved Team Mode. Worth reading how each one solved it, and whether it survived the update, before building. If players might run one of these alongside this mod, check whether it patches the same knockout and hit paths as `Patches.cs`.

---

## 2. Game facts gathered in the chat

- **No level editor, custom maps or Steam Workshop.** One site says the developers have discussed Workshop support internally (undated). So "more obstacles" means placing things onto the existing holes.
- **Content so far:** 45 holes after Frozen Fairway (9 Apr 2026: snow biome, wind, the Freeze Bomb, which can also freeze water hazards to open new paths). Attack on City (16 Jul 2026): City biome with traffic, Teams mode. Base hazards: sand, water, vegetation, mines, traffic.
- **Networking update:** the Tech Update (17 Nov 2026) moved the networking backend from Steam to Epic Online Services, as preparation for console crossplay (no Epic account required, no kernel-level anti-cheat). Notice on Networking (20 Nov) about ping estimates. Hotfix #8 (26 Nov) = 1.4.1-823. 0.7.41 was built against game files of 27 Nov.
- **Consoles:** the developers' Steam announcements give 25 March 2027. Inference, not verified: console players can't run BepInEx mods, so once crossplay is live a lobby with a console player can't be fully modded, and this mod stands down unless everyone is on it.

---

## 3. What the networking update means for these ideas

From `CHANGELOG.md` 0.7.41–0.7.42 and the `BubbleReflects` description in `Plugin.cs`; the "unknown" parts need `decomp/`. The game's own anti-cheat runs in every lobby, including a private one where everyone has this mod.

- **Knockouts are policed.** The game expects at least 1.5 s between two knockouts of one player; a quicker second one isn't counted, and since the update a player who keeps getting them is reported and kicked (0.7.42). Any co-op mechanic that moves a player with force (launching a teammate, a hazard that throws you) must not land as a knockout inside that window, or should not be a knockout at all. Unknown: whether the anti-cheat also checks velocity or position changes.
- **Bounced gunshots count as invalid item use** by the shield's owner (0.7.42): three of them get that player kicked and, since the update, reported to the developers as a cheater (the host never is). Any obstacle or item that redirects projectiles is risky whenever you play with others.
- **Balls, rockets, bombs and carts are predicted on every client** (0.7.41). A physics obstacle that exists on one machine only will fight the prediction (corrections, rubber-banding). Obstacles have to be identical everywhere: the host decides positions (or a seed) and every client builds the same colliders; moving ones also need a shared clock (`NetTiming` already measures ping).
- **Host-wide rules have a precedent:** stock mode's host number travels over SbgNet (0.7.38). Hazard layouts, events and co-op rules would take the same path, sent only after `AllPeersConfirmed`, and would lean on config sync (handoff v6 §8.2).

---

## 4. The assistant's answers in the chat (suggestions, none chosen)

### 4.1 Q1: a mod for solo / not hurting each other, and how to get one made

Pointed at §1: SBG Archipelago (best solo fit), RogueGolf, ChaosMod with the PvP effects (Dodge Ball, Bounty, Hide and Seek, Hunting Grounds, Bumper Cars) switched off, and Improved Team Mode (friendly fire off). For getting a new one made: ask an active modder for a small addition (e.g. a one-click "no PvP" preset in ChaosMod) rather than a whole mod, or post a short spec in the community SBG Modding Discord (it has a mod-releases channel): what the mode is, how you win, what gets turned off, plus mods that prove each piece is doable. The assistant offered to draft that pitch; the user didn't take it up. With the work moving here, building it is the direct route.

### 4.2 Q2: more obstacles

Place obstacles on the existing holes, since there's no editor for new ones. It's clearly possible: ChaosMod spawns bumpers and leaves meteor rocks, HoleBuffs builds rings, ramps and walls, IssaMod plants walls. The smallest version suggested: bumpers and rocks that stay for the whole hole and spread along the fairway, not only around the green. Closest today: ChaosMod with only the world effects on and a short interval, or RogueGolf with hazard modifiers stacking for the run.

### 4.3 Q3: mechanics for a no-PvP game

Framing: in Super Battle Golf the other players supply both the pressure and the interaction. A no-PvP version needs a replacement for each, and should keep the slapstick while changing who it's aimed at.

1. **The course is the opponent.** A threat that moves from the tee toward the green (rising tide, avalanche, storm front), so you race the world instead of each other. Animals and characters that interfere: geese that run off with your ball, a groundskeeper who fills in the shortcut you just opened. Boss holes built around one big moving obstacle (a giant windmill, a drawbridge on a timer).
2. **Attacks become help.** Keep the knockback but use it on friends: launch a teammate across a gap with your club, knock their ball closer with yours. A real-time scramble: everyone hits at once, then the whole team plays from the best shot. A shared stroke limit, so a sloppy shot costs everyone.
3. **Items change the course instead of hitting people.** Ramps, trampolines, fans, bridge planks, charges that blast open shortcuts; each hole becomes a small puzzle about which route your items allow. The Freeze Bomb already hints at this.
4. **Score strokes and time together.** Speedgolf-style scoring (strokes plus minutes), medal targets, races against your own or friends' replays, a daily course everyone plays.
5. **Something that carries solo play.** New abilities (double jump, ball curve, a rocket club) open shortcuts on holes already played; a pick from a few random perks between holes.

If only two: the moving threat (it replaces the race's tension) and launching teammates (it keeps the chaos and makes it friendly). In this mod, both run straight into §3: a teammate launch is a knockout-shaped thing, and a moving threat needs every client to agree where it is.

---

## 5. Next step

Nothing agreed. The assistant's suggestion if the user wants to build one: pick a single mechanic, check its game paths in `decomp/` against §3, and prototype it behind its own master switch, the way the percent layer has one ([user], handoff v6 §10: "The bubble alone is a complete mod; percent/knockback/death are layers with master switches").

---

## Sources (read 25 Nov – 5 Dec 2026)

- RogueGolf: https://thunderstore.io/c/super-battle-golf/p/Techn0m4ncer/RogueGolf/
- ChaosMod: https://thunderstore.io/c/super-battle-golf/p/ModsForMe/ChaosMod/
- SBG Archipelago: https://thunderstore.io/c/super-battle-golf/p/Kaosys/SBG_Archipelago/
- HoleBuffs: https://thunderstore.io/c/super-battle-golf/p/Perc_HoleBuffs/HoleBuffs/
- Improved Team Mode: https://thunderstore.io/c/super-battle-golf/p/Ragnohr10/Team_Mode/
- SBG MultiGoals: https://thunderstore.io/c/super-battle-golf/p/Sapex/MultiGoals/
- IssaMod: https://thunderstore.io/c/super-battle-golf/p/TeamScusemua/IssaMod/
- Nexus team mode and Custom Scoring: https://www.nexusmods.com/superbattlegolf/mods/1, https://www.nexusmods.com/superbattlegolf/mods/top
- SBG Modding Discord (mentioned on ModConfig's page): https://thunderstore.io/c/super-battle-golf/p/AtomicStudio/ModConfig/v/0.1.3/
- No level editor yet: https://gamerblurb.com/articles/super-battle-golf-custom-maps-is-there-a-level-editor
- Frozen Fairway / Freeze Bomb: https://www.operationsports.com/super-battle-golfs-free-frozen-fairway-update-adds-new-modes-items-and-18-holes/
- Attack on City: https://www.gamedeveloper.com/press-release/super-battle-golf-attack-on-city-update-launches-july-16th-with-new-city-biome-teams-mode-items-and-a-free-weekend
- Tech Update (EOS backend), 17 Nov 2026: https://steamdb.info/patchnotes/26729365/
- Hotfix #8 (1.4.1-823), 26 Nov 2026: https://steamdb.info/patchnotes/26946148/
- Notice on Networking and the console date: https://steamcommunity.com/app/4069520/announcements/
