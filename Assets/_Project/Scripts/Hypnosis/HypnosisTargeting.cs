using GameTrial.NPC;
using UnityEngine;

namespace GameTrial.Hypnosis
{
    /// <summary>
    /// Soft-lock targeting from player proximity and camera line of sight.
    /// </summary>
    public sealed class HypnosisTargeting : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField] Camera worldCamera;
        [SerializeField] float maxRange = 9f;
        [SerializeField] float viewDotThreshold = 0.35f;
        [SerializeField] LayerMask losMask = ~0;

        InteractableNPC _current;
        NPCStatusVisuals _currentVisuals;

        public InteractableNPC CurrentNpc => _current;
        public NPCHypnosisState CurrentState => _current != null ? _current.GetComponent<NPCHypnosisState>() : null;

        public void Configure(Transform playerTransform, Camera camera)
        {
            player = playerTransform;
            worldCamera = camera;
        }

        void Update()
        {
            InteractableNPC next = FindBestTarget();
            if (next == _current)
            {
                return;
            }

            if (_currentVisuals != null)
            {
                _currentVisuals.SetTargeted(false);
            }

            _current = next;
            _currentVisuals = _current != null ? _current.GetComponent<NPCStatusVisuals>() : null;
            if (_currentVisuals != null)
            {
                _currentVisuals.SetTargeted(true);
            }
        }

        InteractableNPC FindBestTarget()
        {
            if (player == null)
            {
                return null;
            }

            Camera cam = worldCamera != null ? worldCamera : Camera.main;
            InteractableNPC[] npcs = FindObjectsByType<InteractableNPC>(FindObjectsSortMode.None);
            InteractableNPC best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < npcs.Length; i++)
            {
                InteractableNPC npc = npcs[i];
                if (npc == null)
                {
                    continue;
                }

                Vector3 toNpc = npc.transform.position - player.position;
                float dist = toNpc.magnitude;
                if (dist > maxRange || dist < 0.05f)
                {
                    continue;
                }

                if (cam != null)
                {
                    Vector3 viewport = cam.WorldToViewportPoint(npc.ConversationFocus.position);
                    if (viewport.z <= 0f || viewport.x < 0.05f || viewport.x > 0.95f || viewport.y < 0.05f || viewport.y > 0.95f)
                    {
                        continue;
                    }

                    Vector3 camToNpc = (npc.ConversationFocus.position - cam.transform.position).normalized;
                    if (Vector3.Dot(cam.transform.forward, camToNpc) < viewDotThreshold)
                    {
                        continue;
                    }
                }

                if (!HasLineOfSight(npc))
                {
                    continue;
                }

                if (dist < bestScore)
                {
                    bestScore = dist;
                    best = npc;
                }
            }

            return best;
        }

        bool HasLineOfSight(InteractableNPC npc)
        {
            Vector3 origin = player.position + Vector3.up * 1.5f;
            Vector3 target = npc.ConversationFocus.position;
            Vector3 delta = target - origin;
            float dist = delta.magnitude;
            if (dist <= 0.01f)
            {
                return true;
            }

            if (Physics.Raycast(origin, delta / dist, out RaycastHit hit, dist, losMask, QueryTriggerInteraction.Ignore))
            {
                InteractableNPC hitNpc = hit.collider.GetComponentInParent<InteractableNPC>();
                return hitNpc == npc;
            }

            return true;
        }
    }
}
