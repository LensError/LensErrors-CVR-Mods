using System;
using System.Linq;
using System.Runtime.CompilerServices;
using LumenicMenu.Api;
using MelonLoader;

namespace ThirdPersonPlus.UI
{
    /// <summary>
    /// Soft-dependency facade for LumenicMenu. Must not declare any LumenicMenu types in fields
    /// or signatures so Mono can JIT callers when LumenicMenu.dll is not installed.
    /// </summary>
    internal static class LumenicUiManager
    {
        static bool _initialized;

        public static bool TryInitialize()
        {
            if (_initialized) return true;
            if (!MelonBase.RegisteredMelons.Any(m => m.Info.Name == "LumenicMenu"))
                return false;

            try
            {
                _initialized = TryInitializeImpl();
                return _initialized;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[ThirdPersonPlus] LumenicMenu integration failed, falling back to BTKUILib: {ex.Message}");
                return false;
            }
        }

        public static void Unregister()
        {
            if (!_initialized) return;
            _initialized = false;

            try
            {
                UnregisterImpl();
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[ThirdPersonPlus] Failed to unregister LumenicMenu UI: {ex.Message}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool TryInitializeImpl() => LumenicUiImpl.TryInitialize();

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void UnregisterImpl() => LumenicUiImpl.Unregister();
    }

    internal static class LumenicUiImpl
    {
        const string ModId = "com.lenserror.thirdpersonplus";

        static ExtTabHandle _tab;
        static bool _initialized;

        public static bool TryInitialize()
        {
            if (_initialized) return true;

            if (LumenicApi.ApiVersion < 1 || !LumenicApi.IsQuickMenuActive)
                return false;

            _tab = LumenicApi.RegisterQuickMenuHubEntry(
                hubId: LumenicHubs.Mods,
                hubOptions: null,
                modId: ModId,
                entry: new ExtHubEntryOptions
                {
                    Id = "main",
                    Title = "ThirdPersonPlus",
                    Subtitle = "Camera, orbit and head",
                    Icon = "videocam",
                    BadgeText = () => Settings.Enabled ? "ON" : null,
                    Priority = 30
                },
                build: BuildPage);

            Settings.OnChanged += OnSettingsChanged;
            _initialized = true;
            return true;
        }

        public static void Unregister()
        {
            if (!_initialized) return;
            _initialized = false;
            Settings.OnChanged -= OnSettingsChanged;

            _tab?.Dispose();
            _tab = null;
            LumenicApi.UnregisterMod(ModId);
        }

        static void OnSettingsChanged() => _tab?.MarkDirty();

        static readonly ExtStyle CardStyle = new ExtStyle { Gap = 8f, Px = 10f, Py = 8f };

        static void BuildPage(UiBuilder ui)
        {
            ui.Scroll("rig_scroll", list =>
            {
                list.Card(card =>
                {
                    card.Toggle("enabled", "Enabled", Settings.Enabled, Settings.SetEnabled, icon: "power_settings_new",
                        tooltip: "Master switch for the whole mod: camera, shortcuts and head. Off restores vanilla behaviour.");
                    card.Toggle("orbit", "Free orbit while walking empty-handed", Settings.FreeOrbit, Settings.SetFreeOrbit, icon: "3d_rotation",
                        tooltip: "While walking or sprinting empty-handed in third person the camera orbits freely and your avatar turns to face where you move, so you see it from the front or side. The body holds its heading when you stop. Holding an object, sitting, flying or swimming uses the normal body-locked camera instead.");
                    card.Slider("turn", $"Body turn speed {Settings.TurnSpeed:0} deg/s", Settings.TurnSpeed, 90f, 1440f, Settings.SetTurnSpeed, step: 30f,
                        tooltip: "How fast the avatar turns toward your movement direction while orbiting. Higher feels snappier.");
                }, CardStyle);

                list.Card(card =>
                {
                    card.Text("Camera position (Ctrl+Y cycles)", size: 12f, weight: "semibold", fg: "muted", tooltip: "Where the third-person camera sits. Left, Center and Right are over-the-shoulder positions, Front looks back at your avatar. Ctrl+Y cycles them in that order. Front disables free orbit.");
                    card.Tabs("campos", Settings.CameraPositionNames, (int)Settings.CameraPosition,
                        i => Settings.SetCameraPosition((Settings.CameraPositionOption)i));
                    card.Slider("sh_x", $"Shoulder offset {Settings.ShoulderOffset:0.00} m", Settings.ShoulderOffset, 0f, 1f, Settings.SetShoulderOffset, step: 0.05f,
                        tooltip: "Sideways distance of the over-the-shoulder camera, used by Left and Right.");
                    card.Slider("sh_y", $"Camera height {Settings.ShoulderHeight:0.00} m", Settings.ShoulderHeight, -0.3f, 0.5f, Settings.SetShoulderHeight, step: 0.05f,
                        tooltip: "Vertical offset of the third-person camera.");
                }, CardStyle);

                list.Card(card =>
                {
                    card.Text("Motion", size: 12f, weight: "semibold", fg: "muted");
                    card.Slider("vdamp", $"Vertical damping {Settings.VerticalHalfLife:0.00} s (0 = off)", Settings.VerticalHalfLife, 0f, 0.5f, Settings.SetVerticalHalfLife, step: 0.01f,
                        tooltip: "Smooths the camera's vertical movement over stairs and small steps. 0 turns it off. Crouching and jumping are not smoothed.");
                    card.Slider("pull", $"Speed pull-back {Settings.PullBack:0.00} m", Settings.PullBack, 0f, 1f, Settings.SetPullBack, step: 0.05f,
                        tooltip: "Extra camera distance when moving fast. Never pushes the camera into a wall.");
                    card.Slider("fov", $"Speed FOV bump {Settings.FovBump:0.0} deg", Settings.FovBump, 0f, 20f, Settings.SetFovBump, step: 0.5f,
                        tooltip: "Extra field of view when moving fast, in degrees.");
                    card.Slider("sref", $"Full-effect speed {Settings.SpeedRef:0.0} m/s", Settings.SpeedRef, 2f, 20f, Settings.SetSpeedRef, step: 0.5f,
                        tooltip: "The speed at which pull-back and FOV bump reach full strength. They start rising a little above walking speed.");
                }, CardStyle);

                list.Card(card =>
                {
                    card.Text("Shortcuts", size: 12f, weight: "semibold", fg: "muted");
                    card.Toggle("ctrlt", "Ctrl+T toggles third person", Settings.CtrlTToggle, Settings.SetCtrlTToggle, icon: "keyboard",
                        tooltip: "Ctrl+T switches third person on and off.");
                    card.Toggle("mcz", "Middle click zoom", Settings.MiddleClickZoom, Settings.SetMiddleClickZoom, icon: "zoom_in",
                        tooltip: "Middle click in third person zooms in to first person, middle click again restores the previous distance. Ignored while holding an object, since middle click rotates it.");
                    card.Text("Scroll-to-toggle modifier key", size: 10.5f, fg: "muted", tooltip: "Key you must hold while scrolling for the game's scroll-to-toggle third person to work. None keeps the vanilla behaviour.");
                    card.Dropdown("scrollmod", Settings.ModifierNames, (int)Settings.ScrollModifier,
                        i => Settings.SetScrollModifier((Settings.ModifierKeyOption)i),
                        tooltip: "Key you must hold while scrolling for the game's scroll-to-toggle third person to work. None keeps the vanilla behaviour.",
                        style: new ExtStyle { W = 140f });
                }, CardStyle);

                list.Card(card =>
                {
                    card.Text("True desktop head", size: 12f, weight: "semibold", fg: "muted");
                    card.Toggle("truehead", "Head follows view 1:1", Settings.TrueHead, Settings.SetTrueHead, icon: "face",
                        tooltip: "Makes your avatar's head and neck follow your desktop view directly, instead of the game's look-at that only uses 75% of it and clamps. While orbiting, the head follows the camera only within a natural neck range and faces forward when the camera is behind you.");
                    card.Slider("hweight", $"Head weight {Settings.HeadWeight * 100f:0}%", Settings.HeadWeight, 0f, 1f, Settings.SetHeadWeight, step: 0.05f,
                        tooltip: "How closely the head matches where you look. 100% = exact, 75% = roughly the vanilla amount.");
                    card.Slider("hclamp", $"Head clamp {Settings.HeadClamp * 100f:0}%", Settings.HeadClamp, 0f, 1f, Settings.SetHeadClamp, step: 0.05f,
                        tooltip: "Limits how far the head may turn away from the body. 0% = no limit, higher = tighter. Vanilla is about 50%.");
                    card.Slider("nshare", $"Neck share {Settings.NeckShare * 100f:0}%", Settings.NeckShare, 0f, 1f, Settings.SetNeckShare, step: 0.05f,
                        tooltip: "Share of the turn done by the neck bone before the head finishes it. Higher looks softer, lower looks stiffer.");
                    card.Toggle("raw3p", "Raw 1:1 head in third person (looks broken)", Settings.RawHead3P, Settings.SetRawHead3P, icon: "warning",
                        tooltip: "Applies the raw 1:1 head rotation while orbiting in third person too, instead of the neck-safe direction. WARNING: it will look broken. Walking toward the camera turns the head backwards, and the head can twist or spin as the body turns.");
                    card.Toggle("nolimits", "Remove first-person view limits", Settings.RemoveViewLimits, Settings.SetRemoveViewLimits, icon: "all_inclusive",
                        tooltip: "Opens the first-person look range to a full 360 degrees (vanilla: 110 degrees sideways, 90 up and down). Off by default: with free orbit and the movement camera this lets the view and body get tangled.");
                }, CardStyle);
            }, new ExtStyle { Grow = 1f, Gap = 8f });
        }
    }
}
