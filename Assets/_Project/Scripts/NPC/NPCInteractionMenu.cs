using System;
using GameTrial.Core;
using GameTrial.Dialogue;
using GameTrial.Stats;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameTrial.NPC
{
    /// <summary>
    /// Vertical right-side interaction menu: Follow Me, Change Clothes, Treat / Heal, Leave.
    /// </summary>
    public sealed class NPCInteractionMenu : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text headerLabel;
        [SerializeField] Button followButton;
        [SerializeField] Button clothesButton;
        [SerializeField] Button treatButton;
        [SerializeField] Button leaveButton;
        [SerializeField] TMP_Text followLabel;
        [SerializeField] PlayerStats playerStats;

        InteractableNPC _npc;
        bool _wired;

        public bool IsOpen => root != null && root.activeSelf;
        public event Action Closed;

        public void Configure(
            GameObject panelRoot,
            TMP_Text header,
            Button follow,
            Button clothes,
            Button treat,
            Button leave,
            TMP_Text followText,
            PlayerStats stats)
        {
            root = panelRoot;
            headerLabel = header;
            followButton = follow;
            clothesButton = clothes;
            treatButton = treat;
            leaveButton = leave;
            followLabel = followText;
            playerStats = stats;
            WireButtons();
            Hide();
        }

        void Awake()
        {
            WireButtons();
            Hide();
        }

        public void Show(InteractableNPC npc)
        {
            _npc = npc;
            if (headerLabel != null)
            {
                headerLabel.text = npc != null ? npc.DisplayName : "NPC";
            }

            RefreshFollowLabel();
            SetActionAvailability();
            if (root != null)
            {
                root.SetActive(true);
            }
        }

        public void Hide()
        {
            _npc = null;
            if (root != null)
            {
                root.SetActive(false);
            }
        }

        void WireButtons()
        {
            if (_wired)
            {
                return;
            }

            if (followButton != null)
            {
                followButton.onClick.AddListener(OnFollow);
            }

            if (clothesButton != null)
            {
                clothesButton.onClick.AddListener(OnChangeClothes);
            }

            if (treatButton != null)
            {
                treatButton.onClick.AddListener(OnTreat);
            }

            if (leaveButton != null)
            {
                leaveButton.onClick.AddListener(OnLeave);
            }

            _wired = followButton != null || clothesButton != null || treatButton != null || leaveButton != null;
        }

        void SetActionAvailability()
        {
            NPCData data = _npc != null ? _npc.Data : null;
            if (followButton != null)
            {
                followButton.gameObject.SetActive(data == null || data.canFollow);
            }

            if (clothesButton != null)
            {
                clothesButton.gameObject.SetActive(data == null || data.canChangeClothes);
            }

            if (treatButton != null)
            {
                treatButton.gameObject.SetActive(data == null || data.canTreat);
            }
        }

        void RefreshFollowLabel()
        {
            if (followLabel == null)
            {
                return;
            }

            bool following = _npc != null && _npc.FollowAgent != null && _npc.FollowAgent.IsFollowing;
            followLabel.text = following ? "Stay Here" : "Follow Me";
        }

        void OnFollow()
        {
            if (_npc == null || _npc.FollowAgent == null)
            {
                return;
            }

            _npc.FollowAgent.ToggleFollow();
            RefreshFollowLabel();

            DialogueSequence sequence = null;
            if (_npc.Data != null)
            {
                sequence = _npc.FollowAgent.IsFollowing ? _npc.Data.followDialogue : _npc.Data.stayDialogue;
            }

            PlayFollowUp(sequence);
        }

        void OnChangeClothes()
        {
            if (_npc == null || _npc.OutfitController == null)
            {
                return;
            }

            _npc.OutfitController.CycleNext();
            DialogueSequence sequence = _npc.Data != null ? _npc.Data.outfitDialogue : null;
            PlayFollowUp(sequence);
        }

        void OnTreat()
        {
            if (playerStats != null)
            {
                playerStats.RestoreFullHealth();
            }

            DialogueSequence sequence = _npc != null && _npc.Data != null ? _npc.Data.healDialogue : null;
            PlayFollowUp(sequence);
        }

        void OnLeave()
        {
            Hide();
            Closed?.Invoke();
        }

        void PlayFollowUp(DialogueSequence sequence)
        {
            if (sequence == null || GameSession.Instance == null)
            {
                return;
            }

            GameSession.Instance.PlayFollowUpDialogue(sequence);
        }
    }
}
