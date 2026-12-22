# Game Trial — Resort Vertical Slice

Clean-room Unity 3D third-person hub RPG scaffold. Phase 1 is a playable greybox resort: hotel lobby, indoor pool courtyard, third-person exploration, NPC conversation camera, interaction menu, dialogue, day/night, and HUD.

This repository is a Unity project. Open the **repository root** in Unity Hub (the folder that contains `Assets/`, `Packages/`, and `ProjectSettings/`).

## Requirements

| Item | Version |
| --- | --- |
| Unity Editor (primary) | **Unity 6.3 LTS (`6000.3.31f1`)** or another Unity 6.3 LTS patch |
| Also opens in | Unity 6.0 LTS (`6000.0.x`) after the Editor upgrades packages |
| Render pipeline | Universal Render Pipeline (URP) 17.x |
| Input | New Input System, with legacy Input Manager fallback (`Active Input Handling = Both`) |
| Navigation | AI Navigation (`NavMeshSurface` + `NavMeshAgent`) |
| UI text | TextMeshPro (bundled with `com.unity.ugui` 2.0 on Unity 6) |

Unity 2022.3 LTS uses a different package set (URP 14, AI Navigation 1.1, standalone TextMeshPro). This scaffold targets Unity 6. If you must open it in 2022.3, install those 2022.3 packages and expect URP asset regeneration.

## First-time setup

1. Install **Unity 6.3 LTS** from Unity Hub (or Unity 6.0 LTS if that is what you have).
2. In Unity Hub choose **Open → Add project from disk** and select this repository root.
3. Wait for Package Manager to resolve:
   - `com.unity.render-pipelines.universal`
   - `com.unity.inputsystem`
   - `com.unity.ai.navigation`
   - `com.unity.ugui` (includes TextMeshPro on Unity 6)
4. If the Console reports missing packages, open **Window → Package Manager**, set Packages to **Unity Registry**, and install **Universal RP**, **Input System**, **AI Navigation**, and **Unity UI**.
5. If TextMeshPro asks to import TMP Essentials, accept the import. Runtime UI also builds a fallback font from `LegacyRuntime.ttf` if essentials are not imported yet.
6. Confirm **Edit → Project Settings → Player → Active Input Handling** is **Both**. The checked-in `ProjectSettings` already set this.

The project assigns a URP asset automatically when the Editor loads (`GameTrial/Ensure URP Pipeline`).

## Build the playable scene (one click)

1. In the Unity menu bar choose **GameTrial → Build Vertical Slice Scene**.
2. Confirm the dialog. The builder writes:
   - `Assets/_Project/Scenes/ResortVerticalSlice.unity`
   - default `NPCData`, `DialogueSequence`, `OutfitPreset`, and `ObjectiveData` assets under `Assets/_Project/ScriptableObjects/`
   - greybox materials, URP pipeline assets, and a minimap RenderTexture
3. Open `Assets/_Project/Scenes/ResortVerticalSlice.unity` if it is not already open.
4. Press **Play**.

Rebuild the scene any time from the same menu item. Use **GameTrial → Build Vertical Slice Scene (No Prompt)** for batch or automation runs.

## Play controls

| Action | Keyboard / Mouse | Gamepad |
| --- | --- | --- |
| Move | WASD or arrows | Left stick |
| Look | Mouse | Right stick |
| Sprint | Left / Right Shift | Left stick press |
| Talk / Interact | E | South button |
| Advance / skip typewriter | Space, Enter, or left click | South button |
| Leave conversation | Escape | East button |
| Hotbar slots | 1–0 | — |
| Cycle Day / Sunset / Night | T | Select |

## Vertical slice loop

1. Spawn in the hotel lobby.
2. Walk through the doorway into the indoor pool courtyard.
3. Approach Mira or Sora until the world marker shows `[E] Talk`.
4. Conversation locks movement and blends to a cinematic camera.
5. After dialogue, the right-side menu offers **Follow Me**, **Change Clothes**, **Treat / Heal**, and **Leave**.
6. Return to the lobby to complete **Explore the Resort & talk to an NPC, then return to the Lobby.**
7. Press **T** to preview night pool lights.

Follow AI uses `NavMeshAgent` when the baked mesh is present and falls back to planar steering if the agent is not on a NavMesh.

## Project layout

```
Assets/_Project/
  Scripts/          Runtime gameplay (GameTrial.* namespaces)
  ScriptableObjects/  Created by the scene builder
  Prefabs/
  Scenes/           ResortVerticalSlice.unity after the builder runs
  Materials/
  Shaders/          ResortToonLit.shader
  UI/
  Editor/           VerticalSliceSceneBuilder + URP setup
  Settings/         URP assets created on first Editor load
Packages/manifest.json
ProjectSettings/
```

Runtime code compiles as `GameTrial.Runtime`. Editor tools compile as `GameTrial.Editor`.

## Namespaces

- `GameTrial.Core` — input, session flow, TMP font helper
- `GameTrial.Player` — third-person controller and NPC proximity
- `GameTrial.Camera` — exploration orbit camera and conversation framing
- `GameTrial.NPC` — data, markers, follow AI, outfits, interaction menu
- `GameTrial.Dialogue` — sequences, manager, visual-novel box
- `GameTrial.Quest` — objective data, tracker, lobby return trigger
- `GameTrial.World` — day / sunset / night
- `GameTrial.Stats` — level, EXP, HP, stamina
- `GameTrial.UI` — HUD and minimap follow
- `GameTrial.Editor` — one-click scene builder

## Git LFS

`.gitattributes` routes common art, audio, video, and DCC binaries through Git LFS. Install Git LFS before committing those file types:

```
git lfs install
```

## Troubleshooting

- **Pink materials:** run **GameTrial → Ensure URP Pipeline**, then rebuild the scene.
- **Scripts do not compile:** confirm the packages in `Packages/manifest.json` resolved and that the Console is not waiting on a Safe Mode prompt.
- **No NPC prompt:** walk within about 2.6 m of Mira or Sora. The marker prompt appears only in range.
- **Follow does nothing:** rebuild the scene so the NavMesh is baked. The fallback steering still moves the NPC if the agent is off-mesh.
- **Mouse look stuck:** conversation unlocks the cursor; **Leave** or **Escape** returns to locked exploration look.
