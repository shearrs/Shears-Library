using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shears
{
    /// <summary>
    /// A serializable dictionary that can be used in the Unity Inspector. Supports Unity's <see cref="SerializeReference"/> attribute.
    /// </summary>
    /// <typeparam name="TKey">The type of the dictionary's keys.</typeparam>
    /// <typeparam name="TValue">The type of the dictionary's values.</typeparam>
    [Serializable]
    public class SerializableReferenceDictionary<TKey, TValue>
        : Dictionary<TKey, TValue>,
            ISerializationCallbackReceiver
    {
        [SerializeField]
        private List<TKey> keys = new();

        [SerializeReference]
        private List<TValue> values = new();
        private readonly List<KeyToRemove> keysToRemove = new();

        private readonly struct KeyToRemove
        {
            private readonly TKey key;
            private readonly TValue value;

            public readonly TKey Key => key;
            public readonly TValue Value => value;

            public KeyToRemove(TKey key, TValue value)
            {
                this.key = key;
                this.value = value;
            }
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            foreach (KeyValuePair<TKey, TValue> pair in this)
            {
                if (keys.Contains(pair.Key))
                    continue;

                keys.Add(pair.Key);
                values.Add(pair.Value);
            }

            keysToRemove.Clear();

            for (int i = 0; i < keys.Count; i++)
            {
                if (!ContainsKey(keys[i]))
                    keysToRemove.Add(new(keys[i], values[i]));
            }

            foreach (var key in keysToRemove)
            {
                keys.Remove(key.Key);
                values.Remove(key.Value);
            }
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            Clear();

            int keyCount = keys.Count;
            int valueCount = values.Count;

            if (keyCount != valueCount)
                throw new System.Exception(
                    "Number of keys not equal to number of values! Make sure both types are serializable."
                );

            for (int i = 0; i < keyCount; i++)
                Add(keys[i], values[i]);
        }
    }
}
