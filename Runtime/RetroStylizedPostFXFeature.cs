using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace RetroStylizedPostFX
{
    /// <summary>
    /// URP 17+ Render Graph Renderer Feature executing strictly:
    /// Outline (BeforeRenderingPostProcessing) -> Pixelation -> Oklab Retro Palette (AfterRenderingPostProcessing).
    /// Reads live overrides from RetroStylizedPostFXController.Active when present.
    /// </summary>
    public class RetroStylizedPostFXFeature : ScriptableRendererFeature
    {
        public const string OutlineShaderName = "Hidden/RetroStylizedPostFX/Outline";
        public const string PixelationShaderName = "Hidden/RetroStylizedPostFX/Pixelation";
        public const string PaletteShaderName = "Hidden/RetroStylizedPostFX/RetroPalette";

        public static bool BypassForCapture { get; set; }

        [Serializable]
        public class Settings
        {
            [Header("Default Outline (Pre-Pixelation)")]
            public bool enableOutline = true;
            [Range(0f, 8f)] public float outlineThickness = 2.0f;
            public Color outlineColor = new Color(0.14f, 0.11f, 0.10f, 1f);
            [Range(0f, 1f)] public float outlineOpacity = 0.78f;
            [Range(0f, 1f)] public float outlineColorTintMix = 0.35f;
            [Range(0f, 5f)] public float depthSensitivity = 1.25f;
            [Range(0f, 3f)] public float normalSensitivity = 0.85f;

            [Header("Default Pixelation")]
            public bool enablePixelation = true;
            [Range(1, 16)] public int pixelSize = 3;
            [Range(0f, 1f)] public float preserveOutlineInPixelation = 0.65f;

            [Header("Default Retro Palette")]
            public bool enableRetroPalette = true;
            public RetroPalettePreset palettePreset = RetroPalettePreset.Fantasy;
            [Range(0f, 1f)] public float paletteStrength = 1.0f;
            [Range(0f, 1f)] public float ditherStrength = 0.45f;
            public Texture2D customPaletteTexture;
            public Color[] customPalette = new[]
            {
                new Color(0.09f, 0.08f, 0.14f, 1f),
                new Color(0.24f, 0.18f, 0.22f, 1f),
                new Color(0.55f, 0.34f, 0.23f, 1f),
                new Color(0.84f, 0.62f, 0.38f, 1f),
                new Color(0.20f, 0.44f, 0.26f, 1f),
                new Color(0.52f, 0.76f, 0.28f, 1f),
                new Color(0.72f, 0.78f, 0.85f, 1f),
                new Color(0.95f, 0.94f, 0.86f, 1f)
            };

            [Header("Preview")]
            public bool applyInSceneView = true;
        }

        public Settings settings = new Settings();

        [Header("Shader References (Auto-Assigned)")]
        [SerializeField] private Shader outlineShader;
        [SerializeField] private Shader pixelationShader;
        [SerializeField] private Shader retroPaletteShader;

        private Material m_OutlineMat;
        private Material m_PixelMat;
        private Material m_PaletteMat;
        private OutlinePass m_OutlinePass;
        private PixelAndPalettePass m_PixelPalettePass;

        private void Reset()
        {
            AssignDefaultShaders();
        }

        public void AssignDefaultShaders()
        {
            if (outlineShader == null) outlineShader = Shader.Find(OutlineShaderName);
            if (pixelationShader == null) pixelationShader = Shader.Find(PixelationShaderName);
            if (retroPaletteShader == null) retroPaletteShader = Shader.Find(PaletteShaderName);
        }

        public bool HasValidShaders()
        {
            AssignDefaultShaders();
            return outlineShader != null && pixelationShader != null && retroPaletteShader != null;
        }

        public override void Create()
        {
            EnsureMaterials();
            m_OutlinePass = new OutlinePass
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing
            };
            m_PixelPalettePass = new PixelAndPalettePass
            {
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (BypassForCapture)
                return;

            CameraType camType = renderingData.cameraData.cameraType;
            if (camType != CameraType.Game && camType != CameraType.SceneView)
                return;

            ResolvedParams resolved = ResolveParams();
            if (camType == CameraType.SceneView && !resolved.applyInSceneView)
                return;

            bool runOutline = resolved.enableOutline && resolved.outlineThickness > 0.001f && resolved.outlineOpacity > 0.001f;
            bool runPixel = resolved.enablePixelation && resolved.pixelSize > 1;
            bool runPalette = resolved.enableRetroPalette && resolved.paletteStrength > 0.001f;
            if (!runOutline && !runPixel && !runPalette)
                return;

            EnsureMaterials();
            if (runOutline && m_OutlineMat == null) runOutline = false;
            if (runPixel && m_PixelMat == null) runPixel = false;
            if (runPalette && m_PaletteMat == null) runPalette = false;

            if (runOutline)
            {
                m_OutlinePass.Setup(m_OutlineMat, resolved);
                renderer.EnqueuePass(m_OutlinePass);
            }

            if (runPixel || runPalette)
            {
                if (!runOutline)
                    resolved.preserveOutlineInPixelation = 0f;
                m_PixelPalettePass.Setup(m_PixelMat, m_PaletteMat, resolved, runPixel, runPalette);
                renderer.EnqueuePass(m_PixelPalettePass);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (m_OutlineMat != null)
            {
                CoreUtils.Destroy(m_OutlineMat);
                m_OutlineMat = null;
            }
            if (m_PixelMat != null)
            {
                CoreUtils.Destroy(m_PixelMat);
                m_PixelMat = null;
            }
            if (m_PaletteMat != null)
            {
                CoreUtils.Destroy(m_PaletteMat);
                m_PaletteMat = null;
            }
        }

        private void EnsureMaterials()
        {
            AssignDefaultShaders();
            if (m_OutlineMat == null && outlineShader != null)
                m_OutlineMat = CoreUtils.CreateEngineMaterial(outlineShader);
            if (m_PixelMat == null && pixelationShader != null)
                m_PixelMat = CoreUtils.CreateEngineMaterial(pixelationShader);
            if (m_PaletteMat == null && retroPaletteShader != null)
                m_PaletteMat = CoreUtils.CreateEngineMaterial(retroPaletteShader);
        }

        private ResolvedParams ResolveParams()
        {
            RetroStylizedPostFXController ctrl = RetroStylizedPostFXController.Active;
            if (ctrl != null && ctrl.isActiveAndEnabled)
            {
                return new ResolvedParams
                {
                    enableOutline = ctrl.enableOutline,
                    outlineThickness = ctrl.outlineThickness,
                    outlineColor = ctrl.outlineColor,
                    outlineOpacity = ctrl.outlineOpacity,
                    outlineColorTintMix = ctrl.outlineColorTintMix,
                    depthSensitivity = ctrl.depthSensitivity,
                    normalSensitivity = ctrl.normalSensitivity,
                    enablePixelation = ctrl.enablePixelation,
                    pixelSize = ctrl.pixelSize,
                    preserveOutlineInPixelation = ctrl.preserveOutlineInPixelation,
                    enableRetroPalette = ctrl.enableRetroPalette,
                    palettePreset = ctrl.palettePreset,
                    paletteStrength = ctrl.paletteStrength,
                    ditherStrength = ctrl.ditherStrength,
                    customPaletteTexture = ctrl.customPaletteTexture,
                    customPalette = ctrl.customPalette,
                    applyInSceneView = ctrl.applyInSceneView
                };
            }

            return new ResolvedParams
            {
                enableOutline = settings.enableOutline,
                outlineThickness = settings.outlineThickness,
                outlineColor = settings.outlineColor,
                outlineOpacity = settings.outlineOpacity,
                outlineColorTintMix = settings.outlineColorTintMix,
                depthSensitivity = settings.depthSensitivity,
                normalSensitivity = settings.normalSensitivity,
                enablePixelation = settings.enablePixelation,
                pixelSize = settings.pixelSize,
                preserveOutlineInPixelation = settings.preserveOutlineInPixelation,
                enableRetroPalette = settings.enableRetroPalette,
                palettePreset = settings.palettePreset,
                paletteStrength = settings.paletteStrength,
                ditherStrength = settings.ditherStrength,
                customPaletteTexture = settings.customPaletteTexture,
                customPalette = settings.customPalette,
                applyInSceneView = settings.applyInSceneView
            };
        }

        private struct ResolvedParams
        {
            public bool enableOutline;
            public float outlineThickness;
            public Color outlineColor;
            public float outlineOpacity;
            public float outlineColorTintMix;
            public float depthSensitivity;
            public float normalSensitivity;
            public bool enablePixelation;
            public int pixelSize;
            public float preserveOutlineInPixelation;
            public bool enableRetroPalette;
            public RetroPalettePreset palettePreset;
            public float paletteStrength;
            public float ditherStrength;
            public Texture2D customPaletteTexture;
            public Color[] customPalette;
            public bool applyInSceneView;
        }

        private sealed class OutlinePass : ScriptableRenderPass
        {
            private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
            private static readonly int OutlineThicknessId = Shader.PropertyToID("_OutlineThickness");
            private static readonly int OutlineOpacityId = Shader.PropertyToID("_OutlineOpacity");
            private static readonly int ColorTintMixId = Shader.PropertyToID("_ColorTintMix");
            private static readonly int DepthSensitivityId = Shader.PropertyToID("_DepthSensitivity");
            private static readonly int NormalSensitivityId = Shader.PropertyToID("_NormalSensitivity");
            private static readonly int TargetTexelSizeId = Shader.PropertyToID("_TargetTexelSize");

            private Material m_OutlineMat;
            private ResolvedParams m_Params;

            private class OutlinePassData
            {
                public TextureHandle source;
                public TextureHandle depth;
                public TextureHandle normals;
                public Material material;
            }

            public void Setup(Material outlineMat, ResolvedParams p)
            {
                m_OutlineMat = outlineMat;
                m_Params = p;
                requiresIntermediateTexture = true;
                ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resourcesData = frameData.Get<UniversalResourceData>();
                if (resourcesData.isActiveTargetBackBuffer)
                    return;

                TextureHandle source = resourcesData.activeColorTexture;
                if (!source.IsValid())
                    return;

                TextureDesc desc = renderGraph.GetTextureDesc(source);
                desc.depthBufferBits = DepthBits.None;
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                desc.name = "_RetroStylizedOutlinedColor";

                Vector4 targetTexelSize = new Vector4(
                    1f / Mathf.Max(1, desc.width),
                    1f / Mathf.Max(1, desc.height),
                    desc.width,
                    desc.height);

                m_OutlineMat.SetColor(OutlineColorId, m_Params.outlineColor);
                m_OutlineMat.SetFloat(OutlineThicknessId, m_Params.outlineThickness);
                m_OutlineMat.SetFloat(OutlineOpacityId, m_Params.outlineOpacity);
                m_OutlineMat.SetFloat(ColorTintMixId, m_Params.outlineColorTintMix);
                m_OutlineMat.SetFloat(DepthSensitivityId, m_Params.depthSensitivity);
                m_OutlineMat.SetFloat(NormalSensitivityId, m_Params.normalSensitivity);
                m_OutlineMat.SetVector(TargetTexelSizeId, targetTexelSize);

                TextureHandle outlinedTex = renderGraph.CreateTexture(desc);

                using (var builder = renderGraph.AddRasterRenderPass<OutlinePassData>("RetroStylizedOutlinePass", out var passData, profilingSampler))
                {
                    passData.source = source;
                    passData.depth = resourcesData.cameraDepthTexture;
                    passData.normals = resourcesData.cameraNormalsTexture;
                    passData.material = m_OutlineMat;

                    builder.UseTexture(passData.source, AccessFlags.Read);
                    if (passData.depth.IsValid())
                        builder.UseTexture(passData.depth, AccessFlags.Read);
                    if (passData.normals.IsValid())
                        builder.UseTexture(passData.normals, AccessFlags.Read);

                    builder.SetRenderAttachment(outlinedTex, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (OutlinePassData data, RasterGraphContext context) =>
                    {
                        Blitter.BlitTexture(context.cmd, data.source, new Vector4(1f, 1f, 0f, 0f), data.material, 0);
                    });
                }

                resourcesData.cameraColor = outlinedTex;
            }
        }

        private sealed class PixelAndPalettePass : ScriptableRenderPass
        {
            private static readonly int PixelSizeId = Shader.PropertyToID("_PixelSize");
            private static readonly int OutlineInkId = Shader.PropertyToID("_OutlineInk");
            private static readonly int PreserveOutlineId = Shader.PropertyToID("_PreserveOutline");
            private static readonly int TargetTexelSizeId = Shader.PropertyToID("_TargetTexelSize");
            private static readonly int PaletteCountId = Shader.PropertyToID("_PaletteCount");
            private static readonly int PaletteStrengthId = Shader.PropertyToID("_PaletteStrength");
            private static readonly int ProtectHueId = Shader.PropertyToID("_ProtectHue");
            private static readonly int DitherStrengthId = Shader.PropertyToID("_DitherStrength");
            private static readonly int PaletteLinearId = Shader.PropertyToID("_PaletteLinear");
            private static readonly int PaletteOklabId = Shader.PropertyToID("_PaletteOklab");

            private readonly Vector4[] m_PaletteLinear = new Vector4[RetroPalettePresets.MaxColors];
            private readonly Vector4[] m_PaletteOklab = new Vector4[RetroPalettePresets.MaxColors];

            private Material m_PixelMat;
            private Material m_PaletteMat;
            private ResolvedParams m_Params;
            private bool m_RunPixel;
            private bool m_RunPalette;

            public void Setup(Material pixelMat, Material paletteMat, ResolvedParams p, bool runPixel, bool runPalette)
            {
                m_PixelMat = pixelMat;
                m_PaletteMat = paletteMat;
                m_Params = p;
                m_RunPixel = runPixel;
                m_RunPalette = runPalette;
                requiresIntermediateTexture = true;
                ConfigureInput(ScriptableRenderPassInput.None);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resourcesData = frameData.Get<UniversalResourceData>();
                if (resourcesData.isActiveTargetBackBuffer)
                    return;

                TextureHandle source = resourcesData.activeColorTexture;
                if (!source.IsValid())
                    return;

                TextureDesc desc = renderGraph.GetTextureDesc(source);
                desc.depthBufferBits = DepthBits.None;
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;

                Vector4 targetTexelSize = new Vector4(
                    1f / Mathf.Max(1, desc.width),
                    1f / Mathf.Max(1, desc.height),
                    desc.width,
                    desc.height);

                int paletteCount = 0;
                if (m_RunPalette)
                {
                    Color[] srcPalette = m_Params.customPalette;
                    if (m_Params.palettePreset == RetroPalettePreset.Custom &&
                        (srcPalette == null || srcPalette.Length == 0) &&
                        m_Params.customPaletteTexture != null)
                    {
                        srcPalette = RetroPalettePresets.ExtractReadableTextureColors(m_Params.customPaletteTexture);
                    }

                    paletteCount = RetroPalettePresets.FillPaletteBuffers(
                        m_Params.palettePreset,
                        srcPalette,
                        m_PaletteLinear,
                        m_PaletteOklab);
                    if (paletteCount < 1)
                        m_RunPalette = false;
                }

                if (!m_RunPixel && !m_RunPalette)
                    return;

                if (m_RunPixel)
                {
                    m_PixelMat.SetFloat(PixelSizeId, m_Params.pixelSize);
                    m_PixelMat.SetFloat(PreserveOutlineId, m_Params.preserveOutlineInPixelation);
                    m_PixelMat.SetColor(OutlineInkId, m_Params.outlineColor);
                    m_PixelMat.SetVector(TargetTexelSizeId, targetTexelSize);
                }

                if (m_RunPalette)
                {
                    m_PaletteMat.SetFloat(PaletteCountId, paletteCount);
                    m_PaletteMat.SetFloat(PaletteStrengthId, m_Params.paletteStrength);
                    m_PaletteMat.SetFloat(DitherStrengthId, m_Params.ditherStrength);
                    m_PaletteMat.SetFloat(ProtectHueId, m_Params.palettePreset == RetroPalettePreset.ClassicHandheld ? 0f : 1f);
                    m_PaletteMat.SetFloat(PixelSizeId, m_RunPixel ? m_Params.pixelSize : 1f);
                    m_PaletteMat.SetVector(TargetTexelSizeId, targetTexelSize);
                    m_PaletteMat.SetVectorArray(PaletteLinearId, m_PaletteLinear);
                    m_PaletteMat.SetVectorArray(PaletteOklabId, m_PaletteOklab);
                }

                if (m_RunPixel && m_RunPalette)
                {
                    desc.name = "_RetroStylizedPixelatedTemp";
                    TextureHandle pixTex = renderGraph.CreateTexture(desc);

                    renderGraph.AddBlitPass(
                        new RenderGraphUtils.BlitMaterialParameters(source, pixTex, m_PixelMat, 0),
                        "RetroStylizedPixelationPass");

                    renderGraph.AddBlitPass(
                        new RenderGraphUtils.BlitMaterialParameters(pixTex, source, m_PaletteMat, 0),
                        "RetroStylizedPalettePass");
                }
                else if (m_RunPixel)
                {
                    desc.name = "_RetroStylizedPixelatedColor";
                    TextureHandle pixTex = renderGraph.CreateTexture(desc);

                    renderGraph.AddBlitPass(
                        new RenderGraphUtils.BlitMaterialParameters(source, pixTex, m_PixelMat, 0),
                        "RetroStylizedPixelationPass");
                    resourcesData.cameraColor = pixTex;
                }
                else
                {
                    desc.name = "_RetroStylizedPaletteColor";
                    TextureHandle palTex = renderGraph.CreateTexture(desc);

                    renderGraph.AddBlitPass(
                        new RenderGraphUtils.BlitMaterialParameters(source, palTex, m_PaletteMat, 0),
                        "RetroStylizedPalettePass");
                    resourcesData.cameraColor = palTex;
                }
            }
        }
    }
}
