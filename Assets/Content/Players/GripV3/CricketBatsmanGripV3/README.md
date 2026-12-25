# Cricket Batsman • Grip V3 prototype
This is the **actual editable 3D model and animation pilot** following the approved right-handed grip orientation (not a recreation of the concept illustration). The five user photographs informed wrist/hand placement; the character is original procedural prototype geometry, not a photographic scan.

## Import
1. Extract this archive. Drag `CricketBatsman_Animated_GripV3.fbx` into Unity's Assets.
2. On the Rig tab select **Generic**, create an avatar from this model, and Apply. Generic retains the baked hand and bat relationships. Humanoid conversion/retargeting may change palm roll or attachment offsets; configure and test separately.
3. The Animation tab exposes the seven named takes. Set Loop Time for Batting_Idle, Walk_With_Bat, and Grip_Reference_Raised. Walk is in-place; use character movement in code. The reference is a static comparison pose.
4. For a lighter model use `Models/CricketBatsman_Mobile_GripV3.fbx` (54,274 triangles) or the PC bind model (120,002 triangles). Each retains the same 57-bone rig. Import individual rig-only FBXs from Clips and use the matching Generic avatar. The combined FBX has the PC mesh and all takes. Do not combine/reparent the bat onto a hand bone; the BatController already deforms the bat rigidly.
5. Verify visually in your Unity version before substituting older assets. Existing GripV2 clips should not be mixed with GripV3; the equipment bone names and hand calibration changed. Material colors are assigned; adapt materials to URP/HDRP as needed.

## Grip and rig
- 52 human bones retain original hierarchy and rest matrices, plus 5 independent equipment/wrist marker bones: BatController, TopHandGrip, BottomHandGrip, LeftWristIKTarget, RightWristIKTarget.
- Left (top) hand closest to knob, dorsal glove visible in the front view. Right (bottom) hand is closer to blade with palm-side finger pads visible. Wrists naturally approach from the same general radial side instead of opposing mirror fists.
- BatController is independent of both hands, parented under Hips. Shaft centres are 108 mm apart; wrist targets are *not* shaft centres. See Unity/GripSetup.json for Blender bind-local offsets. Finger articulation and individual palm roll are baked. For runtime shots, target both wrists from the independent bat frame; don't position a wrist on the shaft center.
- Continuous remeshed glove skin, individual finger weights, segmented padding, flexible cuffs. The glove bind mesh was fitted against the shaft in the calibrated pose.

## Clips (30 fps)
Batting_Idle, Straight_Drive, Cover_Drive, Pull_Shot, Lofted_Cover_Drive, Walk_With_Bat, Grip_Reference_Raised.
Unity/AnimationManifest.csv & JSON include durations, suggested contact frames and direction, loop flags, and left-hand grip weights by frame. Shot timing/direction metadata is indicative for game integration, not collision-based ball physics.

## Blender source
Open Source/CricketBatsman_GripV3.blend in Blender 4.3 or newer. Use the Action Editor to select a take; native mesh, rig, materials, all actions and finger articulation remain editable. The embedded original bind model is Source/Base/CricketBatsman.blend. Rebuild from the extracted directory using:
```
blender -b -t 8 --python Source/build_animations.py -- --model Source/Base/CricketBatsman.blend --out .
```
For verification and previews:
```
blender -b --python Source/verify_animations.py -- .
blender -b --python Source/check_combined.py -- . Source/Base/CricketBatsman.blend
blender -b --python Source/check_glove_surface.py -- .
blender -b --python Source/render_grip_detail.py -- .
```

## Validation and limitations
Blender round-trip import passed all 7 individual takes, all 7 combined takes, both static models, 57 bones, normalized skin weights, original 52 bone rest matrices, rigid bat weights and sampled joint locations. Maximum baked grip/wrist marker error across checked frames was approximately 0.003 mm. Sampled native glove vertices were checked against the nominal 16 mm shaft radius in seven representative poses. This is a vertex-only sample test; it does not guarantee triangle-level, glove-on-glove, cuff-on-arm, bat-on-body or all-frame collision clearance. The lower-poly mobile mesh was weight-checked but not full collision-tested. Unity runtime/retargeting has not been tested. The full model remains a procedural prototype: glove padding and forearm positioning may need further visual refinement, including arm/jersey overlap in the drive pose, and the silhouette/materials are simpler than the approved concept illustration. No full master animation library is included. Review the actual previews before mass-producing additional clips.
