using GameTrial.Core;
using GameTrial.NPC;
using GameTrial.Stats;
using TMPro;
using UnityEngine;

namespace GameTrial.Hypnosis
{
    /// <summary>
    /// Tab-toggled STATUS modal listing resort NPCs, trance progress, and player points.
    /// </summary>
    public sealed class StatusModalUI : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text bodyLabel;
        [SerializeField] PlayerStats stats;

        bool _open;

        public bool IsOpen => _open;

        public void Configure(GameObject panelRoot, TMP_Text body, PlayerStats playerStats)
        {
            root = panelRoot;
            bodyLabel = body;
            stats = playerStats;
            SetOpen(false);
        }

        void Update()
        {
            if (GameInput.Instance != null && GameInput.Instance.StatusTogglePressed)
            {
                SetOpen(!_open);
            }

            if (_open)
            {
                Refresh();
            }
        }

        public void SetOpen(bool open)
        {
            _open = open;
            if (root != null)
            {
                root.SetActive(open);
            }

            if (GameSession.Instance != null)
            {
                GameSession.Instance.SetStatusOpen(open);
            }

            if (open)
            {
                Refresh();
            }
        }

        void Refresh()
        {
            if (bodyLabel == null)
            {
                return;
            }

            InteractableNPC[] npcs = FindObjectsByType<InteractableNPC>(FindObjectsSortMode.None);
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            builder.Append("Resort Guests\n");
            for (int i = 0; i < npcs.Length; i++)
            {
                InteractableNPC npc = npcs[i];
                if (npc == null)
                {
                    continue;
                }

                NPCHypnosisState state = npc.GetComponent<NPCHypnosisState>();
                builder.Append(npc.DisplayName);
                if (state != null)
                {
                    builder.Append("   Lv ");
                    builder.Append(state.HypnosisLevel);
                    builder.Append("   Sync ");
                    builder.Append(Mathf.RoundToInt(state.SyncMeter));
                    builder.Append("%   ");
                    builder.Append(state.State);
                }

                builder.Append('\n');
            }

            builder.Append("\nPoints  ");
            builder.Append(stats != null ? stats.Points : 0);
            bodyLabel.text = builder.ToString();
        }
    }
}
