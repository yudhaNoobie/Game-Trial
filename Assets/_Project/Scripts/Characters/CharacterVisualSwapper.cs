using GameTrial.Hypnosis;
using GameTrial.NPC;
using GameTrial.Player;
using UnityEngine;

namespace GameTrial.Characters
{
    /// <summary>
    /// Instantiates a Humanoid VRM/FBX prefab under the player or NPC, hides greybox
    /// placeholders, aligns feet to Y=0, and binds Animator / renderers.
    /// Uses only standard Unity Animator and Renderer APIs so the project compiles
    /// even before UniVRM finishes installing.
    /// </summary>
    public sealed class CharacterVisualSwapper : MonoBehaviour
    {
        static readonly string[] GreyboxNames =
        {
            "Body", "Outfit", "Head", "Hair", "Accent", "LeftArm", "RightArm"
        };

        [SerializeField] GameObject characterPrefab;
        [SerializeField] bool hideGreybox = true;
        [SerializeField] bool alignFeetToGround = true;
        [SerializeField] Vector3 localEuler;
        [SerializeField] float extraGroundOffset;

        GameObject _instance;
        Animator _animator;
        SkinnedMeshRenderer[] _skinnedMeshes;

        public GameObject CharacterPrefab => characterPrefab;
        public GameObject Instance => _instance;
        public Animator BoundAnimator => _animator;
        public SkinnedMeshRenderer[] SkinnedMeshes => _skinnedMeshes;
        public bool HasCharacter => _instance != null;

        public void Configure(GameObject prefab)
        {
            characterPrefab = prefab;
        }

        void Start()
        {
            if (characterPrefab != null && _instance == null)
            {
                Apply();
            }
        }

        public bool Apply()
        {
            if (characterPrefab == null)
            {
                return false;
            }

            ClearInstance();
            _instance = Instantiate(characterPrefab, transform);
            _instance.name = characterPrefab.name + "_Visual";
            _instance.transform.localPosition = Vector3.zero;
            _instance.transform.localRotation = Quaternion.Euler(localEuler);
            _instance.transform.localScale = Vector3.one;

            DisableImportedColliders(_instance);
            if (alignFeetToGround)
            {
                AlignFeetToGround(_instance);
            }

            if (hideGreybox)
            {
                SetGreyboxVisible(false);
            }

            BindAnimatorAndMeshes();
            BindGameplayHooks();
            return true;
        }

        public void ClearInstance()
        {
            if (_instance != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_instance);
                }
                else
                {
                    DestroyImmediate(_instance);
                }
            }

            _instance = null;
            _animator = null;
            _skinnedMeshes = null;
        }

        public void SetGreyboxVisible(bool visible)
        {
            for (int i = 0; i < GreyboxNames.Length; i++)
            {
                Transform child = transform.Find(GreyboxNames[i]);
                if (child != null)
                {
                    child.gameObject.SetActive(visible);
                }
            }
        }

        void BindAnimatorAndMeshes()
        {
            _animator = _instance.GetComponentInChildren<Animator>();
            if (_animator != null)
            {
                _animator.applyRootMotion = false;
                _animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            }

            _skinnedMeshes = _instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        }

        void BindGameplayHooks()
        {
            ThirdPersonController player = GetComponent<ThirdPersonController>();
            if (player != null && _animator != null)
            {
                player.BindAnimator(_animator);
            }

            NPCFollowAgent follow = GetComponent<NPCFollowAgent>();
            if (follow != null && _animator != null)
            {
                follow.BindAnimator(_animator);
            }

            Renderer body;
            Renderer hair;
            Renderer outfit;
            Renderer accent;
            ClassifyRenderers(out body, out hair, out outfit, out accent);

            NPCOutfitController outfits = GetComponent<NPCOutfitController>();
            if (outfits != null)
            {
                outfits.BindCharacterRenderers(body, hair, outfit, accent, true);
            }

            NPCPoseController pose = GetComponent<NPCPoseController>();
            if (pose != null && _animator != null)
            {
                pose.BindHumanoid(_animator);
            }

            NPCVisualFeedback feedback = GetComponent<NPCVisualFeedback>();
            if (feedback == null && GetComponent<InteractableNPC>() != null)
            {
                feedback = gameObject.AddComponent<NPCVisualFeedback>();
            }

            if (feedback != null)
            {
                feedback.BindSkinnedMeshes(_skinnedMeshes, outfit != null ? outfit : body);
            }
        }

        void ClassifyRenderers(out Renderer body, out Renderer hair, out Renderer outfit, out Renderer accent)
        {
            body = null;
            hair = null;
            outfit = null;
            accent = null;
            if (_skinnedMeshes == null)
            {
                return;
            }

            for (int i = 0; i < _skinnedMeshes.Length; i++)
            {
                SkinnedMeshRenderer renderer = _skinnedMeshes[i];
                string name = renderer.name.ToLowerInvariant();
                if (hair == null && (name.Contains("hair") || name.Contains("kami")))
                {
                    hair = renderer;
                }
                else if (outfit == null && (name.Contains("cloth") || name.Contains("wear") || name.Contains("outfit") || name.Contains("shirt") || name.Contains("dress") || name.Contains("jacket")))
                {
                    outfit = renderer;
                }
                else if (accent == null && (name.Contains("acc") || name.Contains("hat") || name.Contains("hijab") || name.Contains("ribbon")))
                {
                    accent = renderer;
                }
                else if (body == null && (name.Contains("body") || name.Contains("face") || name.Contains("skin")))
                {
                    body = renderer;
                }
            }

            if (body == null && _skinnedMeshes.Length > 0)
            {
                body = _skinnedMeshes[0];
            }

            if (outfit == null)
            {
                outfit = body;
            }

            if (hair == null)
            {
                hair = body;
            }

            if (accent == null)
            {
                accent = outfit;
            }
        }

        void AlignFeetToGround(GameObject visual)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            float delta = transform.position.y - bounds.min.y + extraGroundOffset;
            visual.transform.position += new Vector3(0f, delta, 0f);
        }

        static void DisableImportedColliders(GameObject visual)
        {
            Collider[] colliders = visual.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }
        }
    }
}
