using System;
using ABI_RC.Core.Player;
using ABI_RC.Core.Savior;
using ABI_RC.Systems.IK;
using ABI_RC.Systems.Movement;
using RootMotion.FinalIK;
using UnityEngine;

namespace ThirdPersonPlus
{
    /// <summary>
    /// True desktop head (ported from TrueDesktopHead): drives the neck and head bones straight from the view
    /// rotation after the look-at solve, instead of CVR's clamped point-aiming LookAtIK (75% head weight,
    /// flips past +/-90 deg). While orbiting, the orbit-safe look direction is used instead of the raw camera.
    /// </summary>
    static class HeadTracking
    {
        const float VanillaHeadWeight = IKSystem.LookAtHeadWeight;
        const float VanillaLookAtClamp = 0.5f;
        const float VanillaVrikHeadClamp = 0.2f;

        static LookAtIK _lookAtIk;
        static VRIK _vrik;
        static Transform _avatarRoot, _headBone, _neckBone;
        static Quaternion _headToRoot = Quaternion.identity;
        static Quaternion _neckToRoot = Quaternion.identity;
        static Vector2? _vanillaLeftRight, _vanillaUpDown;
        static bool _limitsApplied;

        static bool On => Settings.Enabled && Settings.TrueHead;

        public static void Init()
        {
            Settings.OnChanged += Apply;
        }

        public static void Shutdown()
        {
            Settings.OnChanged -= Apply;
            RestoreVanilla();
            Clear();
        }

        public static void OnLookAtSetup(Animator animator, LookAtIK lookAt)
        {
            Detach();
            _lookAtIk = lookAt;

            if (animator != null)
            {
                _avatarRoot = animator.transform;
                Quaternion inv = Quaternion.Inverse(_avatarRoot.rotation);
                _headBone = animator.GetBoneTransform(HumanBodyBones.Head);
                _headToRoot = _headBone != null ? inv * _headBone.rotation : Quaternion.identity;
                _neckBone = animator.GetBoneTransform(HumanBodyBones.Neck);
                _neckToRoot = _neckBone != null ? inv * _neckBone.rotation : Quaternion.identity;
            }
            else
            {
                _avatarRoot = _headBone = _neckBone = null;
            }

            if (_lookAtIk != null)
                _lookAtIk.onPostSolverUpdate.AddListener(OnPostSolve);

            Apply();
        }

        public static void OnVrikConfigured(VRIK vrik)
        {
            _vrik = vrik;
            Apply();
        }

        public static void OnAvatarDestroyed() => Clear();

        static void Clear()
        {
            Detach();
            _lookAtIk = null;
            _vrik = null;
            _avatarRoot = _headBone = _neckBone = null;
            _headToRoot = _neckToRoot = Quaternion.identity;
        }

        static void Detach()
        {
            if (_lookAtIk != null)
                _lookAtIk.onPostSolverUpdate.RemoveListener(OnPostSolve);
        }

        /// <summary>Applies the current settings. Safe to call at any time.</summary>
        public static void Apply()
        {
            if (!Game.Ready || (MetaPort.Instance != null && MetaPort.Instance.isUsingVr))
                return;

            if (On)
            {
                // Silence point-aiming LookAtIK so the post-solve bone pass owns head and neck.
                if (_lookAtIk != null && _lookAtIk.solver != null)
                {
                    _lookAtIk.solver.headWeight = 0f;
                    _lookAtIk.solver.bodyWeight = 0f;
                }

                if (_vrik != null && _vrik.solver != null && _vrik.solver.spine != null)
                    _vrik.solver.spine.headClampWeight = Settings.HeadClamp;
            }
            else
            {
                RestoreAim();
            }

            ApplyLimits();
        }

        static void RestoreAim()
        {
            if (_lookAtIk != null && _lookAtIk.solver != null)
            {
                _lookAtIk.solver.spine = Array.Empty<IKSolverLookAt.LookAtBone>();
                _lookAtIk.solver.headWeight = VanillaHeadWeight;
                _lookAtIk.solver.clampWeightHead = VanillaLookAtClamp;
                _lookAtIk.solver.clampWeight = VanillaLookAtClamp;
                _lookAtIk.solver.bodyWeight = 0f;
            }

            if (_vrik != null && _vrik.solver != null && _vrik.solver.spine != null)
                _vrik.solver.spine.headClampWeight = VanillaVrikHeadClamp;
        }

        static void RestoreVanilla()
        {
            RestoreAim();
            var look = GetLook();
            if (look == null || !Game.Ready)
                return;
            if (_vanillaLeftRight.HasValue)
                Game.LeftRightRange(look) = _vanillaLeftRight.Value;
            if (_vanillaUpDown.HasValue)
                Game.UpDownRange(look) = _vanillaUpDown.Value;
            _limitsApplied = false;
        }

        /// <summary>Opens the first-person look ranges to a full 360 degrees, or restores the vanilla ones.</summary>
        public static void ApplyLimits()
        {
            var look = GetLook();
            if (look == null || !Game.Ready)
                return;

            if (!_vanillaLeftRight.HasValue)
                _vanillaLeftRight = Game.LeftRightRange(look);
            if (!_vanillaUpDown.HasValue)
                _vanillaUpDown = Game.UpDownRange(look);

            if (Settings.Enabled && Settings.RemoveViewLimits)
            {
                Game.LeftRightRange(look) = new Vector2(-180f, 180f);
                Game.UpDownRange(look) = new Vector2(-180f, 180f);
                _limitsApplied = true;
            }
            else if (_limitsApplied)
            {
                Game.LeftRightRange(look) = _vanillaLeftRight.Value;
                Game.UpDownRange(look) = _vanillaUpDown.Value;
                _limitsApplied = false;
            }
        }

        static BetterCharacterLook GetLook()
        {
            var c = BetterBetterCharacterController.Instance;
            return c == null ? null : c.CharacterLook;
        }

        static void OnPostSolve()
        {
            if (!On || (MetaPort.Instance != null && MetaPort.Instance.isUsingVr))
                return;
            if (PlayerSetup.Instance != null && PlayerSetup.Instance.IsEmotePlaying)
                return;

            float ikWeight = _lookAtIk?.solver != null ? Mathf.Clamp01(_lookAtIk.solver.IKPositionWeight) : 1f;
            float weight = Settings.HeadWeight * ikWeight;
            if (_headBone == null || _avatarRoot == null || weight <= 0.001f)
                return;

            var look = GetLook();
            if (look == null || !Game.Ready)
                return;

            Quaternion target;
            if (!Settings.RawHead3P && Orbit.TryGetLookDirection(Vector3.zero, out Vector3 dir))
            {
                target = Quaternion.LookRotation(dir, BetterBetterCharacterController.Instance.transform.up);
            }
            else
            {
                var pivot = Game.Pivot(look);
                if (pivot == null)
                    return;
                target = pivot.rotation;
            }

            if (Settings.HeadClamp > 0f)
            {
                float max = Mathf.Lerp(180f, 30f, Settings.HeadClamp);
                target = Quaternion.RotateTowards(_avatarRoot.rotation, target, max);
            }

            if (_neckBone != null && Settings.NeckShare > 0f)
                _neckBone.rotation = Quaternion.Slerp(_neckBone.rotation, target * _neckToRoot, weight * Settings.NeckShare);

            _headBone.rotation = Quaternion.Slerp(_headBone.rotation, target * _headToRoot, weight);
        }
    }
}
