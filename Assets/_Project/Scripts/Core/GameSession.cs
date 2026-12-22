using GameTrial.Camera;
using GameTrial.Dialogue;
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
        [SerializeField] PlayerInteractor playerInteractor;

        InteractableNPC _activeNpc;
        bool _waitingForMenuAfterDialogue;

        public bool PlayerMovementLocked { get; private set; }
        public InteractableNPC ActiveNpc => _activeNpc;
        public bool IsInConversation => _activeNpc != null;

        public void Configure(
            ThirdPersonController playerController,
            CameraModeController camera,
            DialogueManager dialogue,
            NPCInteractionMenu menu,
            PlayerInteractor interactor)
        {
            player = playerController;
            cameraMode = camera;
            dialogueManager = dialogue;
            interactionMenu = menu;
            playerInteractor = interactor;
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

            SetCursorLocked(true);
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
            if (interactionMenu != null && _activeNpc != null)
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

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
