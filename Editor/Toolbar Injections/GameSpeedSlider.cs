using UnityEditor;
using UnityEngine;

namespace DevelopmentTools.Editor.Toolbar_Injections {

    public static class GameSpeedSlider {

        private const float width = 200;

        [InitializeOnLoadMethod]
        public static void Initialize() {
            ToolbarGUIInjector.rightOfPlayGUI.Insert(0, (DrawGUI, width, 100000000));
        }

        private static void DrawGUI() {
            Rect rect = EditorGUILayout.GetControlRect(false, 20, GUILayout.Width(width));

            Rect sliderRect = rect;
            sliderRect.x     += 3;
            sliderRect.width = 180;

            Rect buttonRect = rect;
            buttonRect.x     += 185;
            buttonRect.width =  20;

            float scale = GUI.HorizontalSlider(sliderRect, Time.timeScale, 0, 3);
            if (!Mathf.Approximately(scale, Time.timeScale)) // writing every repaint would override game code changing timeScale
                Time.timeScale = scale;

            EditorGUI.BeginDisabledGroup(Mathf.Approximately(Time.timeScale, 1));

            if (GUI.Button(buttonRect, "x1"))
                Time.timeScale = 1;

            EditorGUI.EndDisabledGroup();
        }

    }

}