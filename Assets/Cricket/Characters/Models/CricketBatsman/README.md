# STRIKE — T20 cricket batsman prototype

Original procedural character for Unity, built in Blender 4.3.2. The jersey, team wordmark, character, and number are fictional; no existing team or game assets were used.

## Choose a model

| File | Use |
|---|---|
| Models/CricketBatsman.fbx | Recommended for PC and close-up views |
| Models/CricketBatsman_Mobile.fbx | Reduced-detail variant for mobile and gameplay distance |
| Models/CricketBatsman.glb | Alternative glTF 2.0 model with embedded material colors |
| Source/CricketBatsman.blend | Editable full-detail Blender project in T-pose |
| Source/build_batsman.py | Complete procedural generator, no external asset dependencies |
| Source/verify_exports.py | Blender round-trip validation script |
| Source/mesh_validation.json | Source and mobile mesh and skin weight statistics |
| Source/export_validation.json | Export import and deformation test results |
| Unity/HumanoidBoneMap.csv | Manual mapping for all 52 humanoid bones |
| Preview/ | Images rendered directly from the actual model |

## Geometry and rig

- Approximately 1.845 m tall including helmet, feet at ground level.
- 52 deform bones: hips, spine, chest, upper chest, neck, head; shoulders, arms, hands, three joints per finger including thumbs; thighs, shins, feet and toes.
- Six skinned objects. Every vertex has normalized skin weights; equipment follows the relevant bones.
- Neutral T-pose, ready for Humanoid configuration. No animation clips are included.
- Original teal and midnight-navy uniform with gold trim and fictional STRIKE / 27 branding. Named editable materials, mesh detailing and basic UVs. This does not have painted photographic textures, facial rigging, or texture atlases.
- This is a procedural prototype with stylized/semi-realistic proportions and overlapping anatomical/clothing meshes, not a production-retopologized AAA character. Check clipping and skin deformation in your actual animations.

## Import into Unity (FBX)

1. Unzip. Copy the FBX you want into a folder such as Assets/Cricket/Characters/Batsman. Use the mobile variant for mobile builds and the higher-detail one for close-up characters.
2. Select the FBX in Project > Inspector > Model. Start with Scale Factor 1 and imported units. The model should measure roughly 1.845 meters; compare against a 1-meter Unity cube and correct import scale if necessary.
3. In Rig, choose Animation Type: Humanoid; Avatar Definition: Create From This Model. Apply, then Configure.
4. If auto-mapping misses names with .L or .R, use Unity/HumanoidBoneMap.csv. Use Pose > Enforce T-Pose if required, check the green required joints, and Apply/Done. No eye or jaw joints are included. The Blender tests do not establish that Unity's Avatar is valid; check it in the Inspector.
5. In Materials, extract and/or convert imported materials to your project's Lit shader (Standard/URP/HDRP as appropriate), preserving the colors. No external maps are required.
6. Drag model into the scene, add or assign an Animator Controller, and test an idle, walk, then cricket batting animation. Check hand/bat alignment, equipment clipping and the lower-body deformation.
7. Add your own player controller, Rigidbody/CharacterController and gameplay colliders as required. This is a character asset, not a complete playable prefab.

## Modular skinned meshes

| Mesh | Contents |
|---|---|
| Player_Uniform | Jersey, trousers, shoes, STRIKE/27 artwork |
| Player_Skin | Head, hair, neck, forearms, hands and fingers |
| Equipment_Helmet | Helmet shell, peak and grille |
| Equipment_Gloves | Batting gloves with articulated finger pads |
| Equipment_Pads | Both leg pads, ribs, straps and buckles |
| Equipment_Bat | Willow bat, handle, grip and graphics |

Mobile mesh names have a _Mobile suffix. Bone names and material assignments are preserved.

Toggle each equipment renderer or GameObject to hide/show it without disabling the skeleton. The helmet follows Head; the pads follow shins and knees; the gloves follow hands, wrists and fingers. The bat is rigidly weighted to Hand.R, positioned in the neutral hand. The posed preview demonstrates finger flexion, but calibrate grip alignment to your batting clips. For pickups/drops or interchangeable bats, hide Equipment_Bat and attach a separate rigid bat prop to the right hand using a Grip socket. Use a left-hand IK target for two-handed batting.

## Mobile and PC performance

The main FBX is the full prototype. The mobile FBX has reduced geometry and the same bone names. Start with the mobile mesh for gameplay distance; reserve higher detail for close-up camera shots. Each FBX has its own imported skeleton: if building a Unity LODGroup, rebind both levels to one animated skeleton using corresponding bone names, rather than animating two separate rigs. For a full match on low-end phones, profile actual devices and consider material atlasing and further reductions. No specific frame-rate claim is made.

## Editing and rebuilding

Open Source/CricketBatsman.blend in Blender 4.3+. Select Batsman_Rig, use Pose Mode to rotate individual bones, and edit material colors. Reset the pose to neutral before export. FBX import settings use meters, Y up, -Z forward, no leaf bones.

Rebuild all files with Blender:

    blender -b -t 8 --factory-startup --python Source/build_batsman.py -- --out /absolute/path/to/CricketBatsman

Round-trip check the exports:

    blender -b --factory-startup --python Source/verify_exports.py -- /absolute/path/to/CricketBatsman

The generator exports rigged models before rendering the previews. Cycles CPU preview renders can take a minute or more. Test Humanoid mapping, render-pipeline materials and cricket animations in Unity before using the asset in production.
