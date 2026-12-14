using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Shears
{
    public class DisposableList<T> : List<T>, IDisposable
    {
        public void Dispose()
        {
            CollectionUtil.ReleasePooled(this);
        }
    }

    public class DisposableListPool<T> : CollectionPool<DisposableList<T>, T> { }
}
