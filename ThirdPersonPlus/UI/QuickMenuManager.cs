using System;
using System.Reflection;
using ABI_RC.Systems.UI.UILib;
using ABI_RC.Systems.UI.UILib.UIObjects;
using MelonLoader;

namespace ThirdPersonPlus.UI
{
    static class QuickMenuManager
    {
        const string SharedQuickMenuModName = "LensErrorsMods";
        const string SharedQuickMenuPageName = "Main";
        const string SharedQuickMenuIconName = "lens_errors_mods";

        static bool _built;

        public static void PrepareIcon()
        {
            try
            {
                if (QuickMenuAPI.DoesIconExist(SharedQuickMenuModName, SharedQuickMenuIconName))
                    return;

                var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ThirdPersonPlus.resources.lens_errors_mods.png");
                if (stream != null)
                    QuickMenuAPI.PrepareIcon(SharedQuickMenuModName, SharedQuickMenuIconName, stream);
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[ThirdPersonPlus] Failed to prepare shared icon: {ex.Message}");
            }
        }

        public static void BuildMenu()
        {
            if (_built) return;
            _built = true;

            try
            {
                Page page = Page.GetOrCreatePage(SharedQuickMenuModName, SharedQuickMenuPageName, isRootPage: true, tabIcon: SharedQuickMenuIconName);
                page.MenuTitle = "LensError's Mods";
                page.MenuSubtitle = "Installed mod settings and actions";

                Category cat = page.AddCategory("Third Person Plus");

                // General
                cat.AddToggle("Enabled", "Master switch for the whole mod: camera, shortcuts and head. Off restores vanilla behaviour.", Settings.Enabled).OnValueUpdated += Settings.SetEnabled;
                cat.AddToggle("Free Orbit", "While walking or sprinting empty-handed in third person the camera orbits freely and your avatar turns to face where you move, so you see it from the front or side. The body holds its heading when you stop. Holding an object, sitting, flying or swimming uses the normal body-locked camera instead.", Settings.FreeOrbit).OnValueUpdated += Settings.SetFreeOrbit;
                AddSlider(cat, "Turn Speed", 90f, 1440f, Settings.TurnSpeed, 0, Settings.SetTurnSpeed, "How fast the avatar turns toward your movement direction while orbiting. Higher feels snappier.");

                // Camera
                var pos = cat.AddButton("Camera: " + Settings.CameraPosition, "", "Where the third-person camera sits. Left, Center and Right are over-the-shoulder positions, Front looks back at your avatar. Ctrl+Y cycles them in that order. Front disables free orbit.");
                pos.OnPress += () =>
                {
                    Settings.CycleCameraPosition();
                    pos.ButtonText = "Camera: " + Settings.CameraPosition;
                };
                AddSlider(cat, "Shoulder Offset", 0f, 1f, Settings.ShoulderOffset, 2, Settings.SetShoulderOffset, "Sideways distance of the over-the-shoulder camera, used by Left and Right.");
                AddSlider(cat, "Camera Height", -0.3f, 0.5f, Settings.ShoulderHeight, 2, Settings.SetShoulderHeight, "Vertical offset of the third-person camera.");

                // Motion
                AddSlider(cat, "Vertical Damping", 0f, 0.5f, Settings.VerticalHalfLife, 2, Settings.SetVerticalHalfLife, "Smooths the camera's vertical movement over stairs and small steps. 0 turns it off. Crouching and jumping are not smoothed.");
                AddSlider(cat, "Speed Pull-back", 0f, 1f, Settings.PullBack, 2, Settings.SetPullBack, "Extra camera distance when moving fast. Never pushes the camera into a wall.");
                AddSlider(cat, "Speed FOV Bump", 0f, 20f, Settings.FovBump, 1, Settings.SetFovBump, "Extra field of view when moving fast, in degrees.");
                AddSlider(cat, "Full-effect Speed", 2f, 20f, Settings.SpeedRef, 1, Settings.SetSpeedRef, "The speed at which pull-back and FOV bump reach full strength. They start rising a little above walking speed.");

                // Shortcuts
                cat.AddToggle("Ctrl+T Toggle", "Ctrl+T switches third person on and off.", Settings.CtrlTToggle).OnValueUpdated += Settings.SetCtrlTToggle;
                cat.AddToggle("Middle Click Zoom", "Middle click in third person zooms in to first person, middle click again restores the previous distance. Ignored while holding an object, since middle click rotates it.", Settings.MiddleClickZoom).OnValueUpdated += Settings.SetMiddleClickZoom;
                var mod = cat.AddButton("Scroll Modifier: " + Settings.ModifierNames[(int)Settings.ScrollModifier], "", "Key you must hold while scrolling for the game's scroll-to-toggle third person to work. None keeps the vanilla behaviour.");
                mod.OnPress += () =>
                {
                    int next = ((int)Settings.ScrollModifier + 1) % Settings.ModifierNames.Length;
                    Settings.SetScrollModifier((Settings.ModifierKeyOption)next);
                    mod.ButtonText = "Scroll Modifier: " + Settings.ModifierNames[next];
                };

                // Head
                cat.AddToggle("True Desktop Head", "Makes your avatar's head and neck follow your desktop view directly, instead of the game's look-at that only uses 75% of it and clamps. While orbiting, the head follows the camera only within a natural neck range and faces forward when the camera is behind you.", Settings.TrueHead).OnValueUpdated += Settings.SetTrueHead;
                AddSlider(cat, "Head Weight", 0f, 1f, Settings.HeadWeight, 2, Settings.SetHeadWeight, "How closely the head matches where you look. 100% = exact, 75% = roughly the vanilla amount.");
                AddSlider(cat, "Head Clamp", 0f, 1f, Settings.HeadClamp, 2, Settings.SetHeadClamp, "Limits how far the head may turn away from the body. 0% = no limit, higher = tighter. Vanilla is about 50%.");
                AddSlider(cat, "Neck Share", 0f, 1f, Settings.NeckShare, 2, Settings.SetNeckShare, "Share of the turn done by the neck bone before the head finishes it. Higher looks softer, lower looks stiffer.");
                cat.AddToggle("Raw Head In 3P (Broken)", "Applies the raw 1:1 head rotation while orbiting in third person too, instead of the neck-safe direction. WARNING: it will look broken. Walking toward the camera turns the head backwards, and the head can twist or spin as the body turns.", Settings.RawHead3P).OnValueUpdated += Settings.SetRawHead3P;
                cat.AddToggle("Remove View Limits", "Opens the first-person look range to a full 360 degrees (vanilla: 110 degrees sideways, 90 up and down). Off by default: with free orbit and the movement camera this lets the view and body get tangled.", Settings.RemoveViewLimits).OnValueUpdated += Settings.SetRemoveViewLimits;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[ThirdPersonPlus] Failed to build QuickMenu UI: {ex.Message}");
            }
        }

        static void AddSlider(Category cat, string name, float min, float max, float value, int decimals, Action<float> set, string tooltip)
        {
            var s = cat.AddSlider(name, tooltip, value, min, max, decimals);
            s.OnValueUpdated += v => set(v);
        }
    }
}
