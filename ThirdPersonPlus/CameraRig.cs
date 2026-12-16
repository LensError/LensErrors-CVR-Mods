using ABI_RC.Core.Savior;
using ABI_RC.Core;
using ABI_RC.Core.Player;
using ABI_RC.Systems.Movement;
using UnityEngine;

namespace ThirdPersonPlus
{
    /// <summary>Camera polish: damped vertical pivot, speed pull-back, speed FOV, near-fade, shoulder offset.</summary>
    static class CameraRig
    {
        /// <summary>Smoothed 0..1 speed factor, updated once per frame by RigController.</summary>
        public static float SpeedT;

        // Vertical damping state
        static int _dampFrame = -1;
        static bool _dampInit;
        static float _hSmooth;
        static Vector3 _lastUp;

        static bool _frontApplied;

        public static bool IsFront(BetterCharacterLook look) =>
            Settings.Enabled && look.IsInThirdPerson && Settings.CameraPosition == Settings.CameraPositionOption.Front;

        /// <summary>Front camera: flip the camera in front of the pivot, looking back at the avatar.</summary>
        static void ApplyFront(BetterCharacterLook look, Camera cam)
        {
            Transform t = cam.transform;
            if (IsFront(look))
            {
                Vector3 p = t.localPosition;
                p.z = -p.z;
                t.localPosition = p;
                t.localRotation = Quaternion.Euler(0f, 180f, 0f);
                _frontApplied = true;
            }
            else if (_frontApplied)
            {
                t.localRotation = Quaternion.identity;
                _frontApplied = false;
            }
        }

        /// <summary>Prefix of ApplyCollisionToTarget: cast the collision ray the other way for the front camera.</summary>
        public static void CollisionPrefix(BetterCharacterLook look, out Quaternion? state)
        {
            state = null;
            if (!Game.Ready || !IsFront(look))
                return;
            var pivot = Game.Pivot(look);
            if (pivot == null)
                return;
            state = pivot.rotation;
            pivot.rotation *= Quaternion.Euler(0f, 180f, 0f);
        }

        public static void CollisionPostfix(BetterCharacterLook look, Quaternion? state)
        {
            if (!state.HasValue || !Game.Ready)
                return;
            var pivot = Game.Pivot(look);
            if (pivot != null)
                pivot.rotation = state.Value;
        }

        /// <summary>Postfix of BetterCharacterLook.ApplyCameraLocalPosition (final camera placement).</summary>
        public static void ApplyPlacement(BetterCharacterLook look)
        {
            if (!Game.Ready)
                return;

            var cam = Game.DesktopCamera(look);
            if (cam != null)
                ApplyFront(look, cam);

            if (!Settings.Enabled || !look.IsInThirdPerson
                || MetaPort.Instance == null || MetaPort.Instance.isUsingVr)
            {
                _dampInit = false;
                return;
            }

            var body = BetterBetterCharacterController.Instance;
            if (cam == null || body == null)
                return;

            float scale = Mathf.Max(0.01f, Game.AvatarScale(look));
            Transform t = cam.transform;

            // Speed pull-back, only while the camera has its full free distance (never into a wall).
            float desired = Game.DesiredDistance(look);
            float actual = Game.ActualDistance(look);
            float free = desired > 0.001f ? Mathf.InverseLerp(0.9f, 1f, actual / desired) : 0f;
            float pull = Settings.PullBack * SpeedT * scale * free;
            if (pull > 0.0001f)
            {
                Vector3 lp = t.localPosition;
                lp.z -= IsFront(look) ? -pull : pull;
                t.localPosition = lp;
            }

            // Vertical damping: smooth only the body root height (stairs, small steps), not eye height (crouch).
            // Airborne it decays quickly instead, so jumps never lag and then snap.
            Transform bt = body.transform;
            Vector3 up = bt.up;
            float hBody = Vector3.Dot(bt.position, up);

            if (_dampFrame != Time.frameCount)
            {
                _dampFrame = Time.frameCount;
                float hl = Settings.VerticalHalfLife;
                float diff = hBody - _hSmooth;
                bool snap = !_dampInit
                    || hl <= 0.0001f
                    || Vector3.Angle(up, _lastUp) > 0.5f
                    || Mathf.Abs(diff) > 1.5f * scale;
                if (snap)
                {
                    _hSmooth = hBody;
                    _dampInit = true;
                }
                else
                {
                    if (!body.IsGrounded())
                        hl = Mathf.Min(hl, 0.04f);
                    _hSmooth = hBody + (_hSmooth - hBody) * Mathf.Pow(2f, -Time.deltaTime / hl);
                    float max = 0.3f * scale;
                    _hSmooth = Mathf.Clamp(_hSmooth, hBody - max, hBody + max);
                }
                _lastUp = up;
            }

            float offset = _hSmooth - hBody;
            if (Mathf.Abs(offset) > 0.00001f)
                t.position += up * offset;
        }
    }
}
