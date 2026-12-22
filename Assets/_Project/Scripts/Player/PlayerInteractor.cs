using GameTrial.Core;
using GameTrial.NPC;
using UnityEngine;

namespace GameTrial.Player
{
    /// <summary>
    /// Finds the nearest interactable NPC and starts a conversation on interact.
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] float scanRadius = 8f;
        [SerializeField] LayerMask npcMask = ~0;

        readonly Collider[] _hits = new Collider[24];
        InteractableNPC _focused;
        bool _interactionEnabled = true;

        public InteractableNPC FocusedNpc => _focused;

        public void SetInteractionEnabled(bool enabled)
        {
            _interactionEnabled = enabled;
            if (!enabled)
            {
                SetFocused(null);
            }
        }

        void Update()
        {
            if (!_interactionEnabled)
            {
                return;
            }

            InteractableNPC nearest = FindNearest();
            SetFocused(nearest);

            if (_focused != null && GameInput.Instance != null && GameInput.Instance.InteractPressed)
            {
                GameInput.Instance.ConsumeInteract();
                if (GameSession.Instance != null)
                {
                    GameSession.Instance.BeginNpcConversation(_focused);
                }
            }
        }

        InteractableNPC FindNearest()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, scanRadius, _hits, npcMask, QueryTriggerInteraction.Collide);
            InteractableNPC best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider hit = _hits[i];
                if (hit == null)
                {
                    continue;
                }

                InteractableNPC npc = hit.GetComponentInParent<InteractableNPC>();
                if (npc == null || !npc.isActiveAndEnabled)
                {
                    continue;
                }

                float dist = Vector3.Distance(transform.position, npc.transform.position);
                if (dist <= npc.InteractionRadius && dist < bestDist)
                {
                    best = npc;
                    bestDist = dist;
                }
            }

            return best;
        }

        void SetFocused(InteractableNPC npc)
        {
            if (_focused == npc)
            {
                if (_focused != null)
                {
                    _focused.SetPlayerInRange(true);
                }

                return;
            }

            if (_focused != null)
            {
                _focused.SetPlayerInRange(false);
            }

            _focused = npc;
            if (_focused != null)
            {
                _focused.SetPlayerInRange(true);
            }
        }
    }
}
