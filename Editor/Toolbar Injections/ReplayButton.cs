#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR && !SIMULATE_BUILD
using System;
using DevelopmentEssentials.Extensions.Unity;
using DevelopmentTools.Editor.Settings;
using Sirenix.Utilities;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace DevelopmentTools.Editor.Toolbar_Injections {

    public static class ReplayButton {

        private const string ReplaySessionKey = "DevelopmentTools_ReplayButton_Pending";

        [InitializeOnLoadMethod]
        public static void Initialize() {
            ToolbarGUIInjector.leftOfPlayGUI.Insert(0, (ReplayButtonGUI, 30, 100000000));
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;

            // If a domain reload occurred while replay was pending, re-enter once editor settles
            if (SessionState.GetBool(ReplaySessionKey, false)) {
                QueueReenterPlaymode();
            }
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state) {
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(ReplaySessionKey, false)) {
                QueueReenterPlaymode();
            }
        }

        private static void QueueReenterPlaymode() {
            EditorApplication.update -= PollReenter;
            EditorApplication.update += PollReenter;

            void PollReenter() {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                EditorApplication.update -= PollReenter;
                SessionState.SetBool(ReplaySessionKey, false);
                EditorApplication.EnterPlaymode();
            }
        }

        private static void ReplayButtonGUI() {
            Rect rect = EditorGUILayout.GetControlRect(false, 20, GUILayout.Width(32)).SubX(3);

            SirenixEditorGUI.DrawRoundRect(rect, (EngineSettings.OnCompile.PlayOnCompile ? Color.cyan : Color.white).A(EditorApplication.isPlaying ? .25f : .1f), 4);
            EditorGUIUtility.AddCursorRect(rect, Event.current.control || Event.current.shift || Event.current.alt ? MouseCursor.RotateArrow : MouseCursor.Arrow);

            if (GUI.Button(rect, new GUIContent { tooltip = $"{(EditorApplication.isPlaying ? "Replay" : "Play")} (F4, Ctrl/Shift to toggle AutoPlay)" }, new(EditorStyles.label) { normal = { textColor = Color.white } })
                || SirenixEditorGUI.IconButton(rect.SetHeight(16).AddY(2), EditorIcons.Rotate, EditorStyles.whiteBoldLabel, string.Empty)) {
                if (Event.current.control || Event.current.shift || Event.current.alt)
                    EngineSettings.OnCompile.PlayOnCompile ^= true;
                else
                    Replay();
            }
        }

        [Shortcut("Replay", KeyCode.F4)]
        public static void Replay() {
            try {
                if (!EditorApplication.isPlaying) {
                    EditorApplication.EnterPlaymode();
                    return;
                }

                SessionState.SetBool(ReplaySessionKey, true);
                EditorApplication.ExitPlaymode();
            }
            catch (Exception e) {
                e.LogEx();
            }
        }

    }

}
#endif
