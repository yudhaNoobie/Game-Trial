using GameTrial.Core;
using UnityEngine;

namespace GameTrial.Camera
{
    public enum CameraMode
    {
        Exploration = 0,
        Conversation = 1
    }

    /// <summary>
    /// Third-person orbit camera with collision avoidance, plus a cinematic
    /// conversation framing that blends in and out without external packages.
    /// </summary>
    public sealed class CameraModeController : MonoBehaviour
    {
        [SerializeField] Transform followTarget;
        [SerializeField] Vector3 followOffset = new Vector3(0f, 1.55f, 0f);
        [SerializeField] float distance = 4.4f;
        [SerializeField] float minDistance = 1.4f;
        [SerializeField] float maxDistance = 6.5f;
        [SerializeField] float minPitch = -25f;
        [SerializeField] float maxPitch = 55f;
        [SerializeField] float lookSensitivity = 0.12f;
        [SerializeField] float followSharpness = 14f;
        [SerializeField] float collisionRadius = 0.22f;
        [SerializeField] LayerMask collisionMask = ~0;
        [SerializeField] float conversationBlendTime = 0.55f;
        [SerializeField] Vector3 conversationLocalOffset = new Vector3(1.85f, 1.45f, 2.35f);

        float _yaw;
        float _pitch = 12f;
        float _blend;
        CameraMode _mode = CameraMode.Exploration;
        Transform _conversationFocus;
        Transform _conversationPlayer;
        Vector3 _explorePosition;
        Quaternion _exploreRotation;
        Vector3 _conversationPosition;
        Quaternion _conversationRotation;

        public CameraMode Mode => _mode;
        public Transform FollowTarget => followTarget;

        public void Configure(Transform target)
        {
            followTarget = target;
            if (followTarget != null)
            {
                _yaw = followTarget.eulerAngles.y;
            }
        }

        void Start()
        {
            if (followTarget != null)
            {
                _yaw = followTarget.eulerAngles.y;
                SnapExploration();
            }
        }

        public void EnterConversation(Transform npcFocus, Transform player)
        {
            _conversationFocus = npcFocus;
            _conversationPlayer = player;
            _mode = CameraMode.Conversation;
        }

        public void ExitConversation()
        {
            _mode = CameraMode.Exploration;
            _conversationFocus = null;
            _conversationPlayer = null;
        }

        void LateUpdate()
        {
            if (followTarget == null)
            {
                return;
            }

            float targetBlend = _mode == CameraMode.Conversation ? 1f : 0f;
            float blendSpeed = conversationBlendTime <= 0.01f ? 1f : Time.deltaTime / conversationBlendTime;
            _blend = Mathf.MoveTowards(_blend, targetBlend, blendSpeed);

            UpdateExplorationPose();
            UpdateConversationPose();

            float eased = Smooth01(_blend);
            transform.position = Vector3.Lerp(_explorePosition, _conversationPosition, eased);
            transform.rotation = Quaternion.Slerp(_exploreRotation, _conversationRotation, eased);
        }

        void UpdateExplorationPose()
        {
            bool allowLook = _mode == CameraMode.Exploration && (GameSession.Instance == null || !GameSession.Instance.PlayerMovementLocked);
            if (allowLook && GameInput.Instance != null)
            {
                Vector2 look = GameInput.Instance.Look;
                _yaw += look.x * lookSensitivity;
                _pitch -= look.y * lookSensitivity;
                _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
            }

            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = followTarget.position + followOffset;
            Vector3 desired = pivot - orbit * Vector3.forward * distance;
            desired = ResolveCollision(pivot, desired);

            _explorePosition = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
            if (_blend <= 0.001f)
            {
                _explorePosition = Vector3.Lerp(_explorePosition, desired, 0.35f);
            }

            Vector3 lookPoint = pivot;
            Vector3 toLook = lookPoint - _explorePosition;
            if (toLook.sqrMagnitude < 0.0001f)
            {
                toLook = orbit * Vector3.forward;
            }

            _exploreRotation = Quaternion.LookRotation(toLook.normalized, Vector3.up);
        }

        void UpdateConversationPose()
        {
            Transform focus = _conversationFocus != null ? _conversationFocus : followTarget;
            Transform player = _conversationPlayer != null ? _conversationPlayer : followTarget;
            Vector3 midpoint = (focus.position + player.position) * 0.5f + Vector3.up * 1.25f;

            Vector3 side = Vector3.Cross(Vector3.up, (focus.position - player.position).normalized);
            if (side.sqrMagnitude < 0.01f)
            {
                side = player.right;
            }

            side.Normalize();
            Vector3 back = (player.position - focus.position);
            back.y = 0f;
            if (back.sqrMagnitude < 0.01f)
            {
                back = -player.forward;
            }

            back.Normalize();
            _conversationPosition = midpoint + side * conversationLocalOffset.x + Vector3.up * (conversationLocalOffset.y - 1.25f) + back * conversationLocalOffset.z;
            _conversationPosition = ResolveCollision(midpoint, _conversationPosition);

            Vector3 look = midpoint - _conversationPosition;
            if (look.sqrMagnitude < 0.0001f)
            {
                look = focus.position - _conversationPosition;
            }

            _conversationRotation = Quaternion.LookRotation(look.normalized, Vector3.up);
        }

        Vector3 ResolveCollision(Vector3 pivot, Vector3 desired)
        {
            Vector3 direction = desired - pivot;
            float dist = direction.magnitude;
            if (dist < 0.001f)
            {
                return desired;
            }

            direction /= dist;
            if (Physics.SphereCast(pivot, collisionRadius, direction, out RaycastHit hit, dist, collisionMask, QueryTriggerInteraction.Ignore))
            {
                float safe = Mathf.Max(minDistance * 0.35f, hit.distance - collisionRadius);
                return pivot + direction * safe;
            }

            float clamped = Mathf.Clamp(dist, minDistance * 0.35f, maxDistance + 1.5f);
            return pivot + direction * clamped;
        }

        void SnapExploration()
        {
            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = followTarget.position + followOffset;
            transform.position = pivot - orbit * Vector3.forward * distance;
            transform.rotation = Quaternion.LookRotation((pivot - transform.position).normalized, Vector3.up);
            _explorePosition = transform.position;
            _exploreRotation = transform.rotation;
        }

        static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
