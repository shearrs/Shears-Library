using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Shears.Editor
{
    public readonly ref struct PropertySerializeParams
    {
        public SerializedProperty Property { get; }
        public bool OverridePropertyDrawer { get; }
        public bool IncludeFoldout { get; }
        public bool Decorate { get; }
        public List<string> ExcludedFields { get; }
        public IReadOnlyDictionary<string, string> RenamedFields { get; }
        public string CurrentRename { get; }

        public PropertySerializeParams(
            SerializedProperty property,
            bool overridePropertyDrawer = false,
            bool includeFoldout = true,
            bool decorate = true,
            List<string> excludedFields = null,
            IReadOnlyDictionary<string, string> renamedFields = null,
            string currentRename = null
        )
        {
            Property = property;
            OverridePropertyDrawer = overridePropertyDrawer;
            IncludeFoldout = includeFoldout;
            Decorate = decorate;
            ExcludedFields = excludedFields;
            RenamedFields = renamedFields;
            CurrentRename = currentRename;
        }
    }
}
