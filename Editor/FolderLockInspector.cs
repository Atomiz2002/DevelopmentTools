using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using Object = UnityEngine.Object;

namespace DevelopmentTools.Editor {

    [InitializeOnLoad]
    public static class FolderLockInspector {

        static FolderLockInspector() {
            ActiveEditorTracker.sharedTracker.isLocked =  true;
            Selection.selectionChanged                 += OnSelectionChanged;
        }

        private static void OnSelectionChanged() {

            Object current = Selection.activeObject;
            if (current == null) return;

            string path = AssetDatabase.GetAssetPath(current);

            if (!AssetDatabase.IsValidFolder(path)) {
                ActiveEditorTracker.sharedTracker.isLocked = false;
                ShowInInspectorWithoutChangingSelection(current);
                ActiveEditorTracker.sharedTracker.isLocked = true;
            }
        }

        private static void ShowInInspectorWithoutChangingSelection(Object target) {
            Type       inspectorType          = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.InspectorWindow");
            MethodInfo activeInspectorsMethod = inspectorType.GetMethod("GetInspectors", BindingFlags.Public | BindingFlags.Static);

            if (activeInspectorsMethod?.Invoke(null, null) is not IList list || list.Count == 0) return;

            object inspector = list[0];
            MethodInfo method = inspectorType.GetMethod("ShowButtonContent", BindingFlags.NonPublic | BindingFlags.Instance)
                                ?? inspectorType.GetMethod("SetTarget", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(Object) }, null);

            method?.Invoke(inspector, new object[] { target });
        }

    }

}