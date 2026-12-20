using System;
using System.Collections.Generic;
using System.Reflection;
using Shears.Logging;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    [CustomDecorator]
    public class InterfaceSerializerDecorator
        : IBeforeSerializeObjectDecorator,
            IAfterSerializeObjectDecorator,
            IBeforeSerializePropertyDecorator,
            IAfterSerializePropertyDecorator
    {
        private const string INTERFACE_ENTRIES_FIELD_NAME = "__interfaceEntries";

        public void DecorateBefore(in BeforeSerializeObjectContext context)
        {
            if (context.SerializedObject.targetObject is not IInterfaceSerializable)
                return;

            context.ExcludedFields.Add(INTERFACE_ENTRIES_FIELD_NAME);
        }

        public void DecorateAfter(in AfterSerializeObjectContext context)
        {
            var serializedObject = context.SerializedObject;

            if (serializedObject.targetObject is not IInterfaceSerializable)
                return;

            var entryDictionaryProp = serializedObject.FindProperty(INTERFACE_ENTRIES_FIELD_NAME);
            var targetType = serializedObject.targetObject.GetType();

            SerializeInterfaces(context.Container, entryDictionaryProp, targetType, null, 1);
        }

        public void DecorateBefore(in BeforeSerializePropertyContext context)
        {
            var property = context.Property;

            if (property.isArray)
                return;

            var targetType = property.GetInstanceFieldType();

            if (targetType == null || !typeof(IInterfaceSerializable).IsAssignableFrom(targetType))
                return;

            context.ExcludedFields.Add(INTERFACE_ENTRIES_FIELD_NAME);
        }

        public void DecorateAfter(AfterSerializePropertyContext context)
        {
            var property = context.Property;

            if (property.isArray)
                return;

            var targetType = property.GetInstanceFieldType();

            if (targetType == null || !typeof(IInterfaceSerializable).IsAssignableFrom(targetType))
                return;

            var entryDictionaryProp = property.FindPropertyRelative(INTERFACE_ENTRIES_FIELD_NAME);

            int offset = context.RawSerialize ? 1 : 0;

            SerializeInterfaces(
                context.Container,
                entryDictionaryProp,
                targetType,
                context.FieldRenames,
                offset
            );
        }

        private static void SerializeInterfaces(
            VisualElement fieldsContainer,
            SerializedProperty entryDictionaryProp,
            Type targetType,
            IReadOnlyDictionary<string, string> fieldRenames,
            int fieldOffset = 0
        )
        {
            using DisposableList<Type> types = CollectionUtil.GetDisposableList<Type>();
            using DisposableList<FieldInfo> serializedFields =
                CollectionUtil.GetDisposableList<FieldInfo>();
            using DisposableDictionary<string, int> fieldIndex = CollectionUtil.GetPooled<
                string,
                int
            >();

            var currentType = targetType;

            while (
                currentType != null
                && targetType != typeof(MonoBehaviour)
                && targetType != typeof(ScriptableObject)
            )
            {
                types.Add(currentType);
                currentType = currentType.BaseType;
            }

            types.Reverse();

            foreach (var type in types)
            {
                var fields = type.GetFields(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                );

                foreach (var field in fields)
                {
                    if (
                        field.IsDefined(typeof(SerializeField), true)
                        && !field.IsDefined(typeof(HideInInspector))
                        && field.Name != INTERFACE_ENTRIES_FIELD_NAME
                    )
                        serializedFields.Add(field);
                }
            }

            for (int i = 0; i < serializedFields.Count; i++)
            {
                var field = serializedFields[i];
                fieldIndex[field.Name] = i;
            }

            for (int i = 0; i < entryDictionaryProp.arraySize; i++)
            {
                var entryProp = entryDictionaryProp.GetArrayElementAtIndex(i);
                var keyProp = entryProp.FindPropertyRelative("key");
                var valueProp = entryProp.FindPropertyRelative("value");
                var fieldNameProp = valueProp.FindPropertyRelative("fieldName");

                if (
                    fieldRenames != null
                    && fieldRenames.TryGetValue(fieldNameProp.stringValue, out var rename)
                )
                {
                    var renameProp = valueProp.FindPropertyRelative("fieldRename");
                    renameProp.stringValue = rename;
                }

                var valueField = new PropertyField(valueProp);
                valueField.BindProperty(valueProp);

                if (!fieldIndex.TryGetValue(keyProp.stringValue, out int index))
                {
                    SHLogger.LogError($"Failed to get index for field: {keyProp.stringValue}.");
                    continue;
                }

                index = Mathf.Min(index, fieldsContainer.childCount);

                VisualElement valueContainer = valueField;
                var field = serializedFields[index];
                var headerAttribute = field.GetCustomAttribute<HeaderAttribute>();
                var readonlyAttribute = field.GetCustomAttribute<ReadOnlyAttribute>();

                if (headerAttribute != null)
                {
                    var container = new VisualElement() { name = "Interface Field Container" };
                    container.AddBaseFieldAlignClass();
                    var headerElement = VisualElementEditorUtil.CreateHeader(
                        headerAttribute.header
                    );
                    headerElement.style.marginLeft = 3;

                    container.AddAll(headerElement, valueField);
                    valueContainer = container;
                }

                if (readonlyAttribute != null)
                    valueContainer.enabledSelf = false;

                int insertIndex = Mathf.Min(index + fieldOffset, fieldsContainer.childCount);

                fieldsContainer.Insert(insertIndex, valueContainer);
            }
        }
    }
}
