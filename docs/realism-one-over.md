# Realism vertical slice — one over (draft, not a finished simulation)

## Quality bar
The accepted reference is the user's realistic T20 stadium/athlete concept:
human anatomy and skin, fitted fabric and folds, regulation equipment, weathered
pitch and grass, populated stands, natural light, realistic broadcast framing.
It is an art-direction target, **not an in-engine screenshot**. The old procedural
human meshes (even with improved shading) do not meet that target. Do not label
the slice visually complete until real replacement meshes pass the checks below.

## Install and run
Unity version recorded in ProjectSettings. Checkout the realism PR branch
(includes the preceding V11 branch). Extract the separately delivered
RealismOverAssets.zip and select **Cricket > Install Realism Over Asset Pack**.
The installer copies 5 FBXs into Resources, configures Generic motion import
and validates role clip names. It preserves a different existing V11 file
rather than silently overwriting it. Use Git LFS to commit binary assets from
a workstation after import; the repository connector cannot transfer LFS objects.
Keep the existing asset textures/materials. The distributed role FBX includes
a new BallGrip.R child bone matching the authored palm calibration; the V11 FBX
is byte-for-byte the previously approved bake. No animation file is regenerated
for the striker.

Open the existing generated match scene / use existing scene builder.
The slice ends on six legal balls (temporarily set OversLimit=1).
Space starts the next delivery, then swings after release. A/D moves the striker
laterally; W/S shifts crease depth; hold arrows to rotate aim; Shift loft, Ctrl
defend, G ground, R or gamepad West calls a run (repeat queues another), X or
gamepad East cancels queued run, C camera. R/F5 resets when not live.

## Development work in this draft
- Single visible ball at exact role-rig palm socket in ready/approach state.
  Release sampled at the manifest's authored time; launch from socket rather
  than fixed coordinates. Dead ball concealed until bowler returns to mark.
  This is a temporary between-ball presentation, not yet a visible handoff chain.
- Generic role motions use the actual matching FBX, with acceleration-limited
  translation, animation rate based on authored gait reference speed, recovery
  walks and stable chase assignment. Catch/gather require contact at animated
  hand; throw is sampled at release time and solved to a target.
- Nine non-bowler/keeper fielders; return throw no longer moves the chaser twice
  per frame or ends immediately upon first bounce.
- Aim and timing, measured bat speed, delivery length/height affect response;
  small assisted collision corridor remains enabled, no full bat-face impulse
  model yet. Spin/swing approximations and existing Rigidbody bounce retained.
- Runs can be requested/queued, no automatic run in human batting mode.
  The current striker/non-striker representation still recycles actors at a
  dead-ball camera transition; actual identity-based persistent actors and
  per-end grounded-bat/run-out decisions remain a gate.
- Wicket dimensions corrected, visual static duplicate wickets hidden, small
  leather stitch mesh on ball, short/no trail and diagnostic-only ball marker.
- Delivery framing stable; elevated outfield camera includes chaser and ball,
  retains original shot side on return, damps motion. Camera target requires
  review at actual screen aspect ratios. No camera rail collision test yet.
- Appearance slot: optional Resources/Appearance/V11_Striker_Visual,
  RoleAthlete_Visual or LegacyAthlete_Visual prefab/FBX can replace ONLY
  Player_Skin and Player_Uniform skinned meshes. Bindposes must match the
  canonical rig. Same units, names and mesh local transform as canonical,
  weights for same bones; otherwise fail closed. Keep approved glove, bat and
  finger geometry; retopology/weights must be inspected in all shot poses.
- Blender tools/visuals scripts produce real current-asset look-development
  renders and exact role hand socket. Procedural shader study is Blender only;
  no claim that rendering matches the reference yet.

## Production asset gate (must be done before approval)
Create original, realistic neutral 1.80–1.90 m athlete mesh, one reusable
body topology with face variants, navy/gold and maroon/cream kit materials,
UV/normal/roughness maps and skin detail. Meshes must be separated at garment
and equipment boundaries. Retopologize and skin to canonical rest rig; no
replacement rig changes to V11 actions, finger bones, grip spacing or BatController.
PC budget target 30–55k triangles per close athlete (including gear), mobile
LOD 8–15k, distant 1–3k. 2K body/kit textures PC, 1K mobile. Establish realistic
crowd instancing and pitch PBR materials. Test joint deformation and ball hand
attachment, not just a nice neutral image. Render front/back/side and all shots
from actual Unity scene before signoff.

## Acceptance
Run the existing Unity play mode tests and the new -cricketRealismOverTest
smoke test (through existing scene builder/test runner). That test exercises
real deliveries, requires the FBXs, checks readiness/hand ownership and
score consistency for all six legal balls. It does not prove fun or accuracy.
Manually record separate dot, four, six, two-run, wicket, catch and run-out
scenarios. Check slow motion foot contacts, elbow/wrist, ball release at hand,
screen framing, bounce, pickup, throw direction, no hovering/duplicates. Record
six legal deliveries from first mark to last outcome with frame time.
No final approval without visual review and play test on PC and mobile.

## Remaining
Full foot-plant IK, high-quality animations/body retargeting, modeled swing/seam
and spin physics, bat-face contact dynamics, two/both-end run-out adjudication,
overthrows/extras/LBW and full appeal rules, live ball return chain, keeper
receiving/throwing, directional shot-specific movement, ground materials,
crowd/audio and final camera presentation remain necessary. This is a
foundation for that work, not the polished over.
