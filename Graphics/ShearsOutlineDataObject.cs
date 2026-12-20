using UnityEngine;

namespace Shears.Graphics
{
    [CreateAssetMenu(menuName = "Shears Library/Graphics/Outline Data")]
    public class ShearsOutlineDataObject : ScriptableObject, IShearsOutlineData
    {
        [SerializeField, Foldout(false)]
        private ShearsOutlineData data = new();

        public IReadOnlyOption<Color> Color => data.Color;
        public float Width => data.Width;
        public OutlineDrawMode DrawMode => data.DrawMode;
        public IReadOnlyOption<Color> FillColor => data.FillColor;
        public OutlineFillMode FillMode => data.FillMode;
        public Texture3D ColorPalette => data.ColorPalette;
        public float DitherStrength => data.DitherStrength;
        public bool ScreenSpace => data.ScreenSpace;
        public int StencilReference => data.StencilReference;
    }
}
