using UnityEngine;

namespace GameTrial.Quest
{
    public enum ObjectiveStep
    {
        ExploreAndTalk = 0,
        ReturnToLobby = 1,
        Complete = 2
    }

    [CreateAssetMenu(menuName = "GameTrial/Objective Data", fileName = "ObjectiveData")]
    public sealed class ObjectiveData : ScriptableObject
    {
        public string title = "Resort Welcome";
        [TextArea] public string exploreAndTalkText = "Explore the Resort & talk to an NPC, then return to the Lobby.";
        [TextArea] public string returnToLobbyText = "Return to the Lobby.";
        [TextArea] public string completeText = "Objective complete: Welcome to the resort.";
        public int talkExperienceReward = 25;
        public int completeExperienceReward = 50;
    }
}
