# Cricket World Champions

3D cricket game for Windows, Linux, and macOS. Identities in this repository are original. Real team, player, league, stadium, kit, and sponsor marks stay out of the catalog and the builds.

## Current status

Phase 0 is in place:

- Fictional identity catalog under `Assets/Content/Identities/`
- IP denylist and checker under `Tools/`
- Unity 6.7 LTS URP project pinned to Editor `6000.7.1f1`
- Input System, Cinemachine, and desktop build profiles for Windows, Linux, and macOS

Phase 1 greybox is in `Assets/Scenes/GreyboxPitch.unity`:

- Regulation pitch and stumps
- A visible bat, a bright ball with trail and ground shadow, bounce, bat contact, and stump collision
- Timing meter and broadcast, batter, and bowler cameras
- Batter movement, defend / drive / pull / cut, bowling line and length, and fielders that chase, dive, catch, and throw at the stumps
- Original humanoid players in Harbor Kings and Ridge Falcons kits, with the batter holding the bat
- Fast, medium, spin, yorker, and bouncer deliveries
- Kingswater Oval greybox with stands, pavilion, sight screens, floodlights, fictional hoardings, harbor skyline, and a crowd
- A short 5-over innings score

Open the repository root in Unity Hub with Unity `6000.7.1f1`, then open `GreyboxPitch` and press Play. You start batting for Harbor Kings. Space bowls. A/D moves on the crease. 1 defend, 2 drive, 3 pull, 4 cut. Space or a shot key plays the stroke when the marker is in the yellow. A catch before the bounce is out. After a hit the batters run, and fielders throw at the stumps. B switches to bowling: A/D sets line, W/S sets length, Q changes delivery type, Space bowls. C cycles cameras. R starts the innings again.

## Identity check

```bash
python Tools/check_ip_denylist.py
```

The checker fails if a denylisted cricket board, league, franchise, stadium, player, or sponsor string appears in identity data or other text content. The denylist file itself is excluded from the scan.

## Git LFS

Meshes, textures, audio, and video are tracked with Git LFS. See `docs/git-lfs.md`.

```bash
git lfs install
git lfs pull
```

## Layout

- `Assets/Game/` — simulation, cameras, UI, AI
- `Assets/Content/Identities/` — league, teams, players, kits, stadiums, brands
- `Assets/Content/Stadiums/`, `Kits/`, `Players/` — art that matches catalog ids
- `Assets/Settings/` — URP assets and desktop build profiles
- `Tools/` — denylist and identity checks
- `docs/git-lfs.md` — Git LFS notes

`Library/`, `Temp/`, and `Logs/` stay out of git.
