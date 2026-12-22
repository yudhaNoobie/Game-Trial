using System.Collections.Generic;
using System.IO;
using GameTrial.Characters;
using GameTrial.NPC;
using GameTrial.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameTrial.Editor
{
    /// <summary>
    /// Assigns imported VRoid / VRM prefabs to the protagonist and resort NPCs.
    /// </summary>
    public sealed class VrmCharacterBinderWindow : EditorWindow
    {
        const string ScenePath = "Assets/_Project/Scenes/ResortVerticalSlice.unity";
        const string ProtagonistFolder = "Assets/_Project/Characters/Protagonist";
        const string NpcFolder = "Assets/_Project/Characters/NPCs";

        GameObject _protagonist;
        GameObject _npcMira;
        GameObject _npcSora;
        bool _convertMaterials = true;
        bool _preferLilToon = true;
        Vector2 _scroll;
        string _status = "Drop .vrm files into Assets/_Project/Characters/, then auto-detect.";

        [MenuItem("GameTrial/Assign VRoid (.vrm) Characters")]
        public static void Open()
        {
            VrmCharacterBinderWindow window = GetWindow<VrmCharacterBinderWindow>("VRoid Characters");
            window.minSize = new Vector2(460f, 420f);
            window.AutoDetect();
            window.Show();
        }

        void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.LabelField("VRoid / VRM Character Binder", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Export VRM 1.0 from VRoid Studio, drop files into Assets/_Project/Characters/, then assign them here. UniVRM imports .vrm as Humanoid prefabs. This tool never requires UniVRM types at compile time.",
                MessageType.Info);

            EditorGUILayout.Space();
            _protagonist = (GameObject)EditorGUILayout.ObjectField("Protagonist", _protagonist, typeof(GameObject), false);
            _npcMira = (GameObject)EditorGUILayout.ObjectField("NPC Mira", _npcMira, typeof(GameObject), false);
            _npcSora = (GameObject)EditorGUILayout.ObjectField("NPC Sora", _npcSora, typeof(GameObject), false);

            EditorGUILayout.Space();
            _convertMaterials = EditorGUILayout.Toggle("Convert materials", _convertMaterials);
            using (new EditorGUI.DisabledScope(!_convertMaterials))
            {
                _preferLilToon = EditorGUILayout.Toggle("Prefer lilToon shader", _preferLilToon);
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Auto-detect imported VRM / FBX"))
            {
                AutoDetect();
            }

            if (GUILayout.Button("Assign to Vertical Slice Scene"))
            {
                AssignToScene();
            }

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(_status, MessageType.None);
            EditorGUILayout.EndScrollView();
        }

        void AutoDetect()
        {
            List<GameObject> protagonists = FindCharacterPrefabs(ProtagonistFolder);
            List<GameObject> npcs = FindCharacterPrefabs(NpcFolder);

            if (_protagonist == null && protagonists.Count > 0)
            {
                _protagonist = protagonists[0];
            }

            if (_npcMira == null && npcs.Count > 0)
            {
                _npcMira = npcs[0];
            }

            if (_npcSora == null && npcs.Count > 1)
            {
                _npcSora = npcs[1];
            }
            else if (_npcSora == null && npcs.Count == 1 && _npcMira != npcs[0])
            {
                _npcSora = npcs[0];
            }

            _status = "Detected " + protagonists.Count + " protagonist prefab(s) and " + npcs.Count + " NPC prefab(s).";
        }

        void AssignToScene()
        {
            if (!File.Exists(ScenePath))
            {
                _status = "Build the vertical slice first: GameTrial > Build Vertical Slice Scene.";
                EditorUtility.DisplayDialog("Scene missing", _status, "OK");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int assigned = 0;
            assigned += AssignToNamedObject("Player", _protagonist, false);
            assigned += AssignToNamedObject("NPC_Mira", _npcMira, true);
            assigned += AssignToNamedObject("NPC_Sora", _npcSora, true);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            _status = "Assigned " + assigned + " character prefab(s) into ResortVerticalSlice.";
            EditorUtility.DisplayDialog("VRoid assignment complete", _status + "\nPress Play to preview.", "OK");
        }

        int AssignToNamedObject(string objectName, GameObject prefab, bool npc)
        {
            if (prefab == null)
            {
                return 0;
            }

            GameObject target = GameObject.Find(objectName);
            if (target == null)
            {
                Debug.LogWarning("Could not find " + objectName + " in the open scene.");
                return 0;
            }

            CharacterVisualSwapper swapper = target.GetComponent<CharacterVisualSwapper>();
            if (swapper == null)
            {
                swapper = target.AddComponent<CharacterVisualSwapper>();
            }

            swapper.Configure(prefab);
            swapper.Apply();

            if (_convertMaterials && swapper.Instance != null)
            {
                VrmMaterialUtility.ConvertHierarchy(swapper.Instance, _preferLilToon);
            }

            if (npc && target.GetComponent<NPCVisualFeedback>() == null)
            {
                target.AddComponent<NPCVisualFeedback>();
            }

            if (!npc && target.GetComponent<ThirdPersonController>() == null)
            {
                Debug.LogWarning(objectName + " is missing ThirdPersonController.");
            }

            if (npc && target.GetComponent<InteractableNPC>() == null)
            {
                Debug.LogWarning(objectName + " is missing InteractableNPC.");
            }

            EditorUtility.SetDirty(target);
            return 1;
        }

        static List<GameObject> FindCharacterPrefabs(string folder)
        {
            List<GameObject> results = new List<GameObject>();
            if (!AssetDatabase.IsValidFolder(folder))
            {
                return results;
            }

            string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path))
                {
                    continue;
                }

                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext != ".vrm" && ext != ".fbx" && ext != ".prefab")
                {
                    continue;
                }

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null && !results.Contains(prefab))
                {
                    results.Add(prefab);
                }
            }

            results.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return results;
        }
    }
}
