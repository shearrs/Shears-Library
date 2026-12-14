using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    public readonly ref struct BeforeSerializePropertyContext
    {
        public SerializedProperty Property { get; }
        public List<string> ExcludedFields { get; }

        public BeforeSerializePropertyContext(
            SerializedProperty property,
            List<string> excludedFields
        )
        {
            Property = property;
            ExcludedFields = excludedFields;
        }
    }
}
