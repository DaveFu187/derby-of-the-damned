# Derby of the Damned — First Playable Slice Design Summary

## Vision

A 3D monster roller derby game in Unity 6 with a tilted top-down isometric camera.
Real flat-track roller derby rules give the sport its shape. Players can take any
position, call plays, and build monster gimmick teams in the spirit of the old NES
_Baseball Stars_ with its Ghastly Monsters.

This document covers only the first playable slice. It is deliberately small:
one rink, one jam, two teams, placeholder capsule skaters, and graybox visuals.

## What the slice contains

- One flat oval track: 40.8 m x 18.8 m outer footprint, 22 m straights, 14 m
  centerline curve diameter, 4.8 m skating lane, counter-clockwise travel.
- One jam of up to 2:00, with a 2.5 s pre-jam before the whistle.
- Two teams of five:
  - **Ghastly Monsters** (player-controlled, purple): Frankie the Frankenstein's
    monster (jammer), Vladia the vampire (pivot), Gus the mummy, Gill the gill-man
    and Wisp the ghost (blockers).
  - **The Cryptids** (AI, green): Ozzy the werewolf (jammer), Pickles the mothman
    (pivot), Abbot the bigfoot, Chip the chupacabra and Jersey the Jersey Devil
    (blockers).
- Capsule skaters in team colors. Jammers have a gold five-point star overhead.
  Pivots have a white double-stripe marker overhead. The controlled skater has a
  yellow selection disc at their feet.
- A fixed orthographic camera, pitched 55 degrees down, that fits the whole oval to
  the Game view.
- A graybox IMGUI HUD and round-over screen built in code.
- No art pass, no audio, no animation rigs, no persistent data.

## Controls

| Action | Keys |
| --- | --- |
| Accelerate | `W` or `Up Arrow` |
| Brake | `S` or `Down Arrow` |
| Steer | `A` / `D` or `Left Arrow` / `Right Arrow` |
| Juke dash | `Left Shift` or `Right Shift` |
| Block / tackle | `Space` (pivot or blocker, in the pack) |
| Switch controlled skater | `Tab` |
| Queue or call Wall | `1` (or keypad `1`) |
| Queue or call Whip | `2` (or keypad `2`) |
| Queue or call Waterfall | `3` (or keypad `3`) |
| Call off the jam | `Q` (Ghastly Monsters must have Lead Jammer) |
| Restart at round over | `Enter` or `R` |

Control details:

- The player always controls one Ghastly skater. At each round start this is the
  jammer. `Tab` cycles through all five skaters.
- **Auto-switch:** if the controlled skater is a blocker or pivot, is more than
  8.5 m from the pack, and a teammate is at least 4 m closer to the pack for
  0.8 s, control moves to that teammate. A manual `Tab` switch pauses auto-switch
  for 4 s. Control never auto-switches away from the jammer.
- All other skaters on both teams use the same AI. On the player's team this means
  the four skaters you are not controlling keep skating, blocking and following
  team plays.
- Pushes the block key while controlling a jammer do nothing; jammers evade and
  score instead. Blocking outside the pack does nothing. The controlling panel
  shows `IN PACK - CAN BLOCK` or `OUT OF PACK - BLOCK DISABLED`.
- `Q` calls off the jam for the Ghastly Monsters whenever their jammer has earned
  Lead Jammer, no matter which Ghastly skater is currently controlled. Without
  lead, it shows a short `NO LEAD JAMMER` banner and the jam continues.
- Plays `1`, `2`, `3` can be queued during the pre-jam. A queued play starts at the
  whistle. During the jam, the same keys start a play immediately if the playbook
  is free. Only one play can be queued and only one play can be active per team.

## Rules in the slice

### Positions and movement

- Each team has one jammer, one pivot and three blockers.
- All ten skaters travel counter-clockwise around the oval.
- Movement is a planar arcade model: scalar speed along the facing direction,
  steering, braking, coasting, a juke dash burst, and short-lived impulse velocity
  for bumps and plays. Skaters are clamped inside the track edges.
- Top speed before boosts: jammer 8.1 m/s, pivot and blockers 5.5 m/s.
- Juke dash adds 4.2 m/s up to a 1.32x top-speed cap for 0.35 s and has a 1.6 s
  cooldown.
- Jammers begin behind the jammer line; blockers and pivots begin in the pack
  ahead of the pivot line. The jammer line is drawn 2 m behind the pivot line.

### Passes, Lead Jammer and points

- Progress is measured continuously along the track for every skater.
- A jammer passes an opponent when the difference between their continuous
  progress values crosses a multiple of the track length. On the first trip that
  crossing is at zero relative progress. On each later lap the crossing is at one
  track length, two track lengths, and so on.
- This uses the skaters' actual positions on the track, not a fixed scoring line.
- **Initial trip:** passing all four opposing non-jammers (the pivot and the three
  blockers) completes a clean first pass. It scores no points. If an opponent gets
  back in front before the trip is complete, that opponent must be passed cleanly
  again. The first jammer to complete a clean initial trip becomes **Lead Jammer**
  for their team. Lead is awarded once per jam.
- **Scoring trips:** on every later trip, passing an opposing non-jammer scores
  1 point. When all four have been passed, the trip is complete and the next trip
  starts. The pivot counts as a blocker for this slice, so a full lap scores
  4 points.
- If the jammer loses a position during a scoring trip, that opponent's point is
  not paid a second time in the same trip. Losing and re-taking a position during
  the initial trip does require a clean re-pass.
- A pass is "clean" in this slice when it happens in bounds through normal
  movement. Cutting the track, out-of-bounds penalties, and contact penalties are
  not modeled.
- **Lead Jammer call-off:** while a team has Lead Jammer, pressing `Q` ends the jam
  immediately as `JAM CALLED OFF`. The jam also ends as `TIME EXPIRED` when the
  clock reaches 0:00.

### Pack and engagement zone (simplified)

- The pack is the largest cluster of non-jammers. For every non-jammer, the game
  counts how many non-jammers are within 6.0 m along the track. The cluster with
  the most members defines the pack, and the pack center is the mean progress of
  that cluster.
- A pivot or blocker may block only while within 6.5 m of the pack center.
  Block attempts outside the zone are ignored.
- This is a downgrade of the full flat-track pack definition. There is no
  engagement-zone boundary against jammers, no pack destruction penalty, and no
  pack re-formation whistle.

### Blocking and collisions

- A block targets the nearest opponent within 1.05 m in any direction. It applies
  an impulse away from the blocker and slows the target.
- Against a jammer: impulse 4.4 m/s (scaled up to 1.2x by blocker speed) and speed
  multiplied by 0.60.
- Against a pivot or blocker: impulse 3.4 m/s and speed multiplied by 0.80.
- The blocker also takes a small recoil. Blockers have a 0.65 s cooldown whether
  the block hits or misses.
- All skaters also separate physically with a simple collision bump. Overlap is
  pushed apart over two passes, and an approaching pair receives a small impulse.
- **Penalty box:** not in this slice. Big hits do not trigger a foul yet. See
  "What comes next".

## Playbook

Each team has a playbook with one queued slot, one active slot and a 5.0 s
cooldown that starts when a play ends. A play cannot start while another play is
active or cooling down.

### 1. Wall

- Two AI-controlled non-jammers (the controlled skater is excluded) link and hold
  a lane in front of the opposing jammer.
- They target two adjacent lanes 1.24 m apart, centered on the opposing jammer's
  lane (clamped toward the middle of the track), 2.2 m ahead of that jammer along
  the track.
- A spring pulls them toward the ideal 1.24 m separation and pushes them apart if
  they get too close. A gold line shows the link at chest height.
- The wall lasts up to 5.5 s. It breaks early if the two linked blockers get more
  than 3.2 m apart, with a `WALL BROKEN` banner.
- Both linked blockers still auto-block any opponent in range while in the pack.
- Example use: call Wall in the pre-jam, or mid-jam when your blockers are in
  front of the opposing jammer. Your jammer can use the linked pair as a moving
  screen.

### 2. Whip

- The nearest AI-controlled non-jammer teammate becomes the whipper and slings
  the team's jammer forward immediately.
- The jammer gets +4.5 m/s, capped at 1.38x normal top speed for 1.05 s, plus a
  forward impulse of 2.0. The whipper gets a small backward recoil.
- The play is active for a 0.65 s flash and draws a team-colored link when the
  whipper is within 10 m. It never waits for contact and never misses.
- Example use: call Whip as your jammer reaches a defensive wall, or just after
  breaking past the pack, to open a gap before the next wall can form.

### 3. Waterfall

- The game chooses an AI-controlled non-jammer teammate who is 0.4 m to 9 m ahead
  of the opposing jammer along the track. The skater you control is never assigned.
  Among eligible teammates, it prefers one who is both close ahead and in a lane
  similar to the jammer's lane.
- That blocker faces along the flow of play and skates backward (reverse at up to
  3.1 m/s), leaning toward the jammer's lane as it backs up.
- On contact within 1.45 m, the opposing jammer receives a 6.0 m/s impulse opposite
  the track tangent and has its speed multiplied by 0.42. The blocker is stopped
  and takes a small recoil. The setup lasts up to 3.0 s.
- If no teammate is eligible in front of the opposing jammer, the play does not
  start and the player sees `PLAY NOT AVAILABLE: WATERFALL`.
- Because the push is opposite the flow of travel, it can erase pass progress on
  the initial trip and force the jammer to re-pass opponents.
- Example use: call Waterfall before the opposing jammer reaches your pack, so a
  blocker just ahead of them can peel off and drive them back.

### AI play calling

- The Cryptids use a basic version of all three plays.
- Before each jam the AI rotates its queued play in the order Wall, Whip,
  Waterfall, Wall, and so on across restarts. That queued play starts at the
  whistle.
- During the jam, when the AI playbook is free, it checks every 0.45 s:
  1. Call Waterfall if one of its blockers is 0.4 m to 5.0 m ahead of the player's
     jammer and that jammer is moving faster than 2.0 m/s.
  2. Call Whip if its own jammer is within 5.5 m of a teammate blocker and moving
     faster than 1.5 m/s.
  3. Call Wall if the player's jammer is moving faster than 2.5 m/s.
- The AI uses the same activation, speed, spring, push and cooldown rules as the
  player.

## AI skaters

### Jammers

- A jammer evaluates five candidate lanes across the track and adds danger for
  each opposing non-jammer ahead within 5.5 m whose lane is within 0.85 m.
- It adds a small preference for the inside line and a small cost for changing
  lanes, which stops rapid lane dithering.
- It steers toward the chosen lane and always accelerates. When a blocker is
  within 0.2 m to 3.4 m ahead and in the same general lane, it uses a juke dash
  if available.
- With the fixed inside defensive wall, AI jammers normally read the open outside
  line and go around it. If a Wall play shifts into their lane, they look for the
  next gap.

### Blockers and pivot

- All four non-jammers are treated the same on defense.
- Each has a formation slot and a fixed inside lane: -1.6, -0.95, -0.3 and +0.35,
  clamped to the track lane limits.
- They move toward their lane about 2.0 m to 2.35 m ahead of the opposing jammer
  along the track, staggering two rows slightly.
- The wall covers the inside lanes and leaves the outside line open. This is a
  deliberate abstraction: a four-person wall that spans the full 4.8 m lane
  with touching collision circles would leave no gap and stall scoring.
- The wall cruises at blocker top speed. It does not dash-chase a jammer who has
  broken through, so a faster jammer can lap the pack and score.
- If a blocker is outside the pack engagement zone, it first steers back to the
  pack center instead of holding the defensive line.
- A blocker presses block automatically whenever it is in the pack, its cooldown
  is ready, and an opponent is within about 1.0 m.
- The pivot uses the same blocker logic and formation slots. Its different overhead
  double-stripe marker is the only role difference for this slice.

## HUD

- **Scoreboard (top center):** Ghastly Monsters and The Cryptids names and scores,
  team color strips, jam clock, and a `PRE-JAM` / `JAM LIVE` / `FINAL` tag.
- **Lead strip:** `LEAD JAMMER: <team>` or `LEAD JAMMER: NONE`.
- **Your Play panel (top left):** queued play in pre-jam, active play with time
  left, cooldown time, or `READY`. Below it is the Cryptids play status.
- **Controlling panel (top right):** skater name, role, species, pass progress
  (`INITIAL PASS n/4` or `SCORING TRIP n - n/4`) for jammers, pack/block status for
  non-jammers, and juke dash readiness.
- **Event banner:** center-top banner queue for `LEAD JAMMER`, `POINT +N`,
  `SKATE!`, play queues, play hits, `WALL BROKEN`, `NO LEAD JAMMER`,
  `JAM CALLED OFF` and `TIME EXPIRED`.
- **Pre-jam panel:** `READY`, play keys, and a whistle countdown.
- **Controls bar (bottom):** a two-line legend for movement, block, switch, plays,
  call-off and restart.
- **Round-over overlay:** dims the screen, shows end reason, winner or draw, final
  score, lead line, and `PRESS ENTER OR R TO RESTART`.
- The HUD is IMGUI (`OnGUI`) with runtime-created styles and a white texture. A
  virtual layout of at least 1440 wide and 1080 tall scales to the window.

## Technical design

### Runtime-built scene

- `DerbyBootstrap.EnsureGameExists` runs after every scene load through
  `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]`.
  If the scene has no `DerbyGame`, it creates one.
- `DerbyGame.Awake` builds the camera, light, rink mesh, start lines, ten skaters,
  play link lines and HUD.
- The editor menu `Derby > Create Playable Scene` creates an empty scene with one
  `DerbyGame` object, saves it to `Assets/Scenes/DerbySlice.unity`, and adds it to
  Build Settings. No scene YAML is hand-authored in the repository.
- The package manifest contains only built-in modules: audio, IMGUI and physics.
  The project uses the built-in render pipeline, the Standard shader for lit
  surfaces and Unlit/Color for markers and lines. It uses legacy `Input.GetKey`.

### Main code paths

- `DerbyTypes.cs`: enums, `SkaterInput`, all tuning constants, team colors, names.
- `DerbyTrack.cs`: oval centerline geometry, `PositionAt`, `TangentAt`, projection
  of world points to track coordinates, and angle wrapping.
- `DerbyVisuals.cs`: runtime material and primitive helpers, track ring and infield
  mesh builders, the star marker mesh, and line creation.
- `Skater.cs`: per-skater movement, boosts, dash, clamp-to-track, pass-progress
  tracking, collider-free visuals and billboarded markers.
- `DerbyGame.cs`: round and jam state machine, input, control switching, pack
  detection, blocking, collision resolution, pass and scoring state, playbook
  activation and effects, AI play calling, banner queue, camera fit.
- `SkaterAI.cs`: stateless per-frame input for jammers, blockers and the pivot,
  plus the Wall and Waterfall task steering.
- `TeamPlayState.cs`: queued play, active play, timers, cooldown, assigned skaters.
- `DerbyHud.cs`: all IMGUI drawing.
- `DerbyEditorMenu.cs` (editor only): create/open playable scene menu items.

### Frame order during a live jam

1. Read global keys: `Tab`, auto-switch, play keys, `Q`.
2. Update pack cluster, play timers and effects, and the Cryptids' play-calling AI.
3. Build input for each skater: player input for the controlled Ghastly skater,
   AI input for everyone else. Each skater ticks movement and may trigger a block.
4. Resolve body collisions and update pack again.
5. Update jammer pass state from continuous progress and award lead and points.
6. Check the jam clock expiry.
7. In `LateUpdate`, fit the camera and update play link lines.

### Known simplifications

- No penalty box, no fouls, no cuts, no out-of-bounds penalties, no pack
  destruction penalties.
- The pivot is a fourth blocker for defense, blocking, passing and scoring.
- Jammers cannot block; the block key does nothing for them.
- The defensive wall covers the inside lanes only, leaving the outside open.
- Whip is an immediate team speed burst with a visual tether, not a physical
  sling that needs contact.
- There is no audio, no pause menu, no options, no controller remapping, no
  replays, no save data, no network play and no team selection.
- Only one jam per round and one round per restart; there is no bout structure.
- Values are first-pass tuning from a headless simulation, not from hands-on play.

## What was tested

- Unity Editor is not installed in the build environment. **Play mode was not
  tested in Unity.**
- All runtime and editor scripts were compiled against a stand-in Unity API with
  no errors and no warnings.
- A headless simulation with that stand-in ran 87 automated checks. They covered:
  - Boot, team roles, names, starting behind the pack, pre-jam state.
  - Queued Waterfall activation at the whistle and Cryptids Wall activation.
  - Waterfall reverse charge, connection, backward impulse, and banner.
  - Wall assignment, two linked non-jammers, exclusion of the controlled skater,
    active-play protection, cooldown return.
  - Whip immediate connection, speed increase, temporary boost, banner, end flash.
  - `Tab` switch, `W` acceleration, `S` braking, AI control of other skaters,
    `Left Shift` dash and cooldown, `R` ignored during a live jam.
  - A complete headless jam to time expiry with AI jammers and blockers (the
    player-controlled pivot was left still in this scripted run): lead awarded at
    2.7 s, score 6-10, points and banners, sane progress values, all skaters on the
    track, AI plays running.
  - Round-over restart with `Enter` and `R`, score/clock/queue reset, AI pre-jam
    play rotation, and `Q` call-off with lead plus immediate `JAM CALLED OFF`.
- The test harness uncovered and fixed three real issues during development:
  1. Pass detection only counted the first passing of each opponent and missed
     later laps. It now counts every multiple-of-track-length crossing.
  2. Acceleration was added after the speed cap every frame, so speed grew without
     bound. Acceleration now stops at the cap and only eases down after a boost.
  3. Whip waited for a chasing blocker that could not catch a faster jammer. It is
     now an immediate burst.

## What comes next

1. **Hands-on tuning pass in Unity.** Check camera framing, HUD scale at common
   window sizes, marker readability, speed feel, block strength, wall positioning,
   and AI challenge. The headless numbers are only a starting point.
2. **Penalty box and one simple foul.** For example: a high-speed block that lands
   while the blocker is outside the pack or above a speed threshold sends the
   blocker to a timed box, giving a simple power-play window.
3. **Truer pack rules.** Pack definition, engagement zone, pack destruction, and
   the "no pack" whistle. Restore pivot scoring as the fourth point only after the
   three blockers on a lap if the design wants full WFTDA scoring detail.
4. **More jam realism.** Cut-track detection, out-of-bounds, illegal re-entry,
   jammer lap timing, and a proper start procedure with four whistles.
5. **Better AI.** Lane-change prediction, blockers who use legal blocking zones,
   setting picks, jammers who juke late, AI play selection that reacts to score
   and clock, and difficulty levels.
6. **Playbook depth.** Make plays directional or assignable to specific skaters,
   add pre-jam formation selection, add more plays (e.g., a Brake/Hit, a Screen,
   a Jammer Cut), and let players see which teammates are assigned before the
   whistle.
7. **Presentation.** Capsule-to-mesh replacement, monster silhouettes per species,
   team color customization, jersey numbers, star/stripe marker variants, hit and
   whistle audio, crowd loop, camera shake, and a simple animation pass.
8. **Game shell.** Team select, exhibition bout with multiple jams and a halftime
   score, pause/options, local control remapping, and a build pipeline.
9. **Automated tests in Unity.** Port the logic checks to Unity Test Framework
   EditMode tests and add a few PlayMode smoke tests for scene generation, input,
   and the HUD.
10. **Gimmick team identity.** In the spirit of _Baseball Stars_, give each monster
    team one signature rule-bending play or stat bias, while keeping the base
    flat-track rules shared.

## Pass 2 update

- Track rescaled to WFTDA flat track proportions in feet (1 unit = 1 ft): 35 ft
  straights, 12.5 ft inner radius, 26.5 ft outer radius, 14 ft lane, 10 ft
  officials lane, jammer line 30 ft behind the pivot line. Centerline length is
  about 192.5 ft (inside perimeter about 148.5 ft).
- Player movement is camera-relative: `DerbyControls.CameraRelativeDirection`
  builds the move vector from the camera's up and right axes flattened on the
  rink. The controlled skater uses direct movement (`SkaterInput.DirectMove`)
  and faces the pushed direction. AI skaters keep throttle + steer.
- Camera is orthographic isometric: yaw 45, pitch 35, fit to the rink plus
  officials lane by projecting its bounds onto the camera axes.
- Rink visuals gained height: raised platform, 2.5 ft outer lip wall, officials
  lane band, floor slab, directional light shadows. Skaters keep graybox capsules
  and carry a disabled `SpriteBillboard` quad for the future sprite pass.
- Tutorial overlay: 6 steps (oval, roles, scoring, Lead Jammer, controls, plays)
  with diagrams. Pauses the game (`Time.timeScale = 0`), opens on first Play,
  opens from the HUD `TUTORIAL` button or `T` key, can be skipped, and saves the
  `DerbyTutorialSeen` PlayerPrefs flag.
- Scoring tier math moved to `DerbyScoring` so it can be checked headlessly.
- `Assets/Editor/DerbySliceChecks.cs` runs 360 checks (track dimensions,
  projection, start positions, camera-relative math, scoring math, camera fit,
  tutorial content) from `Derby > Run Slice Checks` or Unity batch mode.

## Pass 3 update

- Movement: player direct-move now turns at `PlayerTurnRateDegrees` (420 deg/s)
  toward the camera-relative key direction, accelerates at `PlayerAcceleration`
  (15.5 ft/s^2), glides with `PlayerCoastDeceleration`, and uses
  `DerbyControls.LaneAssistDirection` at the lane edge. A heading arrow is added
  to the selection visual under the controlled skater. Pure helpers in
  `DerbyControls` (`TurnHeading`, `LaneAssistDirection`) are checked headlessly.
- AI (`SkaterAI`): blockers pick the opposing jammer's lane, aim at a lead point
  ahead of him (`BlockLeadBase` + speed term, pivot leads by extra feet), dash
  when out of position, and block on contact; jammers pick the lowest-danger
  lane, dash in gaps and when blockers are close; `DerbyGame.UpdateAutoPlayCalling`
  lets the Cryptids jammer call Whip earlier. `FindWallPair` puts the pivot as
  `WallA` (leader).
- Sprint (`DerbySprint` in `DerbyTypes.cs`): Space taps add `SprintPumpPerTap`,
  a full bar starts `SprintDuration` (1.25 s) at `SprintMaxMultiplier` (1.42)
  with `SprintBurst`, then `SprintCooldown` (1.6 s). HUD bar in the control panel.
  Blockers still block on the same Space press.
- Whip (`Skater.StartWhipBurst`, `DerbyBoost`): immediate `BurstSpeed` jump, then
  `AdvanceBurstSpeed` holds the jammer along the lane tangent at
  `WhipTargetSpeed` (base x 1.45) for `WhipBoostSeconds` (1.1 s), with flash,
  trail, `DerbySfx` sweep. Play cooldown (5 s) gates spam.
- Roster art: `Assets/Resources/DerbyArt/dotd_roster_sheet.png`, imported by
  `DerbyArtImportSettings` (point, no mips, alpha), sliced in `DerbyArt` at
  `PixelsPerUnit = 64 / SpriteCellFeet` (4.8 ft cells). `Skater` uses a
  `SpriteRenderer` billboard (`RefreshSpriteFrame` picks the 8-way direction from
  facing via `DerbyArt.DirectionIndex`), capsules hidden. `SkaterNames` and
  `SkaterSpecies` match the sheet rows.
- `DerbySliceChecks` adds movement feel, Whip boost, sprint stamina and roster
  art checks: 767 passed, 0 failed in Unity batch mode.

## Pass 4 update

- Rosters: 6 skaters per team (5 rink + 1 bench). `DerbySub` runs a 1 second
  changeover; `DerbyGame` swaps the character (name, species, art row) between the
  rink slot and the bench. `B` requests a player sub; Cryptids AI subs a gassed or
  hurt skater. Bench reuses the pivot sprite row (slots 0..4 rows unchanged).
- Referee: `Referee.cs` skates the officials lane at `RefLateral`, follows the
  pack, and shows a flat vision cone 30 deg wide x 30 ft. `DerbyRef.IsInCone` and
  `DerbyFouls.RefSees` are pure helpers. HUD shows who he watches.
- Dirty moves: `E` elbow (stumble + slow, `ElbowStumbleSeconds`), `X` trip
  (knockdown `TripKnockdownSeconds` 1.5 s), separate cooldowns. Fouls are called
  only if the target is in the ref cone at the hit: whistle, banner, 15 s penalty
  box (`DerbyPenaltyBox`), foul counts. Normal blocks never foul.
- Wall slam: lateral movement is hard-clamped by `DerbyWall.ClampLateral`. Hard
  wall contact stops the skater, knocks back inward and stuns for 0.5 to 1.0 s
  scaled by impact speed, with thud, screen shake and dust puff (`DustPuff`).
- Pace: jammer 19.2, blocker 13.0 ft/s, `MaxImpulseSpeed` 22. `DerbyImpact`
  scales block launch with attacker speed and boost state (whip/sprint/dash).
- `DerbySliceChecks` adds roster/sub, ref cone, fouls/penalty box, wall collision
  and Blitz pace/launch checks: 949 passed, 0 failed.

## Pass 5 update

- AI: `DerbyAI` holds pure judgement helpers (`ShouldChaseJammer`,
  `InterceptLead`, `CanSneakDirtyMove`, `ShouldShoveOut`). `SkaterAI` makes
  blockers hunt the jammer with lead points and dashes, request dirty moves via
  `SkaterInput.Dirty` only when `DerbyGame.RefSees` is false, aim to shove the
  jammer out near the inside line, and use powers via `SkaterInput.PowerPressed`.
- Rail slam: `DerbyWall.WallStun` now scales to `WallStunMax` (2.8 s).
  `DerbyWall.IsCrunch` triggers the `CRUNCH!` banner in
  `DerbyGame.NotifyWallSlam`; knockback and shake max values are up.
- Out of bounds: `DerbyOutOfBounds` (`CrossedInnerLine`, `IsLegalReEntry`,
  `IsCutting`, `CanScore`). `Skater.MoveToRawPosition` uses
  `DerbyWall.ClampLateralIncludingInfield` and tracks the out-of-bounds state
  and exit S. `DerbyGame.NotifyOutOfBounds` / `NotifyReEntry` show banners and
  call a `CUTTING` foul only when the ref sees it. Out-of-bounds skaters are
  slower, skipped in the pack and cannot score. AI re-enters behind the exit
  point (`ThinkReEnter`).
- Powers: `MonsterPower` enum, `DerbyPower.ForSpecies` (one power per
  monster), `DerbyPowerState` cooldown, `DerbyPower.IsFoul` (foul only if the
  ref sees the target). Key `Q` (`TryPlayerPower` / `TryUsePower`); call off is
  on `C`. HUD has a power cooldown bar.
- Arm break: `DerbyArmBreak` (`IsFromBehind`, `CanBreak`, `IsMajorFoul`,
  `ChooseAction`). Elbow or brute charge from behind, out of the cone, rare
  roll -> victim injured for the rest of the jam; `DerbyGame.BreakArm` forces a
  bench sub (`DerbySub.Force`) or play down if the bench is hurt. Seen: major
  foul banner and penalty box.
- `DerbySliceChecks` adds AI/contact, rail slam, out-of-bounds/cutting,
  monster power/cooldown and arm break/injury-sub checks: 1095 passed, 0 failed.

## Pass 6 update

- Back skating: `DerbyBackSkate` (`IsBackSkating`, `FacingHeading`),
  `Skater.IsBackSkating`, `SkaterInput.BackSkating`. Direct move holds the
  track tangent heading while moving back at `BackSkateSpeedFactor`; sprite
  `flipX` shows the flag. AI reverse (Waterfall) sets it too.
- Pump momentum: `DerbySprint` adds `Momentum`, `GlideLeft`, `GlideStrength`,
  `IsGliding`, `GlideFactor`; each tap adds `SprintTapPush` via
  `DerbyGame.HandleSprintPump`, and `UpdateSprintGlide` applies the short
  glide boost and push. HUD bar shows `GLIDE`.
- Camera: `CameraPitchDegrees` 26, `DerbyOrbit` (`ApplyLookYaw`, `Rotation`,
  `IsResetPressed`). `DerbyGame.HandleCameraOrbit` reads `Mouse X` and `Look X`
  (new axes in `InputManager.asset`), Home or middle mouse resets,
  `UpdateCameraPose` follows the controlled skater. WASD stays camera-relative
  via `DerbyControls`; left stick uses the existing Horizontal/Vertical axes.
- Dirty hits: `ElbowRange` 4.8, `TripRange` 4.6, `DirtyHitConeDot` -0.25,
  `DerbyDirty` (`CanReach`, `PopupName`, `KeyLabel`, `StatusText`). Landing
  shows popup, flash, dust and thud; `TryPlayerDirty` records HIT/MISS for the
  HUD lines (`ElbowStatus`, `TripStatus`).
- Wider track / soft edge: `OuterArcRadius` 32.5, `TrackWidth` 20,
  `TrackRadius` 22.5. `DerbyWall.SoftEdgeLimit`, `ClampSoftEdge`, `IsHardPush`;
  `Skater.MoveToRawPosition` slows and nudges back in the 2 ft band unless
  `ImpulseVelocity` inward is past `SoftEdgeBreakSpeed` (or the skater is
  knocked down/stunned/held).
- `DerbySliceChecks` adds back skate, momentum glide, mouse orbit/dead zone,
  dirty reach/status, soft edge and wider track checks: 1174 passed, 0 failed.

## Pass 7 update

- Bindings: `GameAction` and `DerbyBindings` in `DerbyTypes.cs` map mouse
  buttons (0 block, 1 elbow, 2 power, 3 trip, 4 whip), key alternates
  (Space, E, Q, X, 2), pad names and pad axes. `DerbyGame.ActionDown` reads
  mouse, key and pad, and returns false when `DerbyHud.PointerOverHud` is true
  or the tutorial is open (`DerbyBindings.ActionAllowed`). `DerbyHud` records
  panel and button rectangles while drawing. `DerbyGame.ReadPlayerInput` uses
  `ActionDown(Block)`; Space still pumps the sprint; `HandleDirtyKeys` uses
  Elbow and Trip; power and Whip use their actions. `DerbyOrbit.IsResetPressed`
  is Home only.
- Input Manager: added `Mouse Block`, `Mouse Elbow`, `Mouse Power`,
  `Mouse Trip`, `Mouse Whip`, `Pad Block` (joy button 0), `Pad Elbow` (1),
  `Pad Trip` (3), `Pad Power` (4), `Pad Whip` (5). Left/right stick use the
  existing `Horizontal`/`Vertical` and `Look X`/`Look Y` axes.
- Camera: `CameraDistance` 234, `CameraZoom` 0.78. `DerbyGame.FitCamera`
  multiplies the rink fit ortho size by `CameraZoom`. Pitch stays 26 deg.
- Readability: `CryptidsColor` is blue, `CryptidsAccentColor` white,
  `GhastlyAccentColor` green, `TeamAccentColor(team)`. `Skater.BuildVisuals`
  adds always-on `TeamRing`, `TeamRingAccent` and `TeamBand` objects, and
  `CreateRoleTag` adds a `TextMesh` `JAMMER`/`PIVOT` tag under the billboarded
  marker for those two roles. Sheet PNG is untouched.
- `DerbySliceChecks` adds `CheckMouseAndPadBindings` and updates the camera fit
  checks for zoom: 1224 passed, 0 failed.

## Pass 8 update (animation strips)

- `Assets/Resources/DerbyArt/anim/anim_<monster>_<move>.png` + `.json`
  (`frameWidth`, `frameHeight`, `count`, `fps`): 10 monsters x 8 moves
  (`run`, `punch`, `block`, `elbow`, `trip`, `knockdown`, `wallslam`,
  `waterfall`), generated in PixelLab in `pixminimax` mode from the roster
  characters, south direction. `dotd_roster_sheet.png` is untouched.
- `DerbyAnim` (`Core/DerbyAnim.cs`): `DerbyMove` enum, `DerbyClip`, row to
  monster key map, `GetClip`, `FrameAt` (run loops, one-shots hold the last
  frame), and the strip loader. It reads the JSON with a small number parser,
  sets Point filter, and returns null when the PNG, JSON or size is missing.
- `Skater`: `ResolveAnimMove` picks Knockdown (knockdown or stumble), WallSlam
  (wall stun), Waterfall (reaction timer), the short action move (block,
  elbow, trip, punch) or Run (speed above 0.8). `RefreshSpriteFrame` draws the
  strip frame when a clip exists, else the existing sheet direction sprite.
  `StartActionAnim` and `StartWaterfallAnim` set the one-shot timers.
- `DerbyGame`: `TryBlock` starts Block, `TryDirtyMove` starts Elbow or Trip,
  the shove power starts Punch, `TriggerWaterfall` starts Waterfall on the
  jammer.
- `DerbySliceChecks.CheckAnimationStrips`: 80 strip loads, JSON/frame checks,
  point filter, sheet pixel scale, missing-strip null fallbacks, sheet slice
  fallback, frame timing. Total 1992 passed, 0 failed.

## Pass 9 update (real jam flow, controls, camera, roster fix)

- Research (WFTDA rules, January 1, 2025, rules.wftda.com): 2 minute jam, at
  least 30 s between jams; jammer scores 1 point per opposing blocker lapped,
  points start on the second pass (first pass earns Lead); pack is the largest
  group of in-bounds upright blockers from both teams within 10 ft, moving
  counter-clockwise, engagement zone 20 ft each side; legal block to the front
  and sides only, no back block, no tripping, no blocking out of bounds, down,
  stopped or clockwise; slowing is legal but holding a stopped position that
  impedes an opponent is a penalty (2025 change); 30 s penalties, foul out at 7.
  Our Pass 8 blockers parked, blocks glued the jammer with a 0.60 slow and
  0.65 s cooldown, a faster jammer could not push through, and there was no
  easy difficulty.
- `DerbyTypes.cs`: `DerbyDifficulty` (Easy, Normal; `DefaultDifficulty` Easy),
  `SkaterInput.CruiseSpeed`. Constants: `BlockerCruiseSpeed` 9.0,
  `BlockerEngageMinSpeed` 5.5, `BlockerEngageRangeEasy` 8.5,
  `BlockerEngageRangeNormal` 13.0, `JammerPushThroughMargin` 2.5,
  `TurnTurboMinSpeed` 13.0, `TurnTurboKick` 3.2, `TurnTurboMultiplier` 1.12,
  `TurnTurboSeconds` 0.5, `TurnTurboCooldown` 3.5, `BlockContactCooldown` 1.1,
  `BlockGraceSeconds` 0.8, `BlockSlowJammer` 0.70 (was 0.60),
  `BlockImpulseJammer` 8.4 (was 9.7), `BlockSlowOther` 0.82, AI block chance,
  power and range scales for Easy/Normal, `PlayerAcceleration` 34 (was 17),
  `PlayerTurnRateDegrees` 560 (was 420), `PlayerLowSpeedTurnRateDegrees` 760,
  `InputBufferSeconds` 0.15, `CameraFollowRateDegrees` 200,
  `CameraOrbitReturnDelay` 0.35, `CameraOrbitReturnRateDegrees` 160. Top speeds
  are unchanged (jammer 19.2, blocker 13.0).
- New pure helpers: `DerbyAI.EngageRange/BlockChance/BlockPowerScale/
  BlockRangeScale`, `DerbyFlow.JammerPushesPast/TurnTurboEarned/
  BlockerCruiseSpeed/CanHardBlock`, `DerbyScoring.PassBanner`,
  `DerbyOrbit.FollowYaw/ReturnOrbit/BehindYaw`, `DerbyTrack.IsInTurn`,
  `DerbyArt.SubIncomingRow`.
- `Skater.cs`: `_blockGraceTimer` (HasBlockGrace, StartBlockGrace),
  `StartBlockContactCooldown`, `_turnTurboCooldown`, `UpdateTurnTurbo` at the
  end of Tick (jammer leaving a turn at speed), `TickSteer` minimum cruise pace
  from `input.CruiseSpeed`, `TickDirect` speed-blended turn rate.
- `SkaterAI.cs`: ThinkBlocker rewritten (cruise in formation lane when jammer is
  far or out of pack, angle in only when jammer is within engage range, always
  sets `CruiseSpeed`); 7 jammer lanes; easy AI jammer does not dash; AI block
  range scales with difficulty.
- `DerbyGame.cs`: `Difficulty` (default Easy), `DifficultyName`, `ScoreFlash`,
  `LastPassPoints`; `TryBlock` AI chance roll, AI power scale, jammer grace
  light bump, `StartBlockContactCooldown`; `ResolveCollisions` jammer
  push-through slide; `UpdateJammerPasses` sets score flash and uses
  `DerbyScoring.PassBanner`; `CompleteSub` keeps the slot's monster art via
  `DerbyArt.SubIncomingRow` (fixes two Vlad sprites after subs); camera follow
  yaw in `UpdateCameraPose`, orbit delay/return in `HandleCameraOrbit`; dash
  grace buffer in `ReadPlayerInput`; `ResetRound` resets all new state.
- `DerbyHud.cs`: score flashes gold with `+N`, `PASSED!` banner comes from the
  game, Cryptids play panel shows `AI EASY`/`AI NORMAL`; tutorial bodies updated
  for the moving pack, legal blocks, ways past, Easy AI, score tick and camera.
- `DerbySliceChecks.cs`: new `CheckPass9Flow`, `CheckNoDuplicateMonstersOnTeam`
  (spawn rows, names, species unique per team; all 10 rows used once; three
  rounds of subs into every slot keep rows and names unique),
  `CheckCameraFollowsFacing`, `CheckPass9Controls`; `CheckMovementFeel` updated
  for the new control numbers. Total 2745 passed, 0 failed.

## Pass 10 update (bigger rink, open pit, forward only, pump to skate)

- Rink scale: `DerbyConstants.RinkScale = 1.35` multiplies straights, arc radii,
  lane width (20 -> 27 ft), lane edge margin (1.35), officials lane (13.5),
  jammer line (40.5), rail lip (3.375), floor slab (324 x 243), camera distance
  (315.9) and fit padding (4.05), pack cluster radius, pack half length, wall
  play distances, AI lane lists, infield depth (13.5), out-of-bounds re-entry
  behind (0.675), AI chase ranges, shove-out lateral threshold (-8.1), auto
  switch distances, ref speed (21.6), ref vision range (40.5) and look ahead
  (12.15). Camera zoom stays 0.78. Start slots in `DerbyGame` are scaled x1.35.
  New `PenaltyBoxLength` 12.15, `PenaltyBoxWidth` 7.425, `PenaltyBoxCenterX`
  10.8; `DerbyGame.BuildPenaltyBoxes` builds two team-tinted boxes with an
  outline in the pit. Skaters stay the same size (sprite 4.8 ft, radius 0.8).
- Open pit: removed the soft-edge constants (`SoftEdgeBand`,
  `SoftEdgeSpeedFactor`, `SoftEdgeNudge`, `SoftEdgeBreakSpeed`,
  `SoftEdgeNudgeCooldown`), `DerbyWall.SoftEdgeLimit`, `ClampSoftEdge`,
  `IsHardPush`, `Skater.IsHardInwardPush`, `_softEdgeCooldown` and the soft
  clamp in `MoveToRawPosition`. Movement now uses
  `DerbyWall.ClampLateralIncludingInfield` directly. `ApplyLaneAssist` only
  acts at the outer rail. Crossing the inside line still sets out of bounds,
  slows (0.55x), blocks scoring and requires re-entry behind the exit point.
- Forward only: removed `SkaterInput.BackSkating`, `_backSkating`,
  `Skater.IsBackSkating`, `BackSkateSpeedFactor`, `DerbyBackSkate` and the
  `flipX` backpedal flip. `Skater.TickDirect` always turns the heading toward
  the move direction and moves forward along it.
- Pump: new `PumpPushPerTap` 3.0, `PlayerPumpDrag` 3.2,
  `PlayerCoastDeceleration` 4.2; removed `PlayerAcceleration`, `SprintTapPush`.
  New `DerbySkatePush` (`Pump`, `Glide`, `TapsToTopSpeed`). `Skater.AddPumpPush`
  adds the tap push up to the speed cap; `HandleSprintPump` calls it on every
  Space tap
 and still triggers the full-bar sprint. `TickDirect` has no thrust:
  `DerbySkatePush.Glide` bleeds speed to zero. `DerbySprint` is unchanged.
- HUD: tutorial body for the oval mentions the open pit; controls step explains
  pump to skate and 360 degree facing; controls bar and pump bar titles
  updated.
- `DerbySliceChecks`: `CheckTrackDimensions`, `CheckTrackGeometry`,
  `CheckStartPositions`, `CheckCameraFit`, `CheckMovementFeel`,
  `CheckRefereeCone`, `CheckDirtyMovesAndFouls`, `CheckMouseAndPadBindings`,
  `CheckHarderAi`, `CheckMomentumGlide` updated for scale and pump;
  `CheckBackSkating` replaced by `CheckForwardAlwaysForward`; `CheckSoftEdge`
  replaced by `CheckPitEntry`; new `CheckPass10RinkScale` and
  `CheckPass10Pump`; `CheckPass9Controls` and `CheckCameraFollowsFacing`
  updated. Total 3169 passed, 0 failed.
