using GameTrial.Core;
using GameTrial.Stats;
using UnityEngine;

namespace GameTrial.Player
{
    /// <summary>
    /// Camera-relative CharacterController locomotion with sprint, gravity, and animator hooks.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonController : MonoBehaviour
    {
        [SerializeField] Transform cameraTransform;
        [SerializeField] PlayerStats stats;
        [SerializeField] Animator animator;
        [SerializeField] float walkSpeed = 4.2f;
        [SerializeField] float sprintSpeed = 7.1f;
        [SerializeField] float rotationSharpness = 14f;
        [SerializeField] float gravity = -24f;
        [SerializeField] float groundedStickForce = -2.4f;
        [SerializeField] float groundedProbeRadius = 0.28f;
        [SerializeField] float groundedProbeDistance = 0.22f;
        [SerializeField] LayerMask groundMask = ~0;

        CharacterController _controller;
        Vector3 _velocity;
        bool _movementLocked;
        float _animSpeed;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int GroundedHash = Animator.StringToHash("Grounded");
        static readonly int SprintHash = Animator.StringToHash("Sprint");
        static readonly int MoveXHash = Animator.StringToHash("MoveX");
        static readonly int MoveYHash = Animator.StringToHash("MoveY");

        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }
        public float CurrentPlanarSpeed { get; private set; }
        public Transform CameraTransform => cameraTransform;

        public void Configure(Transform camera, PlayerStats playerStats, Animator characterAnimator)
        {
            cameraTransform = camera;
            stats = playerStats;
            animator = characterAnimator;
        }

        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (stats == null)
            {
                stats = GetComponent<PlayerStats>();
            }
        }

        public void BindAnimator(Animator characterAnimator)
        {
            animator = characterAnimator;
        }

        public void SetMovementLocked(bool locked)
        {
            _movementLocked = locked;
            if (locked)
            {
                CurrentPlanarSpeed = 0f;
                IsSprinting = false;
            }
        }

        void Update()
        {
            ProbeGround();
            ApplyGravity();

            Vector3 planar = Vector3.zero;
            if (!_movementLocked && GameInput.Instance != null)
            {
                planar = ComputePlanarVelocity();
            }

            Vector3 motion = planar + new Vector3(0f, _velocity.y, 0f);
            _controller.Move(motion * Time.deltaTime);
            UpdateAnimator(planar);
        }

        Vector3 ComputePlanarVelocity()
        {
            Vector2 input = GameInput.Instance.Move;
            Vector3 camForward = Vector3.forward;
            Vector3 camRight = Vector3.right;
            if (cameraTransform != null)
            {
                camForward = cameraTransform.forward;
                camRight = cameraTransform.right;
            }

            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            Vector3 wish = camForward * input.y + camRight * input.x;
            if (wish.sqrMagnitude > 1f)
            {
                wish.Normalize();
            }

            bool wantsSprint = GameInput.Instance.SprintHeld && wish.sqrMagnitude > 0.05f;
            bool canSprint = stats == null || stats.HasStamina;
            IsSprinting = wantsSprint && canSprint;
            if (IsSprinting && stats != null)
            {
                stats.TrySpendStamina(Time.deltaTime);
            }

            float speed = IsSprinting ? sprintSpeed : walkSpeed;
            Vector3 planar = wish * speed;
            CurrentPlanarSpeed = planar.magnitude;

            if (wish.sqrMagnitude > 0.001f)
            {
                Quaternion target = Quaternion.LookRotation(wish, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));
            }

            return planar;
        }

        void ProbeGround()
        {
            Vector3 origin = transform.position + Vector3.up * (groundedProbeRadius + 0.05f);
            IsGrounded = _controller.isGrounded || Physics.SphereCast(
                origin,
                groundedProbeRadius,
                Vector3.down,
                out _,
                groundedProbeDistance + 0.05f,
                groundMask,
                QueryTriggerInteraction.Ignore);
        }

        void ApplyGravity()
        {
            if (IsGrounded && _velocity.y < 0f)
            {
                _velocity.y = groundedStickForce;
            }
            else
            {
                _velocity.y += gravity * Time.deltaTime;
            }
        }

        void UpdateAnimator(Vector3 planar)
        {
            if (animator == null)
            {
                return;
            }

            float target = _movementLocked ? 0f : planar.magnitude;
            _animSpeed = Mathf.Lerp(_animSpeed, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
            animator.SetFloat(SpeedHash, _animSpeed);
            animator.SetBool(GroundedHash, IsGrounded);
            animator.SetBool(SprintHash, IsSprinting);

            Vector3 local = transform.InverseTransformDirection(planar);
            animator.SetFloat(MoveXHash, local.x);
            animator.SetFloat(MoveYHash, local.z);
        }
    }
}
