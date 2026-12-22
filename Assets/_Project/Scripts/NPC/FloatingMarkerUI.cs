using TMPro;
using UnityEngine;

namespace GameTrial.NPC
{
    /// <summary>
    /// World-space marker that billboards toward the camera and reveals a prompt in range.
    /// </summary>
    public sealed class FloatingMarkerUI : MonoBehaviour
    {
        [SerializeField] Transform billboardRoot;
        [SerializeField] GameObject promptRoot;
        [SerializeField] TMP_Text promptLabel;
        [SerializeField] TMP_Text nameLabel;
        [SerializeField] Camera targetCamera;
        [SerializeField] float bobAmplitude = 0.08f;
        [SerializeField] float bobSpeed = 2.4f;

        Vector3 _baseLocalPosition;
        bool _inRange;

        public void Configure(Transform root, GameObject prompt, TMP_Text promptText, TMP_Text npcName, Camera camera)
        {
            billboardRoot = root;
            promptRoot = prompt;
            promptLabel = promptText;
            nameLabel = npcName;
            targetCamera = camera;
        }

        void Awake()
        {
            if (billboardRoot == null)
            {
                billboardRoot = transform;
            }

            _baseLocalPosition = billboardRoot.localPosition;
            SetInRange(false);
        }

        public void SetDisplayName(string displayName)
        {
            if (nameLabel != null)
            {
                nameLabel.text = displayName;
            }
        }

        public void SetPrompt(string prompt)
        {
            if (promptLabel != null)
            {
                promptLabel.text = prompt;
            }
        }

        public void SetInRange(bool inRange)
        {
            _inRange = inRange;
            if (promptRoot != null)
            {
                promptRoot.SetActive(inRange);
            }
        }

        void LateUpdate()
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam != null && billboardRoot != null)
            {
                Vector3 toCamera = billboardRoot.position - cam.transform.position;
                if (toCamera.sqrMagnitude > 0.0001f)
                {
                    billboardRoot.rotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up);
                }
            }

            if (billboardRoot != null)
            {
                float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
                billboardRoot.localPosition = _baseLocalPosition + Vector3.up * bob;
            }

            if (promptRoot != null && promptRoot.activeSelf != _inRange)
            {
                promptRoot.SetActive(_inRange);
            }
        }
    }
}
