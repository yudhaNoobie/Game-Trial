using GameTrial.Dialogue;
using UnityEngine;

namespace GameTrial.NPC
{
    [CreateAssetMenu(menuName = "GameTrial/NPC Data", fileName = "NPCData")]
    public sealed class NPCData : ScriptableObject
    {
        public string displayName = "Resort Guest";
        public Color portraitColor = new Color(0.95f, 0.72f, 0.78f, 1f);
        public Sprite portraitSprite;
        public DialogueSequence defaultDialogue;
        public DialogueSequence healDialogue;
        public DialogueSequence followDialogue;
        public DialogueSequence stayDialogue;
        public DialogueSequence outfitDialogue;
        [TextArea] public string interactionPrompt = "Talk";
        public bool canFollow = true;
        public bool canChangeClothes = true;
        public bool canTreat = true;
    }
}
