# Approved V11 batting integration — first playable pass

Install the provided **CricketBatsman_V11_Gameplay.fbx** using Unity's
**Cricket > Install Approved V11 Batsman** menu, or put it at
`Assets/Resources/GripV11/CricketBatsman_V11_Gameplay.fbx`.
The importer uses Generic animation, no optimization or compression. The FBX
contains the approved raised/lowered poses plus 16 baked motions. The runtime
loads the model and clips from Resources on mobile and PC. The bat is part of
the rig; do not add a second bat, legacy IK or BatGripController to it. The
right-handed rig is selected for right-handed batters; left-handed players
retain the legacy model pending a separately verified mirror.

The approved FBX is stored at `Assets/Resources/GripV11/CricketBatsman_V11_Gameplay.fbx`
through Git LFS, with its generated `.meta`. Keep this asset on the feature
branch until the match has been tested.

## Playtest

- Arrows and diagonal combinations select the ground sector. Hold Shift for a
  lofted shot, Ctrl for defensive, and press Space to swing while the timing
  marker is green. A/D moves the batter while awaiting the delivery. Direction
  and intent are latched at swing start.
- Inspect both hands and the elbow chain during stance, contact, and follow
  through. Verify that only one bat is visible, including during walks and runs.
- Check a boundary on the ground (four), a direct airborne boundary (six),
  catch, bowled wicket, exit then arrival, and wicket on the sixth ball of an
  over. A new delivery must not begin while the batter is walking.
- This first pass retains the existing assisted bat contact trigger; exact
  mesh/blade collision tuning, fully distinct roster models, and bowler/fielder
  clip integration are subsequent work. Some lofted sectors share an animation.
- Run the existing Phase self-tests in Unity and inspect the Console, then
  manually play on PC and a mobile target. The integration has not been tested
  in a running Unity editor in the authoring environment.

## Follow-up: gameplay controls, camera and gait

- A/D (also J/L or Alt+Left/Right) moves across the crease in screen space.
  Its selected x position survives bowling, and runners are restored before
  applying that x. Left/Right held rotates the radar continuously through
  360 degrees; Up/Down aim straight/back, combinations and numpad select
  diagonals. Shift = loft, Ctrl = defensive, G = ground. Modifiers latch
  the intention, allowing aim to be set before pressing Space.
- The imported top/bottom grip markers define the actual bat shaft; each
  authored shot is sampled at the recorded contact frame once on import.
  Runtime timing uses that contact center and scaled clip playback duration.
  Swept blade contact includes an explicit configurable, bounded timing
  assistance corridor; this is still a prototype, not full bat-face physics.
- The V11 walk/run source has abrupt left free-arm roll changes (Blender
  measured 109.45/115.46 degrees per adjacent frame in walking, 155.53/164.46
  in running). Runtime now stabilizes only that released arm with a smooth
  gait swing. The authored right/bat grip and all two-handed shot poses
  remain unchanged; no new binary import is needed.
- The director owns camera phase; the broadcast tracker cannot chase a dead
  ball, and the presentation camera exclusively frames outgoing/incoming
  batters. Delivery input remains gated until arrival. Dead-ball physics and
  HUD markers are disabled, and the next delivery resets the physics state.
- Delivery launch velocity solves for the selected bounce point with gravity.
  The tiny ball, corrected shadow, non-emissive white ball, glove mesh rather
  than keeper cube, and inward-facing text improve the visual prototype.
- Legacy fielders/keeper now have basic procedural run/reach/reaction poses,
  distinct from the approved V11 animation system. The full authored
  bowler/fielder animation pack, accurate hand release and true catch/pickup
  pose synchronization are still separate integration work.
- Phase tests now use predicted timing rather than a late hard-coded z
  threshold. Phase 4 covers 360-degree aim, diagonal aim, persistent crease
  selection, timing, ballistic bounce and bounded contact. These tests must
  still be executed in Unity; source-level checks aren't a playtest.

## Broadcast scoring and wicket presentation
- The safe-area-scaled scorebug remains at top left throughout gameplay and entry/exit: score, overs, CRR, extras, striker marker, both batters' R/B/4s/6s, current (or just completed) over, partnership and fall-of-wicket scores.
- Wicket cards use a frozen dismissal record (name, dismissal, runs, balls, boundaries, strike rate, team score and over). Incoming cards track the actual next batter; on the last ball of an over the new batter walks to the non-striker end and the surviving partner takes strike. Play remains gated until the entrance finishes.
- No-balls add to extras, not individual runs or legal-ball counts. The over timeline resets on the first delivery of the next over. Reset clears the full score and restores the opening pair.
- The existing player roster moved to `Assets/Resources/Identities/players.json` (same content and Unity GUID) so names and replacements work in packaged builds, not only the editor. Edit that canonical roster going forward.
- Phase 4 covers no-ball extras, over rollover, dismissal snapshots, strike rotation, replacement idempotence, all-out, reset, and runtime roster. Verify the actual HUD, ordinary and sixth-ball wicket entrances, and mobile safe-area layout in Unity Play mode.

## Bowler and non-striker legacy poses
- The existing original FBX has mirrored T-pose arms and separate skin/glove meshes weighted to the hand and individual finger joints. The role-specific controller aims actual shoulder/elbow/wrist axes and computes hand roll from the knuckles; it no longer depends on a fixed mirrored Euler angle for these two roles.
- The bowler stands with lowered, slightly bent arms. Wickets use a short one-arm fist pump, with the other hand relaxed; bowling now shows a cosmetic post-release follow-through, not yet a synchronized run-up or ball-in-hand release.
- The non-striker has a separate, collision-free bat prop with a correctly sized handle, a support-hand curl (based on the current player's handedness), and a free hand clear of the hip. The prop follows the same hand in entry, running and crease idle. The non-striker does not use the approved V11 shot rig, which remains assigned to the striker.
- Legacy names are anchored on the chest back with readable orientation. Phase 4 checks the wrist clearance, idle heights, separate bat grip proximity and absence of a collision volume when the legacy FBX is installed.
