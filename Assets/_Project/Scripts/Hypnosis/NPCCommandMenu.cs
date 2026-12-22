using System;
using GameTrial.Core;
using GameTrial.Dialogue;
using GameTrial.NPC;
using GameTrial.Stats;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameTrial.Hypnosis
{
    /// <summary>
    /// Left-side command menu for a hypnotized NPC: follow, pose, outfit, heal, release.
    /// </summary>
    public sealed class NPCCommandMenu : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text headerLabel;
        [SerializeField] Button followButton;
        [SerializeField] Button poseButton;
        [SerializeField] Button outfitButton;
        [SerializeField] Button treatButton;
        [SerializeField] Button releaseButton;
        [SerializeField] TMP_Text followLabel;
        [SerializeField] TMP_Text poseLabel;
        [SerializeField] PlayerStats playerStats;

        InteractableNPC _npc;
        bool _wired;

        public bool IsOpen => root != null && root.activeSelf;
        public event Action Closed;

        public void Configure(
            GameObject panelRoot,
            TMP_Text header,
            Button follow,
            Button pose,
            Button outfit,
            Button treat,
            Button release,
            TMP_Text followText,
            TMP_Text poseText,
            PlayerStats stats)
        {
            root = panelRoot;
            headerLabel = header;
            followButton = follow;
            poseButton = pose;
            outfitButton = outfit;
            treatButton = treat;
            releaseButton = release;
            followLabel = followText;
            poseLabel = poseText;
            playerStats = stats;
            Wire();
            Hide();
        }

        void Awake()
        {
            Wire();
            Hide();
        }

        public void Show(InteractableNPC npc)
        {
            _npc = npc;
            if (headerLabel != null)
            {
                headerLabel.text = npc != null ? npc.DisplayName : "Guest";
            }

            RefreshLabels();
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

        void Wire()
        {
            if (_wired)
            {
                return;
            }

            if (followButton != null)
            {
                followButton.onClick.AddListener(OnFollow);
            }

            if (poseButton != null)
            {
                poseButton.onClick.AddListener(OnPose);
            }

            if (outfitButton != null)
            {
                outfitButton.onClick.AddListener(OnOutfit);
            }

            if (treatButton != null)
            {
                treatButton.onClick.AddListener(OnTreat);
            }

            if (releaseButton != null)
            {
                releaseButton.onClick.AddListener(OnRelease);
            }

            _wired = followButton != null || releaseButton != null;
        }

        void RefreshLabels()
        {
            if (followLabel != null)
            {
                bool following = _npc != null && _npc.FollowAgent != null && _npc.FollowAgent.IsFollowing;
                followLabel.text = following ? "Stay Here" : "Follow Me";
            }

            if (poseLabel != null)
            {
                NPCPoseController pose = _npc != null ? _npc.GetComponent<NPCPoseController>() : null;
                poseLabel.text = pose != null ? "Set Pose: " + pose.CurrentPose : "Set Pose";
            }
        }

        void OnFollow()
        {
            if (_npc == null || _npc.FollowAgent == null)
            {
                return;
            }

            _npc.FollowAgent.ToggleFollow();
            RefreshLabels();
        }

        void OnPose()
        {
            NPCPoseController pose = _npc != null ? _npc.GetComponent<NPCPoseController>() : null;
            if (pose == null)
            {
                return;
            }

            pose.CycleNext();
            RefreshLabels();
        }

        void OnOutfit()
        {
            if (_npc == null || _npc.OutfitController == null)
            {
                return;
            }

            _npc.OutfitController.CycleNext();
        }

        void OnTreat()
        {
            if (playerStats != null)
            {
                playerStats.RestoreFullHealth();
            }

            DialogueSequence sequence = _npc != null && _npc.Data != null ? _npc.Data.healDialogue : null;
            if (sequence != null && GameSession.Instance != null)
            {
                GameSession.Instance.PlayFollowUpDialogue(sequence);
            }
        }

        void OnRelease()
        {
            NPCHypnosisState state = _npc != null ? _npc.GetComponent<NPCHypnosisState>() : null;
            if (state != null)
            {
                state.Release();
            }

            Hide();
            Closed?.Invoke();
        }
    }
}
