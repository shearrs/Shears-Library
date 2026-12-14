using System;
using System.Collections.Generic;
using System.Reflection;
using KB.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    [CustomEditor(typeof(UnityEngine.Object), true, isFallback = true), CanEditMultipleObjects]
    public class ObjectEditor : UnityEditor.Editor
    {
        private void OnEnable() => ShearsSerializer.OnEnable(target);

        private void OnDestroy() => ShearsSerializer.OnDestroy(target);

        public override VisualElement CreateInspectorGUI() =>
            ShearsSerializer.Serialize(serializedObject);
    }
}
