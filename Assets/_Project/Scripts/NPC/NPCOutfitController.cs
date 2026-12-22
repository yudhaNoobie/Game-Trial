using UnityEngine;

namespace GameTrial.NPC
{
    /// <summary>
    /// Swaps modular outfit colors/materials. Works on greybox primitives and
    /// later on authored character meshes that expose the same renderer slots.
    /// </summary>
    public sealed class NPCOutfitController : MonoBehaviour
    {
        [SerializeField] Renderer bodyRenderer;
        [SerializeField] Renderer hairRenderer;
        [SerializeField] Renderer outfitRenderer;
        [SerializeField] Renderer accentRenderer;
        [SerializeField] OutfitPreset[] presets;
        [SerializeField] int currentIndex;
        [SerializeField] bool preserveAuthoredMaterials;

        public int CurrentIndex => currentIndex;
        public OutfitPreset CurrentPreset => HasPresets ? presets[Mathf.Clamp(currentIndex, 0, presets.Length - 1)] : null;
        public bool HasPresets => presets != null && presets.Length > 0;

        public void Configure(Renderer body, Renderer hair, Renderer outfit, Renderer accent, OutfitPreset[] outfitPresets, int startIndex)
        {
            bodyRenderer = body;
            hairRenderer = hair;
            outfitRenderer = outfit;
            accentRenderer = accent;
            presets = outfitPresets;
            currentIndex = startIndex;
            ApplyCurrent();
        }

        public void BindCharacterRenderers(Renderer body, Renderer hair, Renderer outfit, Renderer accent, bool preserveMaterials)
        {
            bodyRenderer = body;
            hairRenderer = hair;
            outfitRenderer = outfit;
            accentRenderer = accent;
            preserveAuthoredMaterials = preserveMaterials;
            if (!preserveAuthoredMaterials)
            {
                ApplyCurrent();
            }
        }

        void Start()
        {
            ApplyCurrent();
        }

        public OutfitPreset CycleNext()
        {
            if (!HasPresets)
            {
                return null;
            }

            currentIndex = (currentIndex + 1) % presets.Length;
            ApplyCurrent();
            return CurrentPreset;
        }

        public void ApplyPreset(OutfitPreset preset)
        {
            if (preset == null)
            {
                return;
            }

            if (preserveAuthoredMaterials)
            {
                ApplyTintOnly(outfitRenderer, preset.outfitColor);
                ApplyTintOnly(accentRenderer, preset.accentColor);
                return;
            }

            ApplySlot(bodyRenderer, preset.bodyMaterial, preset.bodyColor);
            ApplySlot(hairRenderer, preset.hairMaterial, preset.hairColor);
            ApplySlot(outfitRenderer, preset.outfitMaterial, preset.outfitColor);
            ApplySlot(accentRenderer, preset.accentMaterial, preset.accentColor);
        }

        public void ApplyCurrent()
        {
            if (HasPresets)
            {
                ApplyPreset(CurrentPreset);
            }
        }

        static void ApplyTintOnly(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            Material[] materials = renderer.materials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material instance = materials[i];
                if (instance == null)
                {
                    continue;
                }

                if (instance.HasProperty("_BaseColor"))
                {
                    Color current = instance.GetColor("_BaseColor");
                    instance.SetColor("_BaseColor", Color.Lerp(current, color, 0.18f));
                }
                else if (instance.HasProperty("_Color"))
                {
                    Color current = instance.GetColor("_Color");
                    instance.SetColor("_Color", Color.Lerp(current, color, 0.18f));
                }
                else if (instance.HasProperty("_ShadeColor"))
                {
                    instance.SetColor("_ShadeColor", Color.Lerp(Color.white, color, 0.25f));
                }
            }
        }

        static void ApplySlot(Renderer renderer, Material material, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            Material instance = renderer.material;
            if (instance.HasProperty("_BaseColor"))
            {
                instance.SetColor("_BaseColor", color);
            }

            if (instance.HasProperty("_Color"))
            {
                instance.SetColor("_Color", color);
            }
        }
    }
}
