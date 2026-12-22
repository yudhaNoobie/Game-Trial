using UnityEngine;

namespace GameTrial.UI
{
    /// <summary>
    /// Keeps the orthographic minimap camera centered above the player.
    /// </summary>
    public sealed class MinimapFollower : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float height = 28f;
        [SerializeField] bool rotateWithTarget;

        public void Configure(Transform follow, float cameraHeight)
        {
            target = follow;
            height = cameraHeight;
        }

        void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 pos = target.position;
            pos.y += height;
            transform.position = pos;
            if (rotateWithTarget)
            {
                transform.rotation = Quaternion.Euler(90f, target.eulerAngles.y, 0f);
            }
            else
            {
                transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }
    }
}
