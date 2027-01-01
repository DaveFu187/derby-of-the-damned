# Derby of the Damned — First Playable Slice

Monster roller derby in Unity 6. One flat oval rink, one jam of up to 2 minutes,
two teams of five: **Ghastly Monsters** (the team you control) against **The Cryptids**.
The look is graybox: capsule skaters, team colors, and big overhead role markers.

Everything in the scene is built at runtime from C#. No prefabs, art, fonts, audio,
extra packages or hand-written scene file are needed to play.

The rink uses WFTDA flat track proportions in **feet (1 world unit = 1 foot)**:
35 ft straights, inside arc radius 12.5 ft, outside arc radius 26.5 ft, a 14 ft
skating lane, a 10 ft officials lane, and the jammer line 30 ft behind the pivot
line. The camera is a true orthographic isometric view (yaw 45, pitch 35) that
fits the whole rink. Player movement is camera-relative.

> **Important:** Unity Editor was not available in the environment where this slice
> was built. The C# compiled against a Unity API stand-in and passed a headless
> simulation, but **Play mode in the real Unity Editor was not tested**. See
> [What was and was not tested](#what-was-and-was-not-tested).

## Requirements

- Unity 6.7 installed through Unity Hub.
- The project folder is the folder that contains `Assets/`, `Packages/` and `ProjectSettings/`.
- The project uses the built-in render pipeline and legacy `UnityEngine.Input` only.
  The package manifest has no Input System package, so the default legacy input is active.

`ProjectSettings/ProjectVersion.txt` says `6000.7.0f1`. If your installed Unity 6.7 is a
different patch release (for example `6000.7.2f1`), let Unity Hub open it with your
Unity 6.7 and accept the editor's version-upgrade prompt.

## Open and press Play on Dave's PC

1. Open **Unity Hub**.
2. Click **Add** and choose this project folder (the one with `Assets/`).
3. Open it with **Unity 6.7**. Wait for the first import and script compile to finish.
   The first import can take a minute. There are no external packages to download.
4. In the Unity menu bar, click **Derby > Create Playable Scene**.
   This creates `Assets/Scenes/DerbySlice.unity` with one `DerbyGame` object and adds
   the scene to Build Settings. The scene file is generated; it is not shipped in the repo.
   - Alternative: do not use the menu. Open any empty scene (or the default untitled
     scene) and press Play. The startup hook builds the whole game at runtime.
5. Press **Play** (the triangle button at the top of the editor).
6. A 2.5-second pre-jam starts. Press **1**, **2** or **3** to queue a play. The jam
   starts by itself at the whistle. Skate with **W A S D** or the arrow keys.
7. At round over, press **Enter** or **R** to restart.

The Game view should be set to a free aspect or 16:9. The camera fits the whole rink
to the Game view size. The HUD fits a 1920x1080 layout, scales to the window, and keeps
a virtual width of at least 1440 so narrow views do not overlap panels.

If Play shows a compile error, check that the Unity Console has no old errors and that
**Edit > Project Settings > Player > Active Input Handling** is **Input Manager (Old)**
or **Both**. This slice uses `Input.GetKey`, not the new Input System package.

## Controls

| Action | Keys |
| --- | --- |
| Move (camera-relative: up = screen top, right = screen right) | `W A S D` or arrow keys |
| Juke dash (short speed burst) | `Left Shift` or `Right Shift` |
| Block / tackle (pivot and blockers only, near the pack) | `Space` |
| Sprint pump (tap to fill the bar, full bar sprints) | `Space` (taps) |
| Dirty elbow (stumble; foul only if the ref sees it) | `E` |
| Dirty trip (drops the target about 1.5 s; foul only if seen) | `X` |
| Sub the bench skater in for the controlled skater (1 s) | `B` |
| Switch controlled skater (cycles the five rink skaters) | `Tab` |
| Call / queue Wall | `1` (or keypad `1`) |
| Call / queue Whip | `2` (or keypad `2`) |
| Call / queue Waterfall | `3` (or keypad `3`) |
| Call off the jam (Ghastly Monsters must have Lead Jammer) | `Q` |
| Restart after round over | `Enter` or `R` |

Notes:

- **Q** calls off the jam for the Ghastly Monsters when their jammer has earned Lead
  Jammer. It works no matter which Ghastly skater you currently control.
- **Tab** switches manually. After `Tab`, auto-switch waits 4 seconds.
- **Auto-switch:** if you control a blocker or pivot who is more than 8.5 m from the
  pack, and a teammate is at least 4 m closer to the pack for 0.8 seconds, control
  moves to that teammate. Control does not auto-switch away from your jammer.
- **Space** does nothing for a jammer. A blocker or pivot can only block while in the
  pack (engagement zone). The controlling panel says `IN PACK - CAN BLOCK` or
  `OUT OF PACK - BLOCK DISABLED`.
- At the pre-jam whistle, the play you queued starts automatically. During the jam,
  pressing `1`, `2` or `3` starts the play immediately if the playbook is ready.

## The slice at a glance

**Teams**

| Team | Slot 0: Jammer (star) | Slot 1: Pivot (double stripe) | Slot 2: Blocker | Slot 3: Blocker | Slot 4: Blocker |
| --- | --- | --- | --- | --- | --- |
| Ghastly Monsters (purple, player) | Frankie the Frankenstein's monster | Vladia the vampire | Gus the mummy | Gill the gill-man | Wisp the ghost |
| The Cryptids (green, AI) | Ozzy the werewolf | Pickles the mothman | Abbot the bigfoot | Chip the chupacabra | Jersey the Jersey Devil |

**Rink**

- WFTDA flat track in feet: 88 ft x 53 ft track footprint (35 ft straights, 12.5 ft
  inner radius, 26.5 ft outer radius, 14 ft lane), plus a 10 ft officials lane
  (108 ft x 73 ft padded footprint). Centerline length is about 192.5 ft.
  Counter-clockwise travel. The rink sits on a raised platform with a 2.5 ft lip
  over a floor slab for visible height in the isometric view.
- The white line is the pivot/start line. The gold line 30 ft behind it is the jammer line.
- Player movement is camera-relative: the move vector is built from the camera's
  up and right axes flattened on the rink, so W always moves toward screen top.
- A tutorial overlay opens on first Play (or from the `TUTORIAL` button / `T` key).
  It pauses the game, shows 6 click-through steps with diagrams, and can be skipped.
  The `DerbyTutorialSeen` PlayerPrefs flag stops it from opening again.
- All skaters are clamped inside the track edges. There are no out-of-bounds penalties
  in this slice.

**Rules implemented**

- One jam, maximum 2:00. The jam clock does not run during the 2.5 s pre-jam.
- Each team has 1 jammer (star), 1 pivot (double stripe) and 3 blockers. All skate
  counter-clockwise.
- Jammers start behind the pack. On a jammer's first trip, passing all four opposing
  non-jammers (pivot plus three blockers) makes that jammer **Lead Jammer** for their
  team. Lead is awarded once per jam. The first jammer to finish a clean initial pass
  gets it. The initial trip scores no points.
- A pass happens at the skaters' positions: the jammer's progress along the track
  crosses the opponent's progress. If the opponent gets back in front during the
  initial trip, that opponent must be passed cleanly again.
- On later trips, each opposing non-jammer passed scores **1 point**. If the opposing
  pivot counts like a blocker, a full lap of four opponents scores 4 points. If the
  jammer loses a position during a scoring trip, the point for that opponent is not
  paid twice in the same trip.
- The **Lead Jammer's team** may call off the jam early with `Q` once their jammer has
  Lead. The jam also ends at 0:00.
- **Pack / engagement zone (simplified):** the pack is the largest cluster of
  non-jammers, found with a 6.0 m cluster radius along the track. A pivot or blocker
  may block only if they are within 6.5 m of the pack center. Blocking outside the zone
  is ignored.
- **Blocks:** a block presses a short impulse onto the nearest opponent within 1.05 m
  and slows that opponent. A jammer target is slowed to 60% speed and pushed harder
  than a pivot or blocker. A pivot or blocker target is slowed to 80%. Blockers have
  a 0.65 s block cooldown.
- **Body collisions:** all skaters separate with a simple impulse bump. There are no
  penalties and no penalty box in this slice.

**Playbook** (one active play per team, 5.0 s cooldown after a play ends)

| Key | Play | What happens |
| --- | --- | --- |
| `1` | **Wall** | Two AI-controlled non-jammers (excluding the skater you control) link with a spring and hold two adjacent lanes 2.2 m in front of the opposing jammer for up to 5.5 s. A gold line shows the link. The wall breaks if the two get more than 3.2 m apart. |
| `2` | **Whip** | The nearest AI-controlled non-jammer teammate slings your jammer forward immediately: a speed burst of +4.5 (capped at 1.38x normal top speed for 1.05 s) and a forward impulse. The play flashes for 0.65 s and draws a team-colored link when the blocker is within 10 m. It works from any distance, so it never waits or misses. |
| `3` | **Waterfall** | An AI-controlled blocker in front of the opposing jammer (0.4 m to 9 m ahead along the track) turns along the flow and skates backward into that jammer. The game prefers a blocker who is close ahead and in a lane near the jammer. On contact within 1.45 m, the jammer is pushed backward along the track and slowed to 42% speed. The setup lasts up to 3.0 s. If no eligible blocker is ahead of the opposing jammer, the play does not start and shows `PLAY NOT AVAILABLE: WATERFALL`. |

- You can queue any play during the pre-jam, or call one during the jam.
- The AI Cryptids use a basic version of the same three plays. They queue Wall, Whip,
  Waterfall in rotation for the pre-jam, then call Waterfall when a blocker is just
  ahead of your jammer, Whip when their jammer is near a blocker, and Wall as the
  default defense.

**AI skaters**

- Jammers pick the safest of five lanes, prefer the inside line slightly, steer toward
  that gap, and juke dash when a blocker is close and in the way.
- Blockers and pivots form a four-person defensive wall across the inside lanes about
  2 m in front of the opposing jammer. The outside line stays open, so a jammer who
  reads the wall can skate around it. The wall holds cruising speed and does not
  dash-chase a jammer who has broken through, which lets a fast jammer lap the pack.
  If a blocker falls out of the pack, they first return to the pack. They block any
  opponent in range while in the pack.
- On the player's team, every skater you are not controlling uses the same AI, so your
  other four skaters keep working while you control one.

**HUD**

- Both team scores and the jam clock at the top, plus a `PRE-JAM` / `JAM LIVE` / `FINAL` tag.
- Lead Jammer strip.
- Your current play, queued play or cooldown, plus the Cryptids' play status.
- Controlling panel: skater name, species, role, jammer pass progress or pack/block
  status, and juke dash cooldown.
- Event banner for `LEAD JAMMER`, `POINT +N`, `JAM CALLED OFF`, `TIME EXPIRED`,
  `SKATE!`, play calls and play results.
- Pre-jam `READY` panel with the whistle countdown.
- Round-over screen with the end reason, winner, final score and restart hint.
- Control legend along the bottom.

## Project layout

```
Assets/
  Editor/
    DerbyEditorMenu.cs         Menu: Derby > Create Playable Scene / Open Playable Scene
    DerbySliceChecks.cs        Menu: Derby > Run Slice Checks; batch-mode checks for track, controls, scoring, camera
  Scripts/
    Core/
      DerbyTypes.cs            Enums, input struct, all tuning constants, colors
      DerbyTrack.cs            Oval geometry, projection, track-to-world helpers
      DerbyVisuals.cs          Runtime materials, meshes, primitives, lines
      DerbyBootstrap.cs        Runtime startup hook; makes any scene playable
    Gameplay/
      DerbyGame.cs             Jam flow, input, passes, blocks, pack, plays, AI calls, camera
      Skater.cs                Movement model, collisions hooks, visuals and markers
      SkaterAI.cs              Jammer, blocker, pivot and play-task AI
      TeamPlayState.cs         Per-team playbook state
    UI/
      DerbyHud.cs              IMGUI HUD and overlay screens
Docs/
  roller-derby-slice.md        Design summary, simplifications and next steps
Packages/
  manifest.json                Built-in modules only (audio, IMGUI, physics)
ProjectSettings/
  ProjectVersion.txt           6000.7.0f1
```

The runtime startup hook is `DerbyBootstrap.EnsureGameExists`. It runs after any scene
loads with `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]`.
If the scene has no `DerbyGame`, it creates one. `DerbyGame.Awake` then builds the camera,
light, rink mesh, start lines, ten skaters, play links and HUD in code. The editor menu
only saves a scene with a `DerbyGame` object so the scene appears in Build Settings and
can be opened directly.

## Pass 2 changes

- Camera-relative player movement (`DerbyControls` in `DerbyTypes.cs`, direct move
  mode in `Skater.cs`). AI skaters keep the steering model.
- True isometric orthographic camera (yaw 45, pitch 35) with fit-to-rink framing.
- WFTDA track scale in feet and all gameplay tuning, AI lanes, plays, pack and
  camera fit rescaled with it.
- Raised rink platform, lip wall, officials lane, floor slab, shadows.
- Skaters have a disabled `SpriteBillboard` quad under the `Skater` object;
  `Skater.SetSpriteBillboard(true)` hides the capsule body and shows the quad,
  which faces the camera every frame.
- Tutorial overlay with 6 steps, diagrams, Skip, Next/Back and a saved flag.
- `DerbySliceChecks` (`Derby > Run Slice Checks` or Unity batch mode) checks
  track dimensions, projection, start positions, camera-relative math, scoring
  math, camera fit and tutorial content. Batch run passed 360 checks.

## What was and was not tested

- **Not tested:** Unity Editor Play mode, rendering, real input, real frame rate, and
  the visual look in the Game view. Unity Editor is not installed in this environment.
- **Checked here:** every runtime and editor C# script compiles with zero errors and
  zero warnings against a stand-in Unity API. A headless simulation using that stub
  passed 87 checks: boot and team setup, pre-jam queueing, movement keys, juke dash,
  Tab switching, all three plays and their effects, cooldowns, pass scoring over
  multiple trips, Lead Jammer, the no-lead guard, call-off with lead, round over and
  both restart keys. In the unattended test jam the score was 6-10 with a Lead Jammer
  at 2.7 s. The jammers and blockers ran on AI; the player-controlled pivot was left
  still in that scripted run. The exact stub and checks are not part of the Unity
  project; they lived only in the build environment's temporary folder.
- Treat the camera framing, HUD spacing, marker visibility and feel (speeds, block
  strength, AI challenge) as first-pass values that Dave should tune in the editor.

## Where to tune

All numbers are in `Assets/Scripts/Core/DerbyTypes.cs` under `DerbyConstants`: jam length,
speeds, dash, block strength, pack size, play durations and cooldowns, camera size, and
colors. Start positions and skater names are in `DerbyGame.cs`.

## Pass 3 update (playtest fixes)

- **Movement feel:** the controlled skater turns smoothly toward the key direction
  (`PlayerTurnRateDegrees` 420 deg/s, `PlayerAcceleration` 15.5 ft/s^2) instead of
  snapping, keeps a little more glide, and gets a lane-edge assist so pushing
  across the oval at the line glides along it instead of stalling. A yellow
  selection disc plus a heading arrow on the ground sits under the controlled
  skater so its direction is always clear. Keys stay camera-relative.
- **AI opponents:** enemy blockers now read the opposing jammer's lane, skate
  into the gap in front of him, wall with the body and fire block hits; the pivot
  leads the wall; enemy jammers attack open lanes, juke dash more, and call Whip
  when a teammate is close. The Wall play pairs the pivot (leads) with the
  nearest blocker.
- **Button-mash sprint:** tap **Space** repeatedly to pump the stamina bar (about
  10 taps fill it). A full bar starts a 1.25 s sprint (x1.42 top speed, plus a
  burst). The bar drains during the sprint, then cools down for 1.6 s. Taps do
  nothing while sprinting or cooling down; leftover charge decays when tapping
  stops. Blockers still block with Space on the same tap. The bar is in the top
  right control panel.
- **Whip:** the jammer now gets a real burst: an immediate speed jump and a
  ~1.1 s forward ride along his lane at x1.45 top speed, even with no key held,
  with a gold screen flash, a trail and a procedural sound cue. The play
  cooldown (5 s) stops Whip spam.
- **Roster art:** `Assets/Resources/DerbyArt/dotd_roster_sheet.png` (512x640,
  64 px cells, 8 directions, 10 rows) is imported with point filter, no
  mipmaps, alpha cutout/uncompressed, and sliced at runtime into 64x64 sprites
  (`DerbyArt`, 4.8 ft tall per cell). Skaters use the `SpriteBillboard`
  (driven by `SpriteRenderer`) with the nearest of the 8 screen directions; the
  capsules are hidden. Rows: Cryptids = ozzy (jammer), abbot (pivot), pickles,
  jersey, chupa; Ghastly = mummy (jammer), vlad (pivot), bones, ghoul, brute.
  Star and stripe markers stay above the sprites.
- `DerbySliceChecks` now runs 767 checks, adding movement feel/turn/lane assist,
  Whip boost math, sprint stamina state machine, and roster art slicing and
  direction mapping. Batch run: 767 passed, 0 failed.

### Pass 3: what to check in Play mode

1. Movement: tap and hold W/A/S/D. The skater should curve smoothly toward the
   key, keep speed along the lane line when you push into it, and the yellow
   arrow should show the heading.
2. Enemy AI: as jammer, enemy blockers should come at you and hit you; the
   Cryptids jammer should attack gaps and use Whip.
3. Sprint: tap Space repeatedly; bar fills, `SPRINT!` shows on the bar, speed
   bursts, then the bar reads `COOLDOWN`.
4. Whip: press 2 near a blocker; the jammer should jump forward with a trail,
   gold flash and sound, and the speed should clearly rise for about 1 s.
5. Art: each skater should show the right roster character and turn to the
   nearest of 8 directions as they skate; markers stay readable above them.

Not viewed in Play mode: this pass was checked by headless slice checks only.

## Pass 4 update (Blitz tone)

- **Six skaters per team (bench and subs).** Each team now has 5 skaters on the
  rink plus 1 on the bench (`TeamSkaterCount = 6`, `BenchSlot = 5`). Press **B** to
  bring the bench skater in for the controlled skater after a 1 second changeover
  (`DerbySub`, `SubChangeoverSeconds`). The rink slot keeps its role and markers;
  the characters swap. The control panel shows the bench name and changeover
  countdown. Cryptids AI subs a gassed or hurt skater. The bench reuses the
  pivot sprite row (`DerbyArt.RowFor(..., 5)`); the ten wired rows are unchanged.
- **Referee.** A striped referee (`Referee.cs`) skates in the officials lane
  outside the boundary and follows the pack. A yellow vision cone on the ground
  is 30 degrees wide and 30 ft long (`RefHalfAngleDegrees` 15, `RefVisionRange`
  30). The referee panel shows who he is watching (`DerbyRef.IsInCone`).
- **Dirty moves and fouls.** **E** = elbow (stumble + slow), **X** = trip
  (knockdown about 1.5 s). Both are fast and strong with separate cooldowns.
  The ref calls a foul only if the target is in his cone at the moment of the hit:
  whistle, foul banner, and the fouler sits in the penalty box for 15 seconds of
  the jam (`DerbyPenaltyBox`). If the ref does not see it, nothing happens. Normal
  blocks never cause fouls. HUD shows foul counts and box timers.
- **Wall slam.** The oval boundary is a solid wall. A skater pushed or sliding
  hard into it stops, takes an inward knockback and a stun of 0.5 to 1.0 s that
  scales with impact speed (`DerbyWall`), with a thud, screen shake and a dust
  puff. The wall always clamps lateral position, so no skater can pass through
  or drift outside it.
- **Blitz pace.** Top speeds are up (jammer 19.2, blocker 13.0 ft/s), impulse cap
  is higher, and high-speed or boosted (whip, sprint, dash) blocks launch the
  victim harder (`DerbyImpact`).
- `DerbySliceChecks` now runs 949 checks (added 6-skater roster and sub swap, ref
  cone math, foul-only-when-seen and penalty box timer, wall clamp and stun
  scaling, Blitz pace and launch). Batch run: 949 passed, 0 failed.

### Pass 4: what to check in Play mode

1. Sub: press B during a jam. The control panel shows `CHANGING 0.7s`, then the
   bench name swaps in and the banner names the sub. Try subbing for a blocker
   and for the jammer.
2. Ref: the striped referee should circle in the outside lane with a yellow cone
   on the ground. The referee panel shows `WATCHING: <name>` when a skater is in
   the cone, and `WATCHING: NOBODY` otherwise.
3. Dirty moves: press E and X near an opponent. With the target out of the cone,
   the hit lands and play goes on. With the target in the cone, you should hear
   the whistle, see `FOUL!`, and the fouler disappears into the box for 15 s with
   a countdown in the HUD.
4. Wall slam: push or hit a skater hard into the outer or inner wall. It should
   stop at the wall, bounce inward, stun, thud, and shake the camera with a dust
   puff. Check that nobody ever goes past the line.
5. Pace and launch: the game should feel a little faster, and sprint/whip blocks
   should send skaters flying further.

Not viewed in Play mode: this pass was checked by headless slice checks only.

## Pass 5 update (harder AI, rail slam, out of bounds, monster powers, arm break)

- **Harder AI.** Cryptids blockers now hunt the opposing jammer: wider chase
  range (`DerbyAI.ShouldChaseJammer`), an intercept lead point
  (`DerbyAI.InterceptLead`) so they line up hits at speed, and body blocks on
  contact. They check the ref cone before an elbow or trip and hold off when the
  ref is watching (`DerbyAI.CanSneakDirtyMove`). They aim to shove a jammer near
  the inside line into the infield (`DerbyAI.ShouldShoveOut`). AI also uses its
  monster power when the ref is not looking.
- **Rail slam.** Hard hits into the outer rail now stun longer (up to 2.8 s,
  `DerbyWall.WallStun`) with bigger knockback and shake. Hard hits
  (`RailCrunchMinSpeed`) show a `CRUNCH!` banner with dust, thud and screen
  shake. Bigger hits give bigger reactions.
- **Out of bounds.** The inside boundary line can now be crossed into the
  infield (`DerbyWall.ClampLateralIncludingInfield`). Crossing it shows
  `OUT OF BOUNDS`, removes the skater from the pack, slows him
  (`InfieldSpeedFactor` 0.55) and stops a jammer scoring. He must re-enter
  behind his exit point (`DerbyOutOfBounds.IsLegalReEntry`). Re-entering ahead
  is cutting the track and a foul when the ref sees it. AI steers back behind
  the exit point.
- **Monster powers.** One power per monster on key **Q** with a cooldown bar in
  the control panel (`DerbyPower`, `DerbyPowerState`). Werewolf leap, bigfoot
  heavy shove, mothman blinding dust, vampire mist dash, mummy sticky wrap,
  ghoul slime trail, brute shoulder charge, Jersey Devil wing flick. Foul only
  when the ref sees the target, same as elbows. Call off moved to **C**.
- **Arm break.** A dirty elbow or brute charge from behind, out of the ref
  cone, can break the victim's arm (rare roll, `DerbyArmBreak`). The victim is
  out for the rest of the jam. His team must sub the bench skater after the 1 s
  changeover, or play a skater down if the bench is hurt. If the ref sees it,
  it is a major foul and the penalty box.
- `DerbySliceChecks` now runs 1095 checks (AI chase/hit and ref judgement, rail
  slam stun scaling, out of bounds and cutting, one power per monster with
  cooldown, arm break only out of the cone, forced injury sub). Batch run:
  1095 passed, 0 failed.

### Pass 5: what to check in Play mode

1. AI: let the Cryptids pack catch your jammer. Blockers should chase, hit at
   speed, and stop your jammer's speed. Watch them elbow or trip when the ref is
   not looking, and hold off when the ref cone is on them.
2. Rail slam: hit a skater hard into the outer rail. Expect `CRUNCH!`, dust,
   shake, and a stun of up to about 3 s.
3. Out of bounds: get shoved over the inside line. Expect the `OUT OF BOUNDS`
   banner and slower skating. Re-enter behind your exit point; re-enter ahead
   and check if the ref calls `CUTTING`.
4. Powers: press Q with each monster. The power bar should drain and refill.
   Use an offensive power inside the ref cone to see the foul, and outside it
   to see nothing happen.
5. Arm break: elbow (or brute charge) an opponent from behind outside the ref
   cone. Rarely the `ARM BREAK!` banner shows, the victim leaves the jam and a
   forced sub runs. With the ref watching, expect `MAJOR FOUL!` and the box.
6. Controls: Q is now the monster power; call off is on C.

Not viewed in Play mode: this pass was checked by headless slice checks only.

## Pass 6 update (back skate, pump momentum, mouse orbit, dirty hits, wider track)

- **Back skating.** Hold **S** (or stick down) to skate backwards: the skater
  keeps facing up the track while moving back, at 0.72x speed
  (`DerbyBackSkate`, `BackSkateSpeedFactor`). The sprite flips X for now as the
  back-skate flag.
- **Pump momentum.** Each accepted Space pump tap gives a small push
  (`SprintTapPush`) and builds momentum. A full bar still gives the sprint.
  When tapping stops, momentum turns into a short glide (up to 0.7 s,
  `SprintGlideSeconds`) with a small speed boost. The sprint bar reads `GLIDE`
  while it runs (`DerbySprint.GlideLeft`, `GlideFactor`).
- **Camera.** Lower isometric view: pitch 26 deg, yaw 45 deg. The camera orbits
  around the controlled skater. Move the mouse (or right stick) to orbit the
  yaw; a small dead zone stops drift. **Home** or **middle mouse click** snaps
  the camera back. WASD steering stays screen-relative, and two keys give a
  diagonal. Left stick steers, right stick looks (new `Look X` / `Look Y` axes
  in `ProjectSettings/InputManager.asset`). Keyboard play needs no mouse.
- **Dirty hits.** Pass 5 reaches were too short and the front cone too narrow,
  so E/X looked dead. Elbow reach is 4.8 ft, trip reach is 4.6 ft, and the hit
  arc is wider (`DerbyDirty.CanReach`). A land shows `ELBOW!` / `TRIP!`, a
  thud, a hit flash and dust; elbow stumbles, trip knocks down. A miss shows
  `MISS - ELBOW`. The control panel shows `E ELBOW` and `X TRIP` with
  `READY`, cooldown time, `HIT!` or `MISS`. Keys are still **E** and **X** and
  are printed on the controls bar.
- **Wider track and soft edge.** The track lane is now 20 ft wide (two 10 ft
  lanes), outside arc radius 32.5 ft, centerline radius 22.5 ft. The last 2 ft
  before the inside line is a soft edge: gentle skating slows and is nudged
  back (`DerbyWall.ClampSoftEdge`). Only a shove or hard hit
  (`SoftEdgeBreakSpeed`) knocks a skater out of bounds. The cutting rule is
  unchanged.
- `DerbySliceChecks` now runs 1174 checks (back skating, momentum glide,
  orbit camera and dead zone, dirty reach and HUD status, soft edge, wider
  track). Batch run: 1174 passed, 0 failed.

### Pass 6: what to check in Play mode

1. Back skate: hold S. The skater should face up the track and move back
   slower, with the sprite flipped.
2. Pump: tap Space a few times. The bar fills, each tap pushes a little, and
   after you stop the bar shows `GLIDE` and the skater carries on briefly.
3. Camera: move the mouse to orbit around your skater. Check the dead zone,
   Home and middle mouse reset, and that WASD still steers on screen after an
   orbit. Try a controller: left stick steer, right stick look.
4. Dirty hits: press E and X near an opponent. Expect `ELBOW!` or `TRIP!`, a
   stumble or fall, flash, dust and thud. Check the HUD lines show cooldown and
   HIT! / MISS. Check the controls bar prints E and X.
5. Track: skate near the inside line. You should slow and get nudged back on
   the last 2 ft. A block or power shove should still knock a skater out.
   Confirm re-entry behind the exit point still works.

Not viewed in Play mode: this pass was checked by headless slice checks only.

## Pass 7 update (point-and-click controls, bigger skaters, team readability)

- **Mouse does the moves.** Bindings are in `ProjectSettings/InputManager.asset`
  and `DerbyBindings`:
  - **Left click** = block (same as Space). It does not pump the sprint.
  - **Right click** = elbow (same as E).
  - **Middle click** = monster power (same as Q). Middle click no longer resets
    the camera; **Home** is the camera reset.
  - **Mouse 4** (side back) = trip (same as X).
  - **Mouse 5** (side forward) = whip (same as 2).
  Keys Space / E / Q / X / 2 still work as alternates. Mouse look keeps
  working while buttons are held. Clicks over HUD panels or the tutorial do
  not fire a move (`DerbyHud.PointerOverHud`).
- **Controller.** Left stick steers, right stick orbits the camera. Face
  buttons and shoulders: **A** block, **B** elbow, **Y** trip, **LB** power,
  **RB** whip (Xbox names; PS Cross / Circle / Triangle / L1 / R1). New pad
  axes `Pad Block`, `Pad Elbow`, `Pad Trip`, `Pad Power`, `Pad Whip` are in the
  Input Manager.
- **Bigger skaters.** The orthographic camera is about 22% closer: zoom 0.78
  and distance 234 ft, with the low 26 deg pitch kept.
- **Team readability.** Cryptids are now blue with white accents; Ghastly
  Monsters are purple with green accents. Every skater has an always-on
  team-colour ring and accent disc under the feet and a team-colour band
  across the torso. The jammer and pivot also get a small `JAMMER` / `PIVOT`
  text tag above them. Sprite sheet files on disk are unchanged.
- Controls bar, tutorial and HUD text are updated. `DerbySliceChecks` now runs
  1224 checks (mouse and controller bindings, HUD click guard, camera zoom and
  distance, team colours). Batch run: 1224 passed, 0 failed.

### Pass 7: what to check in Play mode

1. Mouse moves: left click blocks, right click elbows, middle click fires the
   monster power, mouse 4 trips, mouse 5 calls Whip. Check each also still
   works on its key (Space, E, Q, X, 2).
2. HUD clicks: click on the scoreboard, side panels and controls bar. No move
   should fire.
3. Camera: moving the mouse should orbit while you hold a click. Home should
   snap the camera back. (Middle click is power now.)
4. Controller: left stick steer, right stick look, A block, B elbow, Y trip,
   LB power, RB whip.
5. Readability: skaters should be clearly bigger, with blue/white rings on the
   Cryptids and purple/green rings on the Ghastly Monsters, a team band on the
   torso, and a `JAMMER` or `PIVOT` tag over those two roles.

Not viewed in Play mode: this pass was checked by headless slice checks only.

## Pass 8 update (monster animation strips from PixelLab)

- Every roster monster now has eight action strips in
  `Assets/Resources/DerbyArt/anim/`, named `anim_<monster>_<move>.png`, each
  with a small `.json` (`frameWidth`, `frameHeight`, `count`, `fps`). Monsters:
  `ozzy`, `abbot`, `pickles`, `jersey`, `chupa`, `mummy`, `bones`, `vlad`,
  `ghoul`, `brute`. Moves: `run`, `punch`, `block`, `elbow`, `trip`,
  `knockdown` (16 frames, fall and get up), `wallslam`, `waterfall`.
- All strips come from PixelLab characters as 88x88 (jersey 92x92, several
  84x84) frames facing south. The roster sheet `dotd_roster_sheet.png` is
  unchanged.
- Game wiring (`DerbyAnim`, `Skater`): run loops while a skater moves; block,
  elbow, trip and the shove power (punch) play as short one-shot actions on the
  attacker; knockdown plays for hits (elbow stumble) and falls (trip, charge);
  wall slam plays while a skater is stunned against the rail; waterfall plays
  when a skater is caught by the Waterfall play. A missing strip falls back to
  the existing 8-direction roster sheet.
- `DerbySliceChecks` now runs 1992 checks: all 80 strips load in Resources,
  frame counts and sizes match the JSON, strips use point filter and keep the
  sheet pixel scale, missing strips return null, the sheet still slices, and
  frame timing loops run and holds the last frame for one-shots. Batch run:
  1992 passed, 0 failed.

### Pass 8: what to check in Play mode

1. Move skaters at speed: legs should animate with the run strip. Stop and
   the roster sheet idle returns.
2. Block, elbow and trip: the attacker should flash into its action pose.
   The target of an elbow should play the knockdown strip (stumble), and a
   tripped skater should fall and get back up.
3. Push a skater into the outer rail: the wall slam strip should play while
   it is stunned.
4. Trigger the Waterfall play (key 3 or AI): the caught jammer should show the
   waterfall reaction.
5. Watch facing: strips face south (toward the camera), so a skater moving
   away from the camera still shows the south-facing action pose during the
   strip. The idle sheet still uses all 8 directions.

## Pass 9 update (real jam flow, controls, camera behind the skater, roster fix)

### What real WFTDA roller derby does (research)

Sources: WFTDA rules at [rules.wftda.com](https://rules.wftda.com/) (current book
dated January 1, 2025): [1. Parameters](https://rules.wftda.com/01_params.html),
[2. Gameplay](https://rules.wftda.com/02_gameplay.html),
[3. Scoring](https://rules.wftda.com/03_scoring.html),
[4. Penalties](https://rules.wftda.com/04_penalties.html), and the
[Summary](https://rules.wftda.com/summary.html); plus WFTDA's
[Roller Derby Basics](https://static.wftda.com/files/derby-basics/roller-derby-basics.pdf)
and [positions FAQ](https://wftda.org/faq/derby-positions).

- **Jam length:** a jam lasts up to 2 minutes. At least 30 seconds (lineup time)
must pass between jams. The Lead Jammer can call the jam off early by putting
hands on hips.
- **Scoring:** jammers score 1 point every time they lap an opposing Blocker
(they pass that opponent twice in a row). Both jammers start behind the pack, so
the first trip through earns no points; it earns Lead. Points start on the next
trip, up to 4 per trip against a full pack.
- **The pack:** the largest group of in-bounds, upright Blockers from both teams
within 10 ft of each other. It moves counter-clockwise. All Blockers share the job
of keeping it together, and breaking the pack on purpose is illegal. Blockers can
only engage inside the engagement zone, 20 ft ahead and 20 ft behind the pack.
- **The jammer:** she must physically get through the pack to earn Lead and score.
The rules do not force her to stay in the pack; once through she circles back to
score. Speed and weaving are tactics, not rules. The first jammer through legally
is Lead.
- **Legal blocking:** block with the torso, arms above the elbow and legs above
mid-thigh, to the front and sides of the opponent. No blocking to the back. No
tripping (contact below mid-thigh to the wheels is illegal). No blocking while out
of bounds, down, stopped, or moving clockwise. Cutting the track is illegal.
Penalties cost 30 seconds of jam time; seven penalties is a foul out.
- **How blockers stop a jammer:** they stay on their feet and move with the pack,
angle in to the front and sides, slow her down, and can shepherd her into the rail.
Slowing is legal. Standing still to block is not: a 2025 rule change says a skater
who stays stopped and impedes an opponent should be penalised.

**What was wrong with our game compared to that:**

1. Blockers parked. They steered to a fixed spot and braked when they reached it,
so both teams formed two standing clumps. Real blockers must keep skating with
the pack.
2. Blocking glued the jammer. A block pushed her back hard and cut her speed to
60% with a short 0.65 s blocker cooldown and no jammer grace, so once the clumps
met nobody got through.
3. The jammer had no real way past. The AI jammer only dashed, and a body
collision pushed both skaters equally, so a faster jammer could not drive
through.
4. No difficulty level. The only AI setting was hard, so the player's jammer
rarely completed a lap and scored.
5. Snapshots of real rules we already got right: 2-minute jam, 1 point per
blocker after the initial pass, Lead Jammer call-off. Our elbow and trip are
arcade "dirty moves" that only count when the ref sees them. In real WFTDA they
are illegal every time (back blocks, elbows and tripping are fouls).

### What changed in Pass 9

- **Pack flow (`SkaterAI.ThinkBlocker`, `Skater`, `DerbyFlow`):** blockers no
longer seek a parked spot. A blocker skates around the oval in her formation
lane at cruise pace and only slows or angles in when the opposing jammer is
within `BlockerEngageRangeEasy` 8.5 ft (Easy) or 13 ft (Normal).
  - Minimum cruising speed: `BlockerCruiseSpeed` 9.0 ft/s in the pack, and
    `BlockerEngageMinSpeed` 5.5 ft/s while angling in to block. Blocker top
    speed is still 13.0 ft/s.
  - `Skater.TickSteer` enforces the minimum pace through `SkaterInput.CruiseSpeed`.
- **The jammer has ways past:**
  - Weave: AI jammer now picks from 7 lanes (was 5) to find the gap between two
    blockers, and dashes at the gap.
  - Push-through: in `DerbyGame.ResolveCollisions`, if a jammer is at least
    `JammerPushThroughMargin` 2.5 ft/s faster than a blocker in front of her, she
    drives past: the blocker slides sideways off her line and the jammer keeps
    97% of her speed. A slower jammer still gets bumped normally.
  - Turbo off the turn: a jammer leaving a turn at `TurnTurboMinSpeed` 13 ft/s
    or more earns a kick of `TurnTurboKick` 3.2 ft/s and a x1.12 boost for
    `TurnTurboSeconds` 0.5 s, on a 3.5 s cooldown (`Skater.UpdateTurnTurbo`,
    `DerbyTrack.IsInTurn`). This works for the player's jammer too.
- **Blocking slows and redirects, it does not glue:** jammer block slow goes from
0.60 to `BlockSlowJammer` 0.70, jammer block impulse from 9.7 to
`BlockImpulseJammer` 8.4. A hard block now starts `BlockContactCooldown` 1.1 s on
the blocker and `BlockGraceSeconds` 0.8 s on the jammer. During grace a further
block is only a light bump (20% impulse, no slow).
- **Easy AI difficulty (default):** `DerbyDifficulty.Easy` is the default
(`DefaultDifficulty`), with `DerbyDifficulty.Normal` available. On Easy, AI
blockers land 40% of blocks (Normal 85%), blocks hit at 55% power (Normal 100%),
block range is 0.85x and they react at 8.5 ft instead of 13 ft. The AI jammer
does not dash on Easy. The HUD shows `AI EASY` in the Cryptids play panel.
- **Score ticks up:** passing a scoring blocker flashes the scoreboard gold and
shows a gold `+1` (or `+N`) next to the score, plus the banner
`PASSED! +1 - <TEAM>` (`DerbyScoring.PassBanner`).
- **Two Draculas fixed:** the bench skater always used the pivot's art row
(Vlad, row 7). After one sub the rink slot showed Vlad's art, and a second sub
could bring the bench's Vlad row in beside him, so the Ghastly Monsters showed
two Vlads. Now an incoming substitute keeps the outgoing slot's monster art
(`DerbyArt.SubIncomingRow`, used in `DerbyGame.CompleteSub`), so the five rink
slots always show five different monsters. All ten roster monsters are used once
across both teams. A new check (`CheckNoDuplicateMonstersOnTeam`) checks the
spawn roster and simulates three rounds of subs into every slot.
- **Snappier controls:**
  - `PlayerAcceleration` 17 -> 34 ft/s^2: 0 to top speed in about 0.56 s (was 1.13 s).
  - `PlayerTurnRateDegrees` 420 -> 560 deg/s at speed.
  - New `PlayerLowSpeedTurnRateDegrees` 760 deg/s at rest, blending down to
    560 deg/s at top speed.
  - Top speeds unchanged: jammer 19.2 ft/s, blocker 13.0 ft/s.
  - Input: keys are read every frame directly (there is no input queue in the
    player path). A new 0.15 s grace buffer (`InputBufferSeconds`) holds an early
    Shift dash press and fires it on the first frame the dash is ready, so the
    press is not dropped.
- **Camera behind the skater (`DerbyGame.UpdateCameraPose`, `HandleCameraOrbit`,
  `DerbyOrbit`):** the camera yaw now follows the controlled skater's facing
  heading at `CameraFollowRateDegrees` 200 deg/s, so the camera sits behind her
  back and swings with her, including when she faces up the track and skates
  backwards. Mouse look or right stick stays a temporary orbit on top of that:
  it holds for `CameraOrbitReturnDelay` 0.35 s after the last look input, then
eases back at `CameraOrbitReturnRateDegrees` 160 deg/s. Home still resets it.
- **Tutorial and docs:** tutorial steps now describe the moving pack, legal
  blocking, the ways past (gap, push-through, dash, turn turbo), Easy AI, the
  score tick, and the camera behind the skater. README and
  `Docs/roller-derby-slice.md` are updated.
- `DerbySliceChecks` now runs 2745 checks: flow and difficulty (cruise speed,
  contact cooldown, grace, push-through, turn turbo, score banner), no duplicate
  monster per team at spawn and after subs, camera follows facing, and Pass 9
  control numbers. Compile passed with zero errors. Unity batch run:
  **2745 passed, 0 failed**.

### Pass 9: what to check in Play mode

1. Flow: start a jam and watch the pack without touching anything. Blockers
   should keep skating around the oval in a loose group, not stand in a clump.
   When your jammer gets close they should slow and angle in to block.
2. Getting past: skate your jammer into the pack. Try a gap at speed, hold
   Shift to dash, and build speed out of a turn. Blocked hits should slow and
   bounce you, then let you go after a moment. You should get through and
   complete laps in a 2-minute jam.
3. Scoring: when the jammer passes an opposing blocker after the first trip,
   the score should go up, flash gold, show `+1` and the `PASSED!` banner.
4. Two Vlads: press B to sub, then sub again (or let the AI sub). The Ghastly
   Monsters should always show five different monsters; no second Vlad.
5. Controls: start from rest and hold W. The skater should reach top speed in
   about half a second. Tap A/D: turning should feel quick even from a
   standstill. Top speed should feel the same as Pass 8. Press Shift just before
   the dash is ready; it should still fire.
6. Camera: skate straight; the camera should sit behind your skater. Hold S to
   back skate; the camera should swing to stay behind her back. Move the mouse
   to look around; it should hold while you move it, then ease back behind the
   skater. Home should snap it back at once.

Not viewed in Play mode: this pass was checked by compile and headless slice
checks only. The AI flow, blocking feel, camera swing and control feel need a
Play-mode pass by Dave.

## Pass 10 update (bigger rink, open pit, forward always forward, pump to skate)

- **Wider track, whole rink scaled up (x1.35).** `DerbyConstants.RinkScale = 1.35` is
  applied to every rink dimension so everything keeps the same proportion:
  - Straights 35 -> 47.25 ft (half `TrackHalfStraight` 23.625). Inside arc radius
    12.5 -> 16.875 ft. Outside arc radius 32.5 -> 43.875 ft. Centerline radius
    22.5 -> 30.375 ft. Centerline length 211.4 -> 285.4 ft.
  - Skating lane 20 -> 27 ft wide (`TrackWidth`, half 13.5). Lane edge margin
    1.35 ft. Lane assist band 2.43 ft (outer rail only now).
  - Officials lane 10 -> 13.5 ft. Ref lane centre 20.25 ft. Ref vision range
    30 -> 40.5 ft, look ahead 12.15 ft, ref speed 21.6 ft/s.
  - Jammer line 30 -> 40.5 ft behind the pivot line. Start slots and lateral lanes
    scaled x1.35. Wrap-around line widths scaled too.
  - Rail lip height 2.5 -> 3.375 ft. Floor slab 240x180 -> 324x243 ft.
    Infield pit depth 10 -> 13.5 ft. Pack cluster radius 17.82 ft, pack half
    length 19.305 ft. Wall play leads, lane offsets and lanes scaled.
    AI lane lists scaled x1.35.
  - Camera distance 234 -> 315.9 ft, fit padding 3 -> 4.05 ft, zoom kept 0.78.
  - **Penalty boxes:** there was no visible penalty box in the world before
    (fouled skaters are hidden and restored). Two marked boxes are now built in
    the pit, one per team, coloured with team tints, 12.15 x 7.425 ft, centres at
    x = +/-10.8 ft, inside the pit.
  - **Skater size vs lane:** skaters keep their size (1.6 ft wide, 4.8 ft sprite).
    The lane is now 16.9 skater widths wide and 5.6 skater heights wide (was 12.5
    and 4.2), so it reads wider and still looks right.
- **The pit (infield) is enterable.** The Pass 6 "soft edge" invisible wall before
  the inside line is gone (`DerbyWall.ClampSoftEdge` and the soft-edge nudge are
  removed). The player's lane assist now applies only at the outer rail, so
  steering into the pit is never deflected. A skater can skate straight over the
  inside line. Existing rules remain: crossing puts her out of bounds and shows
  `OUT OF BOUNDS`, slows her to 55% speed, stops a jammer scoring, and she must
  re-enter behind her exit point or the ref calls cutting. The pit has a depth
  limit 13.5 ft past the inside line; only the outer rail is solid.
- **Forward is always forward.** The separate back-skate mode is removed
  (`DerbyBackSkate`, `SkaterInput.BackSkating`, `BackSkateSpeedFactor`, the S
  backpedal flip). The player moves any of 360 degrees in screen space; the body
  turns to face the move direction and always skates forward along that facing.
  Pressing S turns the skater around 180 degrees and she skates the other way.
  The sprite no longer flips. The camera still follows the facing, so it swings
  behind her when she turns around.
- **Every pump is speed.** Each Space pump tap now calls `Skater.AddPumpPush()`:
  it adds `PumpPushPerTap` 3.0 ft/s right away along the facing, capped at the
  normal top speed (19.2 ft/s jammer, 13.0 blocker; a boost raises the cap while
  it lasts). Every tap pushes, including taps during sprint or cooldown. A full
  pump bar still gives the extra sprint burst, but it is no longer the only
  reward. Taps to top speed from rest: about 7.
- **Pump to skate.** Holding a direction now only steers: it gives no thrust.
  Between pumps the skater glides: speed drops at `PlayerPumpDrag` 3.2 ft/s^2
  while holding a direction, and at `PlayerCoastDeceleration` 4.2 ft/s^2 with no
  direction held, down to a full stop. One tap from rest glides about 0.9 s.
  Tapping about three times a second gains speed steadily, so it feels like
  pushing on skates, not a chore. Holding a direction alone never reaches top
  speed (it reaches no speed at all). Top speeds are unchanged.
- **Tutorial, controls bar and HUD updated:** tutorial says pump to skate, every
  tap pushes, holding a direction only steers, the pit is open, and the skater
  always faces where she skates. The controls bar shows `PUMP tap Space to skate
  (every tap pushes)` and no longer lists `BACK SKATE hold S`. The pump bar is
  titled `PUMP - TAP SPACE TO SKATE`.
- `DerbySliceChecks` now runs 3169 checks: scaled rink dimensions and proportion,
  skater vs lane size, pen box fit, open pit entry (no clamp at the inside line,
  depth limit, out-of-bounds slow, re-entry rule), forward-only 360 degree
  movement with camera behind, every-tap pump push and hard top speed cap, glide
  to a stop without pumping, and updated camera/ref/start checks. Compile passed
  with zero errors. Unity batch run: **3169 passed, 0 failed**.

### Pass 10: what to check in Play mode

1. Track and framing: the rink should look bigger all round (27 ft lane, longer
   oval, wider officials lane, taller rail lip, bigger floor, two coloured
   penalty boxes in the middle). Camera should still frame the whole rink and
   skaters should still read clearly against the wider lane.
2. Pit: skate straight at the inside line at an angle. The skater should cross
   into the pit with no invisible wall, show `OUT OF BOUNDS`, slow down, and
   become unable to score. Come back over the line behind where you left; check
   that crossing back ahead makes the ref call `CUTTING` when he sees it.
3. Forward only: hold A, S or D. The skater should turn to face that direction
   and skate forward. Press S from heading up the track: she should turn around
   180 degrees and the camera should swing behind her back. No sprite flip.
4. Pump for speed: from still, tap Space. Every tap should push speed up right
   away; the pump bar fills and gives a sprint at full. Holding W without
   tapping should not speed her up.
5. Coast to stop: pump up to speed, then stop tapping. Speed should bleed off
   and she should come to a stop, slower when holding a direction than with no
   keys held.
6. Controls bar and tutorial: check the new pump text and that `BACK SKATE` is
   gone.

Not viewed in Play mode: this pass was checked by compile and headless slice
checks only.
