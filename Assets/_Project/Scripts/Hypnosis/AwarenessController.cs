using GameTrial.NPC;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameTrial.Hypnosis
{
    /// <summary>
    /// Fills while the phone is aimed at an un-hypnotized NPC. At 100% the NPC becomes Alert.
    /// </summary>
    public sealed class AwarenessController : MonoBehaviour
    {
        [SerializeField] HypnosisTargeting targeting;
        [SerializeField] Transform player;
        [SerializeField] Image fill;
        [SerializeField] TMP_Text targetLabel;
        [SerializeField] GameObject root;
        [SerializeField] float fillPerSecond = 28f;
        [SerializeField] float decayPerSecond = 18f;

        float _awareness;
        bool _phoneAiming;

        public float Awareness => _awareness;
        public float AwarenessNormalized => Mathf.Clamp01(_awareness / 100f);

        public void Configure(HypnosisTargeting targetingSystem, Transform playerTransform, Image fillImage, TMP_Text label, GameObject panelRoot)
        {
            targeting = targetingSystem;
            player = playerTransform;
            fill = fillImage;
            targetLabel = label;
            root = panelRoot;
        }

        public void SetPhoneAiming(bool aiming)
        {
            _phoneAiming = aiming;
        }

        public void ResetAwareness()
        {
            _awareness = 0f;
            RefreshUi();
        }

        void Update()
        {
            NPCHypnosisState state = targeting != null ? targeting.CurrentState : null;
            InteractableNPC npc = targeting != null ? targeting.CurrentNpc : null;
            bool filling = _phoneAiming && state != null && state.IsVulnerableToAwareness;

            if (filling)
            {
                _awareness = Mathf.Min(100f, _awareness + fillPerSecond * Time.deltaTime);
                if (_awareness >= 100f && npc != null)
                {
                    state.EnterAlert(player);
                    _awareness = 0f;
                }
            }
            else
            {
                _awareness = Mathf.Max(0f, _awareness - decayPerSecond * Time.deltaTime);
            }

            RefreshUi();
            RefreshTargetLabel(npc, state);
        }

        void RefreshUi()
        {
            if (root != null)
            {
                root.SetActive(true);
            }

            if (fill != null)
            {
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = AwarenessNormalized;
                fill.color = Color.Lerp(new Color(0.95f, 0.82f, 0.3f), new Color(0.9f, 0.22f, 0.25f), AwarenessNormalized);
            }
        }

        void RefreshTargetLabel(InteractableNPC npc, NPCHypnosisState state)
        {
            if (targetLabel == null)
            {
                return;
            }

            if (npc == null || state == null)
            {
                targetLabel.text = "No target";
                return;
            }

            targetLabel.text = npc.DisplayName + "  ·  " + state.State + "  ·  Lv " + state.HypnosisLevel + "  ·  Sync " + Mathf.RoundToInt(state.SyncMeter) + "%";
        }
    }
}
