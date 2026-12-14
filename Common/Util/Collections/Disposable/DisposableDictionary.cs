using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Shears
{
    public class DisposableDictionary<K, V> : Dictionary<K, V>, IDisposable
    {
        public void Dispose()
        {
            CollectionUtil.ReleasePooled(this);
        }
    }

    public class DisposableDictionaryPool<K, V>
        : CollectionPool<DisposableDictionary<K, V>, KeyValuePair<K, V>> { }
}
