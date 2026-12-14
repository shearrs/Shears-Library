using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    public readonly ref struct AfterSerializeObjectContext
    {
        public SerializedObject SerializedObject { get; }
        public IReadOnlyList<string> ExcludedFields { get; }
        public VisualElement Container { get; }

        public AfterSerializeObjectContext(
            SerializedObject serializedObject,
            IReadOnlyList<string> excludedFields,
            VisualElement container
        )
        {
            SerializedObject = serializedObject;
            ExcludedFields = excludedFields;
            Container = container;
        }
    }
}
