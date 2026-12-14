using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Shears
{
    [NoAutoStaticsCleanup]
    public static class ApplicationUtil
    {
        public static bool IsQuitting { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            IsQuitting = false;

            Application.quitting -= OnApplicationQuit;
            Application.quitting += OnApplicationQuit;
        }

        private static void OnApplicationQuit()
        {
            IsQuitting = true;
        }
    }
}
