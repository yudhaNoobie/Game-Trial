using UnityEngine;
using UnityEngine.AI;

namespace GameTrial.NPC
{
    public enum NPCFollowState
    {
        Idle = 0,
        Following = 1,
        Staying = 2
    }

    /// <summary>
    /// NavMesh follow AI with a transform-steering fallback when the mesh is not baked.
    /// </summary>
    public sealed class NPCFollowAgent : MonoBehaviour
    {
        [SerializeField] Transform followTarget;
        [SerializeField] NavMeshAgent agent;
        [SerializeField] Animator animator;
        [SerializeField] float followDistance = 2.4f;
        [SerializeField] float stopThreshold = 1.6f;
        [SerializeField] float repathInterval = 0.2f;
        [SerializeField] float fallbackSpeed = 3.4f;
        [SerializeField] float rotationSharpness = 10f;
        [SerializeField] float navMeshSampleRadius = 1.5f;

        NPCFollowState _state = NPCFollowState.Idle;
        float _repathTimer;
        Vector3 _stayPoint;
        bool _usingNavMesh;
        bool _frozen;
        bool _sleeping;
        bool _alertRetreat;
        float _alertTimer;
        Vector3 _alertDestination;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int WalkingHash = Animator.StringToHash("Walking");

        public NPCFollowState State => _state;
        public bool IsFollowing => _state == NPCFollowState.Following;
        public bool IsFrozen => _frozen;
        public bool IsSleeping => _sleeping;
        public bool IsAlertRetreating => _alertRetreat;
        public float CurrentSpeed { get; private set; }

        public void Configure(Transform target, NavMeshAgent navAgent, Animator characterAnimator)
        {
            followTarget = target;
            agent = navAgent;
            animator = characterAnimator;
        }

        void Awake()
        {
            if (agent == null)
            {
                agent = GetComponent<NavMeshAgent>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            _stayPoint = transform.position;
            RefreshNavMeshUsage();
        }

        public void BindAnimator(Animator characterAnimator)
        {
            animator = characterAnimator;
        }

        public void SetFollowTarget(Transform target)
        {
            followTarget = target;
        }

        public void BeginFollow()
        {
            _state = NPCFollowState.Following;
            RefreshNavMeshUsage();
            if (_usingNavMesh && agent != null)
            {
                agent.isStopped = false;
            }
        }

        public void StayHere()
        {
            _state = NPCFollowState.Staying;
            _stayPoint = transform.position;
            Halt();
        }

        public void ToggleFollow()
        {
            if (_state == NPCFollowState.Following)
            {
                StayHere();
            }
            else
            {
                BeginFollow();
            }
        }

        public void SetFrozen(bool frozen)
        {
            _frozen = frozen;
            if (_frozen)
            {
                CurrentSpeed = 0f;
                Halt();
            }
        }

        public void SetSleeping(bool sleeping)
        {
            _sleeping = sleeping;
            if (_sleeping)
            {
                _state = NPCFollowState.Staying;
                CurrentSpeed = 0f;
                Halt();
            }
        }

        public void BeginAlertRetreat(Vector3 awayFrom, float duration, float distance)
        {
            _alertRetreat = true;
            _alertTimer = Mathf.Max(0.5f, duration);
            Vector3 away = transform.position - awayFrom;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
            {
                away = -transform.forward;
            }

            _alertDestination = transform.position + away.normalized * Mathf.Max(2f, distance);
            _state = NPCFollowState.Staying;
        }

        void Update()
        {
            RefreshNavMeshUsage();

            if (_frozen || _sleeping)
            {
                CurrentSpeed = 0f;
                Halt();
                UpdateAnimator();
                return;
            }

            if (_alertRetreat)
            {
                TickAlertRetreat();
                UpdateAnimator();
                return;
            }

            if (_state == NPCFollowState.Following && followTarget != null)
            {
                TickFollow();
            }
            else
            {
                CurrentSpeed = 0f;
                Halt();
            }

            UpdateAnimator();
        }

        void TickAlertRetreat()
        {
            _alertTimer -= Time.deltaTime;
            if (_usingNavMesh && agent != null)
            {
                _repathTimer -= Time.deltaTime;
                if (_repathTimer <= 0f)
                {
                    _repathTimer = repathInterval;
                    if (NavMesh.SamplePosition(_alertDestination, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
                    {
                        agent.isStopped = false;
                        agent.SetDestination(hit.position);
                    }
                }

                CurrentSpeed = agent.velocity.magnitude;
            }
            else
            {
                SteerFallback(_alertDestination);
            }

            if (_alertTimer <= 0f || PlanarDistance(transform.position, _alertDestination) <= 0.45f)
            {
                _alertRetreat = false;
                CurrentSpeed = 0f;
                Halt();
            }
        }

        void TickFollow()
        {
            Vector3 targetPos = followTarget.position;
            float distance = PlanarDistance(transform.position, targetPos);

            if (distance <= stopThreshold)
            {
                CurrentSpeed = 0f;
                Halt();
                FaceTowards(targetPos);
                return;
            }

            Vector3 destination = targetPos;
            Vector3 away = transform.position - targetPos;
            away.y = 0f;
            if (away.sqrMagnitude > 0.001f)
            {
                destination = targetPos + away.normalized * followDistance;
            }

            if (_usingNavMesh && agent != null)
            {
                _repathTimer -= Time.deltaTime;
                if (_repathTimer <= 0f)
                {
                    _repathTimer = repathInterval;
                    if (NavMesh.SamplePosition(destination, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
                    {
                        agent.isStopped = false;
                        agent.SetDestination(hit.position);
                    }
                    else
                    {
                        SteerFallback(destination);
                    }
                }

                CurrentSpeed = agent.velocity.magnitude;
            }
            else
            {
                SteerFallback(destination);
            }
        }

        void SteerFallback(Vector3 destination)
        {
            if (agent != null && agent.enabled)
            {
                agent.enabled = false;
            }

            Vector3 pos = transform.position;
            Vector3 next = Vector3.MoveTowards(pos, new Vector3(destination.x, pos.y, destination.z), fallbackSpeed * Time.deltaTime);
            Vector3 delta = next - pos;
            transform.position = next;
            CurrentSpeed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            if (delta.sqrMagnitude > 0.0001f)
            {
                FaceTowards(pos + delta);
            }
        }

        void Halt()
        {
            if (_usingNavMesh && agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }
        }

        void FaceTowards(Vector3 worldPoint)
        {
            Vector3 flat = worldPoint - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Quaternion target = Quaternion.LookRotation(flat.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));
        }

        void RefreshNavMeshUsage()
        {
            _usingNavMesh = agent != null && agent.enabled && agent.isOnNavMesh;
        }

        void UpdateAnimator()
        {
            if (animator == null)
            {
                return;
            }

            animator.SetFloat(SpeedHash, CurrentSpeed);
            animator.SetBool(WalkingHash, CurrentSpeed > 0.15f);
        }

        static float PlanarDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
