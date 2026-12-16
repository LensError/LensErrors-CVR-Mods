using System;
using System.Reflection;
using UnityEngine;
using ABI_RC.Systems.IK;
using ABI_RC.Systems.Movement;
using RootMotion.FinalIK;
using HarmonyLib;
using MelonLoader;

namespace ThirdPersonPlus
{
    static class GameEvents
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        static bool _warnedPre, _warnedPost, _warnedHead, _warnedCam, _warnedLook, _warnedTp, _warnedHeadIk;

        internal static void Init(HarmonyLib.Harmony harmony)
        {
            try
            {
                if (!Game.Init())
                    return;

                Patch(harmony, typeof(BetterBetterCharacterController), "HandleInput",
                    prefix: nameof(HandleInputPrefix), postfix: nameof(HandleInputPostfix));
                Patch(harmony, typeof(BetterCharacterLook), "HandleIndependentHeadTurnToggle",
                    postfix: nameof(HeadTurnPostfix));
                PatchHeadTracking(harmony);
                Patch(harmony, typeof(IKSystem), "OnPreSolverUpdateLookAtIK",
                    prefix: nameof(LookAtPrefix));
                Patch(harmony, typeof(BetterCharacterLook), "ApplyCollisionToTarget",
                    prefix: nameof(CollisionPrefix), postfix: nameof(CollisionPostfix));
                Patch(harmony, typeof(BetterCharacterLook), "UpdateThirdPersonDistance",
                    prefix: nameof(ThirdPersonDistancePrefix));
                Patch(harmony, typeof(BetterCharacterLook), "ApplyCameraLocalPosition",
                    postfix: nameof(CameraPostfix));
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[ThirdPersonPlus] Patch setup failed: {ex}");
            }
        }

        static void Patch(HarmonyLib.Harmony harmony, Type type, string method, string prefix = null, string postfix = null)
        {
            var target = type.GetMethod(method, Any);
            if (target == null)
            {
                MelonLogger.Warning($"[ThirdPersonPlus] {type.Name}.{method} not found, related feature disabled.");
                return;
            }

            harmony.Patch(
                target,
                prefix: prefix == null ? null : new HarmonyMethod(typeof(GameEvents).GetMethod(prefix, Any)),
                postfix: postfix == null ? null : new HarmonyMethod(typeof(GameEvents).GetMethod(postfix, Any)));
        }

        static void PatchHeadTracking(HarmonyLib.Harmony harmony)
        {
            var calibrator = AccessTools.TypeByName("ABI_RC.Systems.IK.IKCalibrator");
            if (calibrator == null)
            {
                MelonLogger.Warning("[ThirdPersonPlus] IKCalibrator not found, true desktop head disabled.");
                return;
            }

            Patch(harmony, calibrator, "SetupLookAtIk", postfix: nameof(SetupLookAtIkPostfix));
            Patch(harmony, calibrator, "ConfigureDesktopVrIk", postfix: nameof(ConfigureDesktopVrIkPostfix));
            Patch(harmony, typeof(IKSystem), "OnAvatarDestroyed", postfix: nameof(AvatarDestroyedPostfix));
        }

        static void SetupLookAtIkPostfix(Animator animator, LookAtIK __result)
        {
            try { if (__result != null) HeadTracking.OnLookAtSetup(animator, __result); }
            catch (Exception ex) { if (!_warnedHeadIk) { _warnedHeadIk = true; MelonLogger.Error($"[ThirdPersonPlus] {ex}"); } }
        }

        static void ConfigureDesktopVrIkPostfix(VRIK vrik)
        {
            try { if (vrik != null) HeadTracking.OnVrikConfigured(vrik); }
            catch (Exception ex) { if (!_warnedHeadIk) { _warnedHeadIk = true; MelonLogger.Error($"[ThirdPersonPlus] {ex}"); } }
        }

        static void AvatarDestroyedPostfix()
        {
            try { HeadTracking.OnAvatarDestroyed(); }
            catch (Exception ex) { if (!_warnedHeadIk) { _warnedHeadIk = true; MelonLogger.Error($"[ThirdPersonPlus] {ex}"); } }
        }

        static void HandleInputPrefix(BetterBetterCharacterController __instance)
        {
            try { Orbit.Pre(__instance); }
            catch (Exception ex) { if (!_warnedPre) { _warnedPre = true; MelonLogger.Error($"[ThirdPersonPlus] {ex}"); } }
        }

        static void HandleInputPostfix()
        {
            try { Orbit.Post(); }
            catch (Exception ex) { if (!_warnedPost) { _warnedPost = true; MelonLogger.Error($"[ThirdPersonPlus] {ex}"); } }
        }

        static void HeadTurnPostfix(BetterCharacterLook __instance)
        {
            try { Orbit.ForceHeadTurn(__instance); }
            catch (Exception ex) { if (!_warnedHead) { _warnedHead = true; MelonLogger.Error($"[ThirdPersonPlus] {ex}"); } }
        }

        static bool LookAtPrefix(IKSystem __instance)
        {
            try { return Orbit.LookAtPrefix(__instance); }
            catch (Exception ex) { if (!_warnedLook) { _warnedLook = true; MelonLogger.Error($"[ThirdPersonPlus] {ex}"); } return true; }
        }

        static void CollisionPrefix(BetterCharacterLook __instance, out Quaternion? __state)
        {
            __state = null;
            try { CameraRig.CollisionPrefix(__instance, out __state); }
            catch (Exception ex) { if (!_warnedCam) { _warnedCam = true; MelonLogger.Error($"[ThirdPersonPlus] {ex}"); } }
        }

        static void CollisionPostfix(BetterCharacterLook __instance, Quaternion? __state)
        {
            try { CameraRig.CollisionPostfix(__instance, __state); }
            catch (Exception ex) { if (!_warnedCam) { _warnedCam = true; MelonLogger.Error($"[ThirdPersonPlus] {ex}"); } }
        }

        static void ThirdPersonDistancePrefix()
        {
            try { TpoFeatures.ConsumeNativeToggleIfHeld(); }
            catch (Exception ex) { if (!_warnedTp) { _warnedTp = true; MelonLogger.Error($"[ThirdPersonPlus] {ex}"); } }
        }

        static void CameraPostfix(BetterCharacterLook __instance)
        {
            try { CameraRig.ApplyPlacement(__instance); }
            catch (Exception ex) { if (!_warnedCam) { _warnedCam = true; MelonLogger.Error($"[ThirdPersonPlus] {ex}"); } }
        }
    }
}
