using UnityEngine;

namespace GameTrial.NPC
{
    [CreateAssetMenu(menuName = "GameTrial/Outfit Preset", fileName = "OutfitPreset")]
    public sealed class OutfitPreset : ScriptableObject
    {
        public string presetName = "Casual";
        public Color bodyColor = new Color(0.93f, 0.84f, 0.78f, 1f);
        public Color hairColor = new Color(0.18f, 0.14f, 0.16f, 1f);
        public Color outfitColor = new Color(0.35f, 0.55f, 0.85f, 1f);
        public Color accentColor = new Color(0.95f, 0.95f, 0.98f, 1f);
        public Material bodyMaterial;
        public Material hairMaterial;
        public Material outfitMaterial;
        public Material accentMaterial;
    }
}
