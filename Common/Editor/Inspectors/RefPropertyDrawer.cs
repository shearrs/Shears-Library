using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    [CustomPropertyDrawer(typeof(Ref<>), true)]
    [NoAutoStaticsCleanup]
    public sealed class RefPropertyDrawer : PropertyDrawer
    {
        private static readonly List<string> excludedFields = new() { "refValue" };

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            return ShearsSerializer.Serialize(
                new(
                    property,
                    overridePropertyDrawer: true,
                    includeFoldout: false,
                    decorate: false,
                    excludedFields,
                    renamedFields: new Dictionary<string, string>()
                    {
                        ["value"] = property.displayName,
                    }
                )
            );
        }
    }
}
