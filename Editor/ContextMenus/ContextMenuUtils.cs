using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using DevelopmentEssentials.Editor.Extensions.Unity;
using DevelopmentEssentials.Editor.Helpers.Unity;
using DevelopmentEssentials.Extensions.CS;
using DevelopmentEssentials.Extensions.Unity;
using DevelopmentTools.Editor.Helpers;
using DevelopmentTools.Settings;
using UnityEditor;
using UnityEngine;

namespace DevelopmentTools.Editor.ContextMenus {

    public static class ContextMenuUtils {

        /// <inheritdoc cref="EngineSettings.MenuWindowPath"/>
        public const string MenuGroupPath = EngineSettings.MenuWindowPath + "Helpers/";

        [MenuItem(MenuGroupPath + "Log StackTraces with Links ^x")]
        public static void LogStackTracesWithLinks() {
            if (!EditorHelper.IsConsoleFocused()) {
                EditorApplication.ExecuteMenuItem("Edit/Cut"); // the default action of the shortcut we are overriding
                return;
            }

            EditorApplication.ExecuteMenuItem("Edit/Copy");
            GUIUtility.systemCopyBuffer.LinkPaths().LOG();
        }

        // TODO override Ctrl C to collapse repeating logs like this -> [Repeated X times]

        [MenuItem(MenuGroupPath + "Copy With StackTraces Unformatted ^#&c")]
        public static void CopyWithStackTracesUnformatted() {
            if (!EditorHelper.IsConsoleFocused()) {
                EditorApplication.ExecuteMenuItem("Assets/Copy Path"); // the default action of the shortcut we are overriding
                return;
            }

            EditorApplication.ExecuteMenuItem("Edit/Copy");
            GUIUtility.systemCopyBuffer = GUIUtility.systemCopyBuffer.Unformatted();
        }

        [MenuItem(MenuGroupPath + "Copy Without Stack Traces Raw ^&c")]
        public static void CopyWithoutStackTracesRaw() {
            if (!EditorHelper.IsConsoleFocused()) {
                EditorApplication.ExecuteMenuItem("Assets/Copy Path"); // the default action of the shortcut we are overriding
                return;
            }

            EditorApplication.ExecuteMenuItem("Edit/Copy");
            GUIUtility.systemCopyBuffer = CleanUpStackTraces();
        }

        [MenuItem(MenuGroupPath + "Copy Without Stack Traces Unformatted ^#c")]
        public static void CopyWithoutStackTracesUnformatted() {
            if (!EditorHelper.IsConsoleFocused()) {
                EditorHelper.FocusConsole(); // the default action of the shortcut we are overriding
                return;
            }

            EditorApplication.ExecuteMenuItem("Edit/Copy");
            GUIUtility.systemCopyBuffer = CleanUpStackTraces().Unformatted();
        }

        [MenuItem(MenuGroupPath + "Log Entry Context Menu &`")]
        public static void LogEntryContextMenu() {
            if (!EditorHelper.IsConsoleFocused()) {
                // the default action of the shortcut we are overriding
                return;
            }

            Vector2 mouse = Event.current != null ? Event.current.mousePosition : Vector2.zero; // no GUI event when invoked by shortcut

            EditorUtility.DisplayCustomMenu(new(mouse, Vector2.zero),
                new[] {
                    new GUIContent("Open First Link"),
                    new GUIContent("Re-Log Linked")
                },
                -1,
                (userData, options, selected) => {
                    switch (selected) {
                        case 0: openFirstLink(); break;
                        case 1: relogLinked(); break;
                    }
                },
                null);

            return;

            [MenuItem(MenuGroupPath + "Open First Link &1")]
            void openFirstLink() {
                EditorApplication.ExecuteMenuItem("Edit/Copy");

                System.Text.RegularExpressions.Match match = CleanUpStackTraces().Unformatted().ExtractFilesPaths().Cast<System.Text.RegularExpressions.Match>().FirstOrDefault();

                if (match == null)
                    "No paths in selected log".LOG();
                else
                    match.Value.OpenAsset();
            }

            [MenuItem(MenuGroupPath + "Re-Log Linked &2")]
            void relogLinked() {
                EditorApplication.ExecuteMenuItem("Edit/Copy");
                CleanUpStackTraces().Unformatted().LinkPaths().LOG();
            }
        }

        private static string CleanUpStackTraces() {
            const string pattern = @"(Rethrow as _: .*|.*[:\.].*\(.*\))";

            List<string> result = new();

            foreach (string line in Regex.Split(GUIUtility.systemCopyBuffer, @"\r?\n")) {
                if (Regex.IsMatch(line.Trim(), pattern) || line.IsNullOrWhiteSpace())
                    break;

                result.Add(line);
            }

            return result.Join("\n");
        }

        [MenuItem(MenuGroupPath + "Clear Console &x")]
        public static void ClearConsole() {
            Assembly   assembly = Assembly.GetAssembly(typeof(UnityEditor.Editor));
            Type       type     = assembly.GetType("UnityEditor.LogEntries");
            MethodInfo method   = type?.GetMethod("Clear", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            method.SafeInvoke(null, null);
        }

        [MenuItem("Assets/Development Tools/Set Texture PPU")]
        public static void ShowWindow() {
            List<string> selectedTexturesGUIDs = Selection.GetFiltered<Texture2D>(SelectionMode.DeepAssets).Select(t => t.GetAssetGUID().ToString()).ToList();

            if (selectedTexturesGUIDs.IsEmpty()) {
                "No Texture2Ds selected".LogErr();
                return;
            }

            float currentPPU = selectedTexturesGUIDs.Select(g => g.GUIDToPath().LoadAssetImporter<TextureImporter>()).FirstOrDefault(i => i)?.spritePixelsPerUnit ?? 100;

            GenericDialogEditorWindow.Show("Set Texture PPU", new("Pixels Per Unit", currentPPU, v => v is float f && f > 0, _ => "PPU must be > 0"), ppu => {
                AssetDatabaseHelper.BulkEditGUIDs(selectedTexturesGUIDs,
                    guid => {
                        if (!guid.GUIDToPath().TryLoadAssetImporter(out TextureImporter importer))
                            return;

                        importer.spritePixelsPerUnit = (float) ppu;
                        importer.SaveAndReimport();
                    });
            });
        }

    }

}