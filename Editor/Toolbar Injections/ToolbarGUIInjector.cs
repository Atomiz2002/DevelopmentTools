using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DevelopmentEssentials.Extensions.CS;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using PopupWindow = UnityEditor.PopupWindow;
#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
using Sirenix.Utilities.Editor;
#endif

namespace DevelopmentTools.Editor.Toolbar_Injections {

    [InitializeOnLoad]
    public static class ToolbarGUIInjector {

        public static readonly List<(Action drawGUI, float width, float order)> leftGUI        = new();
        public static readonly List<(Action drawGUI, float width, float order)> rightGUI       = new();
        public static readonly List<(Action drawGUI, float width, float order)> leftOfPlayGUI  = new();
        public static readonly List<(Action drawGUI, float width, float order)> rightOfPlayGUI = new();

        private const string Marker = "CustomToolbarGUI";

        private static readonly Type ToolbarType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.Toolbar");
        private static readonly FieldInfo RootField = ToolbarType?.GetField("m_Root", BindingFlags.NonPublic | BindingFlags.Instance);

        private static double nextCheck;

        static ToolbarGUIInjector() {
            if (ToolbarType == null || RootField == null)
                return; // toolbar internals changed (newer Unity): nothing to inject into

            EditorApplication.update -= DrawInjectedGUIs;
            EditorApplication.update += DrawInjectedGUIs;
        }

        /// Checks periodically (cheap) and re-injects when the toolbar gets recreated (layout change, maximize, ...).
        private static void DrawInjectedGUIs() {
            if (EditorApplication.timeSinceStartup < nextCheck)
                return;

            nextCheck = EditorApplication.timeSinceStartup + 1;

            Object[] toolbars = Resources.FindObjectsOfTypeAll(ToolbarType);
            if (toolbars.Length == 0 || RootField.GetValue(toolbars[0]) is not VisualElement root || root.Q(Marker) != null)
                return;

            root.Add(new VisualElement { name = Marker, style = { display = DisplayStyle.None } });

            foreach ((Action drawGUI, float width, _) in rightGUI.OrderByDescending(e => e.order))
                root.Q("ToolbarZoneRightAlign")?.Add(new IMGUIContainer(drawGUI) { style = { width = width } });

            foreach ((Action drawGUI, float width, _) in leftGUI.OrderByDescending(e => e.order))
                root.Q("ToolbarZoneLeftAlign")?.Add(new IMGUIContainer(drawGUI) { style = { width = width } });

            VisualElement playButtons = root.Q("ToolbarZonePlayMode");
            if (playButtons == null)
                return;

            float leftWidth  = leftOfPlayGUI.Sum(e => e.width);
            float rightWidth = rightOfPlayGUI.Sum(e => e.width);

            foreach ((Action drawGUI, float width, _) in leftOfPlayGUI.OrderByDescending(e => e.order))
                playButtons.Insert(0, new IMGUIContainer(drawGUI) { style = { width = width } });

            foreach ((Action drawGUI, float width, _) in rightOfPlayGUI.OrderByDescending(e => e.order))
                playButtons.Add(new IMGUIContainer(drawGUI) { style = { width = width } });

            // keep the play buttons centered
            if (leftWidth > 0)
                playButtons.style.marginLeft = -leftWidth;

            if (rightWidth > 0)
                playButtons.style.marginRight = rightWidth;
        }

        public static void AddToolbarPopupButton(ToolbarSide side, string buttonName, float buttonWidth, Action drawGUI, float popupWidth, float popupHeight = 0, float order = 0, float space = 15) =>
            AddToolbarPopupButton(side, buttonName, buttonWidth, _ => drawGUI.InvokeSafe(), popupWidth, popupHeight, order, space);

        public static void AddToolbarPopupButton(ToolbarSide side, string buttonName, float buttonWidth, Action<Rect> drawGUI, float popupWidth, float popupHeight = 0, float order = 0, float space = 15) {
            switch (side) {
                case ToolbarSide.Left:        leftGUI.Add((drawToolbarPopupButton, buttonWidth, order)); break;
                case ToolbarSide.Right:       rightGUI.Add((drawToolbarPopupButton, buttonWidth, order)); break;
                case ToolbarSide.LeftOfPlay:  leftOfPlayGUI.Add((drawToolbarPopupButton, buttonWidth, order)); break;
                case ToolbarSide.RightOfPlay: rightOfPlayGUI.Add((drawToolbarPopupButton, buttonWidth, order)); break;
                default:                      throw new ArgumentOutOfRangeException(nameof(side), side, null);
            }

            return;

            void drawToolbarPopupButton() {
                GUILayout.BeginHorizontal();

                if (side is ToolbarSide.Right or ToolbarSide.RightOfPlay)
                    GUILayout.Space(space);

#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
                if (GUILayout.Button(buttonName, SirenixGUIStyles.DropDownMiniButton)) {
#else
                if (GUILayout.Button(buttonName)) {
#endif
                    Vector2 position = GUILayoutUtility.GetLastRect().position;
                    position.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

                    CustomPopup popup     = new(drawGUI, popupWidth, popupHeight);
                    Rect        popupRect = new(position, popup.GetWindowSize());
                    PopupWindow.Show(popupRect, popup);
                }

                if (side is ToolbarSide.Left or ToolbarSide.LeftOfPlay)
                    GUILayout.Space(space);

                GUILayout.EndHorizontal();
            }
        }

        public enum ToolbarSide {

            Left,
            Right,
            LeftOfPlay,
            RightOfPlay

        }

    }

}