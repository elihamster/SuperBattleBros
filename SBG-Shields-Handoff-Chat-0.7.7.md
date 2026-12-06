# Super Battle Golf — Handoff from the first chat (0.7.0 → 0.7.7), with an anti-cheat check

**Written:** 5 Dec 2026, from the claude.ai chat that took the mod from 0.7.0 to 0.7.7 and first published it on Thunderstore (late Aug – early Sep 2026, follow-ups to 5 Dec). Current code: 0.7.43.
**Status:** context only. Nothing here is built. **[user]** marks what the user said; everything else is the assistant's.
**Read with:** `SBG-Shields-Handoff-v6.md` (it already absorbed that chat's v5 handoff) and `CHANGELOG.md`. Terminology per v6 §10: **bubble** = the mod's Shift shield, **shield** = the game's comeback protection. That chat said "shield" for the bubble; translated here.
**Packaging:** the name matches `SBG-Shields-Handoff-*.md`, so `package.ps1` puts it in the `-priv` zip only. The repo is public: once committed, this file is public on GitHub.

Most of that chat is already in v6 or overtaken by 0.7.8–0.7.43. This file carries three things: the status of the tests that chat left the user (§1), what never reached v6 (§2), and a check of the 0.7.42–0.7.43 anti-cheat finding against `decomp/` (§3). §4 is what is still worth running.

---

## 1. Tests that chat left the user, and where they stand

| Test | Why it was asked | Status at 0.7.43 |
|---|---|---|
| Play with `ParryLinger = 0` | Is a release-timed parry fun at all, before deciding what the linger is worth | **Overtaken.** 0.7.8 arms the parry by what is coming at release; 0.7.19 made the linger cosmetic; 0.7.23 lets hits during it land; 0.7.35 is the parry sequence. Nothing to run. |
| Read the `KnockoutDuration` log line | Hitstun was tuned without the real number | **Done.** 3.0 s (v6 §4, settings dump). |
| Feel horizontal reach at cap 34 / multiplier 2.0 | [user] "vertical should always be more than horizontal for sure, but tuning horizontal to be a bit more prevalent is the idea" | **Overtaken** by 0.7.8 (knockback saturates at 100%; `HorizontalMultiplierAtMax` 1.25, cap 34). The intent still stands for any retune. |
| Official Teams match, a teammate hits a held bubble | Does the game's team refusal cost pips | **Coded in 0.7.34** (the game's own refusals come first: no pips, no parry spent). Not known whether confirmed in play: §4. |
| A cart tap vs a ram | [user] saw a tap cost 1 pip and a full hit break the bubble; can cost follow impact speed | **Half answered.** The game scales cart knockback by vehicle speed (v6 §4), and every landed hit logs its speed since 0.7.33. The cost decision is still open (v6 §8.4): §4. |
| Is the game's photo camera reachable without a mod | For the icon, and the camera mod | Icon done. Camera mod not built: §2.1. |

Also asked in that chat and since covered: [user] knockback should depend on how much damage the hit did as well as the current percent (15% taken at 125% should launch differently from 25% at 125%), with explosive distance and being shot, hit by a ball or by a car all factoring in. 0.7.15 does this through the shared input: percent gain scales with the game's own hit speed, which also drives the knockback, and explosions keep their distance scaling. There is no separate damage-to-knockback knob; add one only if the user feels the difference is missing.

---

## 2. From that chat, not in v6

### 2.1 Camera mod (separate package, not started)

[user] Two reasons: (1) players can toggle a free camera while spectating; (2) without touching the console. [user] Spectating includes after holing out ("finished"), and a player who joins a game in progress as a spectator should be able to fly too. The user asked whether to build it before or after the first publish; the assistant said after. The publish is done.

Shape proposed by the assistant:
- Its own BepInEx plugin and Thunderstore package (Mods + Client-Side): client-side, no handshake, no SbgNet, usable without the bubble mod.
- One key, default F5 (the dev build uses F6–F10), calling the game's photo camera toggle (`GameplayCameraManager.TogglePhotoCamera`, a private static console command in the August decompile) by reflection. Config for FOV and horizontal/vertical speed, written to `PhotoCameraModule`'s static fields. Two more keys to save and return to a camera position through the game's own save/apply commands.
- Gate: only while the local player is spectating, since a free camera while playing is a wallhack. `AllowWhileAlive` (default off) for cinematic sessions. `PlayerSpectator.IsSpectating` should cover holed-out players; if a mid-game spectator joiner doesn't set it, `IsInSpectatorMode` may. Check both, and whether `LocalSpectatorCameraFollower` fights the photo camera, in the current `decomp/`: the August reading predates the networking update.
- The game now has a "Console commands" lobby rule (`MatchSetupRules`, Cheats category; `AreCheatsEnabled()` is false whenever crossplay is on). Calling the method directly doesn't depend on it, but don't assume players can reach the console.

### 2.2 Distance record (shelved)

[user] Wanted only a "record" meter, not a "sent N m" line after every launch, and had not decided what the record is relative to. The readout and session best were removed in 0.7.1. Before rebuilding, settle what is measured (hit point to landing?) and over what span (hole, match, session, all time).

### 2.3 Licence

[user] "I suppose my mod should be open source as well ofc." The GitHub repo is public but has no `LICENSE`, which legally means all rights reserved. The assistant suggested MIT; the user didn't choose. Ask, then add the file.

### 2.4 Team mods (pinned)

[user] "let's put a pin in it, and revise the open source mods later so it matches with the already made vanilla teams + some tweaks." v6 §8.6 and §11 already say teams come from the game. Added here: Ragnohr10's mod is now Improved Team Mode 0.3.2, up to 4 teams (NoPvP handoff §1). Before reusing code from it or MultiGoals, read the repo's licence; no licence file means learn from it, don't copy it.

### 2.5 Break stun and percent

[user] "shield break stun duration should correlate to percentage for sure, of course, that turns off when not having to deal with percentages." Built in 0.7.7; then 0.7.8 replaced the stun in place with the bounce and removed its six settings. The current descriptions (`BreakStunMultiplier` 1.3, `BreakMinStun` 3 s, `BreakLandingStun` 0.75 s) don't mention percent. Check whether a break still scales with percent anywhere; if not, ask the user whether the rework replaced that wish or dropped it by accident.

### 2.6 Smaller corrections

- **README risk line.** [user] "for the readme, let's update it right before public." `thunderstore.toml` uses `README.md`, so it is already the public page. Its "Use at your own risk" line predates the networking update: it says what the anti-cheat inspects is unknown and that friends have played without issue. Since the update a kicked player is also reported to the developers (§3). Rewrite that line in the next drop so friends know the actual risk.
- **Thunderstore categories.** `thunderstore.toml` lists `clientside` next to `allclients`, but every player needs the mod. The first upload used Mods + All Clients Required.
- **That chat's claude.ai project still holds the August decompile** (before the networking update). Reason from `decomp/` only.

---

## 3. Anti-cheat: the 0.7.42–0.7.43 claim, checked against `decomp/` on 5 Dec

The claim ("runs in every lobby, including one where everyone has the mod; three bounced gunshots get a player kicked and reported; the host never is") holds. What the code shows:

- **It runs in the host's game.** `BNetworkManager` (server side) subscribes to `AntiCheatRateChecker.PlayerConfirmedCheatingDetected` and `PlayerInventory.ItemUseConfirmedCheating`. Both lead to `OnConfirmedCheating`, which skips the host ("but they are the host"), calls `PlayerReportingMenu.SendAutomaticReport(..., PlayerReportReason.Cheating, ...)` → `BEosPlayerReportingManager.ReportPlayer` (an Epic Online Services player report, category Cheating, marked automatic), then kicks.
- **Nothing on that path looks at the lobby.** No public/private check, and the game's own Console commands (cheats) rule is not consulted. Private and all-modded changes nothing.
- **Reporting is new with the update.** In the August decompile, `OnPlayerConfirmedCheatingDetected` only kicked.
- **Item use.** `PlayerInventory.OnInvalidItemUse`: the third distinct invalid item-use hash from one player counts as confirmed. Raising the bubble only sets SyncVars (`PlayerInfo.LocalPlayerActivateElectromagnetShield`; the change hook is visuals) and never reaches the validation in `CmdActivatedElectromagnet`. A gunshot bounced off a shield is credited to the shield owner's inventory with the shooter's item-use hash (both gun paths in `PlayerInventory`); that is the path 0.7.42 found and 0.7.43 closed.
- **Knockouts.** `PlayerMovement` builds an "Inform knocked out" rate checker with a minimum interval of `KnockoutDuration × 0.5` (1.5 s). Its other arguments (5, 10, `KnockoutDuration × 2`) are interpreted inside `AntiCheat.dll`. Other per-player checkers include "Knockout blocked", "Collision knockout effects", "Speed boost effect" (0.25 s), and `PlayerInfo`'s "Electromagnet shield hit".
- **Gap:** `AntiCheat.dll` isn't decompiled (`decomp/` has GameAssembly, SharedAssembly and Mirror). The counting lives there. Decompile it into `decomp/AntiCheat` before relying on any threshold.

Suggested by the assistant, not discussed with the user:
- An always-on host log line for the game's *suspected* events (`AntiCheatRateChecker.PlayerSuspiciousActivityDetected`, `PlayerInventory.ItemUseSuspectedCheating`, both public static), naming the player and the checker. Subscribe only, change nothing. The game's own handlers for these are empty, so today the first visible sign of trouble is a friend already reported and kicked.
- Don't build anything that switches off, hides from or patches the game's anti-cheat or its reports. It is the developers' system, the repo is public, and keeping the mod's own play inside the limits (what 0.7.42 and 0.7.43 do) is enough.

---

## 4. Still worth running

1. **Teams:** a teammate swings at a held bubble → no pips lost, no parry spent, a refused-hit log line (0.7.34).
2. **Cart:** tap, then ram, a player without a bubble → compare the launch speeds in the hit lines → decide v6 §8.4.
3. **After every session with friends, the host searches `LogOutput.log`** for the game's own lines `attempted to use an invalid item`, `was confirmed cheating` and `Exceeded rate limiter`. Expect none on 0.7.43. If no lines from the game appear in the log at all, BepInEx may not be writing Unity's log to disk; the suggested mod-side line in §3 would make this check reliable.
4. **Camera mod, once built:** after holing out, after joining a hole as a spectator, and while playing (blocked unless `AllowWhileAlive`).

v6 §8.1 is a 0.7.22 list and much of it has been reworked since; prune it against the CHANGELOG.
