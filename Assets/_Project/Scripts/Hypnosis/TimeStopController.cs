using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameTrial.Hypnosis
{
    /// <summary>
    /// Freezes NPC AI for a countdown and applies a safe UI tint overlay.
    /// </summary>
    public sealed class TimeStopController : MonoBehaviour
    {
        public static TimeStopController Instance { get; private set; }

        [SerializeField] float duration = 15f;
        [SerializeField] Image tintOverlay;
        [SerializeField] TMP_Text timerLabel;
        [SerializeField] GameObject timerRoot;
        [SerializeField] Color tintColor = new Color(0.42f, 0.28f, 0.62f, 0.28f);

        float _remaining;
        bool _active;

        public bool IsActive => _active;
        public float Remaining => _remaining;

        public void Configure(Image overlay, TMP_Text timer, GameObject root, float stopDuration)
        {
            tintOverlay = overlay;
            timerLabel = timer;
            timerRoot = root;
            duration = stopDuration;
            ApplyVisuals(false);
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            if (!_active)
            {
                return;
            }

            _remaining -= Time.deltaTime;
            RefreshTimer();
            if (_remaining <= 0f)
            {
                End();
            }
        }

        public void Begin()
        {
            _active = true;
            _remaining = duration;
            SetAllNpcFrozen(true);
            ApplyVisuals(true);
            RefreshTimer();
        }

        public void End()
        {
            if (!_active)
            {
                ApplyVisuals(false);
                return;
            }

            _active = false;
            _remaining = 0f;
            SetAllNpcFrozen(false);
            ApplyVisuals(false);
        }

        void SetAllNpcFrozen(bool frozen)
        {
            NPCHypnosisState[] states = FindObjectsByType<NPCHypnosisState>(FindObjectsSortMode.None);
            for (int i = 0; i < states.Length; i++)
            {
                if (states[i] != null)
                {
                    states[i].SetFrozen(frozen);
                }
            }
        }

        void ApplyVisuals(bool visible)
        {
            if (tintOverlay != null)
            {
                tintOverlay.gameObject.SetActive(visible);
                tintOverlay.color = tintColor;
                tintOverlay.raycastTarget = false;
            }

            if (timerRoot != null)
            {
                timerRoot.SetActive(visible);
            }
        }

        void RefreshTimer()
        {
            if (timerLabel != null)
            {
                timerLabel.text = "TIME STOP  " + Mathf.CeilToInt(Mathf.Max(0f, _remaining)) + "s";
            }
        }
    }
}
