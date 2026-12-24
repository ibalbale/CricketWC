# Cricket World Champions

3D cricket game for Windows, Linux, and macOS. Identities in this repository are original. Real team, player, league, stadium, kit, and sponsor marks stay out of the catalog and the builds.

## Current status

Phase 0 content rules are in place:

- Fictional identity catalog under `Assets/Content/Identities/`
- IP denylist and checker under `Tools/`
- Unity-oriented folder layout, `.gitignore`, and Git LFS tracking

The Unity 6.7 LTS project has not been created yet. That step needs a GPU workstation and the Unity Editor.

## Identity check

```bash
python3 Tools/check_ip_denylist.py
```

The checker fails if a denylisted cricket board, league, franchise, stadium, player, or sponsor string appears in identity data or other text content. The denylist file itself is excluded from the scan.

## Git LFS

Meshes, textures, audio, and video are tracked with Git LFS. See `docs/git-lfs.md`.

```bash
git lfs install
git lfs pull
```

## Layout

- `Assets/Game/` — simulation, cameras, UI, AI (filled when the Unity project exists)
- `Assets/Content/Identities/` — league, teams, players, kits, stadiums, brands
- `Assets/Content/Stadiums/`, `Kits/`, `Players/` — art that matches catalog ids
- `Assets/Settings/` — URP, input, and build profiles (after the Editor creates the project)
- `Tools/` — denylist and identity checks
- `docs/git-lfs.md` — Git LFS notes
