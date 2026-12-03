#if !SIMULATE_BUILD
using System;
using System.Collections.Generic;
using DevelopmentEssentials.Extensions.CS;
using DevelopmentEssentials.Extensions.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
#if DEVELOPMENT_TOOLS_EDITOR_TMP
using TMPro;
#endif
#if DEVELOPMENT_TOOLS_EDITOR_UNITY_UI
using UnityEngine.UI;
#endif

namespace DevelopmentTools.Editor {

    [InitializeOnLoad]
    public static class HierarchyOverhaul {

        private const string IconPrefKey = nameof(HierarchyOverhaul) + ".Icon";
        private const string PlayPrefKey = nameof(HierarchyOverhaul) + ".Play";
        private const string TextPrefKey = nameof(HierarchyOverhaul) + ".Text";
        private const string ShowPrefKey = nameof(HierarchyOverhaul) + ".Show.";

        // EditorPrefs/GlobalObjectId lookups per row per repaint are slow: cached
        private static bool showIcons, showTexts, enabledInPlay;

        private static readonly Dictionary<int, string>     showKeys       = new();
        private static readonly Dictionary<int, bool>       marked         = new();
        private static readonly Dictionary<Sprite, Texture> spriteTextures = new();

        static HierarchyOverhaul() {
            showIcons     = EditorPrefs.GetBool(IconPrefKey);
            showTexts     = EditorPrefs.GetBool(TextPrefKey);
            enabledInPlay = EditorPrefs.GetBool(PlayPrefKey);

            EditorApplication.hierarchyWindowItemOnGUI -= OnHierarchyGUI;
            EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyGUI;

            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneOpened += OnSceneOpened;

            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;

            SceneHierarchyHooks.addItemsToSceneHeaderContextMenu -= AddMenuItems;
            SceneHierarchyHooks.addItemsToSceneHeaderContextMenu += AddMenuItems;
        }

        private static void OnSceneOpened(UnityEngine.SceneManagement.Scene scene, OpenSceneMode _) {
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (IsMarked(t.gameObject))
                    t.Ping();
        }

        private static void OnPlayModeChanged(PlayModeStateChange _) => ClearCaches();

        private static void AddMenuItems(GenericMenu menu, UnityEngine.SceneManagement.Scene _) {
            menu.AddItem(new("Preview Icons"), showIcons, () => EditorPrefs.SetBool(IconPrefKey, showIcons = !showIcons));
            menu.AddItem(new("Preview Texts"), showTexts, () => EditorPrefs.SetBool(TextPrefKey, showTexts = !showTexts));
            menu.AddItem(new("Disable in Play Mode"), !enabledInPlay, () => EditorPrefs.SetBool(PlayPrefKey, enabledInPlay = !enabledInPlay));
            menu.AddItem(new("Clear Cached Icons"), false, ClearCaches);
        }

        private static void ClearCaches() {
            EditorHelper.ClearCachedIcons();
            texts.Clear();
            showKeys.Clear();
            marked.Clear();

            foreach (Texture texture in spriteTextures.Values)
                if (texture)
                    Object.DestroyImmediate(texture);

            spriteTextures.Clear();
        }

        private static string ShowKey(GameObject go) {
            int id = go.GetInstanceID();
            if (!showKeys.TryGetValue(id, out string key))
                showKeys[id] = key = ShowPrefKey + go.GlobalId().targetObjectId;

            return key;
        }

        private static bool IsMarked(GameObject go) {
            int id = go.GetInstanceID();
            if (!marked.TryGetValue(id, out bool value))
                marked[id] = value = EditorPrefs.HasKey(ShowKey(go));

            return value;
        }

        private static void OnHierarchyGUI(int instanceID, Rect selectionRect) {
            if (Application.isPlaying && !enabledInPlay)
                return;

            if (EditorUtility.InstanceIDToObject(instanceID) is not GameObject go || !go)
                return;

            MarkPingedGOs(go, selectionRect);
            DrawIconText(go, instanceID, selectionRect);
        }

        /// Press S over a row to (un)mark it: marked objects get highlighted and pinged when their scene opens
        private static void MarkPingedGOs(GameObject go, Rect selectionRect) {
            Event e = Event.current;

            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.S && !e.control && !e.alt && selectionRect.Contains(e.mousePosition)) {
                string key   = ShowKey(go);
                bool   value = !IsMarked(go);

                if (value)
                    EditorPrefs.SetString(key, string.Empty);
                else
                    EditorPrefs.DeleteKey(key);

                marked[go.GetInstanceID()] = value;
                e.Use();
            }

            if (IsMarked(go))
                selectionRect.DrawColoredTexture(Color.cyan.A(.2f));
        }

        private static void DrawIconText(GameObject go, int instanceID, Rect selectionRect) {
            if (!showIcons && !showTexts)
                return;

            try {
                int  selectionLength = Selection.count;
                bool selected        = Selection.Contains(instanceID);
                bool active          = EditorWindow.focusedWindow && EditorWindow.focusedWindow.GetType().Name == "SceneHierarchyWindow";

                if (showIcons)
                    DrawIcon(go, selectionLength, selected, active, selectionRect);

                if (showTexts)
                    DrawText(go, selectionLength, selected, active, selectionRect);
            }
            catch (Exception e) {
                e.LogEx();
            }
        }

        private static Texture SpriteTexture(Sprite sprite) {
            if (!sprite)
                return null;

            if (spriteTextures.TryGetValue(sprite, out Texture texture) && texture)
                return texture;

            // whole-texture sprites can be drawn directly, sub-sprites get extracted once (never per repaint)
            texture = sprite.texture && sprite.rect.size == new Vector2(sprite.texture.width, sprite.texture.height)
                ? sprite.texture
                : sprite.ToTexture2D();

            if (texture && texture != sprite.texture)
                texture.hideFlags = HideFlags.HideAndDontSave;

            spriteTextures[sprite] = texture;
            return texture;
        }

        private static void DrawIcon(GameObject go, int selectionLength, bool selected, bool active, Rect selectionRect) {
            IHaveIconPreview icon    = go.GetIcon();
            IconPreview      preview = new(icon);

            if (selectionLength <= 3 && (selected || icon == null)) {
                if (go.TryGetComponent(out SpriteRenderer renderer)) {
                    preview = new(SpriteTexture(renderer.sprite), renderer.color);
                }
#if DEVELOPMENT_TOOLS_EDITOR_UNITY_UI
                else if (go.TryGetComponent(out Image image)) {
                    preview = new(SpriteTexture(image.sprite).n() ?? Texture2D.whiteTexture, image.color);
                }
                else if (go.TryGetComponent(out RawImage rawImage)) {
                    preview = new(rawImage.texture.n() ?? Texture2D.whiteTexture, rawImage.color);
                }
#endif
                else
                    preview.Icon = null;

                go.SetIcon(preview, true);
            }

            if (!preview.Icon)
                return;

            preview.DrawIcon(new(selectionRect.x, selectionRect.y, 16, 16), ScaleMode.ScaleToFit, selected, active);
        }

        // TODO use InfoContainer and merge with GetIcon from EditorHelper
        private static readonly Dictionary<int, ((string text, FontStyle style, Color color) content, long timestamp)> texts = new();

        private static void DrawText(GameObject go, int selectionLength, bool selected, bool active, Rect selectionRect) {
            int id = go.GetInstanceID();
            bool cached = texts.TryGetValue(id, out ((string text, FontStyle style, Color color) content, long timestamp) value);
            bool textDisabled = !go.activeInHierarchy;

            if (selectionLength <= 3 && (selected || !cached || DateTime.Now.Ticks - value.timestamp > TimeSpan.FromSeconds(5).Ticks)) {
                value.content = default;
#if DEVELOPMENT_TOOLS_EDITOR_UNITY_UI
                if (go.TryGetComponent(out Text text)) {
                    value.content = (text.text, text.fontStyle, text.color);
                    textDisabled  = !text.isActiveAndEnabled;
                }
#endif
#if DEVELOPMENT_TOOLS_EDITOR_TMP
                if (value.content.text == null && go.TryGetComponent(out TMP_Text tmpro)) {
                    value.content = Process(tmpro);
                    textDisabled  = !tmpro.isActiveAndEnabled;
                }
#endif
                texts[id] = (value.content, DateTime.Now.Ticks);
            }

            if (value.content.text.IsNullOrWhiteSpace())
                return;

            selectionRect.xMin += 16 + GUI.skin.label.CalcSize(new(go.name)).x;
            EditorGUI.BeginDisabledGroup(textDisabled);
            GUI.Label(selectionRect, value.content.text, new(GUI.skin.label) { richText = true, fontStyle = value.content.style, normal = { textColor = value.content.color }, hover = { textColor = value.content.color }, alignment = TextAnchor.MiddleRight, fontSize = 12, clipping = TextClipping.Ellipsis });
            EditorGUI.EndDisabledGroup();
        }

#if DEVELOPMENT_TOOLS_EDITOR_TMP
        private static (string text, FontStyle style, Color color) Process(TMP_Text tmpro) {
            string     text   = tmpro.text;
            FontStyles styles = tmpro.fontStyle;

            if ((styles & FontStyles.UpperCase) != 0) text     = text.ToUpper();
            if ((styles & FontStyles.LowerCase) != 0) text     = text.ToLower();
            if ((styles & FontStyles.SmallCaps) != 0) text     = $"<smallcaps>{text}</smallcaps>";
            if ((styles & FontStyles.Bold) != 0) text          = $"<b>{text}</b>";
            if ((styles & FontStyles.Italic) != 0) text        = $"<i>{text}</i>";
            if ((styles & FontStyles.Underline) != 0) text     = $"<u>{text}</u>";
            if ((styles & FontStyles.Strikethrough) != 0) text = $"<s>{text}</s>";
            if ((styles & FontStyles.Superscript) != 0) text   = $"<sup>{text}</sup>";
            if ((styles & FontStyles.Subscript) != 0) text     = $"<sub>{text}</sub>";

            bool b = (styles & FontStyles.Bold) != 0;
            bool i = (styles & FontStyles.Italic) != 0;
            FontStyle style = b && i
                ? FontStyle.BoldAndItalic
                : b
                    ? FontStyle.Bold
                    : i
                        ? FontStyle.Italic
                        : FontStyle.Normal;

            return (text, style, tmpro.color);
        }
#endif

    }

}
#endif