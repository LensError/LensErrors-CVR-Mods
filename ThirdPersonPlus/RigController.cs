using System.Linq;
using ABI_RC.Core.Savior;
using ABI_RC.Systems.Movement;
using MelonLoader;
using UnityEngine;

namespace ThirdPersonPlus
{
    [DisallowMultipleComponent]
    class RigController : MonoBehaviour
    {
        // Shoulder
        bool _offsetApplied;
        Vector2 _origOffset;
        float _sideT = 1f;

        // Speed
        Vector3 _lastPos;
        bool _hasLastPos;

        // FOV
        float _fovBase;
        float _fovApplied;
        bool _fovActive;
        float _fovT;

        bool _warnedTpo;

        void Awake()
        {
            Settings.OnChanged += OnSettingsChanged;
            _sideT = SideTarget();
        }

        void OnDestroy()
        {
            Settings.OnChanged -= OnSettingsChanged;
            Restore();
        }

        void OnSettingsChanged()
        {
            if (!Settings.Enabled)
                Restore();
        }

        static float SideTarget()
        {
            switch (Settings.CameraPosition)
            {
                case Settings.CameraPositionOption.Left: return -1f;
                case Settings.CameraPositionOption.Right: return 1f;
                default: return 0f;
            }
        }

        static BetterCharacterLook GetLook()
        {
            var c = BetterBetterCharacterController.Instance;
            return c == null ? null : c.CharacterLook;
        }

        void Update()
        {
            var c = BetterBetterCharacterController.Instance;
            var look = c == null ? null : c.CharacterLook;
            if (look == null || !Game.Ready)
                return;

            WarnAboutThirdPersonOptions();
            TpoFeatures.Update(look);
            UpdateSpeed(c, look);
            ApplyShoulder(look);
        }

        void LateUpdate()
        {
            var look = GetLook();
            if (look == null || !Game.Ready)
                return;

            ApplyFov(look);
        }

        void WarnAboutThirdPersonOptions()
        {
            if (_warnedTpo)
                return;
            _warnedTpo = true;
            WarnAboutTrueDesktopHead();
            if (MelonBase.RegisteredMelons.Any(m => m.Info.Name == "ThirdPersonOptions"))
                MelonLogger.Warning("[ThirdPersonPlus] ThirdPersonOptions is loaded. ThirdPersonPlus includes all its features, remove ThirdPersonOptions.dll to avoid conflicts.");
        }

        static void WarnAboutTrueDesktopHead()
        {
            if (MelonBase.RegisteredMelons.Any(m => m.Info.Name == "TrueDesktopHead"))
                MelonLogger.Warning("[ThirdPersonPlus] TrueDesktopHead is loaded. ThirdPersonPlus includes it, remove TrueDesktopHead.dll to avoid both driving the head.");
        }

        void UpdateSpeed(BetterBetterCharacterController c, BetterCharacterLook look)
        {
            float dt = Time.deltaTime;
            Vector3 p = c.transform.position;
            float v = 0f;
            float scale = Mathf.Max(0.01f, Game.AvatarScale(look));

            if (_hasLastPos && dt > 0.0001f)
            {
                Vector3 d = Vector3.ProjectOnPlane(p - _lastPos, c.transform.up);
                // Ignore teleports.
                if (d.magnitude < 3f * scale)
                    v = d.magnitude / dt / scale;
            }
            _lastPos = p;
            _hasLastPos = true;

            float r = Settings.SpeedRef;
            float target = Mathf.Clamp01(Mathf.InverseLerp(0.35f * r, r, v));
            CameraRig.SpeedT = target + (CameraRig.SpeedT - target) * Mathf.Pow(2f, -dt / 0.25f);
        }

        void ApplyShoulder(BetterCharacterLook look)
        {
            if (!Settings.Enabled || !look.IsInThirdPerson)
            {
                RestoreOffset(look);
                return;
            }

            if (!_offsetApplied)
            {
                _origOffset = look.ThirdPersonLocalOffset;
                _offsetApplied = true;
            }

            float target = SideTarget();
            _sideT = target + (_sideT - target) * Mathf.Pow(2f, -Time.deltaTime / 0.06f);
            look.ThirdPersonLocalOffset = new Vector2(_sideT * Settings.ShoulderOffset, Settings.ShoulderHeight);
        }

        void RestoreOffset(BetterCharacterLook look)
        {
            if (!_offsetApplied)
                return;
            look.ThirdPersonLocalOffset = _origOffset;
            _offsetApplied = false;
        }

        void ApplyFov(BetterCharacterLook look)
        {
            var cam = Game.DesktopCamera(look);
            if (cam == null)
                return;

            bool want = Settings.Enabled && look.IsInThirdPerson && Settings.FovBump > 0.01f;
            float targetT = want ? CameraRig.SpeedT : 0f;
            _fovT = targetT + (_fovT - targetT) * Mathf.Pow(2f, -Time.deltaTime / 0.1f);

            if (!_fovActive)
            {
                if (_fovT < 0.001f)
                    return;
                _fovBase = cam.fieldOfView;
                _fovActive = true;
            }
            else if (!Mathf.Approximately(cam.fieldOfView, _fovApplied))
            {
                // Native code rewrote the FOV: that is the new base.
                _fovBase = cam.fieldOfView;
            }

            if (!want && _fovT < 0.001f)
            {
                cam.fieldOfView = _fovBase;
                _fovActive = false;
                return;
            }

            _fovApplied = _fovBase + Settings.FovBump * _fovT;
            cam.fieldOfView = _fovApplied;
            _fovApplied = cam.fieldOfView;
        }

        void Restore()
        {
            var look = GetLook();
            if (look != null && Game.Ready)
            {
                RestoreOffset(look);
                TpoFeatures.Restore(look);
                if (_fovActive)
                {
                    var cam = Game.DesktopCamera(look);
                    if (cam != null)
                        cam.fieldOfView = _fovBase;
                }
            }
            _fovActive = false;
            _fovT = 0f;
            CameraRig.SpeedT = 0f;
        }
    }
}
