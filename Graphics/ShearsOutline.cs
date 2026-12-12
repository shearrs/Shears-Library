using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Shears.Graphics
{
    public class ShearsOutline : MonoBehaviour
    {
        private const string KEYWORD_SCREEN_SPACE = "DRAW_SCREEN_SPACE";

        // These are all cached shader properties.
        private static readonly int COLOR_ID = Shader.PropertyToID("_Color");
        private static readonly int WIDTH_ID = Shader.PropertyToID("_Width");
        private static readonly int STENCIL_ID = Shader.PropertyToID("_StencilRef");
        private static readonly int Z_TEST_ID = Shader.PropertyToID("_ZTest");
        private static readonly int Z_WRITE_ID = Shader.PropertyToID("_ZWrite");
        private static readonly int SRC_BLEND_ID = Shader.PropertyToID("_SrcBlend");
        private static readonly int DST_BLEND_ID = Shader.PropertyToID("_DstBlend");
        private static readonly int PALETTE_ID = Shader.PropertyToID("_ColorPalette");
        private static readonly int SPREAD_ID = Shader.PropertyToID("_Spread");

        [Header("Shaders")]
        [SerializeField, ReadOnly]
        private Shader stencilShader;

        [SerializeField, ReadOnly]
        private Shader outlineShader;

        [SerializeField, ReadOnly]
        private Shader fillShader;

        [Header("Outline")]
        [SerializeField]
        private Option<Color> color = new(UnityEngine.Color.white);

        [SerializeField]
        private float width = 3.0f;

        [SerializeField]
        private OutlineDrawMode drawMode = OutlineDrawMode.Visible;

        [Header("Fill")]
        [SerializeField]
        private Option<Color> fillColor = new();

        [SerializeField]
        private OutlineFillMode fillMode = OutlineFillMode.Add;

        [Header("Palette")]
        [SerializeField]
        private Texture3D colorPalette;

        [SerializeField, Range(0, 1)]
        private float ditherStrength = 0.1f;

        [Header("Drawing Settings")]
        [SerializeField]
        private bool screenSpace = false;

        [SerializeField, Range(1, 255)]
        private int stencilReference = 1;

        [SerializeField]
        private List<Renderer> renderers = new();

        private int? previousStencilReference;
        private Color? previousColor;
        private float? previousWidth;
        private OutlineDrawMode? previousDrawMode;
        private Color? previousFillColor;
        private OutlineFillMode? previousFillMode;
        private Texture3D previousColorPalette;
        private float? previousDitherStrength;
        private bool? previousScreenSpace;

        internal Material StencilMaterial { get; private set; }
        internal Material OutlineMaterial { get; private set; }
        internal Material FillMaterial { get; private set; }

        public Option<Color> Color => color;
        public float Width
        {
            get => width;
            set => width = value;
        }
        public OutlineDrawMode DrawMode
        {
            get => drawMode;
            set => drawMode = value;
        }
        public Option<Color> FillColor => fillColor;
        public OutlineFillMode FillMode
        {
            get => fillMode;
            set => fillMode = value;
        }
        public Texture3D ColorPalette
        {
            get => colorPalette;
            set => colorPalette = value;
        }
        public float DitherStrength
        {
            get => ditherStrength;
            set => ditherStrength = Mathf.Clamp01(value);
        }
        public bool ScreenSpace
        {
            get => screenSpace;
            set => screenSpace = value;
        }
        public int StencilReference
        {
            get => stencilReference;
            set => stencilReference = Mathf.Clamp(value, 1, 255);
        }
        public IReadOnlyList<Renderer> Renderers => renderers;

        private void Reset()
        {
            GetComponentsInChildren(renderers);
        }

        private void Awake()
        {
            StencilMaterial = CoreUtils.CreateEngineMaterial(stencilShader);
            OutlineMaterial = CoreUtils.CreateEngineMaterial(outlineShader);
            FillMaterial = CoreUtils.CreateEngineMaterial(fillShader);
        }

        private void OnEnable()
        {
            OutlineManager.AddOutline(this);
        }

        private void OnDisable()
        {
            OutlineManager.RemoveOutline(this);
        }

        private void OnDestroy()
        {
            if (StencilMaterial != null)
                CoreUtils.Destroy(StencilMaterial);

            if (OutlineMaterial != null)
                CoreUtils.Destroy(OutlineMaterial);

            if (FillMaterial != null)
                CoreUtils.Destroy(FillMaterial);
        }

        public void AddRenderer(Renderer renderer) => renderers.Add(renderer);

        public bool RemoveRenderer(Renderer renderer) => renderers.Remove(renderer);

        public float GetTargetWidth() => DrawMode == OutlineDrawMode.Silhouette ? 0 : Width;

        internal void UpdateMaterials()
        {
            var color = Color.GetValueOrDefault(UnityEngine.Color.clear);
            var fillColor = FillColor.GetValueOrDefault(UnityEngine.Color.clear);
            float width = GetTargetWidth();
            bool drawScreenSpace = screenSpace && drawMode != OutlineDrawMode.Silhouette;

            if (stencilReference != previousStencilReference)
            {
                StencilMaterial.SetFloat(STENCIL_ID, stencilReference);
                OutlineMaterial.SetFloat(STENCIL_ID, stencilReference);
                FillMaterial.SetFloat(STENCIL_ID, stencilReference);

                previousStencilReference = stencilReference;
            }

            if (drawMode != previousDrawMode)
                SetDrawMode();

            if (fillMode != previousFillMode)
                SetFillMode();

            if (color != previousColor)
            {
                OutlineMaterial.SetColor(COLOR_ID, color);
                previousColor = color;
            }

            if (width != previousWidth)
            {
                OutlineMaterial.SetFloat(WIDTH_ID, width);
                previousWidth = width;
            }

            if (drawScreenSpace != previousScreenSpace)
            {
                OutlineMaterial.SetKeyword(
                    new(outlineShader, KEYWORD_SCREEN_SPACE),
                    drawScreenSpace
                );
                previousScreenSpace = drawScreenSpace;
            }

            if (fillColor != previousFillColor)
            {
                FillMaterial.SetColor(COLOR_ID, fillColor);
                previousFillColor = fillColor;
            }

            if (colorPalette != previousColorPalette)
            {
                OutlineMaterial.SetTexture(PALETTE_ID, colorPalette);
                previousColorPalette = colorPalette;
            }

            if (ditherStrength != previousDitherStrength)
            {
                OutlineMaterial.SetFloat(SPREAD_ID, ditherStrength);
                previousDitherStrength = ditherStrength;
            }
        }

        /// <summary>
        /// Set material properties for the given <see cref="OutlineDrawMode"/>.
        /// </summary>
        /// <param name="mode">The mode to set.</param>
        /// <param name="stencilMaterial">The material for drawing the outline's stencil.</param>
        /// <param name="outlineMaterial">The material for drawing the outline.</param>
        private void SetDrawMode()
        {
            switch (drawMode)
            {
                default:
                case OutlineDrawMode.Always:
                    StencilMaterial.SetFloat(Z_TEST_ID, (float)CompareFunction.Always);
                    OutlineMaterial.SetFloat(Z_TEST_ID, (float)CompareFunction.Always);
                    OutlineMaterial.SetFloat(Z_WRITE_ID, 0);

                    break;
                case OutlineDrawMode.Visible:
                    StencilMaterial.SetFloat(Z_TEST_ID, (float)CompareFunction.LessEqual);
                    OutlineMaterial.SetFloat(Z_TEST_ID, (float)CompareFunction.LessEqual);
                    OutlineMaterial.SetFloat(Z_WRITE_ID, 1);
                    break;
                case OutlineDrawMode.Hidden:
                    StencilMaterial.SetFloat(Z_TEST_ID, (float)CompareFunction.Always);
                    OutlineMaterial.SetFloat(Z_TEST_ID, (float)CompareFunction.Greater);
                    OutlineMaterial.SetFloat(Z_WRITE_ID, 1);

                    break;
                case OutlineDrawMode.Silhouette:
                    StencilMaterial.SetFloat(Z_TEST_ID, (float)CompareFunction.LessEqual);
                    OutlineMaterial.SetFloat(Z_TEST_ID, (float)CompareFunction.Greater);
                    OutlineMaterial.SetFloat(Z_WRITE_ID, 1);

                    break;
                case OutlineDrawMode.SilhouetteAndOutline:
                    StencilMaterial.SetFloat(Z_TEST_ID, (float)CompareFunction.LessEqual);
                    OutlineMaterial.SetFloat(Z_TEST_ID, (float)CompareFunction.Always);
                    OutlineMaterial.SetFloat(Z_WRITE_ID, 1);

                    break;
            }

            previousDrawMode = drawMode;
        }

        private void SetFillMode()
        {
            switch (fillMode)
            {
                default:
                case OutlineFillMode.Add:
                    FillMaterial.SetFloat(SRC_BLEND_ID, (float)BlendMode.SrcAlpha);
                    FillMaterial.SetFloat(DST_BLEND_ID, (float)BlendMode.One);
                    break;
                case OutlineFillMode.Blend:
                    FillMaterial.SetFloat(SRC_BLEND_ID, (float)BlendMode.SrcAlpha);
                    FillMaterial.SetFloat(DST_BLEND_ID, (float)BlendMode.OneMinusSrcAlpha);
                    break;
            }

            previousFillMode = fillMode;
        }
    }
}
