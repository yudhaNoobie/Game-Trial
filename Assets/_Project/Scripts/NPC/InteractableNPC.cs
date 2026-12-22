using GameTrial.Dialogue;
using GameTrial.Quest;
using UnityEngine;

namespace GameTrial.NPC
{
    /// <summary>
    /// Scene NPC that owns data, marker, follow, and outfit modules.
    /// </summary>
    public sealed class InteractableNPC : MonoBehaviour
    {
        [SerializeField] NPCData data;
        [SerializeField] Transform conversationFocus;
        [SerializeField] FloatingMarkerUI marker;
        [SerializeField] NPCFollowAgent followAgent;
        [SerializeField] NPCOutfitController outfitController;
        [SerializeField] float interactionRadius = 2.6f;
        [SerializeField] bool countsTowardTalkObjective = true;

        bool _playerInRange;

        public NPCData Data => data;
        public float InteractionRadius => interactionRadius;
        public Transform ConversationFocus => conversationFocus != null ? conversationFocus : transform;
        public NPCFollowAgent FollowAgent => followAgent;
        public NPCOutfitController OutfitController => outfitController;
        public string DisplayName => data != null ? data.displayName : name;

        public void Configure(
            NPCData npcData,
            Transform focus,
            FloatingMarkerUI markerUi,
            NPCFollowAgent follow,
            NPCOutfitController outfits,
            float radius)
        {
            data = npcData;
            conversationFocus = focus;
            marker = markerUi;
            followAgent = follow;
            outfitController = outfits;
            interactionRadius = radius;
            ApplyMarkerCopy();
        }

        void Awake()
        {
            if (conversationFocus == null)
            {
                conversationFocus = transform;
            }

            if (marker == null)
            {
                marker = GetComponentInChildren<FloatingMarkerUI>();
            }

            if (followAgent == null)
            {
                followAgent = GetComponent<NPCFollowAgent>();
            }

            if (outfitController == null)
            {
                outfitController = GetComponent<NPCOutfitController>();
            }

            ApplyMarkerCopy();
        }

        public void SetPlayerInRange(bool inRange)
        {
            _playerInRange = inRange;
            if (marker != null)
            {
                marker.SetInRange(inRange);
            }
        }

        public DialogueSequence ResolveGreeting()
        {
            return data != null ? data.defaultDialogue : null;
        }

        public void NotifyConversationStarted()
        {
            if (marker != null)
            {
                marker.SetInRange(false);
            }

            if (countsTowardTalkObjective && ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.NotifyTalkedToNpc(this);
            }
        }

        public void NotifyConversationEnded()
        {
            if (marker != null)
            {
                marker.SetInRange(_playerInRange);
            }
        }

        void ApplyMarkerCopy()
        {
            if (marker == null || data == null)
            {
                return;
            }

            marker.SetDisplayName(data.displayName);
            marker.SetPrompt(string.IsNullOrEmpty(data.interactionPrompt) ? "Talk" : data.interactionPrompt);
        }
    }
}
