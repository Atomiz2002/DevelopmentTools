using System.Collections.Generic;
using System.Linq;
using DevelopmentEssentials.Extensions.CS;
using DevelopmentEssentials.Extensions.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DevelopmentTools.Editor.ContextMenus {

    [CreateAssetMenu(fileName = "Engine Settings Preset", menuName = "Development Tools/Linked Properties")]
    public class LinkedPropertiesSO : ScriptableObject {

        public List<LinkedPropertyGroup> LinkedGroups = new();

        [InitializeOnLoadMethod]
        private static void Initialize() {
            EditorApplication.contextualPropertyMenu -= OnContextMenu;
            EditorApplication.contextualPropertyMenu += OnContextMenu;
        }

        private static LinkedPropertiesSO i;

        /// Creates the asset if missing. Use <see cref="Existing"/> for read-only access.
        public static LinkedPropertiesSO I => DevelopmentEssentials.EditorHelper.InstanceSO(ref i);

        /// Doesn't create the asset (right-clicking any property must not spawn assets)
        private static LinkedPropertiesSO Existing => i ? i : i = DevelopmentEssentials.EditorHelper.FindSO<LinkedPropertiesSO>();

        private static void OnContextMenu(GenericMenu menu, SerializedProperty prop) {
            Object target = prop?.serializedObject.targetObject;

            if (!target || PrefabUtility.IsPartOfPrefabAsset(target) || PrefabStageUtility.GetCurrentPrefabStage() != null)
                return;

            LinkedPropertiesSO so = Existing;

            if (so) {
                bool changed = so.LinkedGroups.RemoveAll(g => g == null || g.Name.IsNullOrWhiteSpace()) > 0;

                HashSet<string> names = new();
                foreach (LinkedPropertyGroup group in so.LinkedGroups)
                    while (!names.Add(group.Name)) {
                        group.Name += "2";
                        changed    =  true;
                    }

                if (changed)
                    EditorUtility.SetDirty(so);
            }

            GlobalObjectId globalId        = target.GlobalId();
            LinkedProperty linkedProp      = new(prop);
            object         linkedPropValue = linkedProp.GetPropertyValue(prop, out bool isArray);

            if (so && so.LinkedGroups.Any(g => g.Contains(linkedProp))) {
                menu.AddItem(new("🔗 Pull ▼"), false, () => PullValue(globalId, linkedProp, isArray));
                menu.AddItem(new("🔗 Push ▲ (in open scenes)"), false, () => PushValueInOpenScenes(globalId, linkedProp, linkedPropValue, isArray));
                menu.AddItem(new("🔗 ▲ Push (in all scenes)"), false, () => PushValueInAllScenes(globalId, linkedProp, linkedPropValue, isArray));
            }

            menu.AddItem(new("🔗 Edit"), false, () => I.Select());

            if (!so || !so.LinkedGroups.Any())
                return;

            menu.AddSeparator(string.Empty);

            foreach (LinkedPropertyGroup group in so.LinkedGroups) {
                if (group.LinkedProperties.Count == 0) {
                    menu.AddItem(new($"🔗 {group.Name} (empty)"), false, () => AddToGroup(group, linkedProp));
                    continue;
                }

                bool   on    = group.Contains(linkedProp);
                string type  = group.LinkedProperties.First()?.DisplayType;
                string label = $"🔗 {group.Name} ({group.LinkedProperties.Count} - {type})";

                if (group.LinkedProperties.First()?.Type == prop.type)
                    menu.AddItem(new(label), on, () => {
                        if (on)
                            group.Remove(linkedProp);
                        else
                            AddToGroup(group, linkedProp);

                        EditorUtility.SetDirty(I);
                    });
                else
                    menu.AddDisabledItem(new(label));
            }
        }

        private static void PushValueInOpenScenes(GlobalObjectId gid, LinkedProperty lid, object value, bool isArray) => PushValue(true, gid, lid, value, isArray);
        private static void PushValueInAllScenes(GlobalObjectId gid, LinkedProperty lid, object value, bool isArray)  => PushValue(false, gid, lid, value, isArray);

        private static void PushValue(bool inOpenScenesOnly, GlobalObjectId gid, LinkedProperty lid, object value, bool isArray) {
            LinkedPropertiesSO so = Existing;
            if (!so)
                return;

            LinkedPropertyGroup group = so.LinkedGroups.FirstOrDefault(g => g.Contains(lid));
            if (group == null)
                return;

            if (!inOpenScenesOnly && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Object       obj          = gid.ToObject();
            List<Scene>  openedScenes = new();
            string       undoName     = $"🔗 Push {(inOpenScenesOnly ? "(in open scenes)" : "(in all scenes)")}";

            try {
                foreach (LinkedProperty entry in group.LinkedProperties) {
                    if (entry == null || entry.SameAs(lid))
                        continue;

                    Object o = entry.GlobalId.ToObject();

                    // objects in closed scenes can't be resolved: open their scene first (GlobalObjectId.assetGUID = scene asset)
                    if (!o && !inOpenScenesOnly && entry.GlobalId.identifierType == 2) {
                        string scenePath = AssetDatabase.GUIDToAssetPath(entry.GlobalId.assetGUID);

                        if (!string.IsNullOrEmpty(scenePath) && !SceneManager.GetSceneByPath(scenePath).isLoaded) {
                            openedScenes.Add(EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive));
                            o = entry.GlobalId.ToObject();
                        }
                    }

                    if (!o)
                        continue;

                    Undo.RecordObject(o, undoName);
                    entry.SetPropertyValue(value, isArray, o);
                }
            }
            finally {
                foreach (Scene scene in openedScenes) {
                    if (!scene.IsValid())
                        continue;

                    EditorSceneManager.SaveScene(scene);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            if (obj)
                obj.Select();
        }

        private static void PullValue(GlobalObjectId gid, LinkedProperty lid, bool isArray) {
            Object o = gid.ToObject();
            if (!o)
                return;

            LinkedPropertiesSO  so    = Existing;
            LinkedPropertyGroup group = so ? so.LinkedGroups.FirstOrDefault(g => g.Contains(lid)) : null;

            // first other entry that's loaded (an unloaded one would pull null)
            LinkedProperty source = group?.LinkedProperties.FirstOrDefault(entry => entry != null && !entry.SameAs(lid) && entry.GlobalId.ToObject());
            if (source == null) {
                Debug.LogWarning("🔗 Pull: no other loaded linked property");
                return;
            }

            Undo.RecordObject(o, "🔗 Pull");
            lid.SetPropertyValue(source.GetPropertyValue(), isArray, o);

            o.Select();
        }

        private static void AddToGroup(LinkedPropertyGroup group, LinkedProperty linkedProp) {
            LinkedPropertiesSO so = I;

            foreach (LinkedPropertyGroup g in so.LinkedGroups)
                g.Remove(linkedProp);

            group.Add(linkedProp);
            EditorUtility.SetDirty(so);
        }

    }

}
