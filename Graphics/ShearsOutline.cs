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

        [SerializeField, HideInInspector]
        private Shader stencilShader;

        [SerializeField, HideInInspector]
        private Shader outlineShader;

        [SerializeField, HideInInspector]
        private Shader fillShader;

        [SerializeField]
        private bool useDataObject = false;

        [SerializeField, ShowIf(nameof(useDataObject))]
        private ShearsOutlineDataObject dataObject;

        [SerializeField, ShowIf(nameof(useDataObject))]
        private Option<int> stencilOverride = new();

        [SerializeField, Foldout(false), ShowIf(nameof(useDataObject), false)]
        private ShearsOutlineData data = new();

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

        private IShearsOutlineData Data => useDataObject ? dataObject : data;

        internal Material StencilMaterial { get; private set; }
        internal Material OutlineMaterial { get; private set; }
        internal Material FillMaterial { get; private set; }

        public IReadOnlyOption<Color> Color => Data.Color;
        public float Width => Data.Width;
        public OutlineDrawMode DrawMode => Data.DrawMode;
        public IReadOnlyOption<Color> FillColor => Data.FillColor;
        public OutlineFillMode FillMode => Data.FillMode;
        public Texture3D ColorPalette => Data.ColorPalette;
        public float DitherStrength => Data.DitherStrength;
        public bool ScreenSpace => Data.ScreenSpace;
        public int StencilReference =>
            stencilOverride.HasValue ? stencilOverride.Value : Data.StencilReference;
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

        public void Enable() => enabled = true;

        public void Disable() => enabled = false;

        public void AddRenderer(Renderer renderer) => renderers.Add(renderer);

        public bool RemoveRenderer(Renderer renderer) => renderers.Remove(renderer);

        public float GetTargetWidth()
        {
            var drawMode = useDataObject ? dataObject.DrawMode : DrawMode;
            var width = useDataObject ? dataObject.Width : Width;

            return drawMode == OutlineDrawMode.Silhouette ? 0 : width;
        }

        internal void UpdateMaterials()
        {
            var color = Color.GetValueOrDefault(UnityEngine.Color.clear);
            float width = GetTargetWidth();
            var drawMode = DrawMode;
            var fillColor = FillColor.GetValueOrDefault(UnityEngine.Color.clear);
            var fillMode = FillMode;
            var colorPalette = ColorPalette;
            float ditherStrength = DitherStrength;
            bool drawScreenSpace = ScreenSpace && drawMode != OutlineDrawMode.Silhouette;
            int stencilReference = StencilReference;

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
            switch (DrawMode)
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

            previousDrawMode = DrawMode;
        }

        private void SetFillMode()
        {
            switch (FillMode)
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

            previousFillMode = FillMode;
        }
    }
}
