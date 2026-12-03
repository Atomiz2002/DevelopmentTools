#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DevelopmentEssentials.Extensions.CS;
using DevelopmentTools.Settings;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Serialization;
using Sirenix.Utilities;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DevelopmentTools.Editor.Debugging.RealtimeDebugger {

    public class RealtimeDebuggerWindow : OdinEditorWindowSingleton<RealtimeDebuggerWindow> {

        private const  BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly Dictionary<object, Func<object, bool>> _cachedProperties = new();

        [OdinSerialize]
        [ListDrawerSettings(
            OnBeginListElementGUI = nameof(DrawCachedProperties1),
            OnEndListElementGUI = nameof(DrawCachedProperties2))]
        private List<object> cachedProperties = new();

        [MenuItem(EngineSettings.MenuWindowPath + "Realtime Debugger #&r")]
        public static void TryShowWindow() => GetWindow(true);

        public static void CacheProperty<T>(T obj, Func<T, bool> condition = null, bool openWindow = false) {
            if (obj == null)
                return;

            // no condition = always shown (InvokeSafe on a null func would return false)
            _cachedProperties[obj] = condition == null ? _ => true : o => condition.InvokeSafe((T) o);

            Instance.cachedProperties ??= new();
            if (!Instance.cachedProperties.Contains(obj))
                Instance.cachedProperties.Add(obj);

            if (openWindow)
                TryShowWindow();
        }

        protected override void OnEnable() {
            base.OnEnable();

            SceneManager.sceneLoaded -= CachePropertiesOnSceneLoad;
            SceneManager.sceneLoaded += CachePropertiesOnSceneLoad;
        }

        protected override void OnDisable() {
            base.OnDisable();

            SceneManager.sceneLoaded -= CachePropertiesOnSceneLoad;
        }

        private void CachePropertiesOnSceneLoad(Scene scene, LoadSceneMode loadSceneMode) {
            CacheProperties();

            if (autoOpenedWindowOnce || cachedProperties is not { Count: > 0 })
                return;

            TryShowWindow();
            autoOpenedWindowOnce = true;
        }

        protected void OnInspectorUpdate() {
            List<object> list = new();

            // prune destroyed objects
            foreach (object dead in _cachedProperties.Keys.Where(k => k is Object u && !u).ToArray())
                _cachedProperties.Remove(dead);

            foreach ((object key, Func<object, bool> condition) in _cachedProperties)
                if (condition.InvokeSafe(key))
                    list.Add(key);

            cachedProperties = list;
            Repaint();
        }

        private void DrawCachedProperties1(int i) {
            if (cachedProperties == null || i < 0 || i >= cachedProperties.Count)
                return;

            object obj = cachedProperties[i];
            Object o   = obj as Object;

            if (!o && obj == null)
                return;

            SirenixEditorGUI.BeginBox();

            EditorGUILayout.BeginHorizontal();
            o.DrawUnityObjectHeader();
        }

        private void DrawCachedProperties2(int i) {
            if (cachedProperties == null || i < 0 || i >= cachedProperties.Count)
                return;

            object obj = cachedProperties[i];
            Object o   = obj as Object;

            if (!o && obj == null)
                return;

            EditorGUILayout.EndHorizontal();

            SirenixEditorGUI.EndBox();
        }

        [Button]
        private void CacheProperties() {
            foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                bool         debugBehaviour = behaviour.GetType().IsDefined<RealtimeDebugAttribute>(true);
                MemberInfo[] members        = behaviour.GetType().GetMembers(Flags);

                if (!debugBehaviour && !members.Any(m => m.TryGet(out RealtimeDebugAttribute _)))
                    continue;

                _cachedProperties[behaviour] = _ => true; // OnInspectorUpdate rebuilds the displayed list from here
            }

            OnInspectorUpdate();
        }

    }

}
#endif