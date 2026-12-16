using System.Linq;
using MelonLoader;
using ThirdPersonPlus;
using ThirdPersonPlus.UI;
using UnityEngine;

[assembly: MelonInfo(typeof(ThirdPersonPlusMod), "ThirdPersonPlus", "0.1.0", "LensError")]
[assembly: MelonGame(null, "ChilloutVR")]
[assembly: MelonOptionalDependencies("LumenicMenu")]

namespace ThirdPersonPlus
{
    public class ThirdPersonPlusMod : MelonMod
    {
        RigController _controller;
        bool _usingLumenic;

        public override void OnInitializeMelon()
        {
            Settings.Init();
            GameEvents.Init(HarmonyInstance);
            HeadTracking.Init();
        }

        public override void OnLateInitializeMelon()
        {
            if (MelonBase.RegisteredMelons.Any(m => m.Info.Name == "LumenicMenu"))
                _usingLumenic = LumenicUiManager.TryInitialize();

            if (!_usingLumenic)
            {
                QuickMenuManager.PrepareIcon();
                QuickMenuManager.BuildMenu();
            }

            MelonCoroutines.Start(WaitForPlayer());
        }

        public override void OnDeinitializeMelon()
        {
            Orbit.Reset();
            HeadTracking.Shutdown();

            if (_controller != null)
                Object.Destroy(_controller.gameObject);
            _controller = null;

            if (_usingLumenic)
            {
                LumenicUiManager.Unregister();
                _usingLumenic = false;
            }
        }

        System.Collections.IEnumerator WaitForPlayer()
        {
            while (ABI_RC.Core.RootLogic.Instance == null)
                yield return null;

            while (ABI_RC.Core.Player.PlayerSetup.Instance == null)
                yield return null;

            var go = new GameObject("[ThirdPersonPlus]");
            Object.DontDestroyOnLoad(go);
            _controller = go.AddComponent<RigController>();
            HeadTracking.Apply();
        }
    }
}
