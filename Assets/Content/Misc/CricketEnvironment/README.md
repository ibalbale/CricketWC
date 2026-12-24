# STRIKE PARK — Cricket venue asset pack

A fictional, original modern two-tier cricket arena for Unity, matching the teal/navy/gold palette of the STRIKE batsman prototype. All assets are procedurally authored in Blender 4.3.2. No real stadium, existing game assets, logos, or proprietary designs were copied.

## Asset inventory

| File | Contents / use |
|---|---|
| Models/CricketWicket.fbx | One wicket, three independent stumps and two independent bails |
| Models/CricketPitch.fbx | 3.048 m-wide match pitch, prepared square, adjoining pitches and both sets of separate white crease markings |
| Models/CricketGround.fbx | Striped oval grass, edge, optional dotted fielding-circle overlay |
| Models/CricketBoundary.fbx | Separate white/gold boundary rope |
| Models/CricketStadium.fbx | 16 sectors, two seating tiers, individual seat meshes grouped by sector, roofs, fascia, portals, aisle rails, two scoreboards, advertising, four floodlight towers and two dugouts, two sight screens |
| Models/CricketStadium_Mobile.fbx | Same venue with reduced-geometry continuous seat bands rather than individual seats |
| Models/CricketVenue_Complete.fbx | All elements prepositioned, with two wickets, ready for import |
| Models/CricketVenue_Mobile.fbx | All elements prepositioned with mobile stadium mesh |
| Models/CricketVenue_Complete.glb | Alternative single-file glTF 2.0 version |
| Source/CricketVenue.blend | Native Blender source in assembled PC configuration; hidden standalone wicket template and mobile seat bands |
| Source/build_environment.py | Reproducible procedural generator |
| Textures/ | Original tiling albedo PNGs; also packed in the Blender file and embedded in FBX/GLB exports |
| Preview/ | Renders of the actual assembled asset |
| Unity/VenueLayout.json | Selected layout, dimensions and wicket locations |
| Unity/CrowdSeatAnchors.csv | 16,864 individual PC seat locations and yaw angles in intended Unity X/Y/Z coordinates |
| Unity/CricketBoundaryGeometry.cs | Optional segment-versus-ellipse query helper |
| Source/mesh_statistics.json | Export geometry counts |
| Source/export_validation.json | Blender FBX/GLB round-trip import results |

## Dimensions and layout

Designed in meters, at real-world scale. Unity exports are Y up and -Z forward. Blender source uses Z up and +Y pitch axis.

- Wicket center-to-center distance: 20.1168 m (22 yards).
- Match pitch width: 3.048 m (10 feet). The visible prepared surface extends behind the bowling creases.
- Outdoor wicket height: 0.7112 m (28 inches) to the stump top, 0.2286 m total width (9 inches), 0.0368 m stump diameter.
- Two bails have individual origins and are separate objects.
- Bowling crease: 2.6416 m wide. Popping crease: 1.2192 m inside the bowling crease, marked 3.6576 m wide. Return crease marked back from popping crease.
- Oval playing boundary: nominal inner radii 70 m along X and 65 m along Z; outer outfield radii are 79 m and 75 m. The boundary shape is a fictional design choice, not a claim of a universally mandated boundary size.
- Four floodlight towers, 16 sectors, 20 rows (10 lower, 10 upper), 16,864 modeled individual seat positions. The mobile continuous bands are visual stand-ins, not separately modeled chairs.
- The optional dotted fielding circle is a visual 30-yard marking.

The pitch and wicket geometry is based on MCC Laws 6, 7 and 8 and appendices C/D. See https://www.lords.org/mcc/the-laws-of-cricket for cricket laws. The asset does not claim competition certification. Check your target league's local playing conditions.

## Unity import: quickest way

1. Unzip, then copy CricketVenue_Complete.fbx (PC) OR CricketVenue_Mobile.fbx (mobile) into Assets/Cricket/Environment. Alternatively, import individual assets and assemble your own venue. Do not put both full venues at the origin at the same time.
2. In the Model Importer, use the native FBX scale (start with Scale Factor 1), and verify wicket centers about 20.12 Unity units apart. Unity models are static meshes; set Rig to None and make a scene instance or prefab.
3. Use the supplied materials. If you need to modify maps, extract embedded textures/materials from the FBX, or copy the included PNGs into Assets/Cricket/Environment/Textures and assign them as base-color maps to the matching named materials. Convert shaders to your project's Built-in/URP/HDRP Lit shader as required. Repeat UVs are already generated.
4. Drag the selected complete venue into an empty scene at (0,0,0), rotation zero and scale one. Add your batsman, bowler, wicketkeeper and fielders. Define the pitch-facing direction from the two middle-stump transforms; use actual transform positions rather than relying on a fixed sign if your import settings rotate the root.

## Assemble individual assets

- Ground, Pitch, Boundary and Stadium all share the same world center. Set each object's root to position (0,0,0), rotation zero, scale one.
- Wicket is centered at its middle-stump base. Create two instances and place the roots at Unity (0, 0.008, -10.0584) and (0, 0.008, +10.0584). The full venue already includes these wicket instances as separately named pieces, North_ and South_.
- Reuse the same wicket model to reset the physical stumps/bails after a delivery.
- The visible pitch and crease meshes are independent from the ground.

## Ball physics / gameplay integration

This package is geometry and textures, not a complete Unity scene or runtime cricket game. There are no prefab physics components baked into the FBX format.

- Outfield_Grass: use an upward-facing static non-convex MeshCollider or a low-cost flat ground collider. Do not add colliders to Fielding_Circle_Dots or Painted_Creases.
- Pitch_Dry_Surface: optionally use a flat pitch-specific collider and Physics Material for bounce. Avoid stacked coincident colliders; split the floor or handle pitch friction/restitution in code based on ball contact position. Visual plane heights are only millimeters apart.
- Stump_Left/Middle/Right: add appropriate CapsuleColliders or slender primitive collision proxies. Stumps' origins are at the base and they are separate objects. Use individual rigidbodies or constrained fixtures suitable for your wicket physics. Add the ball collider, Rigidbody and continuous collision detection. 
- Bail_Left/Right: add individual CapsuleColliders or primitive compound colliders and lightweight Rigidbodies. Their pivots are centered. Set low mass and tune contacts so bails are stable at rest and dislodge when hit.
- Wicket scoring must use the match state, delivery legality, and actual bail removal. Do not automatically declare the batsman out just because a stump collider registers contact.
- For the boundary, use the inner ellipse dimensions (70 m X, 65 m Z) with the provided optional CricketBoundaryGeometry helper or your own trigger/contact test; the helper tests the ball center and does not replace official contact rules. Maintain a per-delivery touched-ground flag, legally struck-ball state, and score-once latch in your game logic.
- Mark stadium geometry as static. Use simplified collision proxies for concourse/walls and only if players need to reach them. Do not generate MeshColliders for thousands of seats or decorative text.
- Floodlights are modeled fixtures only, not actual Unity lights. Add Directional Light / appropriate stadium spotlights and bake or use sensible realtime lighting.
- Scoreboard display text is placeholder mesh geometry. Replace it with your runtime scoreboard RenderTexture or world-space UI. No real scores are represented.

## Crowd and performance

The PC seat model is grouped into 16 sectors for culling and includes handrails, stand rows and roof. The mobile model uses lightweight banded rows. CrowdSeatAnchors.csv gives zero-based tier/section/row/seat IDs plus world-space Unity positions and estimated yaw facing center; check against the imported root transform and rotate/offset as necessary. For crowd animation, instance lightweight spectators or crowd billboards at a selection of anchor locations, and use your match-event system to trigger animation states. Animated spectators and audio are not included.

Use the mobile venue at gameplay distance, higher detail for PC and cinematics, and profile actual devices. The FBX sources are static meshes and no engine-specific LODGroup or baked lighting is provided. The included albedo textures are procedural tiling color maps, not scanned terrain or a full PBR texture set.

## Rebuild or customize

Open Source/CricketVenue.blend. Edit meshes and materials independently. The full-detail seat sectors are visible; locate the MobileSeats collection and hide full-detail seats to preview reduced geometry. Texture images are packed.

From the extracted package run:

    blender -b -t 8 --factory-startup --python Source/build_environment.py -- --out /absolute/path/to/CricketEnvironment

To verify model imports with Blender:

    blender -b --factory-startup --python Source/verify_exports.py -- /absolute/path/to/CricketEnvironment

The supplied exports were checked in Blender through reimport, object count and real-scale dimensions. Unity runtime import and game-specific physics must still be tested in your project. The optional C# helper is intended for integration and has not been compiled in Unity here.
