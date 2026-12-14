using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    [CustomDecorator]
    [AutoStaticsCleanup]
    public partial class ButtonDecorator : IAfterSerializeObjectDecorator
    {
        private static readonly Dictionary<Type, List<MethodInfo>> buttonMethods = new();

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            var methods = TypeCache.GetMethodsWithAttribute<ButtonAttribute>();

            foreach (var method in methods)
            {
                var type = method.DeclaringType;

                if (!buttonMethods.TryGetValue(type, out var list))
                {
                    list = new();
                    buttonMethods[type] = list;
                }

                list.Add(method);
            }
        }

        public void DecorateAfter(in AfterSerializeObjectContext context)
        {
            var type = context.SerializedObject.targetObject.GetType();

            foreach (var (buttonType, methods) in buttonMethods)
            {
                if (buttonType.IsAssignableFrom(type))
                    CreateButtons(context, methods);
            }
        }

        private void CreateButtons(
            in AfterSerializeObjectContext context,
            IReadOnlyList<MethodInfo> methods
        )
        {
            var serializedObject = context.SerializedObject;
            var instance = serializedObject.targetObject;

            var header = VisualElementEditorUtil.CreateHeader("Actions");
            header.style.marginLeft = 2;
            context.Container.Add(header);

            foreach (var method in methods)
            {
                var attribute = method.GetCustomAttribute<ButtonAttribute>();
                var button = new Button(() =>
                    OnButtonClicked(serializedObject, () => method.Invoke(instance, null))
                )
                {
                    name = $"{method.Name} Button",
                    style = { width = StyleKeyword.Auto, marginRight = StyleKeyword.Auto },
                };

                string title;

                if (!string.IsNullOrEmpty(attribute.Title))
                    title = attribute.Title;
                else
                    title = method.Name.PascalSpace();

                button.text = title;

                context.Container.Add(button);
            }
        }

        private void OnButtonClicked(SerializedObject serializedObject, Action action)
        {
            Undo.RecordObject(serializedObject.targetObject, "Button Action");
            action();
            EditorUtility.SetDirty(serializedObject.targetObject);
        }
    }
}
