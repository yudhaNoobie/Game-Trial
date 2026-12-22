using System;
using GameTrial.Core;
using UnityEngine;

namespace GameTrial.Dialogue
{
    /// <summary>
    /// Plays DialogueSequence assets through DialogueBoxUI with typewriter timing.
    /// </summary>
    public sealed class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        [SerializeField] DialogueBoxUI box;
        [SerializeField] float charactersPerSecond = 42f;

        DialogueSequence _sequence;
        int _lineIndex;
        int _visibleChars;
        float _charTimer;
        bool _lineComplete;
        bool _awaitingChoice;
        string _fullLine = string.Empty;

        public bool IsPlaying { get; private set; }

        public event Action DialogueStarted;
        public event Action DialogueEnded;

        public void Configure(DialogueBoxUI dialogueBox)
        {
            box = dialogueBox;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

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
            if (!IsPlaying)
            {
                return;
            }

            TickTypewriter();

            if (_awaitingChoice)
            {
                return;
            }

            if (GameInput.Instance != null && GameInput.Instance.AdvancePressed)
            {
                GameInput.Instance.ConsumeAdvance();
                SkipOrAdvance();
            }
        }

        public void Play(DialogueSequence sequence)
        {
            if (sequence == null || sequence.lines == null || sequence.lines.Length == 0)
            {
                DialogueEnded?.Invoke();
                return;
            }

            _sequence = sequence;
            _lineIndex = 0;
            IsPlaying = true;
            if (box != null)
            {
                box.Show();
            }

            DialogueStarted?.Invoke();
            PresentLine();
        }

        public void SkipOrAdvance()
        {
            if (!IsPlaying || _awaitingChoice)
            {
                return;
            }

            if (!_lineComplete)
            {
                RevealFullLine();
                return;
            }

            AdvanceLine(_lineIndex + 1);
        }

        public void StopImmediate()
        {
            if (!IsPlaying)
            {
                if (box != null)
                {
                    box.Hide();
                }

                return;
            }

            Finish();
        }

        void PresentLine()
        {
            DialogueLine line = _sequence.lines[_lineIndex];
            _fullLine = line.text ?? string.Empty;
            _visibleChars = 0;
            _charTimer = 0f;
            _lineComplete = _fullLine.Length == 0;
            _awaitingChoice = false;

            if (box != null)
            {
                box.ClearChoices();
                box.SetSpeaker(string.IsNullOrEmpty(line.speakerName) ? "???" : line.speakerName);
                box.SetBody(string.Empty);
                Color tint = line.portraitTint.a <= 0.01f ? Color.white : line.portraitTint;
                box.SetPortrait(line.portrait, tint);
                box.SetContinueHintVisible(false);
            }

            if (_lineComplete)
            {
                HandleLineCompleted();
            }
        }

        void TickTypewriter()
        {
            if (_lineComplete)
            {
                return;
            }

            _charTimer += Time.unscaledDeltaTime * charactersPerSecond;
            int target = Mathf.Min(_fullLine.Length, Mathf.FloorToInt(_charTimer));
            if (target != _visibleChars)
            {
                _visibleChars = target;
                if (box != null)
                {
                    box.SetBody(_fullLine.Substring(0, _visibleChars));
                }
            }

            if (_visibleChars >= _fullLine.Length)
            {
                RevealFullLine();
            }
        }

        void RevealFullLine()
        {
            _visibleChars = _fullLine.Length;
            _lineComplete = true;
            if (box != null)
            {
                box.SetBody(_fullLine);
            }

            HandleLineCompleted();
        }

        void HandleLineCompleted()
        {
            DialogueLine line = _sequence.lines[_lineIndex];
            bool hasChoices = line.choices != null && line.choices.Length > 0;
            if (hasChoices && box != null)
            {
                _awaitingChoice = true;
                box.SetContinueHintVisible(false);
                box.ShowChoices(line.choices, OnChoiceSelected);
            }
            else if (box != null)
            {
                box.SetContinueHintVisible(true);
            }
        }

        void OnChoiceSelected(int choiceIndex)
        {
            if (!_awaitingChoice)
            {
                return;
            }

            DialogueLine line = _sequence.lines[_lineIndex];
            int next = _lineIndex + 1;
            if (line.choices != null && choiceIndex >= 0 && choiceIndex < line.choices.Length)
            {
                int jump = line.choices[choiceIndex].nextLineIndex;
                if (jump >= 0)
                {
                    next = jump;
                }
            }

            _awaitingChoice = false;
            if (box != null)
            {
                box.ClearChoices();
            }

            AdvanceLine(next);
        }

        void AdvanceLine(int nextIndex)
        {
            if (_sequence == null || nextIndex >= _sequence.lines.Length || nextIndex < 0)
            {
                Finish();
                return;
            }

            _lineIndex = nextIndex;
            PresentLine();
        }

        void Finish()
        {
            IsPlaying = false;
            _sequence = null;
            _awaitingChoice = false;
            if (box != null)
            {
                box.Hide();
            }

            DialogueEnded?.Invoke();
        }
    }
}
