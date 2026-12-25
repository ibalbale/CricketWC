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
