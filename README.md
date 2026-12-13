# URP Retro Stylized PostFX (Unity 6 / URP 17+ Render Graph)

A standalone, zero-dependency **Unity 6 / URP 17+ Render Graph** post-processing package that chains three stylized stages in strict order:

> **1. Pre-Pixelation Outline (Depth + Normals)** → **2. Outline-Preserving Pixelation** → **3. Oklab Retro Palette Quantization + Pixel-Aligned Bayer 4×4 Ordered Dithering**

一套完全解耦、开箱即用的 **Unity 6 / URP 17+ Render Graph** 后处理插件，严格按 **像素化前描边 → 保描边像素化 → Oklab 复古色板近似取色 + 像素对齐 Bayer 4×4 有序抖动** 三步执行，并附带一键配置与统一总控面板。

---

## Showcase / 效果预览

| Fantasy (奇幻物语 · 30色) | Retro Sci-Fi (复古科幻 · 29色) |
| :---: | :---: |
| ![Fantasy](Documentation~/images/preset_fantasy.png) | ![RetroSciFi](Documentation~/images/preset_retroscifi.png) |

| Cozy Vintage (怀旧暖阳 · 27色) | Classic Handheld (经典掌机 · 8色) |
| :---: | :---: |
| ![CozyVintage](Documentation~/images/preset_cozyvintage.png) | ![ClassicHandheld](Documentation~/images/preset_handheld.png) |

---

## Features / 核心特性

- **Unity 6 / URP 17+ Native Render Graph**
  - Uses `AddRasterRenderPass`, `RenderGraphUtils.AddBlitPass`, and explicit `Depth | Normal` `ConfigureInput` declarations (zero Compatibility Mode required).
  - Properly splits the pipeline around URP Tone Mapping / Bloom:
    - `OutlinePass` runs at `BeforeRenderingPostProcessing` while full-resolution Depth & Normals buffers are active.
    - `PixelAndPalettePass` runs at `AfterRenderingPostProcessing` so final quantized palette colors are never shifted by URP Tonemapping or Bloom.
- **Grazing-Immune Depth + World-Normal Outlines**
  - Uses distance-invariant Laplacian depth edge detection combined with world-space normal edge detection to prevent zebra stripes across flat tilted floors while cleanly outlining silhouettes and creases.
  - Supports both Perspective and Orthographic cameras.
  - Tinted ink mixing (`outlineColorTintMix`) softly harmonizes outlines with underlying surface hues.
- **Outline-Preserving Pixelation**
  - Coarse pixel blocks examine sub-cell luminance contrast (`preserveOutlineInPixelation`) so crisp pre-pixelation outlines do not break into disconnected dots at higher grain sizes.
- **Oklab Retro Palette + Pixel-Aligned Bayer 4×4 Dithering**
  - Nearest-2 color matching in **Oklab** perceptual color space with a deadzone transition guard (prevents polka-dot noise across clean flat backgrounds).
  - Ordered 4×4 Bayer dithering snaps strictly to quantized pixel-block coordinates.
  - Built-in presets: **Fantasy** (SNES/GBA 16-bit RPG), **RetroSciFi** (PC-98 / DOS alien cyber), **CozyVintage** (warm storybook film), **ClassicHandheld** (8-tone Game Boy LCD), plus **Custom** (up to 32 user colors).
- **Unified Bilingual Inspector & Dockable Control Window (`EN / 中文`)**
  - Auto-detects Unity Editor system language on first open and provides a persistent **`EN / 中文`** header toggle.
  - Edit all toggles, sliders, palette presets (with live color swatch preview), and Scene View preview in one place — either on `Main Camera` (`RetroStylizedPostFXController`) or via the dockable window **`Tools > Retro Stylized PostFX > Control Panel`**.

---

## Requirements / 环境要求

- **Unity 6000.0+** (`Unity 6`)
- **Universal Render Pipeline (URP) 17.0+** (Render Graph enabled)

---

## Installation / 安装方法

### Option 1: Install via Git URL (Unity Package Manager)
1. Open **Window > Package Manager** in Unity.
2. Click **`+`** > **Install package from git URL...**
3. Enter your repository URL:
   ```text
   https://github.com/infamousssss/urp-retro-stylized-postfx.git
   ```

### Option 2: Local Clone
Clone or copy this folder into your project's `Packages/` directory or install via **Install package from disk...** pointing to `package.json`.

---

## Quick Start / 快速上手

1. Click Unity top menu: **`Tools > Retro Stylized PostFX > Setup Active URP Renderer & Main Camera`**.
   - Automatically adds `RetroStylizedPostFXFeature` (with serialized shader references for player builds) to your active URP `UniversalRendererData` assets.
   - Attaches `RetroStylizedPostFXController` to `Main Camera`.
2. Open the unified dockable panel at **`Tools > Retro Stylized PostFX > Control Panel`** (or select **`Main Camera`** in the Hierarchy).
3. Tweak live in Edit Mode or Play Mode (use **`EN / 中文`** in the panel header to switch language anytime):
   - **Master Toggles**: `Outline` (`描边`) / `Pixelation` (`像素化`) / `Palette` (`复古色板`) / `Scene View` (`Scene预览`) / `Reset` (`重置默认`)
   - **1. Outline**: `Thickness` (`描边粗细 0~8`), `Opacity` (`描边不透明度 0~1`), `Ink Color` (`描边颜色`)
   - **2. Pixelation**: `Grain Size` (`像素颗粒大小 1~16`), `Preserve Outline` (`描边保留强度 0~1`)
   - **3. Retro Palette**: Preset buttons (`Fantasy` / `Retro Sci-Fi` / `Cozy Vintage` / `Handheld` / `Custom`), `Ordered Dither` (`有序抖动强度 0~1`), `Palette Blend` (`色板融合强度 0~1`)

> **Note for Custom Shaders**: For custom surface/foliage shaders to be cleanly occluded by outlines and outlined along their silhouettes, ensure they include URP `DepthOnly` and `DepthNormals` passes.

---

## Package Layout / 目录结构

```text
urp-retro-stylized-postfx/
├── package.json
├── README.md
├── LICENSE
├── Runtime/
│   ├── RetroStylizedPostFX.Runtime.asmdef
│   ├── RetroPalettePresets.cs
│   ├── RetroStylizedPostFXController.cs
│   └── RetroStylizedPostFXFeature.cs
├── Editor/
│   ├── RetroStylizedPostFX.Editor.asmdef
│   ├── RetroStylizedPostFXControllerEditor.cs
│   ├── RetroStylizedPostFXLocalization.cs
│   ├── RetroStylizedPostFXSetup.cs
│   └── RetroStylizedPostFXWindow.cs
├── Shaders/
│   ├── RetroStylizedOutline.shader
│   ├── RetroStylizedPixelation.shader
│   └── RetroStylizedPalette.shader
└── Documentation~/
    └── images/
```

---

## Credits & License

- Perceptual color quantization uses the **Oklab** color space designed by Björn Ottosson.
- Released under the [MIT License](LICENSE).
