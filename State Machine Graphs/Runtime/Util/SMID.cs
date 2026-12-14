using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Shears.StateMachineGraphs
{
    [Serializable]
    [NoAutoStaticsCleanup]
    public struct SMID
    {
        public static readonly SMID Empty = new();

        [SerializeField]
        private string id;

        private SMID(Guid id)
        {
            this.id = id.ToString();
        }

        public static SMID Create()
        {
            return new(Guid.NewGuid());
        }

        public override readonly bool Equals(object obj)
        {
            return obj is SMID sMID && id.Equals(sMID.id);
        }

        public override readonly int GetHashCode()
        {
            return id.GetHashCode();
        }

        public override readonly string ToString()
        {
            return id;
        }

        public static bool operator ==(SMID a, SMID b)
        {
            return a.id == b.id;
        }

        public static bool operator !=(SMID a, SMID b)
        {
            return a.id != b.id;
        }
    }
}
