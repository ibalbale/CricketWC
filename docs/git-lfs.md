# Git LFS

Cricket World Champions will store meshes, textures, audio, video, and animation as binary assets. Those files belong in Git LFS so the repository stays usable.

## Setup

Git LFS 3.x is enough. From the repository root:

```bash
git lfs install
git lfs pull
```

`git lfs install` only needs to run once per machine. `.gitattributes` already marks the binary types this project expects.

## What is tracked

Tracked extensions include `.fbx`, `.blend`, `.obj`, `.png`, `.jpg`, `.tga`, `.psd`, `.exr`, `.wav`, `.mp3`, `.ogg`, `.mp4`, `.anim`, and `.unitypackage`. The full list is in `.gitattributes`.

Identity JSON, scripts, and Markdown stay in regular Git.

## Rules

- Add new binary art through Git LFS. Do not commit large meshes or textures as ordinary Git blobs.
- Keep original source files (for example Blender `.blend`) in LFS next to exported game meshes when the source is part of the project.
- Do not put real kit photos, broadcast stills, or licensed logos in LFS or anywhere else in the repo.
- After the Unity Editor creates the project, keep `Library/`, `Temp/`, and `Logs/` out of Git. Those paths are already in `.gitignore`.

## Unity note

The Unity project is not in this repository yet. Create it with Unity 6.7 LTS on a GPU workstation, then keep using this LFS setup for content under `Assets/`.
