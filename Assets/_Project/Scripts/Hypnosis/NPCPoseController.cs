using UnityEngine;

namespace GameTrial.Hypnosis
{
    /// <summary>
    /// Procedural greybox postures: Stand, Sit, Wave, Rest.
    /// </summary>
    public sealed class NPCPoseController : MonoBehaviour
    {
        [SerializeField] Transform body;
        [SerializeField] Transform outfit;
        [SerializeField] Transform head;
        [SerializeField] Transform hair;
        [SerializeField] Transform accent;
        [SerializeField] Transform leftArm;
        [SerializeField] Transform rightArm;

        PoseSnapshot _stand;
        NpcPose _pose = NpcPose.Stand;
        float _waveTime;
        Animator _humanoid;
        Transform _humanoidHips;
        Transform _humanoidRightArm;
        Vector3 _hipsStandLocal;
        Quaternion _rightArmStandLocal;

        public NpcPose CurrentPose => _pose;

        public void Configure(
            Transform bodyTransform,
            Transform outfitTransform,
            Transform headTransform,
            Transform hairTransform,
            Transform accentTransform,
            Transform leftArmTransform,
            Transform rightArmTransform)
        {
            body = bodyTransform;
            outfit = outfitTransform;
            head = headTransform;
            hair = hairTransform;
            accent = accentTransform;
            leftArm = leftArmTransform;
            rightArm = rightArmTransform;
            CaptureStand();
        }

        void Awake()
        {
            CaptureStand();
        }

        public void BindHumanoid(Animator animator)
        {
            _humanoid = animator;
            if (_humanoid == null || !_humanoid.isHuman)
            {
                return;
            }

            _humanoidHips = _humanoid.GetBoneTransform(HumanBodyBones.Hips);
            _humanoidRightArm = _humanoid.GetBoneTransform(HumanBodyBones.RightUpperArm);
            if (_humanoidHips != null)
            {
                _hipsStandLocal = _humanoidHips.localPosition;
            }

            if (_humanoidRightArm != null)
            {
                _rightArmStandLocal = _humanoidRightArm.localRotation;
            }
        }

        void Update()
        {
            if (_pose != NpcPose.Wave)
            {
                return;
            }

            _waveTime += Time.deltaTime * 6f;
            if (_humanoidRightArm != null)
            {
                _humanoidRightArm.localRotation = _rightArmStandLocal * Quaternion.Euler(0f, 0f, -35f + Mathf.Sin(_waveTime) * 28f);
                return;
            }

            if (rightArm == null)
            {
                return;
            }

            Vector3 euler = _stand.rightArmRot.eulerAngles;
            rightArm.localRotation = Quaternion.Euler(euler.x, euler.y, -35f + Mathf.Sin(_waveTime) * 28f);
        }

        public void SetPose(NpcPose pose)
        {
            _pose = pose;
            ApplyPose();
        }

        public NpcPose CycleNext()
        {
            int next = ((int)_pose + 1) % 4;
            SetPose((NpcPose)next);
            return _pose;
        }

        void CaptureStand()
        {
            _stand = PoseSnapshot.Capture(body, outfit, head, hair, accent, leftArm, rightArm);
        }

        void ApplyPose()
        {
            if (_humanoid != null && _humanoid.isHuman)
            {
                ApplyHumanoidPose();
                return;
            }

            _stand.Restore(body, outfit, head, hair, accent, leftArm, rightArm);
            switch (_pose)
            {
                case NpcPose.Sit:
                    OffsetY(body, -0.28f);
                    OffsetY(outfit, -0.28f);
                    OffsetY(head, -0.32f);
                    OffsetY(hair, -0.32f);
                    OffsetY(accent, -0.28f);
                    OffsetY(leftArm, -0.22f);
                    OffsetY(rightArm, -0.22f);
                    break;
                case NpcPose.Wave:
                    if (rightArm != null)
                    {
                        rightArm.localRotation = Quaternion.Euler(0f, 0f, -50f);
                    }
                    break;
                case NpcPose.Rest:
                    if (body != null)
                    {
                        body.localRotation = Quaternion.Euler(78f, 0f, 0f);
                        body.localPosition = new Vector3(0f, 0.38f, 0.15f);
                    }

                    ApplyRestRemainder();
                    break;
            }
        }

        void ApplyRestRemainder()
        {
            if (outfit != null)
            {
                outfit.localRotation = Quaternion.Euler(78f, 0f, 0f);
                outfit.localPosition = new Vector3(0f, 0.36f, 0.12f);
            }

            if (head != null)
            {
                head.localPosition = new Vector3(0f, 0.42f, 0.72f);
            }

            if (hair != null)
            {
                hair.localPosition = new Vector3(0f, 0.5f, 0.78f);
            }

            OffsetY(leftArm, -0.4f);
            OffsetY(rightArm, -0.4f);
        }

        void ApplyHumanoidPose()
        {
            if (_humanoidHips != null)
            {
                _humanoidHips.localPosition = _hipsStandLocal;
            }

            if (_humanoidRightArm != null)
            {
                _humanoidRightArm.localRotation = _rightArmStandLocal;
            }

            switch (_pose)
            {
                case NpcPose.Sit:
                    if (_humanoidHips != null)
                    {
                        _humanoidHips.localPosition = _hipsStandLocal + new Vector3(0f, -0.28f, 0f);
                    }
                    break;
                case NpcPose.Wave:
                    if (_humanoidRightArm != null)
                    {
                        _humanoidRightArm.localRotation = _rightArmStandLocal * Quaternion.Euler(0f, 0f, -50f);
                    }
                    break;
                case NpcPose.Rest:
                    if (_humanoidHips != null)
                    {
                        _humanoidHips.localPosition = _hipsStandLocal + new Vector3(0f, -0.42f, 0.1f);
                    }
                    break;
            }
        }

        static void OffsetY(Transform target, float delta)
        {
            if (target == null)
            {
                return;
            }

            Vector3 pos = target.localPosition;
            pos.y += delta;
            target.localPosition = pos;
        }

        struct PoseSnapshot
        {
            public Vector3 bodyPos, outfitPos, headPos, hairPos, accentPos, leftArmPos, rightArmPos;
            public Quaternion bodyRot, outfitRot, headRot, hairRot, accentRot, leftArmRot, rightArmRot;

            public static PoseSnapshot Capture(
                Transform body,
                Transform outfit,
                Transform head,
                Transform hair,
                Transform accent,
                Transform leftArm,
                Transform rightArm)
            {
                PoseSnapshot snap = new PoseSnapshot();
                CaptureOne(body, out snap.bodyPos, out snap.bodyRot);
                CaptureOne(outfit, out snap.outfitPos, out snap.outfitRot);
                CaptureOne(head, out snap.headPos, out snap.headRot);
                CaptureOne(hair, out snap.hairPos, out snap.hairRot);
                CaptureOne(accent, out snap.accentPos, out snap.accentRot);
                CaptureOne(leftArm, out snap.leftArmPos, out snap.leftArmRot);
                CaptureOne(rightArm, out snap.rightArmPos, out snap.rightArmRot);
                return snap;
            }

            public void Restore(
                Transform body,
                Transform outfit,
                Transform head,
                Transform hair,
                Transform accent,
                Transform leftArm,
                Transform rightArm)
            {
                RestoreOne(body, bodyPos, bodyRot);
                RestoreOne(outfit, outfitPos, outfitRot);
                RestoreOne(head, headPos, headRot);
                RestoreOne(hair, hairPos, hairRot);
                RestoreOne(accent, accentPos, accentRot);
                RestoreOne(leftArm, leftArmPos, leftArmRot);
                RestoreOne(rightArm, rightArmPos, rightArmRot);
            }

            static void CaptureOne(Transform target, out Vector3 pos, out Quaternion rot)
            {
                if (target == null)
                {
                    pos = Vector3.zero;
                    rot = Quaternion.identity;
                    return;
                }

                pos = target.localPosition;
                rot = target.localRotation;
            }

            static void RestoreOne(Transform target, Vector3 pos, Quaternion rot)
            {
                if (target == null)
                {
                    return;
                }

                target.localPosition = pos;
                target.localRotation = rot;
            }
        }
    }
}
