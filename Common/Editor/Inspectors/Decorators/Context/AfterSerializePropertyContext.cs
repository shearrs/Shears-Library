using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    public readonly ref struct AfterSerializePropertyContext
    {
        public SerializedProperty Property { get; }
        public VisualElement Container { get; }
        public IReadOnlyDictionary<string, string> FieldRenames { get; }
        public bool RawSerialize { get; }

        public AfterSerializePropertyContext(
            SerializedProperty property,
            VisualElement container,
            IReadOnlyDictionary<string, string> renames,
            bool rawSerialize
        )
        {
            Property = property;
            Container = container;
            FieldRenames = renames;
            RawSerialize = rawSerialize;
        }
    }
}
