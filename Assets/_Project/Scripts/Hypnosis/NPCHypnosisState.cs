using System;
using GameTrial.NPC;
using GameTrial.Stats;
using UnityEngine;

namespace GameTrial.Hypnosis
{
    /// <summary>
    /// Tracks trance level, sync, and control state for one resort NPC.
    /// </summary>
    public sealed class NPCHypnosisState : MonoBehaviour
    {
        [SerializeField] int hypnosisLevel;
        [SerializeField] float syncMeter;
        [SerializeField] NpcControlState state = NpcControlState.Normal;
        [SerializeField] float alertCooldown = 4.5f;
        [SerializeField] int pointsPerLevel = 40;
        [SerializeField] int experiencePerLevel = 20;

        NPCFollowAgent _follow;
        NPCPoseController _pose;
        NPCStatusVisuals _visuals;
        NpcControlState _stateBeforeFreeze = NpcControlState.Normal;
        float _alertTimer;
        PlayerStats _stats;

        public int HypnosisLevel => hypnosisLevel;
        public float SyncMeter => syncMeter;
        public float SyncNormalized => Mathf.Clamp01(syncMeter / 100f);
        public NpcControlState State => state;
        public bool IsHypnotized => state == NpcControlState.Hypnotized || (_stateBeforeFreeze == NpcControlState.Hypnotized && state == NpcControlState.Frozen);
        public bool IsVulnerableToAwareness => state == NpcControlState.Normal;
        public bool CanReceiveTrance => state == NpcControlState.Normal || state == NpcControlState.Hypnotized;

        public event Action StateChanged;

        public void Configure(NPCFollowAgent follow, NPCPoseController pose, NPCStatusVisuals visuals, PlayerStats stats)
        {
            _follow = follow;
            _pose = pose;
            _visuals = visuals;
            _stats = stats;
        }

        void Awake()
        {
            if (_follow == null)
            {
                _follow = GetComponent<NPCFollowAgent>();
            }

            if (_pose == null)
            {
                _pose = GetComponent<NPCPoseController>();
            }

            if (_visuals == null)
            {
                _visuals = GetComponent<NPCStatusVisuals>();
            }

            hypnosisLevel = Mathf.Clamp(hypnosisLevel, 0, 3);
            syncMeter = Mathf.Clamp(syncMeter, 0f, 100f);
        }

        void Start()
        {
            if (_stats == null)
            {
                _stats = FindFirstObjectByType<PlayerStats>();
            }

            RefreshVisuals();
        }

        void Update()
        {
            if (state != NpcControlState.Alert)
            {
                return;
            }

            _alertTimer -= Time.deltaTime;
            bool retreatDone = _follow == null || !_follow.IsAlertRetreating;
            if (_alertTimer <= 0f && retreatDone)
            {
                SetState(NpcControlState.Normal);
            }
        }

        public void EnterAlert(Transform player)
        {
            if (state != NpcControlState.Normal)
            {
                return;
            }

            SetState(NpcControlState.Alert);
            _alertTimer = alertCooldown;
            if (_follow != null && player != null)
            {
                _follow.BeginAlertRetreat(player.position, alertCooldown, 5.5f);
            }
        }

        public void ApplyTrance(float syncGain)
        {
            if (!CanReceiveTrance)
            {
                return;
            }

            SetState(NpcControlState.Hypnotized);
            AddSync(syncGain);
        }

        public void ApplySleep()
        {
            if (state == NpcControlState.Frozen)
            {
                return;
            }

            SetState(NpcControlState.Sleeping);
            if (_follow != null)
            {
                _follow.SetSleeping(true);
            }

            if (_pose != null)
            {
                _pose.SetPose(NpcPose.Rest);
            }
        }

        public void Release()
        {
            if (state == NpcControlState.Frozen)
            {
                _stateBeforeFreeze = NpcControlState.Normal;
            }

            if (_follow != null)
            {
                _follow.SetSleeping(false);
                _follow.StayHere();
            }

            if (_pose != null)
            {
                _pose.SetPose(NpcPose.Stand);
            }

            SetState(NpcControlState.Normal);
        }

        public void SetFrozen(bool frozen)
        {
            if (frozen)
            {
                if (state != NpcControlState.Frozen)
                {
                    _stateBeforeFreeze = state;
                }

                SetState(NpcControlState.Frozen);
                if (_follow != null)
                {
                    _follow.SetFrozen(true);
                }

                return;
            }

            if (_follow != null)
            {
                _follow.SetFrozen(false);
            }

            NpcControlState restore = _stateBeforeFreeze;
            if (restore == NpcControlState.Frozen)
            {
                restore = NpcControlState.Normal;
            }

            SetState(restore);
            if (_follow != null)
            {
                _follow.SetSleeping(restore == NpcControlState.Sleeping);
            }
        }

        public void AddSync(float amount)
        {
            if (amount <= 0f || hypnosisLevel >= 3)
            {
                syncMeter = hypnosisLevel >= 3 ? 100f : syncMeter;
                StateChanged?.Invoke();
                RefreshVisuals();
                return;
            }

            syncMeter = Mathf.Clamp(syncMeter + amount, 0f, 100f);
            if (syncMeter >= 100f)
            {
                hypnosisLevel = Mathf.Min(3, hypnosisLevel + 1);
                syncMeter = hypnosisLevel >= 3 ? 100f : 0f;
                if (_stats != null)
                {
                    _stats.AddPoints(pointsPerLevel);
                    _stats.AddExperience(experiencePerLevel);
                }
            }

            StateChanged?.Invoke();
            RefreshVisuals();
        }

        void SetState(NpcControlState next)
        {
            state = next;
            if (_follow != null && next != NpcControlState.Sleeping && next != NpcControlState.Frozen)
            {
                _follow.SetSleeping(false);
            }

            StateChanged?.Invoke();
            RefreshVisuals();
        }

        void RefreshVisuals()
        {
            if (_visuals != null)
            {
                _visuals.Refresh(this);
            }
        }
    }
}
