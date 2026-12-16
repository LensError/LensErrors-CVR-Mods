using System;
using System.Linq;
using ExternalTTS;
using ExternalTTS.Services;
using ExternalTTS.UI;
using MelonLoader;

[assembly: MelonInfo(typeof(ExternalTTSMod), "ExternalTTS", "1.0.0", "LensError")]
[assembly: MelonGame(null, "ChilloutVR")]
[assembly: MelonOptionalDependencies("LumenicMenu")]

namespace ExternalTTS
{
    public class ExternalTTSMod : MelonMod
    {
        private bool _usingLumenic;

        public override void OnInitializeMelon()
        {
            Settings.Initialize();
            GameEvents.RegisterTTSModule();
        }

        public override void OnLateInitializeMelon()
        {
            GameEvents.InitializeEvents();

            if (MelonBase.RegisteredMelons.Any(m => m.Info.Name == "LumenicMenu"))
            {
                _usingLumenic = LumenicUiManager.TryInitialize();
            }

            if (!_usingLumenic)
            {
                QuickMenuManager.PrepareIcon();
                QuickMenuManager.BuildMenu();
            }

            // Asynchronously probe Kokoro local voices in background
            _ = KokoroClient.FetchServerVoicesAsync();
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            GameEvents.SyncActiveModule();
        }

        public override void OnDeinitializeMelon()
        {
            if (_usingLumenic)
            {
                LumenicUiManager.Unregister();
                _usingLumenic = false;
            }
        }
    }
}

