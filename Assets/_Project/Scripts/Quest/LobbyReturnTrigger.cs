using UnityEngine;

namespace GameTrial.Quest
{
    /// <summary>
    /// Completes the return-to-lobby step when the player re-enters the hotel lobby volume.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class LobbyReturnTrigger : MonoBehaviour
    {
        void Reset()
        {
            Collider col = GetComponent<Collider>();
            col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<GameTrial.Player.ThirdPersonController>() == null)
            {
                return;
            }

            if (ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.NotifyReturnedToLobby();
            }
        }
    }
}
