using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Shears
{
    public static partial class TimerPool
    {
        [AutoStaticsCleanup]
        private static readonly List<Timer> pool = new();

        public static Timer Get(float time = 1.0f)
        {
            if (pool.Count > 0)
            {
                var timer = pool[^1];
                pool.RemoveAt(pool.Count - 1);

                timer.Time = time;

                return timer;
            }
            else
                return new Timer(time);
        }

        public static void Release(Timer timer)
        {
            timer.Stop();
            timer.ClearOnCompletes();

            pool.Add(timer);
        }
    }
}
