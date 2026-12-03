#if !SIMULATE_BUILD
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using DevelopmentEssentials.Editor.Extensions.Unity;
using DevelopmentEssentials.Extensions.Unity;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DevelopmentTools.Editor {

    [InitializeOnLoad]
    public class ProjectIcons {

        static ProjectIcons() => EditorApplication.projectWindowItemOnGUI += OnProjectGUI;

        [SuppressMessage("ReSharper", "SuspiciousTypeConversion.Global")]
        private static void OnProjectGUI(string guid, Rect selectionRect) {
            try {
                if (selectionRect.height > 16)
                    return;

                if (string.IsNullOrEmpty(guid))
                    return;

                // only assets implementing IHaveIconPreview draw a custom icon
                if (guid.LoadAssetByGUID() is not IHaveIconPreview icon || !icon.Icon)
                    return;

                bool selected = Selection.assetGUIDs.Contains(guid);
                bool active   = EditorWindow.focusedWindow.n()?.GetType().Name == "ProjectBrowser";

                if (selected && active && Selection.count <= 3 && icon is Object asset)
                    asset.SetIcon(icon);

                icon.DrawIcon(selectionRect, ScaleMode.StretchToFill, selected, active);
            }
            catch (Exception e) {
                e.LogEx();
            }
        }

    }

}
#endif