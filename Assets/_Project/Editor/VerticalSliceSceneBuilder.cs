using System.IO;
using GameTrial.Camera;
using GameTrial.Characters;
using GameTrial.Core;
using GameTrial.Dialogue;
using GameTrial.Hypnosis;
using GameTrial.NPC;
using GameTrial.Player;
using GameTrial.Quest;
using GameTrial.Stats;
using GameTrial.UI;
using GameTrial.World;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Camera = UnityEngine.Camera;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace GameTrial.Editor
{
    /// <summary>
    /// One-click builder for the playable Resort Vertical Slice greybox scene.
    /// </summary>
    public static class VerticalSliceSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/ResortVerticalSlice.unity";
        const string SoFolder = "Assets/_Project/ScriptableObjects";
        const string MatFolder = "Assets/_Project/Materials";
        const string UiFolder = "Assets/_Project/UI";

        [MenuItem("GameTrial/Build Vertical Slice Scene")]
        public static void Build()
        {
            if (!EditorUtility.DisplayDialog(
                    "Build Vertical Slice Scene",
                    "This creates or rebuilds Assets/_Project/Scenes/ResortVerticalSlice.unity with the hotel lobby, indoor pool courtyard, player, NPCs, HUD, and default ScriptableObjects.",
                    "Build",
                    "Cancel"))
            {
                return;
            }

            BuildInternal(true);
        }

        [MenuItem("GameTrial/Build Vertical Slice Scene (No Prompt)")]
        public static void BuildNoPrompt()
        {
            BuildInternal(false);
        }

        static void BuildInternal(bool pingScene)
        {
            UrpProjectSetup.EnsurePipelineAssigned();
            EnsureProjectFolders();

            DefaultAssets assets = CreateDefaultAssets();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject worldRoot = new GameObject("ResortWorld");
            GameObject systemsRoot = new GameObject("GameSystems");
            GameObject uiRoot = new GameObject("GameUI");

            Light sun = CreateSun();
            Light[] poolLights = BuildGreyboxResort(worldRoot.transform, assets);
            NavMeshSurface surface = worldRoot.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            DayNightController dayNight = systemsRoot.AddComponent<DayNightController>();
            SetRef(dayNight, "sun", sun);
            SetRefArray(dayNight, "nightAccentLights", poolLights);

            GameInput input = systemsRoot.AddComponent<GameInput>();
            DialogueManager dialogueManager = systemsRoot.AddComponent<DialogueManager>();
            ObjectiveManager objectiveManager = systemsRoot.AddComponent<ObjectiveManager>();
            GameSession session = systemsRoot.AddComponent<GameSession>();

            Camera mainCamera;
            ThirdPersonController player;
            PlayerStats stats;
            PlayerInteractor interactor;
            CameraModeController cameraMode;
            BuildPlayerRig(out player, out stats, out interactor, out mainCamera, out cameraMode);

            InteractableNPC npcA = BuildNpc(
                "NPC_Mira",
                new Vector3(6.5f, 0f, 11.5f),
                assets.mira,
                assets.miraOutfits,
                0,
                player.transform,
                mainCamera);

            InteractableNPC npcB = BuildNpc(
                "NPC_Sora",
                new Vector3(-5.8f, 0f, 13.2f),
                assets.sora,
                assets.soraOutfits,
                1,
                player.transform,
                mainCamera);

            AttachHypnosisModules(npcA, stats);
            AttachHypnosisModules(npcB, stats);

            Camera minimapCamera;
            RenderTexture minimapRt = CreateMinimap(player.transform, out minimapCamera);

            Canvas canvas = CreateCanvas(uiRoot.transform);
            DialogueBoxUI dialogueBox = BuildDialogueBox(canvas.transform);
            NPCInteractionMenu menu = BuildInteractionMenu(canvas.transform, stats);
            HUDController hud = BuildHud(canvas.transform, stats, objectiveManager, dayNight, minimapCamera, minimapRt);
            HypnosisUiRefs hypnosisUi = BuildHypnosisUi(canvas.transform, systemsRoot, player.transform, mainCamera, stats);
            NPCCommandMenu commandMenu = BuildCommandMenu(canvas.transform, stats);
            CreateEventSystem();

            SetRef(dialogueManager, "box", dialogueBox);
            SetRef(objectiveManager, "objective", assets.objective);
            SetRef(objectiveManager, "playerStats", stats);
            SetRef(session, "player", player);
            SetRef(session, "cameraMode", cameraMode);
            SetRef(session, "dialogueManager", dialogueManager);
            SetRef(session, "interactionMenu", menu);
            SetRef(session, "commandMenu", commandMenu);
            SetRef(session, "playerInteractor", interactor);
            SetRef(player, "cameraTransform", mainCamera.transform);
            SetRef(player, "stats", stats);
            SetRef(cameraMode, "followTarget", player.transform);
            SetRef(menu, "playerStats", stats);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (pingScene)
            {
                Object sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
                EditorGUIUtility.PingObject(sceneAsset);
                EditorUtility.DisplayDialog(
                    "Vertical Slice Ready",
                    "ResortVerticalSlice is saved. Press Play.\n\nMove: WASD\nLook: Mouse\nSprint: Shift\nTalk: E\nAdvance dialogue: Space / Click\nHotbar: 1-0\nTime of day: T\nPhone: H\nStatus: Tab",
                    "OK");
            }

            _ = input;
            _ = npcA;
            _ = npcB;
            _ = hud;
            _ = hypnosisUi;
        }

        static void EnsureProjectFolders()
        {
            CreateFolder("Assets", "_Project");
            CreateFolder("Assets/_Project", "Scripts");
            CreateFolder("Assets/_Project", "ScriptableObjects");
            CreateFolder("Assets/_Project", "Prefabs");
            CreateFolder("Assets/_Project", "Scenes");
            CreateFolder("Assets/_Project", "Materials");
            CreateFolder("Assets/_Project", "Shaders");
            CreateFolder("Assets/_Project", "UI");
            CreateFolder("Assets/_Project", "Editor");
            CreateFolder("Assets/_Project", "Settings");
            CreateFolder("Assets/_Project", "Characters");
            CreateFolder("Assets/_Project/Characters", "Protagonist");
            CreateFolder("Assets/_Project/Characters", "NPCs");
            CreateFolder(SoFolder, "NPCs");
            CreateFolder(SoFolder, "Dialogue");
            CreateFolder(SoFolder, "Outfits");
            CreateFolder(SoFolder, "Objectives");
        }

        static void CreateFolder(string parent, string name)
        {
            string path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        struct DefaultAssets
        {
            public ObjectiveData objective;
            public NPCData mira;
            public NPCData sora;
            public OutfitPreset[] miraOutfits;
            public OutfitPreset[] soraOutfits;
            public Material floor;
            public Material wall;
            public Material wood;
            public Material water;
            public Material tile;
            public Material playerBody;
            public Material accent;
        }

        static DefaultAssets CreateDefaultAssets()
        {
            DefaultAssets assets = new DefaultAssets();
            assets.floor = CreateLitMaterial(MatFolder + "/ResortFloor.mat", new Color(0.78f, 0.74f, 0.68f), false);
            assets.wall = CreateLitMaterial(MatFolder + "/ResortWall.mat", new Color(0.9f, 0.88f, 0.84f), false);
            assets.wood = CreateLitMaterial(MatFolder + "/ResortWood.mat", new Color(0.45f, 0.3f, 0.2f), false);
            assets.tile = CreateLitMaterial(MatFolder + "/PoolTile.mat", new Color(0.55f, 0.72f, 0.78f), false);
            assets.water = CreateLitMaterial(MatFolder + "/PoolWater.mat", new Color(0.18f, 0.48f, 0.72f, 0.72f), true);
            assets.playerBody = CreateLitMaterial(MatFolder + "/PlayerBody.mat", new Color(0.35f, 0.55f, 0.82f), false);
            assets.accent = CreateLitMaterial(MatFolder + "/UiAccent.mat", new Color(0.95f, 0.8f, 0.4f), false);

            DialogueSequence miraGreeting = CreateDialogue(
                SoFolder + "/Dialogue/Mira_Greeting.dialogue.asset",
                "mira_greeting",
                new[]
                {
                    Line("Mira", "Welcome to the indoor pool. The water stays warm even after sunset.", DialogueMood.Happy, new Color(0.98f, 0.7f, 0.78f)),
                    Line("Mira", "If you want company, I can walk the courtyard with you. Or I can change into something more poolside.", DialogueMood.Playful, new Color(0.98f, 0.7f, 0.78f))
                });

            DialogueSequence miraHeal = CreateDialogue(
                SoFolder + "/Dialogue/Mira_Heal.dialogue.asset",
                "mira_heal",
                new[] { Line("Mira", "Here, drink this citrus cooler. You look restored already.", DialogueMood.Happy, new Color(0.98f, 0.7f, 0.78f)) });
            DialogueSequence miraFollow = CreateDialogue(
                SoFolder + "/Dialogue/Mira_Follow.dialogue.asset",
                "mira_follow",
                new[] { Line("Mira", "Okay. I'll stay close. Lead the way.", DialogueMood.Happy, new Color(0.98f, 0.7f, 0.78f)) });
            DialogueSequence miraStay = CreateDialogue(
                SoFolder + "/Dialogue/Mira_Stay.dialogue.asset",
                "mira_stay",
                new[] { Line("Mira", "I'll wait here by the water. Come back anytime.", DialogueMood.Neutral, new Color(0.98f, 0.7f, 0.78f)) });
            DialogueSequence miraOutfit = CreateDialogue(
                SoFolder + "/Dialogue/Mira_Outfit.dialogue.asset",
                "mira_outfit",
                new[] { Line("Mira", "A quick change. Tell me if this suits the resort better.", DialogueMood.Playful, new Color(0.98f, 0.7f, 0.78f)) });

            DialogueSequence soraGreeting = CreateDialogue(
                SoFolder + "/Dialogue/Sora_Greeting.dialogue.asset",
                "sora_greeting",
                new[]
                {
                    Line("Sora", "The lobby is quiet this hour. I was just heading toward the pool lights.", DialogueMood.Neutral, new Color(0.62f, 0.78f, 0.95f)),
                    Line("Sora", "Talk to me whenever you like. I can follow, restyle, or share a recovery tonic.", DialogueMood.Shy, new Color(0.62f, 0.78f, 0.95f))
                });
            DialogueSequence soraHeal = CreateDialogue(
                SoFolder + "/Dialogue/Sora_Heal.dialogue.asset",
                "sora_heal",
                new[] { Line("Sora", "This tonic should steady you. Breathe. You're safe here.", DialogueMood.Concerned, new Color(0.62f, 0.78f, 0.95f)) });
            DialogueSequence soraFollow = CreateDialogue(
                SoFolder + "/Dialogue/Sora_Follow.dialogue.asset",
                "sora_follow",
                new[] { Line("Sora", "I'll come with you. Don't walk too fast.", DialogueMood.Shy, new Color(0.62f, 0.78f, 0.95f)) });
            DialogueSequence soraStay = CreateDialogue(
                SoFolder + "/Dialogue/Sora_Stay.dialogue.asset",
                "sora_stay",
                new[] { Line("Sora", "I'll stay put. The courtyard view is nice from here.", DialogueMood.Neutral, new Color(0.62f, 0.78f, 0.95f)) });
            DialogueSequence soraOutfit = CreateDialogue(
                SoFolder + "/Dialogue/Sora_Outfit.dialogue.asset",
                "sora_outfit",
                new[] { Line("Sora", "Is this better? I can try another look if you want.", DialogueMood.Shy, new Color(0.62f, 0.78f, 0.95f)) });

            assets.miraOutfits = new[]
            {
                CreateOutfit(SoFolder + "/Outfits/Mira_Casual.asset", "Casual Rose", new Color(0.96f, 0.84f, 0.8f), new Color(0.42f, 0.18f, 0.22f), new Color(0.86f, 0.38f, 0.5f), new Color(0.98f, 0.92f, 0.9f)),
                CreateOutfit(SoFolder + "/Outfits/Mira_Poolside.asset", "Poolside Mint", new Color(0.96f, 0.84f, 0.8f), new Color(0.42f, 0.18f, 0.22f), new Color(0.35f, 0.75f, 0.68f), new Color(0.95f, 0.98f, 0.97f)),
                CreateOutfit(SoFolder + "/Outfits/Mira_Evening.asset", "Evening Navy", new Color(0.96f, 0.84f, 0.8f), new Color(0.42f, 0.18f, 0.22f), new Color(0.18f, 0.24f, 0.48f), new Color(0.92f, 0.84f, 0.55f))
            };
            assets.soraOutfits = new[]
            {
                CreateOutfit(SoFolder + "/Outfits/Sora_Linen.asset", "Linen Sky", new Color(0.9f, 0.86f, 0.82f), new Color(0.12f, 0.14f, 0.2f), new Color(0.55f, 0.7f, 0.88f), new Color(0.95f, 0.95f, 0.98f)),
                CreateOutfit(SoFolder + "/Outfits/Sora_Sunset.asset", "Sunset Wrap", new Color(0.9f, 0.86f, 0.82f), new Color(0.12f, 0.14f, 0.2f), new Color(0.9f, 0.5f, 0.32f), new Color(0.98f, 0.9f, 0.75f)),
                CreateOutfit(SoFolder + "/Outfits/Sora_Night.asset", "Night Lantern", new Color(0.9f, 0.86f, 0.82f), new Color(0.12f, 0.14f, 0.2f), new Color(0.28f, 0.22f, 0.4f), new Color(0.7f, 0.85f, 1f))
            };

            assets.mira = CreateNpcData(
                SoFolder + "/NPCs/Mira.asset",
                "Mira",
                new Color(0.98f, 0.7f, 0.78f),
                miraGreeting, miraHeal, miraFollow, miraStay, miraOutfit);
            assets.sora = CreateNpcData(
                SoFolder + "/NPCs/Sora.asset",
                "Sora",
                new Color(0.62f, 0.78f, 0.95f),
                soraGreeting, soraHeal, soraFollow, soraStay, soraOutfit);

            assets.objective = LoadOrCreate<ObjectiveData>(SoFolder + "/Objectives/ResortWelcome.asset");
            assets.objective.title = "Resort Welcome";
            assets.objective.exploreAndTalkText = "Explore the Resort & talk to an NPC, then return to the Lobby.";
            assets.objective.returnToLobbyText = "Return to the Lobby.";
            assets.objective.completeText = "Objective complete: Welcome to the resort.";
            assets.objective.talkExperienceReward = 25;
            assets.objective.completeExperienceReward = 50;
            EditorUtility.SetDirty(assets.objective);
            return assets;
        }

        static Light CreateSun()
        {
            GameObject sunGo = new GameObject("Directional Light");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.intensity = 1.15f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.62f, 0.72f);
            return sun;
        }

        static Light[] BuildGreyboxResort(Transform root, DefaultAssets assets)
        {
            GameObject lobby = new GameObject("HotelLobby");
            lobby.transform.SetParent(root, false);
            CreateBox("LobbyFloor", lobby.transform, new Vector3(0f, -0.1f, 0f), new Vector3(16f, 0.2f, 12f), assets.floor);
            CreateBox("LobbyCeiling", lobby.transform, new Vector3(0f, 4.1f, 0f), new Vector3(16f, 0.2f, 12f), assets.wall);
            CreateBox("LobbyWall_Back", lobby.transform, new Vector3(0f, 2f, -6f), new Vector3(16f, 4f, 0.25f), assets.wall);
            CreateBox("LobbyWall_Left", lobby.transform, new Vector3(-8f, 2f, 0f), new Vector3(0.25f, 4f, 12f), assets.wall);
            CreateBox("LobbyWall_Right", lobby.transform, new Vector3(8f, 2f, 0f), new Vector3(0.25f, 4f, 12f), assets.wall);
            CreateBox("LobbyWall_FrontLeft", lobby.transform, new Vector3(-5.2f, 2f, 6f), new Vector3(5.6f, 4f, 0.25f), assets.wall);
            CreateBox("LobbyWall_FrontRight", lobby.transform, new Vector3(5.2f, 2f, 6f), new Vector3(5.6f, 4f, 0.25f), assets.wall);
            CreateBox("FrontDesk", lobby.transform, new Vector3(-4.5f, 0.55f, -3.6f), new Vector3(3.2f, 1.1f, 1.1f), assets.wood);
            CreateBox("LoungeSofa", lobby.transform, new Vector3(4.4f, 0.4f, -3.2f), new Vector3(2.6f, 0.8f, 1.1f), assets.wood);
            CreateBox("HotelBed", lobby.transform, new Vector3(5.2f, 0.35f, 2.4f), new Vector3(2.2f, 0.7f, 3.2f), assets.playerBody);

            GameObject lobbyTrigger = new GameObject("LobbyReturnTrigger");
            lobbyTrigger.transform.SetParent(lobby.transform, false);
            lobbyTrigger.transform.position = new Vector3(0f, 1f, 0f);
            lobbyTrigger.tag = "Lobby";
            BoxCollider trigger = lobbyTrigger.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(14f, 2.5f, 10f);
            lobbyTrigger.AddComponent<LobbyReturnTrigger>();

            GameObject courtyard = new GameObject("IndoorPoolCourtyard");
            courtyard.transform.SetParent(root, false);
            CreateBox("CourtFloor", courtyard.transform, new Vector3(0f, -0.1f, 14f), new Vector3(20f, 0.2f, 16f), assets.tile);
            CreateBox("CourtCeiling", courtyard.transform, new Vector3(0f, 5.2f, 14f), new Vector3(20f, 0.2f, 16f), assets.wall);
            CreateBox("CourtWall_Back", courtyard.transform, new Vector3(0f, 2.5f, 22f), new Vector3(20f, 5f, 0.25f), assets.wall);
            CreateBox("CourtWall_Left", courtyard.transform, new Vector3(-10f, 2.5f, 14f), new Vector3(0.25f, 5f, 16f), assets.wall);
            CreateBox("CourtWall_Right", courtyard.transform, new Vector3(10f, 2.5f, 14f), new Vector3(0.25f, 5f, 16f), assets.wall);
            CreateBox("CourtWall_FrontLeft", courtyard.transform, new Vector3(-6.4f, 2.5f, 6f), new Vector3(7.2f, 5f, 0.25f), assets.wall);
            CreateBox("CourtWall_FrontRight", courtyard.transform, new Vector3(6.4f, 2.5f, 6f), new Vector3(7.2f, 5f, 0.25f), assets.wall);
            CreateBox("PoolBasin", courtyard.transform, new Vector3(0f, -0.35f, 14f), new Vector3(8.5f, 0.5f, 6.5f), assets.tile);
            GameObject water = CreateBox("PoolWater", courtyard.transform, new Vector3(0f, 0.02f, 14f), new Vector3(8f, 0.08f, 6f), assets.water);
            Object.DestroyImmediate(water.GetComponent<Collider>());
            CreateBox("LoungerA", courtyard.transform, new Vector3(-6.5f, 0.25f, 10.5f), new Vector3(0.8f, 0.5f, 2.1f), assets.wood);
            CreateBox("LoungerB", courtyard.transform, new Vector3(6.5f, 0.25f, 17.4f), new Vector3(0.8f, 0.5f, 2.1f), assets.wood);
            CreateBox("Planter", courtyard.transform, new Vector3(-8.2f, 0.4f, 19.5f), new Vector3(1.2f, 0.8f, 1.2f), assets.wood);

            Light[] lights = new Light[4];
            lights[0] = CreatePoolLight("PoolLight_NW", courtyard.transform, new Vector3(-3.2f, 0.4f, 16.4f));
            lights[1] = CreatePoolLight("PoolLight_NE", courtyard.transform, new Vector3(3.2f, 0.4f, 16.4f));
            lights[2] = CreatePoolLight("PoolLight_SW", courtyard.transform, new Vector3(-3.2f, 0.4f, 11.6f));
            lights[3] = CreatePoolLight("PoolLight_SE", courtyard.transform, new Vector3(3.2f, 0.4f, 11.6f));
            return lights;
        }

        static Light CreatePoolLight(string name, Transform parent, Vector3 position)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.28f;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 7.5f;
            light.intensity = 0f;
            light.color = new Color(0.35f, 0.85f, 1f);
            light.enabled = false;
            return light;
        }

        static void BuildPlayerRig(
            out ThirdPersonController player,
            out PlayerStats stats,
            out PlayerInteractor interactor,
            out Camera mainCamera,
            out CameraModeController cameraMode)
        {
            GameObject playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            playerGo.layer = LayerMask.NameToLayer("Player") >= 0 ? LayerMask.NameToLayer("Player") : 0;
            playerGo.transform.position = new Vector3(0f, 0.05f, -1.5f);

            CharacterController controller = playerGo.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.32f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.skinWidth = 0.04f;

            stats = playerGo.AddComponent<PlayerStats>();
            player = playerGo.AddComponent<ThirdPersonController>();
            interactor = playerGo.AddComponent<PlayerInteractor>();

            CreateCharacterVisuals(playerGo.transform, new Color(0.93f, 0.82f, 0.76f), new Color(0.2f, 0.16f, 0.18f), new Color(0.32f, 0.5f, 0.82f), new Color(0.95f, 0.95f, 0.98f));
            playerGo.AddComponent<CharacterVisualSwapper>();

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            mainCamera = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            mainCamera.nearClipPlane = 0.08f;
            mainCamera.fieldOfView = 55f;
            cameraMode = camGo.AddComponent<CameraModeController>();
            cameraMode.Configure(playerGo.transform);
        }

        static InteractableNPC BuildNpc(
            string objectName,
            Vector3 position,
            NPCData data,
            OutfitPreset[] outfits,
            int startOutfit,
            Transform player,
            Camera worldCamera)
        {
            GameObject npcGo = new GameObject(objectName);
            npcGo.tag = "Interactable";
            npcGo.layer = LayerMask.NameToLayer("NPC") >= 0 ? LayerMask.NameToLayer("NPC") : 0;
            npcGo.transform.position = position;

            CapsuleCollider capsule = npcGo.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f;
            capsule.radius = 0.35f;
            capsule.center = new Vector3(0f, 0.9f, 0f);

            NavMeshAgent agent = npcGo.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.8f;
            agent.speed = 3.3f;
            agent.acceleration = 12f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 1.5f;

            CharacterVisuals visuals = CreateCharacterVisuals(
                npcGo.transform,
                outfits[startOutfit].bodyColor,
                outfits[startOutfit].hairColor,
                outfits[startOutfit].outfitColor,
                outfits[startOutfit].accentColor);

            NPCOutfitController outfitController = npcGo.AddComponent<NPCOutfitController>();
            outfitController.Configure(visuals.body, visuals.hair, visuals.outfit, visuals.accent, outfits, startOutfit);

            NPCFollowAgent follow = npcGo.AddComponent<NPCFollowAgent>();
            follow.Configure(player, agent, null);

            FloatingMarkerUI marker = BuildMarker(npcGo.transform, data, worldCamera);
            InteractableNPC npc = npcGo.AddComponent<InteractableNPC>();
            npc.Configure(data, visuals.head, marker, follow, outfitController, 2.6f);

            NPCPoseController pose = npcGo.AddComponent<NPCPoseController>();
            pose.Configure(visuals.bodyTransform, visuals.outfitTransform, visuals.head, visuals.hairTransform, visuals.accentTransform, visuals.leftArm, visuals.rightArm);
            npcGo.AddComponent<CharacterVisualSwapper>();
            npcGo.AddComponent<NPCVisualFeedback>();
            return npc;
        }

        static void AttachHypnosisModules(InteractableNPC npc, PlayerStats stats)
        {
            NPCFollowAgent follow = npc.FollowAgent;
            NPCPoseController pose = npc.GetComponent<NPCPoseController>();
            NPCStatusVisuals visuals = BuildStatusVisuals(npc);
            NPCHypnosisState state = npc.gameObject.AddComponent<NPCHypnosisState>();
            state.Configure(follow, pose, visuals, stats);
        }

        static NPCStatusVisuals BuildStatusVisuals(InteractableNPC npc)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "TargetRing";
            ring.transform.SetParent(npc.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            ring.transform.localScale = new Vector3(1.15f, 0.02f, 1.15f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            Renderer ringRenderer = ring.GetComponent<Renderer>();
            ApplyColor(ringRenderer, new Color(0.72f, 0.42f, 1f, 0.9f));
            ringRenderer.enabled = false;

            GameObject iconGo = new GameObject("StatusIcon");
            iconGo.transform.SetParent(npc.transform, false);
            iconGo.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            TextMeshPro icon = iconGo.AddComponent<TextMeshPro>();
            icon.text = "o";
            icon.fontSize = 6f;
            icon.alignment = TextAlignmentOptions.Center;
            icon.color = Color.white;
            RuntimeUiFont.Apply(icon);
            iconGo.SetActive(false);

            Renderer tint = npc.OutfitController != null ? npc.transform.Find("Outfit")?.GetComponent<Renderer>() : null;
            NPCStatusVisuals visuals = npc.gameObject.AddComponent<NPCStatusVisuals>();
            visuals.Configure(ringRenderer, icon, tint);
            return visuals;
        }

        struct CharacterVisuals
        {
            public Renderer body;
            public Renderer hair;
            public Renderer outfit;
            public Renderer accent;
            public Transform head;
            public Transform bodyTransform;
            public Transform outfitTransform;
            public Transform hairTransform;
            public Transform accentTransform;
            public Transform leftArm;
            public Transform rightArm;
        }

        static CharacterVisuals CreateCharacterVisuals(Transform parent, Color body, Color hair, Color outfit, Color accent)
        {
            CharacterVisuals visuals = new CharacterVisuals();
            GameObject bodyGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bodyGo.name = "Body";
            bodyGo.transform.SetParent(parent, false);
            bodyGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            bodyGo.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            Object.DestroyImmediate(bodyGo.GetComponent<Collider>());
            visuals.body = bodyGo.GetComponent<Renderer>();
            visuals.bodyTransform = bodyGo.transform;
            ApplyColor(visuals.body, body);

            GameObject outfitGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            outfitGo.name = "Outfit";
            outfitGo.transform.SetParent(parent, false);
            outfitGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            outfitGo.transform.localScale = new Vector3(0.78f, 0.85f, 0.5f);
            Object.DestroyImmediate(outfitGo.GetComponent<Collider>());
            visuals.outfit = outfitGo.GetComponent<Renderer>();
            visuals.outfitTransform = outfitGo.transform;
            ApplyColor(visuals.outfit, outfit);

            GameObject headGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            headGo.name = "Head";
            headGo.transform.SetParent(parent, false);
            headGo.transform.localPosition = new Vector3(0f, 1.72f, 0f);
            headGo.transform.localScale = Vector3.one * 0.42f;
            Object.DestroyImmediate(headGo.GetComponent<Collider>());
            ApplyColor(headGo.GetComponent<Renderer>(), body);
            visuals.head = headGo.transform;

            GameObject hairGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hairGo.name = "Hair";
            hairGo.transform.SetParent(parent, false);
            hairGo.transform.localPosition = new Vector3(0f, 1.86f, -0.02f);
            hairGo.transform.localScale = new Vector3(0.46f, 0.32f, 0.46f);
            Object.DestroyImmediate(hairGo.GetComponent<Collider>());
            visuals.hair = hairGo.GetComponent<Renderer>();
            visuals.hairTransform = hairGo.transform;
            ApplyColor(visuals.hair, hair);

            GameObject accentGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            accentGo.name = "Accent";
            accentGo.transform.SetParent(parent, false);
            accentGo.transform.localPosition = new Vector3(0f, 1.22f, 0.18f);
            accentGo.transform.localScale = new Vector3(0.5f, 0.12f, 0.18f);
            Object.DestroyImmediate(accentGo.GetComponent<Collider>());
            visuals.accent = accentGo.GetComponent<Renderer>();
            visuals.accentTransform = accentGo.transform;
            ApplyColor(visuals.accent, accent);

            visuals.leftArm = CreateLimb("LeftArm", parent, new Vector3(-0.42f, 1.05f, 0f), body);
            visuals.rightArm = CreateLimb("RightArm", parent, new Vector3(0.42f, 1.05f, 0f), body);
            return visuals;
        }

        static Transform CreateLimb(string name, Transform parent, Vector3 localPosition, Color color)
        {
            GameObject limb = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            limb.name = name;
            limb.transform.SetParent(parent, false);
            limb.transform.localPosition = localPosition;
            limb.transform.localScale = new Vector3(0.16f, 0.28f, 0.16f);
            Object.DestroyImmediate(limb.GetComponent<Collider>());
            ApplyColor(limb.GetComponent<Renderer>(), color);
            return limb.transform;
        }

        static FloatingMarkerUI BuildMarker(Transform npc, NPCData data, Camera worldCamera)
        {
            GameObject markerGo = new GameObject("FloatingMarker");
            markerGo.transform.SetParent(npc, false);
            markerGo.transform.localPosition = new Vector3(0f, 2.25f, 0f);

            Canvas canvas = markerGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = worldCamera;
            RectTransform canvasRect = markerGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(180f, 70f);
            markerGo.transform.localScale = Vector3.one * 0.012f;
            markerGo.AddComponent<CanvasScaler>();

            TMP_Text name = CreateTmp("Name", markerGo.transform, data.displayName, 28, TextAlignmentOptions.Center);
            RectTransform nameRect = name.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0.45f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
            name.color = Color.white;

            GameObject promptRoot = new GameObject("Prompt", typeof(RectTransform));
            promptRoot.transform.SetParent(markerGo.transform, false);
            RectTransform promptRect = promptRoot.GetComponent<RectTransform>();
            promptRect.anchorMin = new Vector2(0.1f, 0f);
            promptRect.anchorMax = new Vector2(0.9f, 0.45f);
            promptRect.offsetMin = Vector2.zero;
            promptRect.offsetMax = Vector2.zero;
            Image promptBg = promptRoot.AddComponent<Image>();
            promptBg.color = new Color(0.08f, 0.1f, 0.16f, 0.82f);
            TMP_Text prompt = CreateTmp("PromptLabel", promptRoot.transform, "[E] " + data.interactionPrompt, 22, TextAlignmentOptions.Center);
            Stretch(prompt.rectTransform);

            FloatingMarkerUI marker = markerGo.AddComponent<FloatingMarkerUI>();
            marker.Configure(markerGo.transform, promptRoot, prompt, name, worldCamera);
            marker.SetDisplayName(data.displayName);
            marker.SetPrompt("[E] " + data.interactionPrompt);
            marker.SetInRange(false);
            return marker;
        }

        static RenderTexture CreateMinimap(Transform player, out Camera minimapCamera)
        {
            string rtPath = UiFolder + "/Minimap.renderTexture";
            RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(rtPath);
            if (rt == null)
            {
                rt = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32);
                rt.name = "MinimapRT";
                AssetDatabase.CreateAsset(rt, rtPath);
            }

            GameObject camGo = new GameObject("MinimapCamera");
            minimapCamera = camGo.AddComponent<Camera>();
            minimapCamera.orthographic = true;
            minimapCamera.orthographicSize = 14f;
            minimapCamera.clearFlags = CameraClearFlags.SolidColor;
            minimapCamera.backgroundColor = new Color(0.08f, 0.12f, 0.16f, 1f);
            minimapCamera.targetTexture = rt;
            minimapCamera.depth = -10;
            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0)
            {
                minimapCamera.cullingMask = ~(1 << uiLayer);
            }

            MinimapFollower follower = camGo.AddComponent<MinimapFollower>();
            follower.Configure(player, 28f);
            camGo.transform.position = player.position + Vector3.up * 28f;
            camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            return rt;
        }

        static Canvas CreateCanvas(Transform parent)
        {
            GameObject canvasGo = new GameObject("HUDCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(parent, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        static DialogueBoxUI BuildDialogueBox(Transform canvas)
        {
            GameObject root = CreateUiPanel("DialogueBox", canvas, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(1180f, 230f), new Color(0.07f, 0.08f, 0.12f, 0.92f));
            Image portraitFrame = CreateUiImage("PortraitFrame", root.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(110f, 8f), new Vector2(150f, 150f), new Color(0.95f, 0.78f, 0.55f, 1f));
            Image portrait = CreateUiImage("Portrait", portraitFrame.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(132f, 132f), Color.white);
            TMP_Text speaker = CreateTmp("Speaker", root.transform, "Speaker", 28, TextAlignmentOptions.Left);
            SetRect(speaker.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(210f, -28f), new Vector2(420f, 36f));
            speaker.color = new Color(1f, 0.86f, 0.55f);
            TMP_Text body = CreateTmp("Body", root.transform, "", 26, TextAlignmentOptions.TopLeft);
            SetRect(body.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            body.rectTransform.offsetMin = new Vector2(210f, 28f);
            body.rectTransform.offsetMax = new Vector2(-28f, -70f);
            TMP_Text hint = CreateTmp("Hint", root.transform, "Space / Click to continue", 18, TextAlignmentOptions.Right);
            SetRect(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-160f, 22f), new Vector2(280f, 28f));
            hint.color = new Color(0.8f, 0.82f, 0.88f);

            GameObject choices = new GameObject("Choices", typeof(RectTransform), typeof(VerticalLayoutGroup));
            choices.transform.SetParent(root.transform, false);
            RectTransform choiceRect = choices.GetComponent<RectTransform>();
            choiceRect.anchorMin = new Vector2(1f, 1f);
            choiceRect.anchorMax = new Vector2(1f, 1f);
            choiceRect.pivot = new Vector2(1f, 0f);
            choiceRect.anchoredPosition = new Vector2(-24f, 12f);
            choiceRect.sizeDelta = new Vector2(440f, 160f);
            VerticalLayoutGroup layout = choices.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            choices.SetActive(false);

            DialogueBoxUI box = root.AddComponent<DialogueBoxUI>();
            box.Configure(root, speaker, body, portrait, portraitFrame, choices.transform, null, hint);
            return box;
        }

        static NPCInteractionMenu BuildInteractionMenu(Transform canvas, PlayerStats stats)
        {
            GameObject root = CreateUiPanel("InteractionMenu", canvas, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-170f, 20f), new Vector2(280f, 360f), new Color(0.08f, 0.1f, 0.16f, 0.92f));
            TMP_Text header = CreateTmp("Header", root.transform, "NPC", 28, TextAlignmentOptions.Center);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(240f, 40f));

            Button follow = CreateMenuButton(root.transform, "Follow Me", new Vector2(0f, 70f), out TMP_Text followLabel);
            Button clothes = CreateMenuButton(root.transform, "Change Clothes", new Vector2(0f, 10f), out _);
            Button treat = CreateMenuButton(root.transform, "Treat / Heal", new Vector2(0f, -50f), out _);
            Button leave = CreateMenuButton(root.transform, "Leave", new Vector2(0f, -110f), out _);

            NPCInteractionMenu menu = root.AddComponent<NPCInteractionMenu>();
            menu.Configure(root, header, follow, clothes, treat, leave, followLabel, stats);
            return menu;
        }

        static HUDController BuildHud(
            Transform canvas,
            PlayerStats stats,
            ObjectiveManager objectives,
            DayNightController dayNight,
            Camera minimapCamera,
            RenderTexture minimapRt)
        {
            GameObject vitals = CreateUiPanel("Vitals", canvas, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(210f, 92f), new Vector2(360f, 140f), new Color(0.07f, 0.08f, 0.12f, 0.8f));
            TMP_Text level = CreateTmp("Level", vitals.transform, "Lv 1", 26, TextAlignmentOptions.Left);
            SetRect(level.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(70f, -24f), new Vector2(120f, 32f));
            Image exp = CreateBar(vitals.transform, "EXP", new Vector2(0f, 28f), new Color(0.95f, 0.82f, 0.35f));
            Image hp = CreateBar(vitals.transform, "HP", new Vector2(0f, -4f), new Color(0.86f, 0.28f, 0.34f));
            Image sta = CreateBar(vitals.transform, "STA", new Vector2(0f, -36f), new Color(0.32f, 0.72f, 0.48f));
            TMP_Text hpLabel = CreateTmp("HPLabel", vitals.transform, "72 / 100", 16, TextAlignmentOptions.Right);
            SetRect(hpLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-70f, -4f), new Vector2(110f, 22f));
            TMP_Text staLabel = CreateTmp("STALabel", vitals.transform, "STA 100", 16, TextAlignmentOptions.Right);
            SetRect(staLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-70f, -36f), new Vector2(110f, 22f));

            GameObject mapPanel = CreateUiPanel("Minimap", canvas, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(92f, 250f), new Vector2(150f, 150f), new Color(0.05f, 0.06f, 0.09f, 0.9f));
            GameObject rawGo = new GameObject("MinimapImage", typeof(RectTransform), typeof(RawImage));
            rawGo.transform.SetParent(mapPanel.transform, false);
            Stretch(rawGo.GetComponent<RectTransform>(), 6f);
            RawImage raw = rawGo.GetComponent<RawImage>();
            raw.texture = minimapRt;

            GameObject hotbar = new GameObject("Hotbar", typeof(RectTransform));
            hotbar.transform.SetParent(canvas, false);
            RectTransform hotbarRect = hotbar.GetComponent<RectTransform>();
            hotbarRect.anchorMin = new Vector2(0f, 1f);
            hotbarRect.anchorMax = new Vector2(0f, 1f);
            hotbarRect.pivot = new Vector2(0f, 1f);
            hotbarRect.anchoredPosition = new Vector2(24f, -24f);
            hotbarRect.sizeDelta = new Vector2(620f, 64f);

            Image[] slots = new Image[10];
            Image[] highlights = new Image[10];
            string[] labels = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" };
            for (int i = 0; i < 10; i++)
            {
                GameObject slot = CreateUiPanel("Slot" + labels[i], hotbar.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f + i * 60f, 0f), new Vector2(54f, 54f), new Color(0.12f, 0.14f, 0.2f, 0.85f));
                slots[i] = slot.GetComponent<Image>();
                Image highlight = CreateUiImage("Highlight", slot.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 58f), new Color(0.95f, 0.78f, 0.35f, 0.95f));
                highlight.enabled = i == 0;
                highlights[i] = highlight;
                highlight.transform.SetAsFirstSibling();
                TMP_Text key = CreateTmp("Key", slot.transform, labels[i], 18, TextAlignmentOptions.BottomRight);
                Stretch(key.rectTransform, 4f);
            }

            GameObject objective = CreateUiPanel("ObjectiveTracker", canvas, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-210f, -90f), new Vector2(380f, 140f), new Color(0.07f, 0.08f, 0.12f, 0.82f));
            Image portrait = CreateUiImage("PortraitSlot", objective.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -42f), new Vector2(64f, 64f), new Color(0.95f, 0.78f, 0.55f, 1f));
            TMP_Text title = CreateTmp("Title", objective.transform, "Resort Welcome", 22, TextAlignmentOptions.Left);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(40f, -28f), new Vector2(-90f, 32f));
            title.rectTransform.offsetMin = new Vector2(84f, -48f);
            title.rectTransform.offsetMax = new Vector2(-12f, -12f);
            TMP_Text body = CreateTmp("Body", objective.transform, "Explore the Resort & talk to an NPC, then return to the Lobby.", 18, TextAlignmentOptions.TopLeft);
            body.rectTransform.anchorMin = new Vector2(0f, 0f);
            body.rectTransform.anchorMax = new Vector2(1f, 1f);
            body.rectTransform.offsetMin = new Vector2(16f, 12f);
            body.rectTransform.offsetMax = new Vector2(-12f, -78f);

            TMP_Text timeLabel = CreateTmp("TimeOfDay", canvas, "Day  [T]", 20, TextAlignmentOptions.Right);
            SetRect(timeLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -180f), new Vector2(200f, 28f));

            HUDController hud = canvas.gameObject.AddComponent<HUDController>();
            hud.Configure(stats, objectives, dayNight, level, hpLabel, staLabel, exp, hp, sta, raw, minimapCamera, minimapRt, title, body, portrait, slots, highlights, timeLabel);
            return hud;
        }

        struct HypnosisUiRefs
        {
            public HypnosisTargeting targeting;
            public AwarenessController awareness;
            public TimeStopController timeStop;
            public SmartphoneHypnosisApp phone;
            public StatusModalUI status;
        }

        static HypnosisUiRefs BuildHypnosisUi(Transform canvas, GameObject systemsRoot, Transform player, Camera worldCamera, PlayerStats stats)
        {
            HypnosisTargeting targeting = systemsRoot.AddComponent<HypnosisTargeting>();
            targeting.Configure(player, worldCamera);

            GameObject awarenessRoot = CreateUiPanel("AwarenessHud", canvas, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(520f, 58f), new Color(0.07f, 0.08f, 0.12f, 0.82f));
            TMP_Text targetLabel = CreateTmp("TargetLabel", awarenessRoot.transform, "No target", 18, TextAlignmentOptions.Center);
            SetRect(targetLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(500f, 24f));
            Image awarenessFill = CreateBar(awarenessRoot.transform, "Awareness", new Vector2(0f, -16f), new Color(0.95f, 0.82f, 0.3f));
            AwarenessController awareness = systemsRoot.AddComponent<AwarenessController>();
            awareness.Configure(targeting, player, awarenessFill, targetLabel, awarenessRoot);

            GameObject tintGo = CreateUiPanel("TimeStopTint", canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.42f, 0.28f, 0.62f, 0.28f));
            RectTransform tintRect = tintGo.GetComponent<RectTransform>();
            tintRect.anchorMin = Vector2.zero;
            tintRect.anchorMax = Vector2.one;
            tintRect.offsetMin = Vector2.zero;
            tintRect.offsetMax = Vector2.zero;
            Image tint = tintGo.GetComponent<Image>();
            tint.raycastTarget = false;
            tintGo.transform.SetAsFirstSibling();

            GameObject timerRoot = CreateUiPanel("TimeStopTimer", canvas, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -210f), new Vector2(240f, 40f), new Color(0.18f, 0.1f, 0.28f, 0.9f));
            TMP_Text timerLabel = CreateTmp("Timer", timerRoot.transform, "TIME STOP  15s", 20, TextAlignmentOptions.Center);
            Stretch(timerLabel.rectTransform);

            TimeStopController timeStop = systemsRoot.AddComponent<TimeStopController>();
            timeStop.Configure(tint, timerLabel, timerRoot, 15f);

            GameObject phoneRoot = CreateUiPanel("SmartphoneApp", canvas, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-190f, -20f), new Vector2(320f, 520f), new Color(0.08f, 0.07f, 0.12f, 0.94f));
            TMP_Text phoneTitle = CreateTmp("PhoneTitle", phoneRoot.transform, "Resort Link", 24, TextAlignmentOptions.Center);
            SetRect(phoneTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(280f, 32f));

            GameObject spiralGo = new GameObject("Spiral", typeof(RectTransform), typeof(Image));
            spiralGo.transform.SetParent(phoneRoot.transform, false);
            RectTransform spiralRect = spiralGo.GetComponent<RectTransform>();
            spiralRect.anchorMin = new Vector2(0.5f, 1f);
            spiralRect.anchorMax = new Vector2(0.5f, 1f);
            spiralRect.anchoredPosition = new Vector2(0f, -150f);
            spiralRect.sizeDelta = new Vector2(180f, 180f);
            Image spiralImage = spiralGo.GetComponent<Image>();
            SpiralGraphic.Apply(spiralImage);

            TMP_Text phoneStatus = CreateTmp("PhoneStatus", phoneRoot.transform, "Aim at a guest.", 18, TextAlignmentOptions.Center);
            SetRect(phoneStatus.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -255f), new Vector2(280f, 28f));

            Button hypnotize = CreateMenuButton(phoneRoot.transform, "Hypnotize (Trance)", new Vector2(0f, -40f), out _);
            Button timeStopBtn = CreateMenuButton(phoneRoot.transform, "Time Stop", new Vector2(0f, -98f), out _);
            Button sleep = CreateMenuButton(phoneRoot.transform, "Calm / Sleep", new Vector2(0f, -156f), out _);
            Button release = CreateMenuButton(phoneRoot.transform, "Release", new Vector2(0f, -214f), out _);

            GameObject hudPhone = CreateUiPanel("PhoneHudButton", canvas, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-90f, 48f), new Vector2(140f, 44f), new Color(0.28f, 0.16f, 0.42f, 0.92f));
            Button hudToggle = hudPhone.AddComponent<Button>();
            TMP_Text hudPhoneLabel = CreateTmp("Label", hudPhone.transform, "Phone [H]", 18, TextAlignmentOptions.Center);
            Stretch(hudPhoneLabel.rectTransform);

            SmartphoneHypnosisApp phone = systemsRoot.AddComponent<SmartphoneHypnosisApp>();
            phone.Configure(phoneRoot, spiralRect, phoneStatus, hypnotize, timeStopBtn, sleep, release, hudToggle, targeting, awareness, timeStop);

            GameObject statusRoot = CreateUiPanel("StatusModal", canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 360f), new Color(0.07f, 0.08f, 0.12f, 0.94f));
            TMP_Text statusTitle = CreateTmp("StatusTitle", statusRoot.transform, "STATUS", 28, TextAlignmentOptions.Center);
            SetRect(statusTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(500f, 36f));
            TMP_Text statusBody = CreateTmp("StatusBody", statusRoot.transform, "", 20, TextAlignmentOptions.TopLeft);
            statusBody.rectTransform.anchorMin = new Vector2(0f, 0f);
            statusBody.rectTransform.anchorMax = new Vector2(1f, 1f);
            statusBody.rectTransform.offsetMin = new Vector2(28f, 24f);
            statusBody.rectTransform.offsetMax = new Vector2(-28f, -64f);
            StatusModalUI status = systemsRoot.AddComponent<StatusModalUI>();
            status.Configure(statusRoot, statusBody, stats);

            HypnosisUiRefs refs = new HypnosisUiRefs();
            refs.targeting = targeting;
            refs.awareness = awareness;
            refs.timeStop = timeStop;
            refs.phone = phone;
            refs.status = status;
            return refs;
        }

        static NPCCommandMenu BuildCommandMenu(Transform canvas, PlayerStats stats)
        {
            GameObject root = CreateUiPanel("CommandMenu", canvas, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(170f, 10f), new Vector2(280f, 400f), new Color(0.1f, 0.08f, 0.16f, 0.94f));
            TMP_Text header = CreateTmp("Header", root.transform, "Guest", 26, TextAlignmentOptions.Center);
            SetRect(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(240f, 36f));
            Button follow = CreateMenuButton(root.transform, "Follow Me", new Vector2(0f, 90f), out TMP_Text followLabel);
            Button pose = CreateMenuButton(root.transform, "Set Pose", new Vector2(0f, 32f), out TMP_Text poseLabel);
            Button outfit = CreateMenuButton(root.transform, "Change Outfit", new Vector2(0f, -26f), out _);
            Button treat = CreateMenuButton(root.transform, "Treat / Heal", new Vector2(0f, -84f), out _);
            Button release = CreateMenuButton(root.transform, "Release", new Vector2(0f, -142f), out _);
            NPCCommandMenu menu = root.AddComponent<NPCCommandMenu>();
            menu.Configure(root, header, follow, pose, outfit, treat, release, followLabel, poseLabel, stats);
            return menu;
        }

        static void CreateEventSystem()
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        static GameObject CreateBox(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static Material CreateLitMaterial(string path, Color color, bool transparent)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("GameTrial/ResortToonLit");
            if (transparent || shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }

            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = 3000;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void ApplyColor(Renderer renderer, Color color)
        {
            Material mat = new Material(Shader.Find("GameTrial/ResortToonLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }

            mat.color = color;
            renderer.sharedMaterial = mat;
        }

        static DialogueSequence CreateDialogue(string path, string id, DialogueLine[] lines)
        {
            DialogueSequence sequence = LoadOrCreate<DialogueSequence>(path);
            sequence.sequenceId = id;
            sequence.lines = lines;
            EditorUtility.SetDirty(sequence);
            return sequence;
        }

        static DialogueLine Line(string speaker, string text, DialogueMood mood, Color tint)
        {
            return new DialogueLine
            {
                speakerName = speaker,
                text = text,
                mood = mood,
                portraitTint = tint
            };
        }

        static OutfitPreset CreateOutfit(string path, string presetName, Color body, Color hair, Color outfit, Color accent)
        {
            OutfitPreset preset = LoadOrCreate<OutfitPreset>(path);
            preset.presetName = presetName;
            preset.bodyColor = body;
            preset.hairColor = hair;
            preset.outfitColor = outfit;
            preset.accentColor = accent;
            EditorUtility.SetDirty(preset);
            return preset;
        }

        static NPCData CreateNpcData(
            string path,
            string displayName,
            Color portrait,
            DialogueSequence greeting,
            DialogueSequence heal,
            DialogueSequence follow,
            DialogueSequence stay,
            DialogueSequence outfit)
        {
            NPCData data = LoadOrCreate<NPCData>(path);
            data.displayName = displayName;
            data.portraitColor = portrait;
            data.defaultDialogue = greeting;
            data.healDialogue = heal;
            data.followDialogue = follow;
            data.stayDialogue = stay;
            data.outfitDialogue = outfit;
            data.interactionPrompt = "Talk";
            data.canFollow = true;
            data.canChangeClothes = true;
            data.canTreat = true;
            EditorUtility.SetDirty(data);
            return data;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                string dir = Path.GetDirectoryName(path)?.Replace("\\", "/");
                if (!string.IsNullOrEmpty(dir) && !AssetDatabase.IsValidFolder(dir))
                {
                    Directory.CreateDirectory(dir);
                    AssetDatabase.Refresh();
                }

                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        static GameObject CreateUiPanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchored, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchored;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return go;
        }

        static Image CreateUiImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchored, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchored;
            rect.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        static Image CreateBar(Transform parent, string name, Vector2 anchored, Color color)
        {
            GameObject bg = CreateUiPanel(name + "Bg", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchored, new Vector2(250f, 16f), new Color(0.15f, 0.16f, 0.2f, 1f));
            Image fill = CreateUiImage(name + "Fill", bg.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(125f, 0f), new Vector2(250f, 16f), color);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 1f;
            RectTransform fillRect = fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fillRect.pivot = new Vector2(0f, 0.5f);
            return fill;
        }

        static Button CreateMenuButton(Transform parent, string label, Vector2 anchored, out TMP_Text text)
        {
            GameObject go = CreateUiPanel(label, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchored, new Vector2(230f, 48f), new Color(0.16f, 0.2f, 0.3f, 0.95f));
            Button button = go.AddComponent<Button>();
            text = CreateTmp("Label", go.transform, label, 22, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            return button;
        }

        static TMP_Text CreateTmp(string name, Transform parent, string content, float size, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            RuntimeUiFont.Apply(tmp);
            return tmp;
        }

        static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchored, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchored;
            rect.sizeDelta = size;
        }

        static void SetRef(Object target, string field, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogError("Missing serialized field '" + field + "' on " + target.GetType().Name);
            }
        }

        static void SetRefArray(Object target, string field, Object[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError("Missing serialized array '" + field + "' on " + target.GetType().Name);
                return;
            }

            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddSceneToBuildSettings(string scenePath)
        {
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i].path == scenePath)
                {
                    existing[i].enabled = true;
                    EditorBuildSettings.scenes = existing;
                    return;
                }
            }

            EditorBuildSettingsScene[] next = new EditorBuildSettingsScene[existing.Length + 1];
            for (int i = 0; i < existing.Length; i++)
            {
                next[i] = existing[i];
            }

            next[existing.Length] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = next;
        }
    }
}
