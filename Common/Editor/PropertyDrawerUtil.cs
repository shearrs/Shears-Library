using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;

namespace Shears.Editor
{
    [NoAutoStaticsCleanup]
    public static partial class PropertyDrawerUtil
    {
        private static readonly HashSet<string> UNITY_GENERIC_TYPES = new() { "UnityEvent" };

        private static readonly HashSet<Type> drawerTypes = new();

        private static readonly List<Type> inheritedDrawerTypes = new();

        private static bool isExitingPlayMode = false;

        [OnEnteringPlayMode]
        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            drawerTypes.Clear();
            inheritedDrawerTypes.Clear();

            var typeField = typeof(CustomPropertyDrawer).GetField(
                "m_Type",
                BindingFlags.NonPublic | BindingFlags.Instance
            );
            var childrenField = typeof(CustomPropertyDrawer).GetField(
                "m_UseForChildren",
                BindingFlags.NonPublic | BindingFlags.Instance
            );

            var cachedDrawerTypes = TypeCache.GetTypesDerivedFrom<PropertyDrawer>();

            foreach (var drawerType in cachedDrawerTypes)
            {
                if (drawerType.IsAbstract)
                    continue;

                var attributes = drawerType.GetCustomAttributes<CustomPropertyDrawer>(
                    inherit: false
                );

                foreach (var attribute in attributes)
                {
                    var targetType = typeField?.GetValue(attribute) as Type;

                    if (targetType == null)
                        continue;

                    if (typeof(PropertyAttribute).IsAssignableFrom(targetType))
                        continue;

                    bool useForChildren =
                        childrenField != null && (bool)childrenField.GetValue(attribute);

                    if (useForChildren)
                        inheritedDrawerTypes.Add(targetType);
                    else
                        drawerTypes.Add(targetType);
                }
            }
        }

        [OnExitingPlayMode]
        private static void OnExitingPlayMode()
        {
            isExitingPlayMode = true;
        }

        public static bool HasCustomPropertyDrawer(SerializedProperty property)
        {
            if (isExitingPlayMode)
            {
                Initialize();
                isExitingPlayMode = false;
            }

            if (property == null)
                return false;
            else if (UNITY_GENERIC_TYPES.Contains(property.type))
                return true;

            var propertyType = property.GetInstanceFieldType();

            if (propertyType == null)
                return false;

            if (drawerTypes.Contains(propertyType))
                return true;
            else if (
                propertyType.IsGenericType
                && drawerTypes.Contains(propertyType.GetGenericTypeDefinition())
            )
                return true;

            foreach (var baseType in inheritedDrawerTypes)
            {
                if (baseType.IsAssignableFrom(propertyType))
                    return true;
                else if (
                    baseType.IsGenericTypeDefinition
                    && IsAssignableToGenericType(propertyType, baseType)
                )
                    return true;
            }

            return false;
        }

        private static bool IsAssignableToGenericType(Type givenType, Type genericType)
        {
            var currentType = givenType;

            while (currentType != null && currentType != typeof(object))
            {
                if (
                    currentType.IsGenericType
                    && currentType.GetGenericTypeDefinition() == genericType
                )
                    return true;
                else
                    currentType = currentType.BaseType;
            }

            return false;
        }
    }
}
