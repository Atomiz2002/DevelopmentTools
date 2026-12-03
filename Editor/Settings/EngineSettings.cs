using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using DevelopmentEssentials.Editor.Extensions.Unity;
using DevelopmentEssentials.Extensions.CS;
using DevelopmentEssentials.Extensions.Unity;
using DevelopmentTools.Editor.Toolbar_Injections;
using JetBrains.Annotations;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
#if DEVELOPMENT_TOOLS_EDITOR_NEWTONSOFT_JSON
using Newtonsoft.Json;
#endif
#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
using Sirenix.Utilities;
using Sirenix.Utilities.Editor;
#endif

namespace DevelopmentTools.Editor.Settings {

    public static class EngineSettings {

        public const string SIMULATE_BUILD = "SIMULATE_BUILD";

#if !SIMULATE_BUILD
        [InitializeOnLoadMethod]
        public static void Initialize() =>
            ToolbarGUIInjector.AddToolbarPopupButton(ToolbarGUIInjector.ToolbarSide.LeftOfPlay, "Engine Settings", 115, DrawEngineSettingsGUI, 500, 0, 101);

        [MenuItem(DevelopmentTools.Settings.EngineSettings.MenuWindowPath + "Engine Settings", false, -10000)]
        public static void ShowWindow() {
            SettingsService.OpenProjectSettings("Development Tools/Engine Settings");
        }

        [SettingsProvider]
        public static SettingsProvider CreateMyCustomSettingsProvider() =>
            new("Development Tools/Engine Settings", SettingsScope.Project) {
                guiHandler = _ => DrawEngineSettingsGUI()
            };

        private static void DrawEngineSettingsGUI() {
            EngineSettingsPreset preset = PresetGUID.GUIDToPath().LoadAsset<EngineSettingsPreset>();
            PresetGUID = EditorGUILayout.ObjectField("Preset", preset, typeof(EngineSettingsPreset), false).GetAssetPath().PathToGUID();
            EditorGUILayout.Space();

            EditorGUI.BeginDisabledGroup(preset);
            preset.n()?.Apply();

#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
            SirenixEditorGUI.Title("Debug Logger", null, TextAlignment.Left, true);
            DebugLogger.ShowOnPlay      = EditorGUILayout.Toggle(nameof(DebugLogger.ShowOnPlay).SplitPascalCase(), DebugLogger.ShowOnPlay);
            DebugLogger.MergeDuplicates = EditorGUILayout.Toggle(nameof(DebugLogger.MergeDuplicates).SplitPascalCase(), DebugLogger.MergeDuplicates);
            EditorGUILayout.Space();
#endif

#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
            SirenixEditorGUI.Title("On Compile", null, TextAlignment.Left, true);
            OnCompile.FocusOnCompile = EditorGUILayout.Toggle(nameof(OnCompile.FocusOnCompile).SplitPascalCase(), OnCompile.FocusOnCompile);
            OnCompile.PlayOnCompile  = EditorGUILayout.Toggle(nameof(OnCompile.PlayOnCompile).SplitPascalCase(), OnCompile.PlayOnCompile);
            EditorGUI.BeginDisabledGroup(!OnCompile.PlayOnCompile);
            OnCompile.FocusOnPlay = EditorGUILayout.Toggle(nameof(OnCompile.FocusOnPlay).SplitPascalCase(), OnCompile.FocusOnPlay);
#else
            EditorGUILayout.LabelField("On Compile", EditorStyles.boldLabel);
            OnCompile.FocusOnCompile = EditorGUILayout.Toggle(nameof(OnCompile.FocusOnCompile), OnCompile.FocusOnCompile);
            OnCompile.PlayOnCompile = EditorGUILayout.Toggle(nameof(OnCompile.PlayOnCompile), OnCompile.PlayOnCompile);
            EditorGUI.BeginDisabledGroup(!OnCompile.PlayOnCompile);
            OnCompile.FocusOnPlay = EditorGUILayout.Toggle(nameof(OnCompile.FocusOnPlay), OnCompile.FocusOnPlay);
#endif

            EditorGUI.EndDisabledGroup();

            EditorGUI.EndDisabledGroup();

            EditorGUILayout.BeginHorizontal();

#if DEVELOPMENT_TOOLS_EDITOR_NEWTONSOFT_JSON
#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
            if (GUILayout.Button("Copy")) {
                new Dictionary<string, object> {
                    { nameof(DebugLogger.ShowOnPlay), DebugLogger.ShowOnPlay },
                    { nameof(DebugLogger.MergeDuplicates), DebugLogger.MergeDuplicates }
                }.CopyObjToClipboard();
            }

            if (GUILayout.Button("Paste")) {
                try {
                    Dictionary<string, object> data = JsonConvert.DeserializeObject<Dictionary<string, object>>(EditorGUIUtility.systemCopyBuffer);

                    if (data.TryGetValue(nameof(DebugLogger.ShowOnPlay), out object debugLoggerShowOnPlay))
                        DebugLogger.ShowOnPlay = Convert.ToBoolean(debugLoggerShowOnPlay);

                    if (data.TryGetValue(nameof(DebugLogger.MergeDuplicates), out object debugLoggerMergeDuplicates))
                        DebugLogger.MergeDuplicates = Convert.ToBoolean(debugLoggerMergeDuplicates);

                    if (data.TryGetValue(nameof(OnCompile.FocusOnCompile), out object onCompileFocus))
                        OnCompile.FocusOnCompile = Convert.ToBoolean(onCompileFocus);

                    if (data.TryGetValue(nameof(OnCompile.PlayOnCompile), out object onCompilePlay))
                        OnCompile.PlayOnCompile = Convert.ToBoolean(onCompilePlay);

                    if (data.TryGetValue(nameof(OnCompile.FocusOnPlay), out object onCompileFocusOnPlay))
                        OnCompile.FocusOnPlay = Convert.ToBoolean(onCompileFocusOnPlay);
                }
                catch (Exception) {
#if ENABLE_LOGS
                    $"Invalid format:\n{EditorGUIUtility.systemCopyBuffer}".LogEx();
#endif
                }
            }
#endif
#endif

            EditorGUILayout.EndHorizontal();
        }

#endif

        public static GUID PresetGUID {
            get => GUID.TryParse(EditorPrefs.GetString(nameof(PresetGUID)), out GUID guid) ? guid : default;
            set {
                if (PresetGUID != value)
                    EditorPrefs.SetString(nameof(PresetGUID), value.ToString());
            }
        }

        /// EditorPrefs writes only on change (the settings GUI assigns every repaint).
        private static void SetPref(string key, bool value) {
            if (EditorPrefs.GetBool(key) != value)
                EditorPrefs.SetBool(key, value);
        }

#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
        public static class DebugLogger {

            public static bool ShowOnPlay {
                get => EditorPrefs.GetBool(nameof(ShowOnPlay));
                set => SetPref(nameof(ShowOnPlay), value);
            }

            public static bool MergeDuplicates {
                get => EditorPrefs.GetBool(nameof(MergeDuplicates));
                set => SetPref(nameof(MergeDuplicates), value);
            }

        }
#endif

        public static class OnCompile {

            private const string CompiledKey = nameof(OnCompile) + ".Compiled";

            public static bool FocusOnCompile {
                get => EditorPrefs.GetBool(nameof(FocusOnCompile));
                set => SetPref(nameof(FocusOnCompile), value);
            }

            public static bool PlayOnCompile {
                get => EditorPrefs.GetBool(nameof(PlayOnCompile));
                set => SetPref(nameof(PlayOnCompile), value);
            }

            public static bool FocusOnPlay {
                get => EditorPrefs.GetBool(nameof(FocusOnPlay));
                set => SetPref(nameof(FocusOnPlay), value);
            }

            [InitializeOnLoadMethod]
            public static void Initialize() {
                UnityEditor.Compilation.CompilationPipeline.compilationStarted -= OnCompilationStarted;
                UnityEditor.Compilation.CompilationPipeline.compilationStarted += OnCompilationStarted;

                // InitializeOnLoad also runs on editor start and on play mode domain reloads: act only after an actual script compile
                if (!SessionState.GetBool(CompiledKey, false))
                    return;

                SessionState.SetBool(CompiledKey, false);
                EditorApplication.delayCall += AfterCompile;
            }

            private static void OnCompilationStarted(object _) => SessionState.SetBool(CompiledKey, true);

            private static void AfterCompile() {
                if (FocusOnCompile)
                    FocusUnity();

                if (!PlayOnCompile || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
                    return;

                if (FocusOnPlay) {
                    EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                    EditorApplication.playModeStateChanged += OnPlayModeChanged;
                }

                EditorApplication.isPlaying = true;
            }

            private static void OnPlayModeChanged(PlayModeStateChange state) {
                if (state != PlayModeStateChange.EnteredPlayMode)
                    return;

                EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                FocusUnity();
            }

#if UNITY_EDITOR_WIN
            [DllImport("user32.dll")]   private static extern uint   GetWindowThreadProcessId(IntPtr hWnd, IntPtr lpdwProcessId);
            [DllImport("user32.dll")]   private static extern IntPtr GetForegroundWindow();
            [DllImport("kernel32.dll")] private static extern uint   GetCurrentThreadId();
            [DllImport("user32.dll")]   private static extern bool   AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
            [DllImport("user32.dll")]   private static extern bool   BringWindowToTop(IntPtr hWnd);
            [DllImport("user32.dll")]   private static extern bool   ShowWindow(IntPtr hWnd, int nCmdShow);
            [DllImport("user32.dll")]   private static extern bool   SetForegroundWindow(IntPtr hWnd);
#endif

            /// Brings this editor's main window to the front (Windows only).
            public static void FocusUnity() {
#if UNITY_EDITOR_WIN
                try {
                    using Process process = Process.GetCurrentProcess();
                    IntPtr hWnd = process.MainWindowHandle;

                    if (hWnd == IntPtr.Zero)
                        return;

                    const int SW_SHOW    = 5;
                    uint      foreThread = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
                    uint      appThread  = GetCurrentThreadId();
                    bool      attach     = foreThread != 0 && foreThread != appThread;

                    if (attach)
                        AttachThreadInput(foreThread, appThread, true);

                    BringWindowToTop(hWnd);
                    ShowWindow(hWnd, SW_SHOW);
                    SetForegroundWindow(hWnd);

                    if (attach)
                        AttachThreadInput(foreThread, appThread, false);
                }
                catch (Exception) {
                    // focusing is best effort
                }
#endif
            }

        }

        [CanBeNull]
        public static EditorWindow TryFocusWindow(string name) => DevelopmentTools.Settings.EngineSettings.TryFocusWindow(name);

        public static void TryShowWindow(Object instance, string name = null) => DevelopmentTools.Settings.EngineSettings.TryShowWindow(instance, name);

    }

}
