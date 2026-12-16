using System;
using ABI_RC.Core.InteractionSystem;
using ABI_RC.Core.InteractionSystem.Base;
using ABI_RC.Core.Player;
using ABI_RC.Systems.IK;
using ABI_RC.Systems.Movement;
using RootMotion.FinalIK;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

namespace ThirdPersonPlus
{
    /// <summary>Reflection accessors for private BetterCharacterLook / ControllerRay state.</summary>
    static class Game
    {
        public static AccessTools.FieldRef<BetterCharacterLook, float> FollowAngleX;
        public static AccessTools.FieldRef<BetterCharacterLook, float> FollowAngleY;
        public static AccessTools.FieldRef<BetterCharacterLook, float> TargetAngleX;
        public static AccessTools.FieldRef<BetterCharacterLook, float> TargetAngleY;
        public static AccessTools.FieldRef<BetterCharacterLook, float> ManualAngleX;
        public static AccessTools.FieldRef<BetterCharacterLook, float> FollowVelocityY;
        public static AccessTools.FieldRef<BetterCharacterLook, float> DesiredDistance;
        public static AccessTools.FieldRef<BetterCharacterLook, float> ActualDistance;
        public static AccessTools.FieldRef<BetterCharacterLook, float> AvatarScale;
        public static AccessTools.FieldRef<BetterCharacterLook, Camera> DesktopCamera;
        public static AccessTools.FieldRef<BetterCharacterLook, Transform> Pivot;
        public static AccessTools.FieldRef<BetterCharacterLook, Vector2> LeftRightRange;
        public static AccessTools.FieldRef<BetterCharacterLook, Vector2> UpDownRange;
        public static AccessTools.FieldRef<ControllerRay, Pickupable> Grabbed;
        public static AccessTools.FieldRef<IKSystem, LookAtIK> IkLookAt;
        public static AccessTools.FieldRef<IKSystem, Transform> IkRig;
        public static AccessTools.FieldRef<IKSystem, Transform> IkLookTarget;
        public static Action<BetterCharacterLook, bool> SetHeadTurn;

        public static bool Ready { get; private set; }

        /// <summary>True while the desktop ray holds a pickup (middle click then rotates the object).</summary>
        public static bool HoldingObject()
        {
            var ps = PlayerSetup.Instance;
            return Ready && ps != null && ps.desktopRay != null && Grabbed(ps.desktopRay) != null;
        }

        public static bool Init()
        {
            try
            {
                var t = typeof(BetterCharacterLook);
                FollowAngleX = AccessTools.FieldRefAccess<BetterCharacterLook, float>("_followAngleX");
                FollowAngleY = AccessTools.FieldRefAccess<BetterCharacterLook, float>("_followAngleY");
                TargetAngleX = AccessTools.FieldRefAccess<BetterCharacterLook, float>("_targetAngleX");
                TargetAngleY = AccessTools.FieldRefAccess<BetterCharacterLook, float>("_targetAngleY");
                ManualAngleX = AccessTools.FieldRefAccess<BetterCharacterLook, float>("_manualAngleX");
                FollowVelocityY = AccessTools.FieldRefAccess<BetterCharacterLook, float>("_followVelocityY");
                DesiredDistance = AccessTools.FieldRefAccess<BetterCharacterLook, float>("_desiredThirdPersonDistance");
                ActualDistance = AccessTools.FieldRefAccess<BetterCharacterLook, float>("_actualThirdPersonDistance");
                AvatarScale = AccessTools.FieldRefAccess<BetterCharacterLook, float>("_avatarScaleRelation");
                DesktopCamera = AccessTools.FieldRefAccess<BetterCharacterLook, Camera>("_desktopCamera");
                Pivot = AccessTools.FieldRefAccess<BetterCharacterLook, Transform>("cameraPivotTransform");
                LeftRightRange = AccessTools.FieldRefAccess<BetterCharacterLook, Vector2>("leftRightRange");
                UpDownRange = AccessTools.FieldRefAccess<BetterCharacterLook, Vector2>("upDownRange");
                Grabbed = AccessTools.FieldRefAccess<ControllerRay, Pickupable>("grabbedObject");

                IkLookAt = AccessTools.FieldRefAccess<IKSystem, LookAtIK>("_lookAtIk");
                IkRig = AccessTools.FieldRefAccess<IKSystem, Transform>("_desktopCameraRig");
                IkLookTarget = AccessTools.FieldRefAccess<IKSystem, Transform>("_desktopLookAtTarget");

                var setter = AccessTools.PropertySetter(t, nameof(BetterCharacterLook.IndependentHeadTurn));
                if (setter == null)
                    throw new MissingMemberException("IndependentHeadTurn setter");
                SetHeadTurn = AccessTools.MethodDelegate<Action<BetterCharacterLook, bool>>(setter);

                Ready = true;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[ThirdPersonPlus] Game API changed, mod disabled: {ex.Message}");
                Ready = false;
            }

            return Ready;
        }
    }
}
