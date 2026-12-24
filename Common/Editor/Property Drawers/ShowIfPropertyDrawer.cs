using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    /// <summary>
    /// A property drawer for <see cref="ShowIfAttribute"/>.
    /// </summary>
    [CustomPropertyDrawer(typeof(ShowIfAttribute))]
    public class ShowIfPropertyDrawer : PropertyDrawer
    {
        private readonly struct Comparison
        {
            private readonly string propertyName;
            private readonly bool negate;
            private readonly object compareValue;

            public Comparison(string propertyName, bool negate, object compareValue)
            {
                this.propertyName = propertyName;
                this.negate = negate;
                this.compareValue = compareValue;
            }

            public readonly bool Evaluate(SerializedProperty parent)
            {
                var property = parent.FindPropertyRelative(propertyName);

                var value = compareValue;

                if (value is Enum)
                    value = (int)compareValue;

                if (property.boxedValue == null)
                    return (null == value) != negate;

                return property.boxedValue.Equals(value) != negate;
            }

            public readonly bool Evaluate(SerializedObject parent)
            {
                var property = parent.FindProperty(propertyName);
                var value = compareValue;

                if (value is Enum)
                    value = (int)compareValue;

                if (property.boxedValue == null)
                    return (null == value) != negate;

                return property.boxedValue.Equals(value) != negate;
            }
        }

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var propertyField = new PropertyField(property) { name = property.displayName };

            Decorate(property, propertyField, attribute as ShowIfAttribute);

            return propertyField;
        }

        private static SerializedProperty GetConditionProperty(
            SerializedProperty targetProperty,
            string conditionName
        )
        {
            var parent = targetProperty.FindParentProperty();

            if (parent != null)
            {
                if (targetProperty.propertyPath == $"{parent.name}.Array.data[0]")
                {
                    var nextParent = parent.FindParentProperty();

                    if (nextParent != null)
                        return nextParent.FindPropertyRelative(conditionName);
                    else
                        return parent.serializedObject.FindProperty(conditionName);
                }
                else
                    return parent.FindPropertyRelative(conditionName);
            }

            var serializedObject = targetProperty.serializedObject;

            return serializedObject.FindProperty(conditionName);
        }

        private static List<Comparison> GetComparisons(
            SerializedProperty property,
            ShowIfAttribute attribute
        )
        {
            var comparisons = new List<Comparison>();

            foreach (var condition in attribute.Conditions)
            {
                string name = condition.ConditionName;
                bool negate = name.StartsWith("!");

                if (negate)
                    name = name[1..];

                var conditionProperty = GetConditionProperty(property, name);

                if (conditionProperty == null)
                {
                    Debug.LogError($"Could not find property {name} in {property.displayName}!");
                    return comparisons;
                }

                comparisons.Add(new(name, negate, condition.CompareValue));
            }

            return comparisons;
        }

        public static void Decorate(
            SerializedProperty property,
            VisualElement container,
            ShowIfAttribute attribute
        )
        {
            var parentProperty = property.FindParentProperty();
            var comparisons = GetComparisons(property, attribute);

            bool isArray = false;

            void onValueChanged(SerializedProperty parentProperty, SerializedObject parentObject)
            {
                bool isValid = true;

                foreach (var comparison in comparisons)
                {
                    if (parentProperty != null)
                    {
                        if (!comparison.Evaluate(parentProperty))
                        {
                            isValid = false;
                            break;
                        }
                    }
                    else
                    {
                        if (!comparison.Evaluate(parentObject))
                        {
                            isValid = false;
                            break;
                        }
                    }
                }

                var targetElement = container;

                if (isArray)
                {
                    while (targetElement != null && targetElement is not ListView)
                        targetElement = targetElement.parent;
                }

                if (targetElement == null)
                    return;

                if (isValid)
                    targetElement.style.display = DisplayStyle.Flex;
                else
                    targetElement.style.display = DisplayStyle.None;
            }

            if (
                parentProperty != null
                && property.propertyPath == $"{parentProperty.name}.Array.data[0]"
            )
            {
                property = parentProperty;
                parentProperty = property.FindParentProperty();
                isArray = true;
            }

            container.TrackSerializedObjectValue(
                property.serializedObject,
                _ => onValueChanged(parentProperty, property.serializedObject)
            );

            onValueChanged(parentProperty, property.serializedObject);
        }
    }
}
