using System;
using MelonLoader;
using UnityEngine;

namespace ThirdPersonPlus
{
    static class Settings
    {
        /// <summary>Order is the Ctrl+Y cycle order.</summary>
        public enum CameraPositionOption { Left, Center, Right, Front }

        public enum ModifierKeyOption
        {
            LeftCtrl, RightCtrl, LeftShift, RightShift, LeftAlt, RightAlt, F, G, T, None,
        }

        public static readonly string[] CameraPositionNames = { "Left", "Center", "Right", "Front" };

        public static readonly string[] ModifierNames =
            { "Left Ctrl", "Right Ctrl", "Left Shift", "Right Shift", "Left Alt", "Right Alt", "F", "G", "T", "None" };

        static readonly KeyCode[] ModifierCodes =
        {
            KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftShift, KeyCode.RightShift,
            KeyCode.LeftAlt, KeyCode.RightAlt, KeyCode.F, KeyCode.G, KeyCode.T, KeyCode.None,
        };

        public static event Action OnChanged;

        // General
        public static bool Enabled => _enabled.Value;
        public static bool FreeOrbit => _freeOrbit.Value;
        public static float TurnSpeed => _turnSpeed.Value;

        // Camera
        public static CameraPositionOption CameraPosition => _cameraPosition.Value;
        public static float ShoulderOffset => _shoulderOffset.Value;
        public static float ShoulderHeight => _shoulderHeight.Value;

        // Motion
        public static float VerticalHalfLife => _verticalHalfLife.Value;
        public static float PullBack => _pullBack.Value;
        public static float FovBump => _fovBump.Value;
        public static float SpeedRef => _speedRef.Value;

        // Shortcuts
        public static bool CtrlTToggle => _ctrlTToggle.Value;
        public static bool MiddleClickZoom => _middleClickZoom.Value;
        public static ModifierKeyOption ScrollModifier => _scrollModifier.Value;
        public static KeyCode ScrollModifierKey => ModifierCodes[(int)_scrollModifier.Value];

        // Head
        public static bool TrueHead => _trueHead.Value;
        public static float HeadWeight => _headWeight.Value;
        public static float HeadClamp => _headClamp.Value;
        public static float NeckShare => _neckShare.Value;
        public static bool RawHead3P => _rawHead3P.Value;
        public static bool RemoveViewLimits => _removeViewLimits.Value;

        static MelonPreferences_Entry<bool> _enabled;
        static MelonPreferences_Entry<bool> _freeOrbit;
        static MelonPreferences_Entry<float> _turnSpeed;
        static MelonPreferences_Entry<CameraPositionOption> _cameraPosition;
        static MelonPreferences_Entry<float> _shoulderOffset;
        static MelonPreferences_Entry<float> _shoulderHeight;
        static MelonPreferences_Entry<float> _verticalHalfLife;
        static MelonPreferences_Entry<float> _pullBack;
        static MelonPreferences_Entry<float> _fovBump;
        static MelonPreferences_Entry<float> _speedRef;
        static MelonPreferences_Entry<bool> _ctrlTToggle;
        static MelonPreferences_Entry<bool> _middleClickZoom;
        static MelonPreferences_Entry<ModifierKeyOption> _scrollModifier;
        static MelonPreferences_Entry<bool> _trueHead;
        static MelonPreferences_Entry<float> _headWeight;
        static MelonPreferences_Entry<float> _headClamp;
        static MelonPreferences_Entry<float> _neckShare;
        static MelonPreferences_Entry<bool> _rawHead3P;
        static MelonPreferences_Entry<bool> _removeViewLimits;

        public static void Init()
        {
            var c = MelonPreferences.CreateCategory("TPPLUS", "Third Person Plus");

            _enabled = c.CreateEntry("Enabled", true, null, null, true);
            _freeOrbit = c.CreateEntry("FreeOrbit", true, null, null, true);
            _turnSpeed = c.CreateEntry("TurnSpeed", 720f, null, null, true);
            _cameraPosition = c.CreateEntry("CameraPosition", CameraPositionOption.Right, null, null, true);
            _shoulderOffset = c.CreateEntry("ShoulderOffset", 0.45f, null, null, true);
            _shoulderHeight = c.CreateEntry("ShoulderHeight", 0.05f, null, null, true);
            _verticalHalfLife = c.CreateEntry("VerticalHalfLife", 0.12f, null, null, true);
            _pullBack = c.CreateEntry("PullBack", 0.35f, null, null, true);
            _fovBump = c.CreateEntry("FovBump", 6f, null, null, true);
            _speedRef = c.CreateEntry("SpeedRef", 7f, null, null, true);
            _ctrlTToggle = c.CreateEntry("CtrlTToggle", true, null, null, true);
            _middleClickZoom = c.CreateEntry("MiddleClickZoom", true, null, null, true);
            _scrollModifier = c.CreateEntry("ScrollModifier", ModifierKeyOption.LeftShift, null, null, true);
            _trueHead = c.CreateEntry("TrueHead", true, null, null, true);
            _headWeight = c.CreateEntry("HeadWeight", 1f, null, null, true);
            _headClamp = c.CreateEntry("HeadClamp", 0f, null, null, true);
            _neckShare = c.CreateEntry("NeckShare", 0.35f, null, null, true);
            _rawHead3P = c.CreateEntry("RawHead3P", false, null, null, true);
            _removeViewLimits = c.CreateEntry("RemoveViewLimits", false, null, null, true);
        }

        public static void SetEnabled(bool v) => Set(_enabled, v);
        public static void SetFreeOrbit(bool v) => Set(_freeOrbit, v);
        public static void SetTurnSpeed(float v) => Set(_turnSpeed, Mathf.Clamp(v, 90f, 1440f));
        public static void SetCameraPosition(CameraPositionOption v) => Set(_cameraPosition, v);
        public static void SetShoulderOffset(float v) => Set(_shoulderOffset, Mathf.Clamp(v, 0f, 1f));
        public static void SetShoulderHeight(float v) => Set(_shoulderHeight, Mathf.Clamp(v, -0.3f, 0.5f));
        public static void SetVerticalHalfLife(float v) => Set(_verticalHalfLife, Mathf.Clamp(v, 0f, 0.5f));
        public static void SetPullBack(float v) => Set(_pullBack, Mathf.Clamp(v, 0f, 1f));
        public static void SetFovBump(float v) => Set(_fovBump, Mathf.Clamp(v, 0f, 20f));
        public static void SetSpeedRef(float v) => Set(_speedRef, Mathf.Clamp(v, 2f, 20f));
        public static void SetCtrlTToggle(bool v) => Set(_ctrlTToggle, v);
        public static void SetMiddleClickZoom(bool v) => Set(_middleClickZoom, v);
        public static void SetScrollModifier(ModifierKeyOption v) => Set(_scrollModifier, v);
        public static void SetTrueHead(bool v) => Set(_trueHead, v);
        public static void SetHeadWeight(float v) => Set(_headWeight, Mathf.Clamp01(v));
        public static void SetHeadClamp(float v) => Set(_headClamp, Mathf.Clamp01(v));
        public static void SetNeckShare(float v) => Set(_neckShare, Mathf.Clamp01(v));
        public static void SetRawHead3P(bool v) => Set(_rawHead3P, v);
        public static void SetRemoveViewLimits(bool v) => Set(_removeViewLimits, v);

        /// <summary>Left, Center, Right, Front, then back to Left.</summary>
        public static void CycleCameraPosition() =>
            SetCameraPosition((CameraPositionOption)(((int)CameraPosition + 1) % CameraPositionNames.Length));

        static void Set<T>(MelonPreferences_Entry<T> entry, T value)
        {
            if (entry == null || Equals(entry.Value, value))
                return;
            entry.Value = value;
            OnChanged?.Invoke();
        }
    }
}
