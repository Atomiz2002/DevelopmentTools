using System;
using System.Collections.Generic;
using System.Linq;

namespace DevelopmentTools.Editor.ContextMenus {

    [Serializable]
    public class LinkedPropertyGroup {

        public string               Name;
        public List<LinkedProperty> LinkedProperties = new();

        public void Add(LinkedProperty linkedProperty) {
            if (linkedProperty != null && !Contains(linkedProperty))
                LinkedProperties.Add(linkedProperty);
        }

        public void Remove(LinkedProperty linkedProperty)   => LinkedProperties.RemoveAll(lp => lp == null || lp.SameAs(linkedProperty));
        public bool Contains(LinkedProperty linkedProperty) => LinkedProperties.Any(lp => lp != null && lp.SameAs(linkedProperty));

    }

}