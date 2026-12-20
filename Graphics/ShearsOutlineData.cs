using UnityEngine;

namespace Shears.Graphics
{
    public interface IShearsOutlineData
    {
        public IReadOnlyOption<Color> Color { get; }
        public float Width { get; }
        public OutlineDrawMode DrawMode { get; }
        public IReadOnlyOption<Color> FillColor { get; }
        public OutlineFillMode FillMode { get; }
        public Texture3D ColorPalette { get; }
        public float DitherStrength { get; }
        public bool ScreenSpace { get; }
        public int StencilReference { get; }
    }

    [System.Serializable]
    public class ShearsOutlineData : IShearsOutlineData
    {
        [Header("Outline")]
        [SerializeField]
        private Option<Color> color = new(UnityEngine.Color.white);

        [SerializeField, Min(0.0f)]
        private float width = 2.0f;

        [SerializeField]
        private OutlineDrawMode drawMode = OutlineDrawMode.Visible;

        [Header("Fill")]
        [SerializeField]
        private Option<Color> fillColor = new();

        [SerializeField]
        private OutlineFillMode fillMode = OutlineFillMode.Add;

        [Header("Palette")]
        [SerializeField, Required]
        private Texture3D colorPalette;

        [SerializeField, Range(0, 1)]
        private float ditherStrength = 0.1f;

        [Header("Drawing Settings")]
        [SerializeField]
        private bool screenSpace = false;

        [SerializeField, Range(1, 255)]
        private int stencilReference = 1;

        public IReadOnlyOption<Color> Color => color;
        public float Width => width;
        public OutlineDrawMode DrawMode => drawMode;
        public IReadOnlyOption<Color> FillColor => fillColor;
        public OutlineFillMode FillMode => fillMode;
        public Texture3D ColorPalette => colorPalette;
        public float DitherStrength => ditherStrength;
        public bool ScreenSpace => screenSpace;
        public int StencilReference => stencilReference;
    }
}
