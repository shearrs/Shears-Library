using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Shears
{
    public class RenderScaler : MonoBehaviour
    {
        [SerializeField]
        private Vector2Int targetResolution = new(512, 512);

        void Update()
        {
            float scaleX = (float)targetResolution.x / Screen.width;
            float scaleY = (float)targetResolution.y / Screen.height;
            float finalScale = Mathf.Min(scaleX, scaleY);

            UniversalRenderPipeline.asset.renderScale = finalScale;
        }
    }
}
