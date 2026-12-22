using GameTrial.Camera;
using GameTrial.Dialogue;
using GameTrial.Hypnosis;
using GameTrial.NPC;
using GameTrial.Player;
using UnityEngine;

namespace GameTrial.Core
{
    /// <summary>
    /// Coordinates exploration lock, NPC conversation flow, and cursor state.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }

        [SerializeField] ThirdPersonController player;
        [SerializeField] CameraModeController cameraMode;
        [SerializeField] DialogueManager dialogueManager;
        [SerializeField] NPCInteractionMenu interactionMenu;
        [SerializeField] NPCCommandMenu commandMenu;
        [SerializeField] PlayerInteractor playerInteractor;

        InteractableNPC _activeNpc;
        bool _waitingForMenuAfterDialogue;
        bool _phoneOpen;
        bool _statusOpen;

        public bool PlayerMovementLocked { get; private set; }
        public InteractableNPC ActiveNpc => _activeNpc;
        public bool IsInConversation => _activeNpc != null;
        public bool BlocksCameraLook => PlayerMovementLocked || _phoneOpen || _statusOpen;

        public void Configure(
            ThirdPersonController playerController,
            CameraModeController camera,
            DialogueManager dialogue,
            NPCInteractionMenu menu,
            PlayerInteractor interactor,
            NPCCommandMenu commands = null)
        {
            player = playerController;
            cameraMode = camera;
            dialogueManager = dialogue;
            interactionMenu = menu;
            playerInteractor = interactor;
            commandMenu = commands;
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

        void OnEnable()
        {
            if (dialogueManager != null)
            {
                dialogueManager.DialogueEnded += HandleDialogueEnded;
            }

            if (interactionMenu != null)
            {
                interactionMenu.Closed += HandleMenuClosed;
            }

            if (commandMenu != null)
            {
                commandMenu.Closed += HandleMenuClosed;
            }
        }

        void Start()
        {
            SetCursorLocked(true);
        }

        void OnDisable()
        {
            if (dialogueManager != null)
            {
                dialogueManager.DialogueEnded -= HandleDialogueEnded;
            }

            if (interactionMenu != null)
            {
                interactionMenu.Closed -= HandleMenuClosed;
            }

            if (commandMenu != null)
            {
                commandMenu.Closed -= HandleMenuClosed;
            }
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
            if (GameInput.Instance == null)
            {
                return;
            }

            if (GameInput.Instance.CancelPressed && IsInConversation)
            {
                GameInput.Instance.ConsumeCancel();
                if (dialogueManager != null && dialogueManager.IsPlaying)
                {
                    dialogueManager.SkipOrAdvance();
                }
                else
                {
                    EndConversation();
                }
            }
        }

        public void BeginNpcConversation(InteractableNPC npc)
        {
            if (npc == null || IsInConversation)
            {
                return;
            }

            _activeNpc = npc;
            PlayerMovementLocked = true;
            SmartphoneHypnosisApp phone = FindFirstObjectByType<SmartphoneHypnosisApp>();
            if (phone != null && phone.IsOpen)
            {
                phone.SetOpen(false);
            }

            SetCursorLocked(false);

            if (player != null)
            {
                player.SetMovementLocked(true);
            }

            if (playerInteractor != null)
            {
                playerInteractor.SetInteractionEnabled(false);
            }

            if (cameraMode != null)
            {
                cameraMode.EnterConversation(npc.ConversationFocus, player != null ? player.transform : null);
            }

            npc.NotifyConversationStarted();

            NPCHypnosisState hypnosis = npc.GetComponent<NPCHypnosisState>();
            if (hypnosis != null && hypnosis.IsHypnotized)
            {
                OpenInteractionMenu();
                return;
            }

            DialogueSequence sequence = npc.ResolveGreeting();
            if (dialogueManager != null && sequence != null)
            {
                _waitingForMenuAfterDialogue = true;
                dialogueManager.Play(sequence);
            }
            else
            {
                OpenInteractionMenu();
            }
        }

        public void PlayFollowUpDialogue(DialogueSequence sequence)
        {
            if (sequence == null || dialogueManager == null)
            {
                return;
            }

            if (interactionMenu != null)
            {
                interactionMenu.Hide();
            }

            if (commandMenu != null)
            {
                commandMenu.Hide();
            }

            _waitingForMenuAfterDialogue = true;
            dialogueManager.Play(sequence);
        }

        public void EndConversation()
        {
            if (_activeNpc != null)
            {
                _activeNpc.NotifyConversationEnded();
            }

            _activeNpc = null;
            _waitingForMenuAfterDialogue = false;
            PlayerMovementLocked = false;

            if (dialogueManager != null && dialogueManager.IsPlaying)
            {
                dialogueManager.StopImmediate();
            }

            if (interactionMenu != null)
            {
                interactionMenu.Hide();
            }

            if (commandMenu != null)
            {
                commandMenu.Hide();
            }

            if (player != null)
            {
                player.SetMovementLocked(false);
            }

            if (playerInteractor != null)
            {
                playerInteractor.SetInteractionEnabled(true);
            }

            if (cameraMode != null)
            {
                cameraMode.ExitConversation();
            }

            RefreshCursor();
        }

        public void SetPhoneOpen(bool open)
        {
            _phoneOpen = open;
            RefreshCursor();
        }

        public void SetStatusOpen(bool open)
        {
            _statusOpen = open;
            RefreshCursor();
        }

        void HandleDialogueEnded()
        {
            if (!_waitingForMenuAfterDialogue)
            {
                return;
            }

            _waitingForMenuAfterDialogue = false;
            if (_activeNpc != null)
            {
                OpenInteractionMenu();
            }
        }

        void OpenInteractionMenu()
        {
            if (_activeNpc == null)
            {
                return;
            }

            NPCHypnosisState hypnosis = _activeNpc.GetComponent<NPCHypnosisState>();
            if (hypnosis != null && hypnosis.IsHypnotized && commandMenu != null)
            {
                if (interactionMenu != null)
                {
                    interactionMenu.Hide();
                }

                commandMenu.Show(_activeNpc);
                return;
            }

            if (interactionMenu != null)
            {
                interactionMenu.Show(_activeNpc);
            }
        }

        void HandleMenuClosed()
        {
            if (dialogueManager != null && dialogueManager.IsPlaying)
            {
                return;
            }

            EndConversation();
        }

        void RefreshCursor()
        {
            bool unlocked = IsInConversation || _phoneOpen || _statusOpen;
            SetCursorLocked(!unlocked);
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
