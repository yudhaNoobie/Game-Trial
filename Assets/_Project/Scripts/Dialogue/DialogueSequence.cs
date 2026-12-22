using System;
using UnityEngine;

namespace GameTrial.Dialogue
{
    public enum DialogueMood
    {
        Neutral = 0,
        Happy = 1,
        Shy = 2,
        Concerned = 3,
        Playful = 4
    }

    [Serializable]
    public sealed class DialogueChoice
    {
        public string label = "Continue";
        public int nextLineIndex = -1;
    }

    [Serializable]
    public sealed class DialogueLine
    {
        public string speakerName = "NPC";
        [TextArea(2, 5)] public string text = "";
        public Sprite portrait;
        public Color portraitTint = Color.white;
        public DialogueMood mood = DialogueMood.Neutral;
        public DialogueChoice[] choices;
    }

    [CreateAssetMenu(menuName = "GameTrial/Dialogue Sequence", fileName = "DialogueSequence")]
    public sealed class DialogueSequence : ScriptableObject
    {
        public string sequenceId = "dialogue";
        public DialogueLine[] lines;
    }
}
