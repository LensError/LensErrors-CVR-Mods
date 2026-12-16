using System.Linq;
using System.Reflection;
using ABI_RC.Core.InteractionSystem;
using ABI_RC.Core.Savior;
using ABI_RC.Systems.InputManagement;
using ABI_RC.Systems.Movement;
using MelonLoader;
using UnityEngine;

namespace ThirdPersonPlus
{
    /// <summary>Features ported from the former ThirdPersonOptions mod.</summary>
    static class TpoFeatures
    {
        static readonly MethodInfo EnterThirdPerson = typeof(BetterCharacterLook).GetMethod(
            "EnterThirdPerson", BindingFlags.Instance | BindingFlags.NonPublic);

        static readonly MethodInfo ExitThirdPerson = typeof(BetterCharacterLook).GetMethod(
            "ExitThirdPerson", BindingFlags.Instance | BindingFlags.NonPublic);

        static bool _restoreAfterZoom;
        static float _savedDistance;
        static bool _ctrlTWas;
        static bool _ctrlYWas;
        static bool _warnedToggle;

        public static bool IsCtrlTHeld() =>
            Input.GetKey(KeyCode.T) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));

        static bool IsCtrlYHeld() =>
            Input.GetKey(KeyCode.Y) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));

        static bool GameplayInput()
        {
            var vm = ViewManager.Instance;
            return vm == null || !vm.IsAnyMenuOpen;
        }

        static bool NativeScrollToggle()
        {
            var mp = MetaPort.Instance;
            return mp == null || mp.settings == null || mp.settings.GetSettingsBool("ScrollToToggleThirdPerson", true);
        }

        static bool ScrollModifierPressed()
        {
            if (!Settings.Enabled || Settings.ScrollModifier == Settings.ModifierKeyOption.None)
                return true;
            return Input.GetKey(Settings.ScrollModifierKey);
        }

        /// <summary>Called from the UpdateThirdPersonDistance prefix so the native Ctrl+T toggle does not fire twice.</summary>
        public static void ConsumeNativeToggleIfHeld()
        {
            if (LegacyLoaded)
                return;
            if (IsCtrlTHeld() && CVRInputManager.Instance != null)
                CVRInputManager.Instance.toggleThirdPerson = false;
        }

        /// <summary>True when the old ThirdPersonOptions mod is also loaded: it handles these inputs itself.</summary>
        static bool LegacyLoaded =>
            MelonBase.RegisteredMelons.Any(m => m.Info.Name == "ThirdPersonOptions");

        public static void Update(BetterCharacterLook look)
        {
            if (LegacyLoaded)
                return;

            look.ScrollToToggleThirdPerson = NativeScrollToggle() && ScrollModifierPressed();

            if (!Settings.Enabled || !Settings.MiddleClickZoom)
                RestoreAfterZoom(look);
            else if (GameplayInput() && !Game.HoldingObject() && Input.GetMouseButtonDown(2))
                ToggleMiddleClickZoom(look);

            bool t = IsCtrlTHeld();
            if (t && !_ctrlTWas)
            {
                ConsumeNativeToggleIfHeld();
                if (Settings.Enabled && Settings.CtrlTToggle && GameplayInput())
                    Toggle(look);
            }
            _ctrlTWas = t;

            bool y = IsCtrlYHeld();
            if (y && !_ctrlYWas && Settings.Enabled && GameplayInput())
                Settings.CycleCameraPosition();
            _ctrlYWas = y;
        }

        public static void Restore(BetterCharacterLook look)
        {
            RestoreAfterZoom(look);
            look.ScrollToToggleThirdPerson = NativeScrollToggle();
        }

        static void ToggleMiddleClickZoom(BetterCharacterLook look)
        {
            if (_restoreAfterZoom)
            {
                RestoreAfterZoom(look);
                return;
            }

            if (!look.IsInThirdPerson || !look.IsThirdPersonAllowed)
                return;

            _savedDistance = Game.DesiredDistance(look);
            Toggle(look);
            _restoreAfterZoom = !look.IsInThirdPerson;
        }

        static void RestoreAfterZoom(BetterCharacterLook look)
        {
            if (!_restoreAfterZoom)
                return;

            _restoreAfterZoom = false;
            if (!look.IsThirdPersonAllowed)
                return;

            if (!look.IsInThirdPerson)
                Toggle(look);

            if (look.IsInThirdPerson)
                Game.DesiredDistance(look) = _savedDistance;
        }

        static void Toggle(BetterCharacterLook look)
        {
            if (!look.IsThirdPersonAllowed)
                return;

            var method = look.IsInThirdPerson ? ExitThirdPerson : EnterThirdPerson;
            if (method != null)
            {
                method.Invoke(look, null);
                return;
            }

            if (!_warnedToggle)
            {
                _warnedToggle = true;
                MelonLogger.Warning("[ThirdPersonPlus] Could not find third-person toggle methods.");
            }
        }
    }
}
