using ABI_RC.Core.Savior;
using ABI_RC.Systems.IK;
using System;
using ABI_RC.Core.Player;
using ABI_RC.Systems.InputManagement;
using ABI_RC.Systems.Movement;
using MelonLoader;
using UnityEngine;

namespace ThirdPersonPlus
{
    /// <summary>
    /// Decoupled free-orbit: camera orbits independently (native independent head turn), the body turns
    /// toward the camera-relative move direction. Body heading is held when idle.
    /// </summary>
    static class Orbit
    {
        public static bool Active { get; private set; }

        static bool _savedHeadTurn;
        static bool _hasMove;
        static float _moveMag;
        static bool _warned;
        static bool _lookDirValid;
        static Vector3 _lookDir;
        static int _lookFrame = -1;

        static bool ShouldBeActive(BetterBetterCharacterController c, BetterCharacterLook look)
        {
            if (!Settings.Enabled || !Settings.FreeOrbit)
                return false;
            if (MetaPort.Instance == null || MetaPort.Instance.isUsingVr)
                return false;
            if (!look.IsInThirdPerson || !look.IsThirdPersonAllowed)
                return false;
            if (Settings.CameraPosition == Settings.CameraPositionOption.Front)
                return false;
            if (c.IsSitting() || c.IsFlying() || c.IsSwimming() || c.UseZeroGravityControls)
                return false;
            if (c.IsControllingCameraDrone || c.IsHoloPorting())
                return false;
            return !Game.HoldingObject();
        }

        public static void Pre(BetterBetterCharacterController c)
        {
            _hasMove = false;
            if (!Game.Ready)
                return;

            var look = c.CharacterLook;
            if (look == null)
                return;

            bool want = ShouldBeActive(c, look);
            if (want && !Active)
                Enter(look);
            else if (!want && Active)
                Exit(c, look);

            if (!Active)
                return;

            var im = CVRInputManager.Instance;
            if (im == null || !c.CanMove())
                return;

            Vector3 mv = im.movementVector;
            var planar = new Vector3(mv.x, 0f, mv.z);
            float mag = planar.magnitude;
            if (mag < 0.01f)
                return;

            // Desired move direction in the body's current local space (camera yaw is local to the body).
            float camYaw = Game.FollowAngleY(look);
            Vector3 dirLocal = Quaternion.Euler(0f, camYaw, 0f) * (planar / mag);

            float delta = Mathf.Atan2(dirLocal.x, dirLocal.z) * Mathf.Rad2Deg;
            float applied = 0f;
            if (c.CanRotate())
            {
                float maxStep = Settings.TurnSpeed * Time.deltaTime;
                applied = Mathf.Clamp(delta, -maxStep, maxStep);
                if (Mathf.Abs(applied) > 0.001f)
                {
                    c.AddYawInput(applied);
                    // Keep the camera fixed in world space: the pivot is a child of the body.
                    Game.FollowAngleY(look) -= applied;
                    Game.TargetAngleY(look) -= applied;
                }
                else
                {
                    applied = 0f;
                }
            }

            // World velocity stays correct regardless of how far the body has turned so far.
            Vector3 newLocal = Quaternion.Euler(0f, -applied, 0f) * dirLocal;
            im.movementVector = new Vector3(newLocal.x * mag, mv.y, newLocal.z * mag);
            _hasMove = true;
            _moveMag = mag;
        }

        /// <summary>After native movement consumed the vector: feed the animator forward-only input.</summary>
        public static void Post()
        {
            if (!_hasMove)
                return;
            _hasMove = false;

            var im = CVRInputManager.Instance;
            if (im == null)
                return;

            Vector3 mv = im.movementVector;
            im.movementVector = new Vector3(0f, mv.y, _moveMag);
        }

        /// <summary>Force native independent head turn while orbiting (runs after the native toggle logic).</summary>
        public static void ForceHeadTurn(BetterCharacterLook look)
        {
            if (Active && Game.Ready)
                Game.SetHeadTurn(look, true);
        }

        /// <summary>
        /// Replaces the native look-at update while orbiting. Native flips the look target to face the camera
        /// when the camera is behind-ish, and that flip slerps through antipodal vectors (head spins).
        /// Here the head follows the camera yaw only while it is within the neck range, fading to body-forward.
        /// Returns false to skip the native method.
        /// </summary>
        public static bool LookAtPrefix(IKSystem ik)
        {
            if (!Active || !Game.Ready)
            {
                _lookDirValid = false;
                return true;
            }

            // Same origin the game uses: it aims at head position plus a unit direction.
            var lookAt = Game.IkLookAt(ik);
            var headBone = lookAt == null ? null : lookAt.solver.head;
            if (headBone == null || headBone.transform == null)
                return true;

            Vector3 origin = headBone.transform.position;
            if (!TryGetLookDirection(lookAt.solver.IKPosition - origin, out Vector3 dir))
                return true;

            lookAt.solver.IKPosition = origin + dir;
            return false;
        }

        /// <summary>
        /// Orbit-safe head look direction: follows the camera yaw (and half its pitch) while the camera is within
        /// the neck range, fading to body-forward behind the avatar. Smoothed once per frame.
        /// </summary>
        public static bool TryGetLookDirection(Vector3 currentGuess, out Vector3 dir)
        {
            dir = Vector3.forward;
            if (!Active || !Game.Ready)
            {
                _lookDirValid = false;
                return false;
            }

            var c = BetterBetterCharacterController.Instance;
            var look = c == null ? null : c.CharacterLook;
            if (look == null)
                return false;

            if (_lookFrame != Time.frameCount || !_lookDirValid)
            {
                float yaw = Mathf.DeltaAngle(0f, Game.FollowAngleY(look));
                float w = Mathf.InverseLerp(120f, 60f, Mathf.Abs(yaw));
                Quaternion q = c.transform.rotation * Quaternion.Euler(Game.FollowAngleX(look) * 0.5f, yaw * w, 0f);
                Vector3 target = q * Vector3.forward;

                if (!_lookDirValid)
                {
                    _lookDir = currentGuess.sqrMagnitude > 0.0001f ? currentGuess.normalized : target;
                    _lookDirValid = true;
                }

                float k = 1f - Mathf.Pow(2f, -Time.deltaTime / 0.08f);
                _lookDir = Vector3.Slerp(_lookDir, target, k);
                _lookFrame = Time.frameCount;
            }

            dir = _lookDir;
            return true;
        }

        static void Enter(BetterCharacterLook look)
        {
            _savedHeadTurn = look.IndependentHeadTurn;
            Game.SetHeadTurn(look, true);
            Active = true;
        }

        static void Exit(BetterBetterCharacterController c, BetterCharacterLook look)
        {
            Active = false;
            _hasMove = false;

            try
            {
                // Make the body face where the camera is looking so the view does not swing back.
                if (c.CanRotate() && !c.IsSitting())
                {
                    float yaw = Game.FollowAngleY(look);
                    if (Mathf.Abs(yaw) > 0.01f)
                        c.AddYawInput(yaw);
                    Game.FollowAngleY(look) = 0f;
                    Game.TargetAngleY(look) = 0f;
                    Game.FollowVelocityY(look) = 0f;
                }

                // Native non-independent look would sweep pitch back to a stale manual angle.
                Game.ManualAngleX(look) = Game.TargetAngleX(look);
                Game.SetHeadTurn(look, _savedHeadTurn);
            }
            catch (Exception ex)
            {
                if (!_warned)
                {
                    _warned = true;
                    MelonLogger.Error($"[ThirdPersonPlus] Orbit exit failed: {ex.Message}");
                }
            }
        }

        public static void Reset()
        {
            var c = BetterBetterCharacterController.Instance;
            if (Active && c != null && c.CharacterLook != null && Game.Ready)
                Exit(c, c.CharacterLook);
            Active = false;
        }
    }
}
