# Game Trial — Resort Vertical Slice

Clean-room Unity 3D third-person hub RPG scaffold. The playable greybox resort includes hotel lobby exploration, indoor pool courtyard, NPC conversation, a strictly SFW smartphone trance / time-stop loop, dialogue, day/night, and HUD.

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
   - greybox materials, URP pipeline assets, a minimap RenderTexture, smartphone UI, awareness HUD, time-stop overlay, command menu, and STATUS modal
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
| Toggle smartphone | H or HUD **Phone** button | North button |
| Toggle STATUS modal | Tab | Start |

## Vertical slice loop

1. Spawn in the hotel lobby.
2. Walk through the doorway into the indoor pool courtyard.
3. Approach Mira or Sora until the world marker shows `[E] Talk`.
4. Conversation locks movement and blends to a cinematic camera.
5. After dialogue, the right-side menu offers **Follow Me**, **Change Clothes**, **Treat / Heal**, and **Leave**.
6. Return to the lobby to complete **Explore the Resort & talk to an NPC, then return to the Lobby.**
7. Press **T** to preview night pool lights.

Follow AI uses `NavMeshAgent` when the baked mesh is present and falls back to planar steering if the agent is not on a NavMesh.

## Using VRoid Studio Characters (.vrm)

The greybox capsules are only placeholders. Swap in VRoid models with this pipeline:

1. Let Package Manager finish resolving UniVRM (`com.vrmc.gltf`, `com.vrmc.vrm`, optional `com.vrmc.univrm`) and lilToon. Git must be installed and on `PATH`.
2. In **VRoid Studio**, export a **VRM 1.0** `.vrm` file.
3. Drop the protagonist file into `Assets/_Project/Characters/Protagonist/` and NPC files into `Assets/_Project/Characters/NPCs/`.
4. Wait for Unity to import each `.vrm` as a Humanoid prefab.
5. Run **GameTrial → Assign VRoid (.vrm) Characters**.
6. Auto-detect or assign the Protagonist, Mira, and Sora models. Leave **Convert materials** on to prefer lilToon, with `ResortToonLit` as the fallback.
7. Press **Play**.

`CharacterVisualSwapper` hides the greybox meshes, aligns feet to `Y=0`, and binds the Humanoid `Animator` plus skinned meshes. Runtime code uses only Unity `Animator` / `Renderer` APIs, so the project still compiles if UniVRM has not finished installing.

Official UPM pins used by this repo:

- UniVRM `v0.131.5`: `com.vrmc.gltf`, `com.vrmc.univrm`, `com.vrmc.vrm` from `https://github.com/vrm-c/UniVRM.git?path=/Packages/...`
- lilToon `2.4.1`: `https://github.com/lilxyzw/lilToon.git?path=Assets/lilToon#2.4.1`

`com.vrmc.vrmshaders` is omitted on purpose. UniVRM removed that package in v0.125 and folded the shaders into UniGLTF / VRM10.

## Smartphone trance and time stop (SFW)

All hypnosis content is strictly safe-for-work: trance, rest, modest outfit presets, and simple poses only.

1. Press **H** to open the right-side smartphone. A purple spiral animates while the app is open.
2. Soft-lock targeting picks the nearest guest in range and camera line of sight. The top-center HUD shows name, state, trance level, and sync.
3. Aiming the phone at a normal guest fills the Awareness bar. If it reaches 100% before trance completes, the guest enters **Alert** (`!` marker), walks away briefly, then cools down.
4. **Hypnotize (Trance)** channels for a short duration. Success sets the guest to Hypnotized and raises Sync. 100% Sync levels `HypnosisLevel` (0–3) and awards points plus EXP.
5. **Time Stop** freezes NPC movement for 15 seconds, shows a countdown, and tints the screen with a Canvas overlay.
6. **Calm / Sleep** puts the targeted guest into a rest pose. **Release** returns them to Normal.
7. Interact with a hypnotized guest to open the left-side Command Menu: **Follow Me** (multiple followers supported), **Set Pose** (Stand / Sit / Wave / Rest), **Change Outfit** (modest presets), **Treat / Heal**, and **Release**.
8. Press **Tab** for the STATUS modal listing every guest, trance level, sync, state, and player points.

## Project layout

```
Assets/_Project/
  Scripts/          Runtime gameplay (GameTrial.* namespaces)
  ScriptableObjects/  Created by the scene builder
  Prefabs/
  Scenes/           ResortVerticalSlice.unity after the builder runs
  Materials/
  Characters/       Drop VRoid .vrm files here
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
- `GameTrial.Hypnosis` — smartphone app, targeting, awareness, trance state, time stop, command menu, STATUS modal
- `GameTrial.Dialogue` — sequences, manager, visual-novel box
- `GameTrial.Quest` — objective data, tracker, lobby return trigger
- `GameTrial.World` — day / sunset / night
- `GameTrial.Stats` — level, EXP, HP, stamina, points
- `GameTrial.UI` — HUD and minimap follow
- `GameTrial.Characters` — VRM/FBX visual swapper and NPC mesh feedback
- `GameTrial.Editor` — one-click scene builder and VRoid binder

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
- **Mouse look stuck:** conversation, phone, and STATUS unlock the cursor; close those overlays to return to locked exploration look.
- **Phone has no target:** face the guest so they are on screen and within about 9 m, with a clear line of sight.
- **VRM import fails:** confirm Git is installed, Package Manager resolved UniVRM `v0.131.5`, and the file is a `.vrm` dropped under `Assets/_Project/Characters/`.
- **Pink VRM materials:** enable material conversion in the binder window, or assign lilToon / URP materials manually.
