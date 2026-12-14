using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;

namespace Shears.Editor
{
    public static partial class PropertyDrawerUtil
    {
        [NoAutoStaticsCleanup]
        private static readonly HashSet<string> UNITY_GENERIC_TYPES = new() { "UnityEvent" };

        [AutoStaticsCleanup]
        private static readonly HashSet<Type> drawerTypes = new();

        [AutoStaticsCleanup]
        private static readonly List<Type> inheritedDrawerTypes = new();

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            var typeField = typeof(CustomPropertyDrawer).GetField(
                "m_Type",
                BindingFlags.NonPublic | BindingFlags.Instance
            );
            var childrenField = typeof(CustomPropertyDrawer).GetField(
                "m_UseForChildren",
                BindingFlags.NonPublic | BindingFlags.Instance
            );

            foreach (var drawerType in TypeCache.GetTypesDerivedFrom<PropertyDrawer>())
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

        public static bool HasCustomPropertyDrawer(SerializedProperty property)
        {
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
