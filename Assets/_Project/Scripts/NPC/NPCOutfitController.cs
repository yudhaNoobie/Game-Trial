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
