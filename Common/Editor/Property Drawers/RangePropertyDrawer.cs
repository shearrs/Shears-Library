using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    [CustomPropertyDrawer(typeof(Range<>), true)]
    public class RangePropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var root = new VisualElement()
            {
                name = "Range Property Drawer",
                style = { marginLeft = 3 },
            };
            root.AddBaseFieldAlignClass();

            var minProp = property.FindPropertyRelative("min");
            var maxProp = property.FindPropertyRelative("max");

            var header = new Label(property.displayName) { style = { marginBottom = 1 } };
            header.AddBaseFieldLabelClass();
            var minField = new PropertyField(minProp)
            {
                style =
                {
                    marginLeft = 5,
                    paddingLeft = 8,
                    borderLeftWidth = 1,
                    borderLeftColor = ShearsStyles.UnityLightGray,
                },
            };
            var maxField = new PropertyField(maxProp)
            {
                style =
                {
                    marginLeft = 5,
                    paddingLeft = 8,
                    borderLeftWidth = 1,
                    borderLeftColor = ShearsStyles.UnityLightGray,
                },
            };

            root.AddAll(header, minField, maxField);

            void enforceMinMax(SerializedPropertyChangeEvent evt)
            {
                if (
                    minProp.boxedValue is IComparable minValue
                    && maxProp.boxedValue is IComparable maxValue
                )
                {
                    if (minValue.CompareTo(maxValue) > 0)
                    {
                        if (SerializedProperty.EqualContents(evt.changedProperty, minProp))
                            maxProp.boxedValue = minValue;
                        else
                            minProp.boxedValue = maxValue;

                        minProp.serializedObject.ApplyModifiedProperties();
                    }
                }
            }

            minField.RegisterValueChangeCallback(enforceMinMax);
            maxField.RegisterValueChangeCallback(enforceMinMax);

            return root;
        }
    }
}
