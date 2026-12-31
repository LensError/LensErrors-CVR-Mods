using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using ExternalTTS.Services;
using LumenicMenu.Api;
using MelonLoader;

namespace ExternalTTS.UI
{
    /// <summary>
    /// Soft-dependency facade for LumenicMenu. Must not declare any LumenicMenu types in fields
    /// or signatures so Mono can JIT callers when LumenicMenu.dll is not installed.
    /// </summary>
    internal static class LumenicUiManager
    {
        private static bool _initialized;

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
                MelonLogger.Warning($"[ExternalTTS] LumenicMenu integration failed, falling back to BTKUILib: {ex.Message}");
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
                MelonLogger.Warning($"[ExternalTTS] Failed to unregister LumenicMenu UI: {ex.Message}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool TryInitializeImpl() => LumenicUiImpl.TryInitialize();

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void UnregisterImpl() => LumenicUiImpl.Unregister();
    }

    internal static class LumenicUiImpl
    {
        private const string ModId = "com.lenserror.externaltts";

        private static ExtTabHandle _tab;
        private static bool _initialized;

        // Draft strings for text inputs so keystrokes do not flush MelonPreferences to disk
        private static string _fishEndpointDraft = string.Empty;
        private static string _fishVoiceIdDraft = string.Empty;
        private static string _kokoroEndpointDraft = string.Empty;
        private static string _kokoroCustomBlendDraft = string.Empty;

        public static bool TryInitialize()
        {
            if (_initialized) return true;

            if (LumenicApi.ApiVersion < 1 || !LumenicApi.IsQuickMenuActive)
            {
                return false;
            }

            SyncDraftsFromSettings();

            _tab = LumenicApi.RegisterQuickMenuHubEntry(
                hubId: LumenicHubs.Mods,
                hubOptions: null,
                modId: ModId,
                entry: new ExtHubEntryOptions
                {
                    Id = "main",
                    Title = "ExternalTTS",
                    Subtitle = "Fish Audio & Kokoro TTS",
                    Icon = "record_voice_over",
                    BadgeText = () => Settings.Enabled ? "ON" : null,
                    Priority = 20
                },
                build: BuildPage);

            Settings.OnSettingsChanged += OnSettingsChanged;
            KokoroClient.OnVoicesUpdated += OnVoicesUpdated;

            _initialized = true;
            MelonLogger.Msg("[ExternalTTS] Registered Quick Menu UI in LumenicMenu shared Mods hub.");
            return true;
        }

        public static void Unregister()
        {
            if (!_initialized) return;
            _initialized = false;

            Settings.OnSettingsChanged -= OnSettingsChanged;
            KokoroClient.OnVoicesUpdated -= OnVoicesUpdated;

            _tab?.Dispose();
            _tab = null;
            LumenicApi.UnregisterMod(ModId);
        }

        private static void OnSettingsChanged()
        {
            SyncDraftsFromSettings();
            _tab?.MarkDirty();
        }

        private static void OnVoicesUpdated()
        {
            _tab?.MarkDirty();
        }

        private static void SyncDraftsFromSettings()
        {
            _fishEndpointDraft = Settings.ActiveFishEndpoint ?? string.Empty;
            _fishVoiceIdDraft = Settings.FishVoiceId ?? string.Empty;
            _kokoroEndpointDraft = Settings.KokoroEndpoint ?? string.Empty;
            _kokoroCustomBlendDraft = Settings.KokoroCustomBlend ?? string.Empty;
        }

        private static void BuildPage(UiBuilder ui)
        {
            // Master Controls Card
            ui.Card(card =>
            {
                card.Row(top =>
                {
                    top.Col(col =>
                    {
                        col.Row(titleRow =>
                        {
                            titleRow.Text("External TTS", size: 13.5f, weight: "bold");
                            titleRow.Badge(
                                Settings.Enabled ? "Active" : "Disabled",
                                fg: Settings.Enabled ? "emerald" : "muted");
                        }, new ExtStyle { Align = "center", Gap = 6f });

                        col.Text(
                            $"Provider: {(Settings.Provider == TTSProvider.FishAudio ? "Fish Audio" : "Kokoro")}",
                            size: 10.5f,
                            fg: "muted");
                    }, new ExtStyle { Grow = 1f, Gap = 2f });

                    top.Button(
                        id: "test_voice",
                        label: "Test Voice",
                        onClick: () =>
                        {
                            GameEvents.SpeakMessage("Testing an External Text To Speech Mod, does it sound good?");
                            LumenicApi.ShowToast("Sent test voice message to TTS pipeline", 2.0f);
                        },
                        icon: "volume_up",
                        variant: "accent",
                        disabled: !Settings.Enabled);
                }, new ExtStyle { Align = "center", Gap = 8f });

                card.Row(toggles =>
                {
                    toggles.Toggle(
                        id: "enabled",
                        label: "Enabled",
                        value: Settings.Enabled,
                        onChange: val => Settings.SetEnabled(val),
                        icon: "power_settings_new",
                        style: new ExtStyle { Grow = 1f });

                    toggles.Toggle(
                        id: "speak_chatbox",
                        label: "ChatBox",
                        value: Settings.SpeakChatBox,
                        onChange: val => Settings.SetSpeakChatBox(val),
                        icon: "chat",
                        style: new ExtStyle { Grow = 1f });

                    toggles.Toggle(
                        id: "speak_osc",
                        label: "OSC",
                        value: Settings.SpeakOSC,
                        onChange: val => Settings.SetSpeakOSC(val),
                        icon: "sensors",
                        style: new ExtStyle { Grow = 1f });
                }, new ExtStyle { Gap = 6f });

                card.Toggle(
                    id: "fallback_system",
                    label: "Fallback to System TTS on Failure",
                    value: Settings.FallbackToSystem,
                    onChange: val => Settings.SetFallbackToSystem(val),
                    icon: "settings_backup_restore");
            }, new ExtStyle { Gap = 8f, Px = 10f, Py = 8f });

            // Provider Selector
            int providerIdx = Settings.Provider == TTSProvider.FishAudio ? 0 : 1;
            ui.Tabs(
                id: "provider_tabs",
                options: new[] { "Fish Audio", "Kokoro Local" },
                selectedIndex: providerIdx,
                onChange: idx =>
                {
                    TTSProvider next = idx == 0 ? TTSProvider.FishAudio : TTSProvider.Kokoro;
                    if (Settings.Provider != next)
                    {
                        Settings.SetProvider(next);
                        LumenicApi.ShowToast($"Active TTS Provider: {next}", 2.0f);
                    }
                });

            // Scrollable Provider Settings
            ui.Scroll("provider_scroll", list =>
            {
                if (Settings.Provider == TTSProvider.FishAudio)
                {
                    BuildFishAudioSection(list);
                }
                else
                {
                    BuildKokoroSection(list);
                }
            }, new ExtStyle { Grow = 1f, Gap = 8f });
        }

        private static void BuildFishAudioSection(UiBuilder list)
        {
            list.Card(card =>
            {
                card.Text("Connection & Mode", size: 12f, weight: "semibold", fg: "muted");

                card.Row(r =>
                {
                    r.Toggle(
                        id: "fish_cloud",
                        label: "Use Cloud Endpoint",
                        value: Settings.FishUseCloud,
                        onChange: val => Settings.SetFishUseCloud(val),
                        icon: "cloud",
                        style: new ExtStyle { Grow = 1f });

                    r.Button(
                        id: "fish_autofill",
                        label: "Default URL",
                        onClick: () =>
                        {
                            if (Settings.FishUseCloud)
                                Settings.SetFishCloudEndpoint("https://api.fish.audio/v1/tts");
                            else
                                Settings.SetFishLocalEndpoint("http://127.0.0.1:8080/v1/tts");
                            LumenicApi.ShowToast("Fish Audio endpoint set to default", 2.0f);
                        },
                        icon: "restart_alt");
                }, new ExtStyle { Align = "center", Gap = 6f });

                card.Text(Settings.FishUseCloud ? "Cloud Endpoint URL" : "Local Endpoint URL", size: 10.5f, fg: "muted");
                card.Row(r =>
                {
                    r.TextInput(
                        id: "fish_endpoint",
                        text: _fishEndpointDraft,
                        placeholder: Settings.FishUseCloud ? "https://api.fish.audio/v1/tts" : "http://127.0.0.1:8080/v1/tts",
                        onChange: s => _fishEndpointDraft = s ?? string.Empty,
                        onSubmit: SaveFishEndpoint,
                        style: new ExtStyle { Grow = 1f });

                    r.IconButton(
                        id: "fish_endpoint_save",
                        icon: "check",
                        onClick: () => SaveFishEndpoint(_fishEndpointDraft),
                        variant: "accent",
                        tooltip: "Apply endpoint URL");
                }, new ExtStyle { Align = "center", Gap = 6f });

                card.Row(r =>
                {
                    bool hasKey = !string.IsNullOrWhiteSpace(Settings.FishApiKey);
                    r.Col(col =>
                    {
                        col.Text("API Key (Bearer Token)", size: 11f, weight: "medium");
                        col.Text(hasKey ? "Configured (hidden)" : "Not set", size: 10f, fg: hasKey ? "emerald" : "amber");
                    }, new ExtStyle { Grow = 1f, Gap = 2f });

                    r.Button(
                        id: "fish_apikey_edit",
                        label: hasKey ? "Change Key" : "Set Key",
                        onClick: () =>
                        {
                            LumenicApi.OpenKeyboard(
                                initialText: Settings.FishApiKey,
                                onSubmit: newKey =>
                                {
                                    Settings.SetFishApiKey(newKey != null ? newKey.Trim() : string.Empty);
                                    LumenicApi.ShowToast(
                                        string.IsNullOrWhiteSpace(newKey) ? "Fish API key cleared" : "Fish API key updated",
                                        2.0f);
                                },
                                title: "Fish Audio API Key",
                                placeholder: "Paste Bearer token...",
                                maxLen: 256,
                                masked: true,
                                surface: ExtSurface.QuickMenu);
                        },
                        icon: "key",
                        disabled: !Settings.FishUseCloud);
                }, new ExtStyle { Align = "center", Gap = 6f, Px = 8f, Py = 6f, Bg = "card_inner", Radius = 6f });
            }, new ExtStyle { Gap = 6f, Px = 10f, Py = 8f });

            list.Card(card =>
            {
                card.Text("Model & Voice", size: 12f, weight: "semibold", fg: "muted");

                card.Toggle(
                    id: "fish_pro_model",
                    label: "Pro Model (s2.1-pro)",
                    value: Settings.FishUseProModel,
                    onChange: val => Settings.SetFishUseProModel(val),
                    icon: "auto_awesome");

                card.Text("Custom Voice Reference ID (optional)", size: 10.5f, fg: "muted");
                card.Row(r =>
                {
                    r.TextInput(
                        id: "fish_voice_id",
                        text: _fishVoiceIdDraft,
                        placeholder: "Leave blank for default voice",
                        onChange: s => _fishVoiceIdDraft = s ?? string.Empty,
                        onSubmit: SaveFishVoiceId,
                        style: new ExtStyle { Grow = 1f });

                    r.IconButton(
                        id: "fish_voice_save",
                        icon: "check",
                        onClick: () => SaveFishVoiceId(_fishVoiceIdDraft),
                        variant: "accent",
                        tooltip: "Apply Voice Reference ID");
                }, new ExtStyle { Align = "center", Gap = 6f });
            }, new ExtStyle { Gap = 6f, Px = 10f, Py = 8f });
        }

        private static void BuildKokoroSection(UiBuilder list)
        {
            list.Card(card =>
            {
                card.Row(header =>
                {
                    header.Text("Connection", size: 12f, weight: "semibold", fg: "muted", style: new ExtStyle { Grow = 1f });

                    header.Button(
                        id: "kokoro_autofill",
                        label: "Default URL",
                        onClick: () =>
                        {
                            Settings.SetKokoroEndpoint("http://127.0.0.1:8880/v1/audio/speech");
                            LumenicApi.ShowToast("Kokoro endpoint set to default", 2.0f);
                        },
                        icon: "restart_alt");

                    header.Button(
                        id: "kokoro_refresh_voices",
                        label: "Refresh Voices",
                        onClick: () =>
                        {
                            LumenicApi.ShowToast("Fetching Kokoro voices...", 1.5f);
                            _ = KokoroClient.FetchServerVoicesAsync();
                        },
                        icon: "refresh");
                }, new ExtStyle { Align = "center", Gap = 6f });

                card.Row(r =>
                {
                    r.TextInput(
                        id: "kokoro_endpoint",
                        text: _kokoroEndpointDraft,
                        placeholder: "http://127.0.0.1:8880/v1/audio/speech",
                        onChange: s => _kokoroEndpointDraft = s ?? string.Empty,
                        onSubmit: SaveKokoroEndpoint,
                        style: new ExtStyle { Grow = 1f });

                    r.IconButton(
                        id: "kokoro_endpoint_save",
                        icon: "check",
                        onClick: () => SaveKokoroEndpoint(_kokoroEndpointDraft),
                        variant: "accent",
                        tooltip: "Apply Kokoro endpoint");
                }, new ExtStyle { Align = "center", Gap = 6f });
            }, new ExtStyle { Gap = 6f, Px = 10f, Py = 8f });

            list.Card(card =>
            {
                card.Text("Voice Selection & Blending", size: 12f, weight: "semibold", fg: "muted");

                List<string> primaryOptions = BuildVoiceOptions(Settings.KokoroPrimaryVoice, out int primaryIdx);
                card.Row(r =>
                {
                    r.Text("Primary Voice", size: 11f, weight: "medium", style: new ExtStyle { Grow = 1f });
                    r.Dropdown(
                        id: "kokoro_primary_voice",
                        options: primaryOptions,
                        selectedIndex: primaryIdx,
                        onChange: idx =>
                        {
                            if (idx >= 0 && idx < primaryOptions.Count)
                                Settings.SetKokoroPrimaryVoice(primaryOptions[idx]);
                        },
                        searchable: true,
                        style: new ExtStyle { W = 210f });
                }, new ExtStyle { Align = "center", Gap = 8f });

                card.Toggle(
                    id: "kokoro_use_blending",
                    label: "Enable Voice Blending",
                    value: Settings.KokoroUseBlending,
                    onChange: val => Settings.SetKokoroUseBlending(val),
                    icon: "tune");

                bool blendEnabled = Settings.KokoroUseBlending;
                List<string> secondaryOptions = BuildVoiceOptions(Settings.KokoroSecondaryVoice, out int secondaryIdx);
                card.Row(r =>
                {
                    r.Text("Secondary Voice", size: 11f, weight: "medium", fg: blendEnabled ? "primary" : "muted", style: new ExtStyle { Grow = 1f });
                    r.Dropdown(
                        id: "kokoro_secondary_voice",
                        options: secondaryOptions,
                        selectedIndex: secondaryIdx,
                        onChange: idx =>
                        {
                            if (idx >= 0 && idx < secondaryOptions.Count)
                                Settings.SetKokoroSecondaryVoice(secondaryOptions[idx]);
                        },
                        searchable: true,
                        disabled: !blendEnabled,
                        style: new ExtStyle { W = 210f });
                }, new ExtStyle { Align = "center", Gap = 8f });

                int primaryPct = (int)Math.Round(Settings.KokoroBlendWeight * 100f);
                int secondaryPct = 100 - primaryPct;
                card.Slider(
                    id: "kokoro_blend_weight",
                    label: $"Blend Ratio ({primaryPct}% Primary / {secondaryPct}% Secondary)",
                    value: Settings.KokoroBlendWeight,
                    min: 0.0f,
                    max: 1.0f,
                    onChange: val => Settings.SetKokoroBlendWeight(val),
                    step: 0.05f,
                    disabled: !blendEnabled,
                    style: new ExtStyle { WFrac = 1f });

                card.Text("Custom Blend Expression (overrides above)", size: 10.5f, fg: "muted");
                card.Row(r =>
                {
                    r.TextInput(
                        id: "kokoro_custom_blend",
                        text: _kokoroCustomBlendDraft,
                        placeholder: "e.g. af_bella(2)+af_heart(1)",
                        onChange: s => _kokoroCustomBlendDraft = s ?? string.Empty,
                        onSubmit: SaveKokoroCustomBlend,
                        style: new ExtStyle { Grow = 1f });

                    r.IconButton(
                        id: "kokoro_custom_blend_save",
                        icon: "check",
                        onClick: () => SaveKokoroCustomBlend(_kokoroCustomBlendDraft),
                        variant: "accent",
                        tooltip: "Apply custom blend expression");
                }, new ExtStyle { Align = "center", Gap = 6f });

                card.Text($"Active Voice: {KokoroClient.GetActiveVoiceString()}", size: 10f, fg: "dim", ellipsis: true);
            }, new ExtStyle { Gap = 6f, Px = 10f, Py = 8f });

            list.Card(card =>
            {
                card.Text("Audio Modifiers", size: 12f, weight: "semibold", fg: "muted");

                card.Slider(
                    id: "kokoro_speed",
                    label: $"Speech Speed ({Settings.KokoroSpeed:0.00}x)",
                    value: Settings.KokoroSpeed,
                    min: 0.5f,
                    max: 2.0f,
                    onChange: val => Settings.SetKokoroSpeed(val),
                    step: 0.05f,
                    style: new ExtStyle { WFrac = 1f });
            }, new ExtStyle { Gap = 6f, Px = 10f, Py = 8f });
        }

        private static List<string> BuildVoiceOptions(string currentVoice, out int selectedIndex)
        {
            var voices = KokoroClient.AvailableVoices;
            var result = new List<string>(voices != null ? voices.Count + 1 : 1);
            selectedIndex = -1;

            if (voices != null)
            {
                for (int i = 0; i < voices.Count; i++)
                {
                    string v = voices[i];
                    result.Add(v);
                    if (selectedIndex < 0 && string.Equals(v, currentVoice, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIndex = i;
                    }
                }
            }

            if (selectedIndex < 0 && !string.IsNullOrWhiteSpace(currentVoice))
            {
                result.Insert(0, currentVoice.Trim());
                selectedIndex = 0;
            }
            else if (selectedIndex < 0)
            {
                selectedIndex = 0;
            }

            return result;
        }

        private static void SaveFishEndpoint(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            string trimmed = value.Trim();
            if (Settings.FishUseCloud)
                Settings.SetFishCloudEndpoint(trimmed);
            else
                Settings.SetFishLocalEndpoint(trimmed);
            LumenicApi.ShowToast("Fish Audio endpoint saved", 1.5f);
        }

        private static void SaveFishVoiceId(string value)
        {
            Settings.SetFishVoiceId(value != null ? value.Trim() : string.Empty);
            LumenicApi.ShowToast("Fish Voice ID saved", 1.5f);
        }

        private static void SaveKokoroEndpoint(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            Settings.SetKokoroEndpoint(value.Trim());
            LumenicApi.ShowToast("Kokoro endpoint saved", 1.5f);
        }

        private static void SaveKokoroCustomBlend(string value)
        {
            Settings.SetKokoroCustomBlend(value != null ? value.Trim() : string.Empty);
            LumenicApi.ShowToast("Kokoro custom blend saved", 1.5f);
        }
    }
}
