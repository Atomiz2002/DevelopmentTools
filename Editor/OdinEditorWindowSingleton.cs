#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities;
using UnityEngine;

namespace DevelopmentTools.Editor {

    public abstract class OdinEditorWindowSingleton<T> : OdinEditorWindow where T : OdinEditorWindow {

#if UNITY_EDITOR && !SIMULATE_BUILD

        protected static bool autoOpenedWindowOnce;

        private static T instance;

        protected static T Instance {
            get {
                if (instance)
                    return instance;

                T[] existing = Resources.FindObjectsOfTypeAll<T>();
                if (existing.Length > 0)
                    return instance = existing[0];

                if (autoOpenedWindowOnce) // user closed it: collect data in a hidden instance instead of reopening
                    {
                    instance           = CreateInstance<T>();
                    instance.hideFlags = HideFlags.HideAndDontSave;
                    return instance;
                }

                autoOpenedWindowOnce = true;
                return instance = GetWindow(true);
            }
        }

        protected static T GetWindow(bool focus) => GetWindow<T>(typeof(T).Name.ToTitleCase(), focus);

#endif

    }

}
#endif