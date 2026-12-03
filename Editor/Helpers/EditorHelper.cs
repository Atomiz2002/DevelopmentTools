using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DevelopmentEssentials.Extensions.CS;
using DevelopmentEssentials.Extensions.Unity;
using DevelopmentTools.Editor.Extensions;
using JetBrains.Annotations;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
#if DEVELOPMENT_TOOLS_EDITOR_UNITY_ADDRESSABLES
using UnityEngine.AddressableAssets;
#endif

namespace DevelopmentTools.Editor {

    public static class EditorHelper {

        public static void AddSymbol(string symbol) => SetSymbols(new[] { symbol }, null);

        public static void RemoveSymbol(string symbol) => SetSymbols(null, new[] { symbol });

        /// Adds/removes several symbols with a single (recompiling) write. Writes only if something changed.
        public static bool SetSymbols([CanBeNull] IEnumerable<string> add, [CanBeNull] IEnumerable<string> remove) {
            NamedBuildTarget buildTarget = EditorUserBuildSettings.selectedBuildTargetGroup.ToNamed();
            string           current     = PlayerSettings.GetScriptingDefineSymbols(buildTarget) ?? string.Empty;

            List<string> defines = current.Split(';').Select(d => d.Trim()).Where(d => d.Length > 0).Distinct().ToList();

            if (remove != null)
                foreach (string symbol in remove)
                    if (!string.IsNullOrWhiteSpace(symbol))
                        defines.Remove(symbol.Trim());

            if (add != null)
                foreach (string symbol in add)
                    if (!string.IsNullOrWhiteSpace(symbol) && !defines.Contains(symbol.Trim()))
                        defines.Add(symbol.Trim());

            string updated = string.Join(";", defines);
            if (updated == current)
                return false;

            PlayerSettings.SetScriptingDefineSymbols(buildTarget, updated);
            return true;
        }

        public static string[] GetDefineSymbols() {
            NamedBuildTarget targetGroup = EditorUserBuildSettings.selectedBuildTargetGroup.ToNamed();
            PlayerSettings.GetScriptingDefineSymbols(targetGroup, out string[] symbols);
            return symbols ?? Array.Empty<string>();
        }

        public static bool IsSymbolDefined(string symbol) => GetDefineSymbols().Contains(symbol);

        public static void GUILayoutLine() {
            GUILayout.Space(10);
            Rect rect3 = EditorGUILayout.GetControlRect(false, 2);
            rect3.height = 2;
            EditorGUI.DrawRect(rect3, Color.gray);
            GUILayout.Space(10);
        }

        public static void DrawDropZone<T>(Rect rect, Action<T[]> onAcceptDrag) where T : Object {
            Event evt = Event.current;

            if (!rect.Contains(evt.mousePosition))
                return;

            if (evt.type != EventType.DragUpdated && evt.type != EventType.DragPerform)
                return;

            DragAndDrop.visualMode = DragAndDropVisualMode.Link;

            if (evt.type == EventType.DragPerform && DragAndDrop.objectReferences is { Length: > 0 } refs && refs.All(x => x && x.Is<T>())) {
                DragAndDrop.AcceptDrag();
                onAcceptDrag.InvokeSafe(DragAndDrop.objectReferences.Cast<T>().ToArray());
            }

            evt.Use();
        }

        public static void DrawDashedBorder(Rect rect, float dashLength, float gapLength, float thickness, Color color) {
            Handles.BeginGUI();
            Handles.color = color;
            DrawDashedLine(new(rect.x, rect.y), new(rect.x + rect.width, rect.y), dashLength, gapLength, thickness);
            DrawDashedLine(new(rect.x + rect.width, rect.y), new(rect.x + rect.width, rect.y + rect.height), dashLength, gapLength, thickness);
            DrawDashedLine(new(rect.x + rect.width, rect.y + rect.height), new(rect.x, rect.y + rect.height), dashLength, gapLength, thickness);
            DrawDashedLine(new(rect.x, rect.y + rect.height), new(rect.x, rect.y), dashLength, gapLength, thickness);
            Handles.EndGUI();
        }

        private static void DrawDashedLine(Vector3 start, Vector3 end, float dashLength, float gapLength, float thickness) {
            float   distance      = Vector3.Distance(start, end);
            Vector3 direction     = (end - start).normalized;
            float   currentLength = 0f;

            while (currentLength < distance) {
                Vector3 dashStart       = start + direction * currentLength;
                float   remainingLength = distance - currentLength;
                float   segmentLength   = Mathf.Min(dashLength, remainingLength);
                Vector3 dashEnd         = dashStart + direction * segmentLength;
                Handles.DrawAAPolyLine(thickness, dashStart, dashEnd);
                currentLength += dashLength + gapLength;
            }
        }

        public static Color BackgroundColor(bool selectedBackground = false, bool activeSelection = false) =>
            (selectedBackground
                ? activeSelection
                    ? EditorGUIUtility.isProSkin ? new(0.17f, 0.36f, 0.53f) : new Color(0.24f, 0.49f, 0.91f) // Active
                    : EditorGUIUtility.isProSkin
                        ? new(0.30f, 0.30f, 0.30f)
                        : new Color(0.68f, 0.68f, 0.68f) // Inactive
                : EditorGUIUtility.isProSkin
                    ? new(0.22f, 0.22f, 0.22f)
                    : new Color(0.76f, 0.76f, 0.76f)) // Default
            * GUI.color; // Handle PlayMode tint, GUI.enabled, etc.

        public static Rect DrawColoredTexture(this Rect rect, Color color) {
            Color prevColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, EditorGUIUtility.whiteTexture, ScaleMode.StretchToFill);
            GUI.color = prevColor;
            return rect;
        }

        public static void DrawUnityObjectHeader(this object obj, bool vertical = false) {
            Object o = obj as Object;

            if (!o)
                return;

            if (!Event.current.control)
                return;

            if (vertical)
                EditorGUILayout.BeginVertical();
            else
                EditorGUILayout.BeginHorizontal(GUILayout.Width(200));

            if (GUILayout.Button("Select")) o.SelectAndPing();
            if (GUILayout.Button("Ping")) o.Ping();

            if (obj.OpenScript(out Action open) && GUILayout.Button("Open Script"))
                open.InvokeSafe();

            GUILayout.FlexibleSpace();

            if (vertical)
                EditorGUILayout.EndVertical();
            else
                EditorGUILayout.EndHorizontal();
        }

        // todo can return incorrect line
        private static bool OpenScript(this object obj, out Action open, string target = null) {
            open = () => {};
            MonoScript monoScript;

            switch (obj) {
                case MonoBehaviour mb when mb:    monoScript = MonoScript.FromMonoBehaviour(mb); break;
                case ScriptableObject so when so: monoScript = MonoScript.FromScriptableObject(so); break;
                default:                          return false;
            }

            if (!monoScript)
                return false;

            string targetMatchPattern = @$"\b{Regex.Escape(target ?? monoScript.name)}(?!\w)";

            string[] lines      = (monoScript.text ?? string.Empty).Split('\n');
            int      targetLine = Math.Max(1, Array.FindIndex(lines, line => Regex.IsMatch(line, targetMatchPattern)) + 1);

            open = () => AssetDatabase.OpenAsset(monoScript, targetLine);
            return true;
        }

        #region GlobalObjectId

        [Pure]
        public static GlobalObjectId GlobalId(this Object obj) => GlobalObjectId.GetGlobalObjectIdSlow(obj);

        [Pure]
        public static GlobalObjectId GlobalId(this Object obj, out GlobalObjectId id) => id = GlobalObjectId.GetGlobalObjectIdSlow(obj);

        [Pure]
        public static Object ToObject(this GlobalObjectId id) => GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id);

        [Pure]
        public static Object ToObject(this GlobalObjectId id, out Object obj) => obj = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id);

        [Pure]
        public static Object ToObject(this string globalObjectId) => GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalObjectId.ToGlobalObjectId());

        [Pure]
        public static Object ToObject(this string globalObjectId, out Object obj) => obj = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalObjectId.ToGlobalObjectId());

        [Pure]
        public static GlobalObjectId ToGlobalObjectId(this string globalObjectId) {
            GlobalObjectId.TryParse(globalObjectId, out GlobalObjectId id);
            return id;
        }

        #endregion

        #region Get/Set Icon

        // keyed by instance id: GetGlobalObjectIdSlow on every repaint is very expensive
        private static readonly Dictionary<int, (IHaveIconPreview icon, long timestamp)> cachedIcons = new();

        public static void SetIcon(this Object obj, [CanBeNull] IHaveIconPreview icon, bool acceptNull = false) {
            if (!obj)
                return;

            if (icon != null && icon.Icon)
                cachedIcons[obj.GetInstanceID()] = (icon, DateTime.Now.Ticks);
            else if (acceptNull)
                cachedIcons[obj.GetInstanceID()] = (null, DateTime.Now.Ticks);
        }

        [CanBeNull]
        public static IHaveIconPreview GetIcon(this Object obj, bool fallback = false) {
            if (!obj)
                return null;

            int id = obj.GetInstanceID();

            if (cachedIcons.TryGetValue(id, out (IHaveIconPreview icon, long timestamp) c)) {
                if (c.icon != null && c.icon.Icon)
                    return c.icon;

                if (DateTime.Now.Ticks - c.timestamp > TimeSpan.FromSeconds(5).Ticks)
                    cachedIcons.Remove(id);
            }
            else {
                cachedIcons[id] = (null, DateTime.Now.Ticks);
            }

            if (fallback) {
                Texture texture = EditorGUIUtility.ObjectContent(obj, obj.GetType()).n()?.image;
                if (texture)
                    return new IconPreview(texture, Color.white);

                texture = EditorGUIUtility.GetIconForObject(obj);
                if (texture)
                    return new IconPreview(texture, Color.white);

                texture = AssetPreview.GetAssetPreview(obj);
                if (texture)
                    return new IconPreview(texture, Color.white);
            }

            return null;
        }

        public static void DrawIcon(this IHaveIconPreview icon, Rect rect, ScaleMode scaleMode, bool selectedBackground = false, bool activeSelection = false) {
            if (icon == null || !icon.Icon)
                return;

            rect.DrawColoredTexture(BackgroundColor(selectedBackground, activeSelection));

            Color c = GUI.color;
            GUI.color = icon.IconColor ?? Color.white;

            GUI.DrawTexture(rect, icon.Icon, scaleMode);

            GUI.color = c;
        }

        [InitializeOnLoadMethod]
        public static void ClearCachedIcons() {
            cachedIcons.Clear();
        }

        #endregion

        public static bool IsConsoleFocused() => EditorWindow.focusedWindow.n()?.GetType().Name == "ConsoleWindow";

        public static void FocusConsole() => EditorApplication.ExecuteMenuItem("Window/General/Console");

        public static void NotifyGameView(string notification, float duration = 1) {
            Type gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gameView == null)
                return;

            // only notify an open game view (GetWindow would open/dock a new one)
            Object[] views = Resources.FindObjectsOfTypeAll(gameView);
            if (views.Length > 0 && views[0] is EditorWindow window)
                window.ShowNotification(new(notification), duration);
        }

        public class SimpleInputDialogWindow : EditorWindow {

            private string               input = "";
            private string               label;
            private Action<string>       action;
            private string               ok;
            private string               cancel;
            private Func<string, bool>   validation;
            private Func<string, string> error;
            private bool                 errored;

            public static void ShowWindow(string label, Action<string> action, string ok = "Ok", string cancel = null, Func<string, bool> validation = null, Func<string, string> error = null) {
                SimpleInputDialogWindow window = GetWindow<SimpleInputDialogWindow>(true, label ?? "Input", true);
                window.label      = label;
                window.input      = string.Empty;
                window.errored    = false;
                window.action     = action ?? (_ => "Aren't we forgetting something?".LOG());
                window.ok         = ok ?? "Ok";
                window.cancel     = cancel;
                window.validation = validation ?? (_ => true);
                window.error      = error ?? (_ => "Invalid input");
                Rect rect = window.position;
                window.position = new(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing);
                window.titleContent = new(label ?? "Input");
            }

            private void OnGUI() {
                GUI.SetNextControlName("SimpleInputDialogWindowInput");
                input = EditorGUILayout.TextField(label == null ? GUIContent.none : new(label), input);
                GUI.FocusControl("SimpleInputDialogWindowInput");

                if (!cancel.IsNullOrWhiteSpace())
                    GUILayout.BeginHorizontal();

                if (GUILayout.Button(ok)) {
                    if (validation != null && !validation.InvokeSafe(input)) {
                        errored = true;
                    }
                    else {
                        action.InvokeSafe(input);
                        Close();
                    }
                }

                if (errored) {
                    EditorGUILayout.HelpBox(error?.InvokeSafe(input) ?? "Invalid input", MessageType.Error);
                    Rect rect = position;
                    position = new(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing + GUILayoutUtility.GetLastRect().height);
                }

                if (!cancel.IsNullOrWhiteSpace()) {
                    if (GUILayout.Button(cancel))
                        Close();

                    GUILayout.EndHorizontal();
                }
            }

        }

#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR

        public static void DrawTabbedList(IEnumerable<string> tabs) {
            // TODO take from DebugLoggerEditor
        }

#endif

    }

}