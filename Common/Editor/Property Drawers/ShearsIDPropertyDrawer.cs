using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    [CustomPropertyDrawer(typeof(ShearsID))]
    public class ShearsIDPropertyDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var root = new VisualElement()
            {
                name = $"{nameof(ShearsID)} Property Drawer",
                style = { flexDirection = FlexDirection.Row },
            };

            var mostProp = property.FindPropertyRelative("mostSignificantBits");
            var leastProp = property.FindPropertyRelative("leastSignificantBits");

            var label = new Label(property.displayName)
            {
                style =
                {
                    unityTextAlign = TextAnchor.MiddleLeft,
                    marginLeft = 3,
                    marginRight = StyleKeyword.Auto,
                    flexGrow = 0.4f,
                },
            };
            label.AddBaseFieldLabelClass();
            label.AddPropertyFieldLabelClass();

            var mostField = new PropertyField(mostProp)
            {
                label = string.Empty,
                style = { flexGrow = 0.3f },
            };
            mostField.AddBaseFieldAlignClass();
            var leastField = new PropertyField(leastProp)
            {
                label = string.Empty,
                style = { flexGrow = 0.3f },
            };
            leastField.AddBaseFieldAlignClass();
            var connectorLabel = new Label("-")
            {
                style = { unityTextAlign = TextAnchor.MiddleCenter, marginLeft = 4 },
            };
            connectorLabel.SetAllPadding(0);

            root.AddAll(label, mostField, connectorLabel, leastField);

            return root;
        }
    }
}
