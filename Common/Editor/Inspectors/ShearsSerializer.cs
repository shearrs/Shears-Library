using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Shears.Editor
{
    [NoAutoStaticsCleanup]
    public static class ShearsSerializer
    {
        public const string SCRIPT_FIELD = "m_Script";

        private static readonly List<IEnableSerializeDecorator> enableDecorators = new();
        private static readonly List<IDestroySerializeDecorator> destroyDecorators = new();
        private static readonly List<IBeforeSerializeObjectDecorator> beforeObjectDecorators =
            new();
        private static readonly List<IAfterSerializeObjectDecorator> afterObjectDecorators = new();
        private static readonly List<IBeforeSerializePropertyDecorator> beforePropertyDecorators =
            new();
        private static readonly List<IAfterSerializePropertyDecorator> afterPropertyDecorators =
            new();

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            enableDecorators.Clear();
            destroyDecorators.Clear();
            beforeObjectDecorators.Clear();
            afterObjectDecorators.Clear();
            beforePropertyDecorators.Clear();
            afterPropertyDecorators.Clear();

            var types = TypeCache.GetTypesWithAttribute<CustomDecoratorAttribute>();

            foreach (var type in types)
            {
                var instance = Activator.CreateInstance(type);

                if (instance is IEnableSerializeDecorator enable)
                    enableDecorators.Add(enable);
                if (instance is IDestroySerializeDecorator destroy)
                    destroyDecorators.Add(destroy);
                if (instance is IBeforeSerializeObjectDecorator beforeObject)
                    beforeObjectDecorators.Add(beforeObject);
                if (instance is IAfterSerializeObjectDecorator afterObject)
                    afterObjectDecorators.Add(afterObject);
                if (instance is IBeforeSerializePropertyDecorator beforeProperty)
                    beforePropertyDecorators.Add(beforeProperty);
                if (instance is IAfterSerializePropertyDecorator afterProperty)
                    afterPropertyDecorators.Add(afterProperty);
            }
        }

        public static void OnEnable(Object target)
        {
            foreach (var decorator in enableDecorators)
                decorator.DecorateOnEnable(target);
        }

        public static void OnDestroy(Object target)
        {
            foreach (var decorator in destroyDecorators)
                decorator.DecorateOnDestroy(target);
        }

        public static VisualElement Serialize(
            SerializedObject serializedObject,
            List<string> excludedFields = null
        )
        {
            var objectContainer = new VisualElement { name = "Default Fields" };
            var iterator = serializedObject.GetIterator();
            bool isNext = iterator.Next(true);

            if (!isNext)
                return objectContainer;

            bool poolFieldList = excludedFields == null;

            if (poolFieldList)
                CollectionUtil.GetPooled(out excludedFields);

            foreach (var beforeDecorator in beforeObjectDecorators)
                beforeDecorator.DecorateBefore(
                    new(serializedObject, excludedFields, objectContainer)
                );

            while (iterator.NextVisible(false))
            {
                var prop = iterator.Copy();

                if (excludedFields.Contains(prop.name))
                    continue;

                var field = Serialize(new(prop));

                if (prop.name == SCRIPT_FIELD)
                    field.SetEnabled(false);

                objectContainer.Add(field);
            }

            foreach (var afterDecorator in afterObjectDecorators)
                afterDecorator.DecorateAfter(
                    new(serializedObject, excludedFields, objectContainer)
                );

            if (poolFieldList)
                CollectionUtil.ReleasePooled(excludedFields);

            return objectContainer;
        }

        public static VisualElement Serialize(in PropertySerializeParams propertyParams)
        {
            var property = propertyParams.Property;

            if (
                !propertyParams.OverridePropertyDrawer
                && PropertyDrawerUtil.HasCustomPropertyDrawer(property)
            )
            {
                var drawer = new PropertyField(property);
                drawer.BindProperty(property);

                return drawer;
            }

            var excludedFields = propertyParams.ExcludedFields;
            var iterator = property.Copy();
            bool isNext = iterator.Next(true);
            string displayName = propertyParams.CurrentRename ?? property.displayName;

            if (property.isArray)
            {
                var arrayField = new PropertyField(property) { label = displayName };
                arrayField.BindProperty(property);

                return arrayField;
            }

            if (
                (
                    property.propertyType != SerializedPropertyType.Generic
                    && property.propertyType != SerializedPropertyType.ManagedReference
                ) || !isNext
            )
            {
                var field = SerializeProperty(propertyParams);

                return field;
            }

            bool poolFieldList = excludedFields == null;

            if (poolFieldList)
                CollectionUtil.GetPooled(out excludedFields);

            var decoratorContainer = new VisualElement() { name = "Decorator Container" };

            if (propertyParams.Decorate)
                Decorate(property, decoratorContainer);

            VisualElement container;

            if (propertyParams.IncludeFoldout)
            {
                var foldout = new Foldout { name = "Default Fields", text = displayName };
                foldout.BindToExpanded(property);

                container = foldout;
            }
            else
                container = new() { name = "Default Fields" };

            foreach (var beforePropDecorator in beforePropertyDecorators)
                beforePropDecorator.DecorateBefore(new(property, excludedFields));

            do
            {
                var prop = iterator.Copy();

                if (prop.depth <= property.depth)
                    break;

                if (excludedFields.Contains(prop.name))
                    continue;

                string rename = null;
                propertyParams.RenamedFields?.TryGetValue(prop.name, out rename);

                var field = Serialize(new(prop, currentRename: rename));

                container.Add(field);
            } while (iterator.NextVisible(false));

            foreach (var afterPropDecorator in afterPropertyDecorators)
                afterPropDecorator.DecorateAfter(
                    new(property, container, propertyParams.RenamedFields, false)
                );

            if (poolFieldList)
                CollectionUtil.ReleasePooled(excludedFields);

            decoratorContainer.Add(container);

            return decoratorContainer;
        }

        private static VisualElement SerializeProperty(in PropertySerializeParams propertyParams)
        {
            var property = propertyParams.Property;
            var excludedFields = propertyParams.ExcludedFields;
            var poolFieldList = excludedFields == null;

            if (poolFieldList)
                CollectionUtil.GetPooled(out excludedFields);

            var container = new VisualElement { name = "Field Container" };

            foreach (var beforePropDecorator in beforePropertyDecorators)
                beforePropDecorator.DecorateBefore(new(property, excludedFields));

            string displayName = propertyParams.CurrentRename ?? property.displayName;

            var field = new PropertyField(property) { label = displayName };
            field.BindProperty(property);

            container.Add(field);

            foreach (var afterPropDecorator in afterPropertyDecorators)
                afterPropDecorator.DecorateAfter(
                    new(property, container, propertyParams.RenamedFields, true)
                );

            if (poolFieldList)
                CollectionUtil.ReleasePooled(excludedFields);

            return container;
        }

        private static void Decorate(SerializedProperty property, VisualElement container)
        {
            var attributes = property.GetAttributes();

            foreach (var attribute in attributes)
            {
                if (attribute is HeaderAttribute header)
                    container.Add(VisualElementEditorUtil.CreateHeader(header.header));
                else if (attribute is ReadOnlyAttribute)
                    container.enabledSelf = false;
                else if (attribute is ShowIfAttribute showIf)
                    ShowIfPropertyDrawer.Decorate(property, container, showIf);
            }
        }
    }
}
