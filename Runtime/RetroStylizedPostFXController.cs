using UnityEngine;

namespace RetroStylizedPostFX
{
    /// <summary>
    /// Live Inspector controller for pre-pixelation outlines, outline-preserving pixelation,
    /// and Oklab retro palette quantization with Bayer 4x4 ordered dithering.
    /// Overrides the Renderer Feature defaults in both Edit Mode and Play Mode.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [AddComponentMenu("Rendering/Retro Stylized PostFX Controller")]
    public class RetroStylizedPostFXController : MonoBehaviour
    {
        public static RetroStylizedPostFXController Active { get; private set; }

        [Header("1. Outline (Pre-Pixelation)")]
        [Tooltip("Enable depth + world-normal outline pass before pixelation.")]
        public bool enableOutline = true;

        [Tooltip("Outline thickness in screen pixels."), Range(0f, 8f)]
        public float outlineThickness = 2.0f;

        [Tooltip("Base ink color for outlines.")]
        public Color outlineColor = new Color(0.14f, 0.11f, 0.10f, 1f);

        [Tooltip("Outline opacity."), Range(0f, 1f)]
        public float outlineOpacity = 0.78f;

        [Tooltip("Blend ratio of underlying surface color into ink color."), Range(0f, 1f)]
        public float outlineColorTintMix = 0.35f;

        [Tooltip("Depth silhouette sensitivity."), Range(0f, 5f)]
        public float depthSensitivity = 1.25f;

        [Tooltip("World normal crease sensitivity."), Range(0f, 3f)]
        public float normalSensitivity = 0.85f;

        [Header("2. Pixelation")]
        [Tooltip("Enable screen-space pixelation pass after tone mapping.")]
        public bool enablePixelation = true;

        [Tooltip("Pixel grain size (1 disables pixelation)."), Range(1, 16)]
        public int pixelSize = 3;

        [Tooltip("Preserves dark pre-pixelation outlines inside coarse pixel blocks."), Range(0f, 1f)]
        public float preserveOutlineInPixelation = 0.65f;

        [Header("3. Retro Palette & Ordered Dithering")]
        [Tooltip("Enable Oklab nearest-palette quantization after pixelation.")]
        public bool enableRetroPalette = true;

        [Tooltip("Built-in retro palette preset or Custom.")]
        public RetroPalettePreset palettePreset = RetroPalettePreset.Fantasy;

        [Tooltip("Palette quantization blend factor (1 = strict palette colors)."), Range(0f, 1f)]
        public float paletteStrength = 1.0f;

        [Tooltip("Pixel-aligned Bayer 4x4 ordered dithering strength (0 = flat bands)."), Range(0f, 1f)]
        public float ditherStrength = 0.45f;

        [Tooltip("Optional palette swatch texture (PNG/LUT) to extract custom colors from.")]
        public Texture2D customPaletteTexture;

        [Tooltip("Custom palette colors used when Preset is Custom (up to 32 colors).")]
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
        [Tooltip("Preview the full effect inside the Unity Scene View as well.")]
        public bool applyInSceneView = true;

        private void OnEnable()
        {
            Active = this;
        }

        private void OnDisable()
        {
            if (Active == this)
                Active = null;
        }

        public void ResetToDefaults()
        {
            enableOutline = true;
            outlineThickness = 2.0f;
            outlineColor = new Color(0.14f, 0.11f, 0.10f, 1f);
            outlineOpacity = 0.78f;
            outlineColorTintMix = 0.35f;
            depthSensitivity = 1.25f;
            normalSensitivity = 0.85f;

            enablePixelation = true;
            pixelSize = 3;
            preserveOutlineInPixelation = 0.65f;

            enableRetroPalette = true;
            palettePreset = RetroPalettePreset.Fantasy;
            paletteStrength = 1.0f;
            ditherStrength = 0.45f;
            applyInSceneView = true;
        }
    }
}
