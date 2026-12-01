using UnityEngine;

namespace Shears.HitDetection
{
    public abstract class HitShape : MonoBehaviour
    {
        protected const string DRAW_GIZMOS_FLAG = nameof(drawGizmos);

        [Header("Gizmos")]
        [SerializeField]
        private bool drawGizmos = true;

        [Header("Hit Shape")]
        [SerializeField, ReadOnly]
        private HitBody body;

        protected bool ShouldDrawGizmos => drawGizmos;
        public HitBody Body
        {
            get => body;
            internal set => body = value;
        }

        public abstract SweepResult Sweep(in SweepContext context);

        protected abstract void DrawGizmos();

        private void OnDrawGizmosSelected()
        {
            if (drawGizmos)
                DrawGizmos();
        }
    }
}
