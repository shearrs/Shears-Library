using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Pool;

namespace Shears
{
    /// <summary>
    /// Utility class for collections.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class CollectionUtil
    {
        /// <summary>
        /// Cached reusable <see cref="StringBuilder"/>.
        /// </summary>
        private static readonly StringBuilder stringBuilder = new();

        /// <summary>
        /// Parse a collection into a string by converting each value with ToString() and combining them with a separator.
        /// </summary>
        /// <typeparam name="T">The type of collection to parse.</typeparam>
        /// <param name="collection">The collection to parse.</param>
        /// <param name="toString">An optional delegate for converting elements to strings.</param>
        /// <param name="separator">The character for separating elements in the string.</param>
        /// <returns>A parsed string of each item in the list.</returns>
        public static string ToCollectionString<T>(
            this IReadOnlyCollection<T> collection,
            Func<T, string> toString = null,
            string separator = ", "
        )
        {
            stringBuilder.Clear();

            for (int i = 0; i < collection.Count; i++)
            {
                if (toString != null)
                    stringBuilder.Append(toString(collection.ElementAt(i)));
                else
                {
                    var element = collection.ElementAt(i);
                    string value = (element != null) ? element.ToString() : "NULL";

                    stringBuilder.Append(value);
                }

                if (i < collection.Count - 1)
                    stringBuilder.Append(separator);
            }

            return stringBuilder.ToString();
        }

        public static void Remove<T>(this List<T> list, Ref<T> refVariable)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(list[i], refVariable.Value))
                {
                    list.RemoveAt(i);
                    return;
                }
            }
        }

        public static void Remove<T>(this List<Ref<T>> list, T var)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(list[i].Value, var))
                {
                    list.RemoveAt(i);
                    return;
                }
            }
        }

        public static int IndexOf<T>(this List<Ref<T>> list, T var)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(list[i].Value, var))
                    return i;
            }

            return -1;
        }

        public static int IndexOf<T>(this IReadOnlyList<T> list, T var)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(list[i], var))
                    return i;
            }

            return -1;
        }

        public static T Random<T>(this List<T> list)
        {
            if (list.Count == 0)
                return default;
            else
                return list[UnityEngine.Random.Range(0, list.Count)];
        }

        public static T Random<T>(this T[] array)
        {
            if (array.Length == 0)
                return default;
            else
                return array[UnityEngine.Random.Range(0, array.Length)];
        }

        public static void GetPooled<T>(int capacity, out T[] array)
        {
            array = ArrayPool<T>.Shared.Rent(capacity);
        }

        public static void ReleasePooled<T>(T[] array)
        {
            ArrayPool<T>.Shared.Return(array);
        }

        public static void GetPooled<T>(out List<T> list)
        {
            ListPool<T>.Get(out list);
        }

        public static void ReleasePooled<T>(List<T> list)
        {
            if (list == null)
                return;

            ListPool<T>.Release(list);
        }

        public static void GetPooled<TKey, TValue>(out Dictionary<TKey, TValue> dictionary)
        {
            DictionaryPool<TKey, TValue>.Get(out dictionary);
        }

        public static void ReleasePooled<TKey, TValue>(Dictionary<TKey, TValue> dictionary)
        {
            if (dictionary == null)
                return;

            DictionaryPool<TKey, TValue>.Release(dictionary);
        }

        public static void GetPooled<T>(out HashSet<T> set)
        {
            HashSetPool<T>.Get(out set);
        }

        public static void ReleasePooled<T>(HashSet<T> set)
        {
            if (set == null)
                return;

            HashSetPool<T>.Release(set);
        }

        public static DisposableList<T> GetDisposableList<T>()
        {
            return DisposableListPool<T>.Get();
        }

        public static void ReleasePooled<T>(DisposableList<T> list)
        {
            DisposableListPool<T>.Release(list);
        }

        public static DisposableDictionary<K, V> GetPooled<K, V>()
        {
            return DisposableDictionaryPool<K, V>.Get();
        }

        public static void ReleasePooled<K, V>(DisposableDictionary<K, V> dictionary)
        {
            DisposableDictionaryPool<K, V>.Release(dictionary);
        }
    }
}
