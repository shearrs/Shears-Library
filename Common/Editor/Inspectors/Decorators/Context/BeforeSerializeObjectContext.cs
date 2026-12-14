using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    public readonly ref struct BeforeSerializeObjectContext
    {
        public SerializedObject SerializedObject { get; }
        public List<string> ExcludedFields { get; }
        public VisualElement Container { get; }

        public BeforeSerializeObjectContext(
            SerializedObject serializedObject,
            List<string> excludedFields,
            VisualElement container
        )
        {
            SerializedObject = serializedObject;
            ExcludedFields = excludedFields;
            Container = container;
        }
    }
}
