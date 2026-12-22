using System;
using GameTrial.NPC;
using GameTrial.Stats;
using UnityEngine;

namespace GameTrial.Quest
{
    /// <summary>
    /// Tracks the active resort objective and completion state.
    /// </summary>
    public sealed class ObjectiveManager : MonoBehaviour
    {
        public static ObjectiveManager Instance { get; private set; }

        [SerializeField] ObjectiveData objective;
        [SerializeField] PlayerStats playerStats;

        ObjectiveStep _step = ObjectiveStep.ExploreAndTalk;
        bool _talkedToNpc;

        public ObjectiveData Objective => objective;
        public ObjectiveStep Step => _step;
        public bool IsComplete => _step == ObjectiveStep.Complete;
        public string ActiveText
        {
            get
            {
                if (objective == null)
                {
                    return string.Empty;
                }

                switch (_step)
                {
                    case ObjectiveStep.ReturnToLobby:
                        return objective.returnToLobbyText;
                    case ObjectiveStep.Complete:
                        return objective.completeText;
                    default:
                        return objective.exploreAndTalkText;
                }
            }
        }

        public event Action ObjectiveChanged;

        public void Configure(ObjectiveData data, PlayerStats stats)
        {
            objective = data;
            playerStats = stats;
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

        void Start()
        {
            ObjectiveChanged?.Invoke();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void NotifyTalkedToNpc(InteractableNPC npc)
        {
            if (_talkedToNpc || _step == ObjectiveStep.Complete)
            {
                return;
            }

            _talkedToNpc = true;
            _step = ObjectiveStep.ReturnToLobby;
            if (playerStats != null && objective != null)
            {
                playerStats.AddExperience(objective.talkExperienceReward);
            }

            ObjectiveChanged?.Invoke();
        }

        public void NotifyReturnedToLobby()
        {
            if (_step != ObjectiveStep.ReturnToLobby)
            {
                return;
            }

            _step = ObjectiveStep.Complete;
            if (playerStats != null && objective != null)
            {
                playerStats.AddExperience(objective.completeExperienceReward);
            }

            ObjectiveChanged?.Invoke();
        }
    }
}
