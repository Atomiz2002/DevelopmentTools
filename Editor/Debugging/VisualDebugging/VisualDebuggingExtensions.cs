using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using DevelopmentEssentials.Extensions.CS;
using DevelopmentEssentials.Extensions.Unity;
using UnityEditor;
using UnityEngine;

namespace DevelopmentTools.Editor.Debugging.VisualDebugging {

    public static class VisualDebuggerExtensions {

        private static readonly Color[]                   colors;
        private static readonly Dictionary<string, Color> assignedColors = new();

        static VisualDebuggerExtensions() {
            Type colorType = typeof(Color);

            colors = colorType.GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Where(p => p.PropertyType == colorType)
                .Select(p => (Color) p.GetValue(null))
                .Where(c => c.a > 0)
                .ToArray();
        }

        // use stack trace if issues with same caller member (method) name from different classes. most probable in behaviours
        public static void QueueDraw(Action draw, int index = 0, [CallerMemberName] string member = null, [CallerLineNumber] int line = 0) =>
            VisualDebugger.Queue(Caller(member, line, index), draw);

        public static Vector2 Draw(this Vector3 v3, Vector2 offset, int thickness = 1, Color color = default, int index = 0, [CallerMemberName] string member = null, [CallerLineNumber] int line = 0) =>
            v3.V2().Draw(offset, thickness, color, index, member, line);

        public static Vector2Int Draw(this Vector2Int v2, Vector2 offset, int thickness = 1, Color color = default, int index = 0, [CallerMemberName] string member = null, [CallerLineNumber] int line = 0) {
            ((Vector2) v2).Draw(offset, thickness, color, index, member, line);
            return v2;
        }

        public static Vector2Int Draw(this Vector2Int v2, Vector2Int offset, int thickness = 1, Color color = default, int index = 0, [CallerMemberName] string member = null, [CallerLineNumber] int line = 0) {
            ((Vector2) v2).Draw(offset, thickness, color, index, member, line);
            return v2;
        }

        /// <paramref name="color"/> default: a stable random color per caller (half transparent)
        public static Vector2 Draw(this Vector2 v2, Vector2 offset, int thickness = 1, Color color = default, int index = 0, [CallerMemberName] string member = null, [CallerLineNumber] int line = 0) {
            string caller = Caller(member, line, index);

            if (color == default && !assignedColors.TryGetValue(caller, out color))
                assignedColors[caller] = color = colors.Length > 0 ? colors.Random().A(.5f) : Color.white;

            VisualDebugger.Queue(caller, () => {
                Handles.color = color;
                Handles.DrawLine(offset, offset + v2, thickness);
            });

            return v2;
        }

        private static string Caller(string member, int line, int index) => $"{member}:{line}:{index}";

    }

}
