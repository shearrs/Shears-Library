using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Shears.Logging;
using Unity.Hierarchy;
using Unity.Hierarchy.Editor;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Assemblies;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Shears.Editor
{
    [NoAutoStaticsCleanup, InitializeOnLoad]
    public class RequiredIconManager
    {
        private const string ICON_PATH = "Shears Library/Symbols/requiredError";
        private const string ICON_NAME = "Required Icon";

        private static readonly Dictionary<
            Type,
            List<(string name, RequiredAttribute attribute)>
        > targetTypes = new();
        private static readonly Dictionary<GameObject, HashSet<Component>> targetComponents = new();
        private static readonly Dictionary<GameObject, HierarchyViewItem> viewItems = new();
        private static readonly List<GameObject> rootObjects = new();
        private static Texture2D errorIcon;
        private static HierarchyView view;

        private static Texture2D ErrorIcon
        {
            get
            {
                if (errorIcon == null)
                {
                    errorIcon = Resources.Load<Texture2D>(ICON_PATH);

                    if (errorIcon == null)
                    {
                        SHLogger.LogError(
                            $"Failed to load required error icon at path: 'Resources/{ICON_PATH}'."
                        );
                        return null;
                    }
                }

                return errorIcon;
            }
        }

        static RequiredIconManager()
        {
            var attributeFields = TypeCache.GetFieldsWithAttribute<RequiredAttribute>();

            if (attributeFields.Count == 0)
                return;

            var fieldsByDeclaringType =
                new Dictionary<Type, List<(string name, RequiredAttribute attribute)>>();

            foreach (var field in attributeFields)
            {
                var declaringType = field.DeclaringType;

                if (declaringType == null)
                    continue;

                if (!fieldsByDeclaringType.TryGetValue(declaringType, out var list))
                {
                    list = new();
                    fieldsByDeclaringType[declaringType] = list;
                }

                list.Add((field.Name, field.GetCustomAttribute<RequiredAttribute>()));
            }

            foreach (var (type, fields) in fieldsByDeclaringType)
            {
                if (!type.IsAbstract)
                    AddFieldsToTarget(type, fields);

                var derivedTypes = TypeCache.GetTypesDerivedFrom(type);

                foreach (var derivedType in derivedTypes)
                {
                    if (!derivedType.IsAbstract)
                        AddFieldsToTarget(derivedType, fields);
                }
            }

            ObjectChangeEvents.changesPublished += OnObjectsChanged;
            EditorSceneManager.activeSceneChangedInEditMode += OnSceneLoaded;
            PrefabStage.prefabStageOpened += OnPrefabOpened;
            PrefabStage.prefabStageClosing += OnPrefabClosed;
            HierarchyWindow.BindView += OnBindView;

            InitializeAllObjects();
        }

        private static void AddFieldsToTarget(
            Type type,
            List<(string name, RequiredAttribute attribute)> fields
        )
        {
            if (!targetTypes.TryGetValue(type, out var list))
            {
                list = new(fields.Count);
                targetTypes[type] = list;
            }

            list.AddRange(fields);
        }

        private static void OnObjectsChanged(ref ObjectChangeEventStream stream)
        {
            if (!ShouldUpdate())
                return;

            for (int i = 0; i < stream.length; i++)
            {
                var type = stream.GetEventType(i);
                GameObject gameObject = null;

                Debug.Log("type: " + type);

                switch (type)
                {
                    case ObjectChangeKind.CreateGameObjectHierarchy:
                        stream.GetCreateGameObjectHierarchyEvent(i, out var e0);
                        gameObject = EditorUtility.EntityIdToObject(e0.entityId) as GameObject;
                        break;
                    case ObjectChangeKind.ChangeGameObjectStructureHierarchy:
                        stream.GetChangeGameObjectStructureHierarchyEvent(i, out var e1);
                        gameObject = EditorUtility.EntityIdToObject(e1.entityId) as GameObject;
                        break;
                    case ObjectChangeKind.ChangeGameObjectStructure:
                        stream.GetChangeGameObjectStructureEvent(i, out var e2);
                        gameObject = EditorUtility.EntityIdToObject(e2.entityId) as GameObject;
                        break;
                    case ObjectChangeKind.ChangeGameObjectParent:
                        stream.GetChangeGameObjectParentEvent(i, out var e3);
                        var previousParent =
                            EditorUtility.EntityIdToObject(e3.previousParentEntityId) as GameObject;

                        if (previousParent != null)
                            InitializeObject(previousParent);

                        gameObject = EditorUtility.EntityIdToObject(e3.entityId) as GameObject;
                        break;
                    case ObjectChangeKind.ChangeGameObjectOrComponentProperties:
                        stream.GetChangeGameObjectOrComponentPropertiesEvent(i, out var e4);
                        var component = EditorUtility.EntityIdToObject(e4.entityId) as Component;

                        if (component != null)
                            gameObject = component.gameObject;

                        break;
                    case ObjectChangeKind.DestroyGameObjectHierarchy:
                        stream.GetDestroyGameObjectHierarchyEvent(i, out var e5);
                        gameObject = EditorUtility.EntityIdToObject(e5.entityId) as GameObject;
                        break;
                }

                if (gameObject != null)
                    InitializeObject(gameObject);
            }
        }

        private static void OnSceneLoaded(Scene scene0, Scene scene1)
        {
            InitializeAllObjects();
        }

        private static void OnPrefabOpened(PrefabStage _)
        {
            InitializeAllObjects();
        }

        private static void OnPrefabClosed(PrefabStage _)
        {
            InitializeAllObjects();
        }

        private static void InitializeAllObjects()
        {
            targetComponents.Clear();
            rootObjects.Clear();

            if (!ShouldUpdate())
                return;

            var prefab = PrefabStageUtility.GetCurrentPrefabStage();

            if (prefab != null)
            {
                var root = prefab.prefabContentsRoot;

                rootObjects.Add(root);
            }
            else
            {
                for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                {
                    var scene = EditorSceneManager.GetSceneAt(i);
                    var objects = scene.GetRootGameObjects();

                    rootObjects.AddRange(objects);
                }
            }

            foreach (var obj in rootObjects)
                InitializeObject(obj);
        }

        private static void InitializeObject(GameObject gameObject)
        {
            if (!ShouldUpdate())
                return;

            using DisposableList<Component> components =
                CollectionUtil.GetDisposableList<Component>();
            gameObject.GetComponentsInChildren(true, components);

            static void tryRegisterComponent(Component component)
            {
                if (component == null)
                    return;

                var componentType = component.GetType();

                if (!targetTypes.ContainsKey(componentType))
                    return;

                if (!targetComponents.TryGetValue(component.gameObject, out var componentSet))
                {
                    componentSet = new();
                    targetComponents[component.gameObject] = componentSet;
                }

                componentSet.Add(component);
            }

            foreach (var component in components)
                tryRegisterComponent(component);

            var parent = gameObject.transform.parent;

            if (parent == null)
            {
                UpdateIcon(gameObject);
                return;
            }

            parent.GetComponentsInParent(true, components);

            foreach (var component in components)
                tryRegisterComponent(component);

            UpdateIcon(gameObject);
        }

        private static void OnBindView(HierarchyWindow _, HierarchyView view)
        {
            RequiredIconManager.view = view;

            view.BindViewItem += OnBindViewItem;
            view.UnbindViewItem += OnUnbindViewItem;
        }

        private static void OnBindViewItem(HierarchyView _, HierarchyViewItem item)
        {
            if (!ShouldUpdate())
                return;

            if (item.Handler is not HierarchyGameObjectHandler handler)
                return;

            var gameObject = handler.GetGameObject(item.Node);

            if (gameObject == null)
                return;

            viewItems[gameObject] = item;

            UpdateIcon(gameObject);
        }

        private static void OnUnbindViewItem(HierarchyView _, HierarchyViewItem item)
        {
            if (item.Handler is not HierarchyGameObjectHandler handler)
                return;

            var gameObject = handler.GetGameObject(item.Node);

            if (gameObject == null)
                return;

            VisualElement icon = item.RowContainer.Query(ICON_NAME);

            icon?.RemoveFromHierarchy();
            viewItems.Remove(gameObject);
        }

        private static void UpdateIcon(GameObject gameObject)
        {
            if (!viewItems.TryGetValue(gameObject, out var item))
                return;

            if (
                item == null
                || item.RowContainer == null
                || item.Node == HierarchyNode.Null
                || !view.Source.Exists(item.Node)
            )
            {
                viewItems.Remove(gameObject);
                return;
            }

            using DisposableList<Component> components =
                CollectionUtil.GetDisposableList<Component>();
            GetComponentsForObject(gameObject, components);

            VisualElement icon = item.RowContainer.Query(ICON_NAME);

            foreach (var component in components)
            {
                if (component == null)
                    continue;

                var componentType = component.GetType();

                if (!targetTypes.ContainsKey(componentType))
                    continue;

                var serializedObject = new SerializedObject(component);

                var (shouldShowError, propertyPath) = ShouldShowError(
                    componentType,
                    s => serializedObject.FindProperty(s)
                );

                if (shouldShowError)
                {
                    if (icon != null)
                        return;

                    icon = new Image
                    {
                        name = ICON_NAME,
                        tooltip =
                            $"Property at path '{propertyPath}' is unassigned on component '{componentType.Name}'.",
                        image = ErrorIcon,
                        style = { position = Position.Absolute, left = 42 },
                        pickingMode = PickingMode.Position,
                    };

                    item.RowContainer.Insert(0, icon);

                    return;
                }
            }

            // If we get here, we didn't need to show the error.
            icon?.RemoveFromHierarchy();
        }

        private static (bool shouldShowError, string propertyPath) ShouldShowError(
            Type type,
            Func<string, SerializedProperty> propertyGetter
        )
        {
            if (!targetTypes.TryGetValue(type, out var fields))
                return (false, string.Empty);

            foreach (var (name, attribute) in fields)
            {
                var prop = propertyGetter(name);
                bool hasAlternativeValue = false;

                if (prop == null)
                {
                    SHLogger.LogError($"Could not find property '{name}' in type '{type.Name}'.");
                    continue;
                }

                if (prop.isArray)
                {
                    var targetSize = attribute.TargetCollectionSize;

                    if (targetSize == -1)
                        continue;
                    else if (prop.arraySize >= targetSize)
                    {
                        var fieldType = prop.GetCollectionElementType();

                        for (int i = 0; i < prop.arraySize; i++)
                        {
                            var element = prop.GetArrayElementAtIndex(i);

                            if (
                                element.propertyType != SerializedPropertyType.Generic
                                && element.propertyType != SerializedPropertyType.ManagedReference
                            )
                                break;

                            var (shouldShow, path) = ShouldShowError(
                                fieldType,
                                s => element.FindPropertyRelative(s)
                            );

                            if (shouldShow)
                                return (shouldShow, path);
                        }

                        continue;
                    }
                    else
                        return (true, prop.propertyPath);
                }

                var altValues = attribute.AlternativeValues;

                if (altValues != null && altValues.Length > 0)
                {
                    foreach (var altValue in altValues)
                    {
                        var altProp = propertyGetter(altValue);

                        if (
                            altProp != null
                            && (
                                (
                                    altProp.propertyType == SerializedPropertyType.ManagedReference
                                    && altProp.managedReferenceValue != null
                                )
                                || altProp.boxedValue != null
                            )
                        )
                        {
                            hasAlternativeValue = true;
                            break;
                        }
                    }
                }

                if (prop.propertyType == SerializedPropertyType.Generic && prop.boxedValue != null)
                {
                    var propType = prop.boxedValue.GetType();

                    if (!targetTypes.TryGetValue(propType, out var genericFields))
                        continue;

                    return ShouldShowError(propType, s => prop.FindPropertyRelative(s));
                }
                else if (prop.propertyType == SerializedPropertyType.ManagedReference)
                {
                    if (prop.managedReferenceValue == null)
                        return (true, prop.propertyPath);

                    var propType = prop.managedReferenceValue.GetType();

                    if (!targetTypes.TryGetValue(propType, out var genericFields))
                        continue;

                    return ShouldShowError(propType, s => prop.FindPropertyRelative(s));
                }
                else if (prop.boxedValue == null && !hasAlternativeValue)
                    return (true, prop.propertyPath);
            }

            return (false, string.Empty);
        }

        private static void GetComponentsForObject(
            GameObject gameObject,
            List<Component> components
        )
        {
            if (gameObject == null)
                return;

            if (targetComponents.TryGetValue(gameObject, out var objComponents))
                components.AddRange(objComponents);

            if (
                viewItems.TryGetValue(gameObject, out var item)
                && item.Node != HierarchyNode.Null
                && !IsExpanded(item)
            )
            {
                for (int i = 0; i < gameObject.transform.childCount; i++)
                {
                    var child = gameObject.transform.GetChild(i);

                    GetComponentsForObject(child.gameObject, components);
                }
            }
        }

        private static bool ShouldUpdate() =>
            !Application.isPlaying && !ShearsSettings.HideRequiredIcons;

        private static bool IsExpanded(HierarchyViewItem item)
        {
            var current = item.Node;
            var source = view.Source;

            while (current != HierarchyNode.Null && source.Exists(current))
            {
                if (!view.IsExpanded(current))
                    return false;

                current = view.Source.GetParent(current);
            }

            return true;
        }
    }
}
