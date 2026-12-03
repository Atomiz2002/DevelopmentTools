using System;
using System.Collections.Generic;
using DevelopmentEssentials.Extensions.CS;
using UnityEditor;
using UnityEngine;

namespace DevelopmentTools.Editor.Debugging.VisualDebugging {

    /// Draws queued requests in every scene view. Requests not re-queued for <see cref="Lifetime"/> seconds are dropped.
    [InitializeOnLoad]
    public static class VisualDebugger {

        private const double Lifetime = .25;

        private static readonly Dictionary<string, (Action draw, double time)> drawRequests = new();
        private static readonly List<string>                                   expired      = new();

        static VisualDebugger() {
            SceneView.duringSceneGui -= OnSceneGUI;
            SceneView.duringSceneGui += OnSceneGUI;
        }

        internal static void Queue(string key, Action draw) {
            if (draw == null)
                return;

            drawRequests[key ?? string.Empty] = (draw, EditorApplication.timeSinceStartup);
            SceneView.RepaintAll();
        }

        private static void OnSceneGUI(SceneView _) {
            if (Event.current.type != EventType.Repaint || drawRequests.Count == 0)
                return;

            double now = EditorApplication.timeSinceStartup;
            expired.Clear();

            foreach ((string key, (Action draw, double time)) in drawRequests) {
                if (now - time > Lifetime) {
                    expired.Add(key);
                    continue;
                }

                Handles.color = Color.white;
                draw.InvokeSafe();
            }

            foreach (string key in expired)
                drawRequests.Remove(key);
        }

    }

}
