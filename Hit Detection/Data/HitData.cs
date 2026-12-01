using System;
using UnityEngine;

namespace Shears.HitDetection
{
    public readonly ref struct HitData
    {
        public HitShape SourceShape { get; }
        public HurtBody HurtBody { get; }
        public Vector3 HitPoint { get; }
        public Vector3 HitNormal { get; }
        public float HitDistance { get; }
        public ReadOnlySpan<HitSubdata> Subdata { get; }

        public HitData(
            HitShape sourceShape,
            HurtBody hurtBody,
            Vector3 hitPoint,
            Vector3 hitNormal,
            float hitDistance,
            ReadOnlySpan<HitSubdata> subdata
        )
        {
            SourceShape = sourceShape;
            HurtBody = hurtBody;
            HitPoint = hitPoint;
            HitNormal = hitNormal;
            HitDistance = hitDistance;
            Subdata = subdata;
        }

        public bool TryGetData<T>(out T data)
            where T : HitSubdata
        {
            foreach (ref readonly var subdata in Subdata)
            {
                if (subdata is T typeData)
                {
                    data = typeData;
                    return true;
                }
            }

            data = default;
            return false;
        }
    }
}
