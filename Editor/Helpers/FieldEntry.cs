using System;

namespace DevelopmentTools.Editor.Helpers {

    public class FieldEntry {
        public string               label;
        public object               value;
        public string               info;
        public bool                 visible;
        public Func<object, bool>   validation;
        public Func<object, string> error;
        public bool                 errored;

        /// Field type when <see cref="value"/> is null (e.g. an empty object field)
        public Type type;

        public FieldEntry(string label, object value, string info = null, bool visible = true) {
            this.label   = label;
            this.value   = value;
            this.info    = info;
            this.visible = visible;
            type         = value?.GetType();
        }

        public FieldEntry(string label, object value, Func<object, bool> validation, Func<object, string> error, string info = null, bool visible = true) : this(label, value, info, visible) {
            this.validation = validation;
            this.error      = error;
        }

        public FieldEntry(string label, object value, string info, Func<object, bool> validation, Func<object, string> error, bool visible = true) : this(label, value, validation, error, info, visible) {}
        public FieldEntry(string label, object value, string info, bool visible, Func<object, bool> validation, Func<object, string> error) : this(label, value, validation, error, info, visible) {}

    }

}