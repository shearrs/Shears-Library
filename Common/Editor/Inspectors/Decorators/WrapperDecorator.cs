using System.Collections.Generic;
using System.Reflection;
using Shears.Logging;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    [CustomDecorator]
    [NoAutoStaticsCleanup]
    public class WrapperDecorator
        : IEnableSerializeDecorator,
            IDestroySerializeDecorator,
            IAfterSerializeObjectDecorator
    {
        private const string HIDE_FLAGS = "m_ObjectHideFlags";
        private static readonly Dictionary<Object, Component> wrappedValues = new();

        public void DecorateOnEnable(Object target)
        {
            if (target == null)
                return;

            var targetType = target.GetType();

            if (!TypeCache.GetTypesWithAttribute<WrapperAttribute>().Contains(targetType))
                return;

            var attribute = targetType.GetCustomAttribute<WrapperAttribute>();
            var targetComponent = target as Component;
            var wrappedValue = targetComponent.GetComponent(attribute.WrappedType);

            if (wrappedValue == null)
            {
                SHLogger.LogError(
                    $"Wrapper of type '{targetType.Name}' has no component of type '{attribute.WrappedType.Name}' to wrap! You should add the {nameof(RequireComponent)} attribute."
                );

                return;
            }

            wrappedValues[target] = wrappedValue;

            EditorApplication.delayCall += () =>
            {
                if (target == null || attribute == null)
                    return;

                var wrappedSO = new SerializedObject(wrappedValue);
                var hideFlagsProp = wrappedSO.FindProperty(HIDE_FLAGS);

                if (hideFlagsProp.intValue == (int)HideFlags.HideInInspector)
                    return;

                hideFlagsProp.intValue = (int)HideFlags.HideInInspector;
                wrappedSO.ApplyModifiedPropertiesWithoutUndo();
            };
        }

        public void DecorateOnDestroy(Object target)
        {
            if (target == null || !wrappedValues.TryGetValue(target, out var wrappedValue))
                return;

            var components = wrappedValue.GetComponents<Component>();
            var wrapperTypes = TypeCache.GetTypesWithAttribute<WrapperAttribute>();

            foreach (var component in components)
            {
                var type = component.GetType();

                if (wrapperTypes.Contains(type))
                {
                    var attribute = type.GetCustomAttribute<WrapperAttribute>();

                    if (attribute.WrappedType == wrappedValue.GetType())
                        return;
                }
            }

            if (Application.isPlaying)
                Object.Destroy(wrappedValue);
            else
                Undo.DestroyObjectImmediate(wrappedValue);
        }

        public void DecorateAfter(in AfterSerializeObjectContext context)
        {
            var wrapperTypes = TypeCache.GetTypesWithAttribute<WrapperAttribute>();
            var targetType = context.SerializedObject.targetObject.GetType();

            if (!wrapperTypes.Contains(targetType))
                return;

            if (
                !wrappedValues.TryGetValue(
                    context.SerializedObject.targetObject,
                    out var wrappedComponent
                )
            )
            {
                SHLogger.LogError(
                    $"Wrapper doesn't have a registered wrapped component!",
                    context.SerializedObject.targetObject
                );

                return;
            }

            var attribute = targetType.GetCustomAttribute<WrapperAttribute>();
            var wrappedType = attribute.WrappedType;
            var insertIndex = attribute.SerializedFieldIndex;
            var fields = attribute.SerializedFields;

            if (!attribute.SerializeWrappedFields)
                return;

            var wrappedSO = new SerializedObject(wrappedComponent);

            if (fields.Length == 0)
            {
                using DisposableList<string> iteratedFields =
                    CollectionUtil.GetDisposableList<string>();

                var iterator = wrappedSO.GetIterator();

                if (iterator.NextVisible(true))
                {
                    do
                    {
                        if (iterator.name != ShearsSerializer.SCRIPT_FIELD)
                            iteratedFields.Add(iterator.name);
                    } while (iterator.NextVisible(false));
                }

                fields = iteratedFields.ToArray();
            }

            int fieldOffset = 1;
            var container = context.Container;

            for (int i = 0; i < fields.Length; i++)
            {
                var field = fields[i];
                var prop = wrappedSO.FindProperty(field);

                if (prop == null)
                {
                    SHLogger.LogWarning(
                        $"Could not find property '{field}' on type {wrappedType.Name}."
                    );
                    continue;
                }

                var propertyField = new PropertyField();
                propertyField.BindProperty(prop);

                VisualElement element = propertyField;

                if (i == 0 && !string.IsNullOrEmpty(attribute.Header))
                {
                    var elementContainer = new VisualElement();
                    var header = VisualElementEditorUtil.CreateHeader(attribute.Header);

                    elementContainer.AddAll(header, propertyField);

                    element = elementContainer;
                }

                int targetFieldIndex = insertIndex + fieldOffset;

                if (insertIndex == -1)
                    container.Add(element);
                else if (targetFieldIndex > container.childCount)
                {
                    SHLogger.Log(
                        $"{nameof(WrapperAttribute)} target field index {targetFieldIndex} is out of bounds, appending to end indstead."
                    );
                    container.Add(element);
                }
                else
                {
                    container.Insert(targetFieldIndex, element);
                    fieldOffset++;
                }
            }
        }
    }
}
