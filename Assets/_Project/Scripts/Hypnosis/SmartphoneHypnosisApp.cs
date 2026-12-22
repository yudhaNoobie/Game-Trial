using GameTrial.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameTrial.Hypnosis
{
    /// <summary>
    /// Right-side smartphone overlay with a swirling spiral and trance / time-stop actions.
    /// </summary>
    public sealed class SmartphoneHypnosisApp : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] RectTransform spiral;
        [SerializeField] TMP_Text statusLabel;
        [SerializeField] Button hypnotizeButton;
        [SerializeField] Button timeStopButton;
        [SerializeField] Button sleepButton;
        [SerializeField] Button releaseButton;
        [SerializeField] Button hudToggleButton;
        [SerializeField] HypnosisTargeting targeting;
        [SerializeField] AwarenessController awareness;
        [SerializeField] TimeStopController timeStop;
        [SerializeField] float hypnotizeDuration = 2.4f;
        [SerializeField] float syncPerTrance = 34f;
        [SerializeField] float spiralSpeed = 90f;

        bool _open;
        bool _channeling;
        float _channel;
        bool _wired;

        public bool IsOpen => _open;

        public void Configure(
            GameObject panelRoot,
            RectTransform spiralTransform,
            TMP_Text status,
            Button hypnotize,
            Button timeStopBtn,
            Button sleep,
            Button release,
            Button hudToggle,
            HypnosisTargeting targetingSystem,
            AwarenessController awarenessMeter,
            TimeStopController timeStopController)
        {
            root = panelRoot;
            spiral = spiralTransform;
            statusLabel = status;
            hypnotizeButton = hypnotize;
            timeStopButton = timeStopBtn;
            sleepButton = sleep;
            releaseButton = release;
            hudToggleButton = hudToggle;
            targeting = targetingSystem;
            awareness = awarenessMeter;
            timeStop = timeStopController;
            Wire();
            SetOpen(false);
        }

        void Awake()
        {
            Wire();
            SetOpen(false);
        }

        void Update()
        {
            if (GameInput.Instance != null && GameInput.Instance.PhoneTogglePressed)
            {
                Toggle();
            }

            if (_open && spiral != null)
            {
                spiral.Rotate(0f, 0f, -spiralSpeed * Time.unscaledDeltaTime);
            }

            TickChannel();
            RefreshStatus();

            if (awareness != null)
            {
                awareness.SetPhoneAiming(_open);
            }
        }

        public void Toggle()
        {
            SetOpen(!_open);
        }

        public void SetOpen(bool open)
        {
            _open = open;
            if (!open)
            {
                CancelChannel();
            }

            if (root != null)
            {
                root.SetActive(open);
            }

            if (GameSession.Instance != null)
            {
                GameSession.Instance.SetPhoneOpen(open);
            }
        }

        void Wire()
        {
            if (_wired)
            {
                return;
            }

            if (hypnotizeButton != null)
            {
                hypnotizeButton.onClick.AddListener(BeginHypnotize);
            }

            if (timeStopButton != null)
            {
                timeStopButton.onClick.AddListener(ActivateTimeStop);
            }

            if (sleepButton != null)
            {
                sleepButton.onClick.AddListener(ApplySleep);
            }

            if (releaseButton != null)
            {
                releaseButton.onClick.AddListener(ReleaseTarget);
            }

            if (hudToggleButton != null)
            {
                hudToggleButton.onClick.AddListener(Toggle);
            }

            _wired = hypnotizeButton != null || hudToggleButton != null;
        }

        void BeginHypnotize()
        {
            NPCHypnosisState state = targeting != null ? targeting.CurrentState : null;
            if (state == null || !state.CanReceiveTrance)
            {
                SetStatus("No valid trance target.");
                return;
            }

            _channeling = true;
            _channel = 0f;
            SetStatus("Focusing trance...");
        }

        void TickChannel()
        {
            if (!_channeling)
            {
                return;
            }

            NPCHypnosisState state = targeting != null ? targeting.CurrentState : null;
            if (!_open || state == null || !state.CanReceiveTrance)
            {
                CancelChannel();
                SetStatus("Trance interrupted.");
                return;
            }

            if (state.State == NpcControlState.Alert)
            {
                CancelChannel();
                SetStatus("Target noticed the phone.");
                return;
            }

            _channel += Time.deltaTime;
            SetStatus("Trance " + Mathf.RoundToInt((_channel / hypnotizeDuration) * 100f) + "%");
            if (_channel >= hypnotizeDuration)
            {
                _channeling = false;
                state.ApplyTrance(syncPerTrance);
                if (awareness != null)
                {
                    awareness.ResetAwareness();
                }

                SetStatus("Trance established.");
            }
        }

        void CancelChannel()
        {
            _channeling = false;
            _channel = 0f;
        }

        void ActivateTimeStop()
        {
            if (timeStop == null)
            {
                return;
            }

            if (timeStop.IsActive)
            {
                timeStop.End();
                SetStatus("Time resumed.");
            }
            else
            {
                timeStop.Begin();
                SetStatus("Time stopped.");
            }
        }

        void ApplySleep()
        {
            NPCHypnosisState state = targeting != null ? targeting.CurrentState : null;
            if (state == null)
            {
                SetStatus("No target to calm.");
                return;
            }

            state.ApplySleep();
            SetStatus("Target is resting.");
        }

        void ReleaseTarget()
        {
            NPCHypnosisState state = targeting != null ? targeting.CurrentState : null;
            if (state == null)
            {
                SetStatus("No target to release.");
                return;
            }

            state.Release();
            SetStatus("Target released.");
        }

        void RefreshStatus()
        {
            if (_channeling || statusLabel == null)
            {
                return;
            }

            NPCHypnosisState state = targeting != null ? targeting.CurrentState : null;
            if (state == null)
            {
                statusLabel.text = "Aim at a guest.";
                return;
            }

            statusLabel.text = state.State + "  Lv" + state.HypnosisLevel;
        }

        void SetStatus(string text)
        {
            if (statusLabel != null)
            {
                statusLabel.text = text;
            }
        }
    }
}
