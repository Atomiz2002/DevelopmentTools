#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR && !SIMULATE_BUILD
using System;
using DevelopmentTools.Editor.Extensions;
using Sirenix.OdinInspector;
using UnityEngine;

namespace DevelopmentTools.Editor.Debugging.StateDebugger.WrapperHandling {

    [Serializable]
    public class PropertyTreeWrapper<T> {

        [PropertyTreeWrapper]
        [InlineProperty]
        [HideLabel]
        [HideReferenceObjectPicker]
        [SerializeReference]
        public object obj;

        /// Snapshot: plain data is deep-cloned, Unity objects are kept by reference (json-cloning them breaks)
        public PropertyTreeWrapper(T t) {
            if (t == null || t is UnityEngine.Object) {
                obj = t;
                return;
            }

            try {
                obj = t.CloneJson();
            }
            catch (Exception) {
                obj = t; // not json-serializable: live reference instead of a snapshot
            }
        }

    }

}
#endif