#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR && !SIMULATE_BUILD
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using DevelopmentEssentials.Editor.Extensions.Unity;
using DevelopmentTools.Editor.Debugging.StateDebugger.WrapperHandling;
using DevelopmentTools.Editor.Extensions;
using DevelopmentTools.IndexedList;
using DevelopmentTools.Settings;
using Sirenix.OdinInspector.Editor;
using Sirenix.Serialization;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;

namespace DevelopmentTools.Editor.Debugging.StateDebugger {

    public class StateDebuggerWindow : EditorWindow {

        [OdinSerialize]
        private Dictionary<string, IndexedList<(PropertyTree tree, DateTime time, StackFrame frame)>> fieldsStates = new();

        // [OdinSerialize]
        // public PropertyTree tree;

        private const int MaxStates = 100;

        // keyed by name: the newest tree changes on every new state
        private static readonly Dictionary<string, (float min, float max)> visibleStatesRange = new();

        // private static bool RealtimeUpdate = false; // TODO + button "snapshot"

        private readonly Dictionary<string, bool> fieldsStatesFoldouts = new();

        private static Vector2 scrollPosition;

        [MenuItem(EngineSettings.MenuWindowPath + "State Debugger")]
        public static void TryShowWindow() => EngineSettings.TryShowWindow(GetWindow<StateDebuggerWindow>(), "State Debugger");

        public static void DebugState<T>(T t, string name) {
            StateDebuggerWindow debugger = GetWindow<StateDebuggerWindow>(false, "State Debugger", false); // don't steal focus from the game view
            name ??= (t?.ToString() ?? typeof(T).ToString()).Replace("\n", string.Empty);

            debugger.fieldsStates ??= new();
            debugger.fieldsStates.TryAdd(name, new(IndexedListBehaviour.Default));

            IndexedList<(PropertyTree tree, DateTime time, StackFrame frame)> states = debugger.fieldsStates[name];

            PropertyTree prevTree = states.Count > 0 ? states[0].tree : null;
            PropertyTree currTree = PropertyTree.Create(new PropertyTreeWrapper<T>(t));
            currTree.AttributeProcessorLocator = new PropertyTreeWrapperAttributeProcessorLocator();

            MarkDiffs(currTree, prevTree);

            (PropertyTree tree, DateTime Now, StackFrame frame) state = (currTree, DateTime.Now, new StackTrace(2, true).GetFrame(0));

            states.Insert(0, state);

            while (states.Count > MaxStates) {
                states[states.Count - 1].tree?.Dispose();
                states.RemoveAt(states.Count - 1);
            }
        }

        private static void SetDiff(InspectorProperty property, bool prev, bool value) {
            PropertyTreeWrapperAttribute attribute = property?.GetAttribute<PropertyTreeWrapperAttribute>();
            if (attribute == null)
                return;

            if (prev)
                attribute.DiffPrev = value;
            else
                attribute.DiffNext = value;
        }

        private static void MarkDiffs(PropertyTree curr, PropertyTree prev) {
            if (prev == null)
                return;

            List<InspectorProperty> currProps = curr?.EnumerateTree().ToList();
            List<InspectorProperty> prevProps = prev?.EnumerateTree().ToList();

            for (int i = 0; i < currProps?.Count; i++) {
                InspectorProperty currProp = currProps[i];
                InspectorProperty prevProp = prevProps?.ElementAtOrDefault(i);

                if (currProp == null) {
                    SetDiff(prevProp, false, true);
                    continue;
                }

                if (prevProp == null) {
                    SetDiff(currProp, true, true);
                    continue;
                }

                bool same;
                try {
                    same = currProp.ValueEntry?.WeakSmartValue?.ToJson() == prevProp.ValueEntry?.WeakSmartValue?.ToJson();
                }
                catch (Exception) {
                    same = Equals(currProp.ValueEntry?.WeakSmartValue, prevProp.ValueEntry?.WeakSmartValue);
                }

                SetDiff(currProp, true, !same);
                SetDiff(prevProp, false, !same);
            }
        }

        protected void OnInspectorUpdate() => Repaint();

        protected void OnGUI() => DrawCachedProperties();

        private void DrawCachedProperties() {
            if (fieldsStates == null)
                return;

            if (GUILayout.Button("Diffs"))
                foreach (IndexedList<(PropertyTree tree, DateTime time, StackFrame frame)> states in fieldsStates.Values) {
                    for (int i = 0; i + 1 < states.Count; i++) // [0] = newest: compare each with the older one
                        MarkDiffs(states[i].tree, states[i + 1].tree);
                }

            GUIStyle warningLabelStyle = new(GUI.skin.label) {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                normal    = { textColor = Color.yellow }
            };

            GUIStyle foldoutLabelStyle = new(EditorStyles.foldout) {
                fontSize  = 12,
                fontStyle = FontStyle.Bold
            };

            GUIStyle timeLabelStyle = new(EditorStyles.boldLabel) {
                alignment = TextAnchor.MiddleCenter,
                hover = {
                    textColor = Color.cyan
                }
            };

            GUIHelper.PushColor(Color.yellow);
            SirenixEditorGUI.BeginBox();
            GUIHelper.PopColor();
            EditorGUILayout.LabelField("Modifications are not persisted!", warningLabelStyle);
            SirenixEditorGUI.EndBox();

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            foreach ((string name, IndexedList<(PropertyTree tree, DateTime time, StackFrame frame)> fieldStates) in fieldsStates) {
                if (fieldStates.Count == 0)
                    continue;

                PropertyTree tree = fieldStates[0].tree;

                EditorGUILayout.BeginHorizontal();
                visibleStatesRange.TryAdd(name, (0, 1));
                (float min, float max) = visibleStatesRange[name];
                EditorGUILayout.MinMaxSlider(ref min, ref max, 0, fieldStates.Count);
                visibleStatesRange[name] = (min, max);
                EditorGUILayout.EndHorizontal();

                int from  = Mathf.Clamp(Mathf.RoundToInt(min), 0, fieldStates.Count - 1);
                int count = Mathf.Clamp(Mathf.RoundToInt(max) - from, 1, fieldStates.Count - from);

                EditorGUILayout.BeginVertical();

                fieldsStatesFoldouts.TryAdd(name, true);

                if (fieldsStatesFoldouts[name] = EditorGUI.Foldout(EditorGUILayout.GetControlRect(true), fieldsStatesFoldouts[name], name, true, foldoutLabelStyle)) {
                    if (tree == null || tree.EnumerateTree().ElementAtOrDefault(0) == null) {
                        GUIHelper.PushColor(Color.yellow);
                        SirenixEditorGUI.BeginBox();
                        GUIHelper.PopColor();
                        EditorGUILayout.LabelField("null", warningLabelStyle);
                        SirenixEditorGUI.EndBox();

                        EditorGUILayout.EndVertical();
                        continue;
                    }

                    EditorGUILayout.BeginHorizontal(new GUIStyle { fixedWidth = position.width - 20 });

                    for (int i = from; i < from + count; i++) {
                        (PropertyTree t, DateTime time, StackFrame frame) = fieldStates[i];
                        if (t == null)
                            continue;

                        EditorGUILayout.BeginVertical();
                        SirenixEditorGUI.BeginBox();

                        Rect buttonRect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
                        EditorGUIUtility.AddCursorRect(buttonRect, MouseCursor.Orbit);

                        if (i + 1 < fieldStates.Count && buttonRect.Contains(Event.current.mousePosition)) { // hover: delta to the older state
                            if (GUI.Button(buttonRect, $@"{time - fieldStates[i + 1].time:ss\.fff}", timeLabelStyle))
                                frame.OpenAsset();
                        }
                        else {
                            if (GUI.Button(buttonRect, $@"{time:mm\:ss\.fff}", timeLabelStyle))
                                frame.OpenAsset();
                        }

                        t.Draw(false);

                        SirenixEditorGUI.EndBox();
                        EditorGUILayout.EndVertical();
                    }

                    EditorGUILayout.EndHorizontal();
                }

                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndScrollView();
        }

    }

}
#endif