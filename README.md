# URP Retro Stylized PostFX

[English](#english) | [中文说明](#中文说明)

---

<a id="english"></a>
## English

A standalone, zero-dependency **Unity 6 / URP 17+ Render Graph** post-processing package that executes three stylized stages in strict order:

> **1. Pre-Pixelation Outline (Depth + Normals)** → **2. Outline-Preserving Pixelation** → **3. Oklab Retro Palette Quantization + Pixel-Aligned Bayer 4×4 Dithering**

Includes one-click URP Renderer Feature setup, live runtime parameter overrides on your camera, custom palette upload/import, and a unified dockable Control Panel with an instant `EN / 中文` language toggle.

### Live Motion Preview

![Motion Stability Preview](Documentation~/images/motion_preview.gif)

### Why This Plugin?

- **Native Unity 6 / URP 17+ Render Graph**: Upgrading to Unity 6 breaks or deprecates many legacy post-processing scripts. This package is built natively on Render Graph (`AddRasterRenderPass` / `RenderGraphUtils.AddBlitPass`) with zero Compatibility Mode required.
- **Built for Clean Aesthetics**: Naive downsampling breaks outlines and muddies colors. Our strict **Outline → Outline-Preserving Pixelation → Oklab + Pixel-Aligned Bayer 4×4** order keeps silhouettes crisp and colors clean.
- **Artist & Game Jam Friendly**: Zero HLSL knowledge required—1-click URP setup, live bilingual Control Panel, and instant **Lospec** palette compatibility (`.hex`, `.gpl`, `.pal`, `.png` / 1D swatch textures).
- **Motion & Camera Stability**: Includes a deadzone transition guard to prevent dithering noise across flat surfaces, pixel-locked Bayer coordinates, and full support for both Perspective and Orthographic cameras.

### Pipeline Progression

Every stage can be toggled independently, and core parameters such as **Outline Thickness** (`0–8`) and **Pixel Grain Size** (`1–16`) can be tuned live in both Scene View and Game View.

| Original (No PostFX) | Stage 1: Outline Only (`Thickness = 2`) | Stage 2: Outline + Pixelation (`Grain Size = 3`) |
| :---: | :---: | :---: |
| ![Original](Documentation~/images/stage_0_original.png) | ![Outline Only](Documentation~/images/stage_1_outline.png) | ![Outline + Pixelation](Documentation~/images/stage_2_outline_pixel.png) |

### Stage 3: Retro Palette Presets (After Pixelation)

| Fantasy (30 Colors) | Retro Sci-Fi (29 Colors) |
| :---: | :---: |
| ![Fantasy](Documentation~/images/preset_fantasy.png) | ![RetroSciFi](Documentation~/images/preset_retroscifi.png) |

| Cozy Vintage (27 Colors) | Classic Handheld (8 Colors) |
| :---: | :---: |
| ![CozyVintage](Documentation~/images/preset_cozyvintage.png) | ![ClassicHandheld](Documentation~/images/preset_handheld.png) |

### Adjustable Parameters

All switches and numeric parameters are consolidated into one unified panel on `RetroStylizedPostFXController` and in `Tools > Retro Stylized PostFX > Control Panel`:

| Section | Parameter | Range / Type | Description |
| :--- | :--- | :--- | :--- |
| **Stage Toggles** | `Enable Outline`, `Enable Pixelation`, `Enable Retro Palette` | `bool` | Independently enable or bypass any stage in the pipeline |
| **1. Outline** | `Thickness` | `0.0 – 8.0` | Live pre-pixelation outline width in pixel units |
| **1. Outline** | `Opacity` / `Ink Color` / `Surface Tint Mix` | `0.0 – 1.0` / `Color` | Ink opacity, base ink color, and underlying surface color harmony |
| **1. Outline** | `Depth Sensitivity` / `Normal Sensitivity` | `0–5` / `0–3` | Fine-tune outer silhouettes vs. interior crease edges |
| **2. Pixelation** | `Grain Size` (`pixelSize`) | `1 – 16` | Live screen-space pixel grid size (`1` = native resolution) |
| **2. Pixelation** | `Preserve Outline` | `0.0 – 1.0` | Keeps dark pre-pixelation outlines intact at coarse grain sizes |
| **3. Retro Palette** | `Preset` | `5 Options` | `Fantasy`, `RetroSciFi`, `CozyVintage`, `ClassicHandheld`, `Custom` |
| **3. Retro Palette** | `Ordered Dither` | `0.0 – 1.0` | Pixel-aligned Bayer 4×4 ordered dithering (`0` = flat bands) |
| **3. Retro Palette** | `Palette Blend` | `0.0 – 1.0` | Blend strength toward the nearest quantized palette colors |
| **Preview** | `Apply in Scene View` | `bool` | Toggle live effect preview inside the Unity Scene View viewport |

### Custom Palette Upload & Import

Switch `Preset` to **Custom** in the Control Panel to supply your own palette (up to 32 colors):

1. **Texture Upload (`Palette Texture`)**: Drag and drop any `.png` / `.jpg` palette strip or LUT `Texture2D` (works even without *Read/Write Enabled* checked in Import Settings) to extract colors automatically.
2. **File Import (`Import File`)**: Click **Import File (.hex/.gpl/.pal/.png)** to import Lospec `.hex` files, GIMP / Aseprite `.gpl` files, JASC-PAL `.pal` files, or `.png`/`.jpg` swatch images directly from disk.
3. **Clone Any Built-in Preset (`Copy Preset...`)**: Copy any of the 4 built-in presets into your editable `Custom Colors` array as a starting point.

### Features

- **Unity 6 / URP 17+ Native Render Graph**: Uses `AddRasterRenderPass`, `RenderGraphUtils.AddBlitPass`, and explicit `Depth | Normal` declarations without Compatibility Mode.
- **Correct Ordering Around URP Post-Processing**: `OutlinePass` executes at `BeforeRenderingPostProcessing` (full-res depth/normals), while `PixelAndPalettePass` executes at `AfterRenderingPostProcessing` so URP Tone Mapping or Bloom never distorts quantized palette colors.
- **Grazing-Immune Edge Detection**: Distance-invariant Laplacian depth edge detection avoids zebra striping across shallow tilted floors and outlines fine geometry cleanly on both Perspective and Orthographic cameras.
- **Oklab Perceptual Quantization**: Matches colors in Björn Ottosson's Oklab space with a clean deadzone guard so flat shaded areas stay smooth without noisy dithering artifacts.
- **Bilingual Inspector & Dockable Window (`EN / 中文`)**: Auto-detects Unity Editor language on first open with an instant persistent language toggle.

### Requirements & Installation

- **Unity 6000.0+** (`Unity 6`) with **URP 17.0+** (Render Graph enabled)
- Open `Window > Package Manager` → `+` → `Add package from git URL...`:

```text
https://github.com/infamousssss/urp-retro-stylized-postfx.git
```

Or add directly to `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.retrostylized.urp-postfx": "https://github.com/infamousssss/urp-retro-stylized-postfx.git"
  }
}
```

### Quick Setup

1. Run **`Tools > Retro Stylized PostFX > Setup Active URP Renderer & Camera`**.
2. Adjust settings either on **`Main Camera > RetroStylizedPostFXController`** or via **`Tools > Retro Stylized PostFX > Control Panel`**.

> Note for Custom Shaders: Ensure custom surface or foliage shaders include URP `DepthOnly` and `DepthNormals` passes so their silhouettes receive clean outlines and occlude background edges properly.

---

<a id="中文说明"></a>
## 中文说明

一套完全解耦、零外部依赖的 **Unity 6 / URP 17+ Render Graph** 风格化后处理插件，严格按以下三阶段顺序执行：

> **1. 像素化前描边（深度 + 法线）** → **2. 保描边像素化** → **3. Oklab 复古色板近似取色 + 像素对齐 Bayer 4×4 有序抖动**

支持一键配置 URP 管线、相机实时覆盖调参、自定义色板文件导入与贴图上传，以及支持 **`EN / 中文`** 实时切换的可停靠统一总控面板。

### 动态实机演示

![动态实机演示](Documentation~/images/motion_preview.gif)

### 为什么选择这个插件？

- **Unity 6 / URP 17+ 原生 Render Graph 支持**：升级到 Unity 6 后，大量旧版像素化/描边脚本会报错或提示过时。本插件零外部依赖，原生基于 Render Graph 构建，无需开启兼容模式。
- **解决“断线”与“发灰发脏”痛点**：区别于简单的暴力降采样，严格采用 **像素化前描边 → 保描边像素化 → Oklab 感知取色 + 像素对齐 Bayer 4×4 抖动**，保证轮廓连贯、色彩干净。
- **对美术与个人开发者友好**：无需改写 HLSL 代码，支持一键配置、中英双语总控面板，并**直接兼容 Lospec 常见色板格式**（`.hex`、`.gpl`、`.pal`、`.png` / 1D 贴图），适合独立游戏、Game Jam 快速出效果或作为技术美术作品集展示。
- **动态与相机兼容性**：内置死区过渡保护以减少纯色平面噪点闪烁，抖动网格严格对齐像素块，同时支持透视相机与正交相机。

### 分阶段效果预览

每个阶段都可以独立开关；其中 **描边粗细（Outline Thickness `0–8`）** 与 **像素颗粒大小（Pixel Grain Size `1–16`）** 等核心参数均支持在 Scene 视图与 Game 视图中实时拖动调节。

| 原始画面（无后处理） | 阶段 1：仅开启描边（`粗细 = 2`） | 阶段 2：描边 + 像素化（`颗粒大小 = 3`） |
| :---: | :---: | :---: |
| ![原始画面](Documentation~/images/stage_0_original.png) | ![仅描边](Documentation~/images/stage_1_outline.png) | ![描边加像素化](Documentation~/images/stage_2_outline_pixel.png) |

### 阶段 3：复古色板预设对比（在像素化之后执行）

| 奇幻物语（Fantasy · 30 色） | 复古科幻（Retro Sci-Fi · 29 色） |
| :---: | :---: |
| ![奇幻物语](Documentation~/images/preset_fantasy.png) | ![复古科幻](Documentation~/images/preset_retroscifi.png) |

| 怀旧暖阳（Cozy Vintage · 27 色） | 经典掌机（Classic Handheld · 8 色） |
| :---: | :---: |
| ![怀旧暖阳](Documentation~/images/preset_cozyvintage.png) | ![经典掌机](Documentation~/images/preset_handheld.png) |

### 可调节参数汇总

所有开关、滑杆与预设已整合至相机组件 `RetroStylizedPostFXController` 与统一窗口 `Tools > Retro Stylized PostFX > Control Panel`：

| 分组 | 参数名称 | 取值范围 / 类型 | 功能说明 |
| :--- | :--- | :--- | :--- |
| **阶段开关** | `开启描边`、`开启像素化`、`开启复古色板` | `开关` | 任意独立启用或跳过三个阶段中的某一步 |
| **1. 描边** | `描边粗细 (Thickness)` | `0.0 – 8.0` | 实时调节像素化前的描边线条宽度 |
| **1. 描边** | `不透明度` / `墨色` / `混原色比例` | `0.0 – 1.0` / `颜色` | 调节描边浓度、基础墨色以及与物体表面色调的融合度 |
| **1. 描边** | `深度敏感度` / `法线敏感度` | `0–5` / `0–3` | 分别微调外轮廓边缘与模型内部折角线 |
| **2. 像素化** | `像素颗粒大小 (Grain Size)` | `1 – 16` | 实时调节屏幕像素块网格尺寸（`1` 表示原生分辨率） |
| **2. 像素化** | `描边保留强度 (Preserve Outline)` | `0.0 – 1.0` | 在较大像素颗粒下保持深色描边清晰不断裂 |
| **3. 复古色板** | `色板预设 (Preset)` | `5 种选项` | 内置 4 套风格预设 + `Custom` 自定义色板 |
| **3. 复古色板** | `有序抖动强度 (Ordered Dither)` | `0.0 – 1.0` | 默认开启像素对齐 Bayer 4×4 有序抖动，`0` 为纯平涂过渡 |
| **3. 复古色板** | `色板融合强度 (Palette Blend)` | `0.0 – 1.0` | 控制画面向近似复古色板靠拢的混合比例 |
| **预览设置** | `在 Scene 视图预览` | `开关` | 控制是否在编辑器 Scene 视图同步预览后处理效果 |

### 自定义上传色板功能

在复古色板栏目中选择 **自定义 (`Custom`)** 后，可通过以下三种方式快速上传或生成自己的颜色板（最多支持 32 种颜色）：

1. **拖拽贴图上传（`色板贴图上传`）**：直接将任意 `.png` / `.jpg` 色板条或 LUT 贴图拖入槽位（无需在导入设置中勾选 *Read/Write Enabled*），插件会自动提取颜色写入自定义色板列表。
2. **从本地导入色板文件（`导入色板文件`）**：点击 **`导入色板文件 (.hex/.gpl/.pal/.png)`**，直接选择 Lospec `.hex`、GIMP / Aseprite `.gpl`、JASC `.pal` 或任意 `.png`/`.jpg` 色板图文件。
3. **从内置预设复制微调（`从预设复制...`）**：一键将内置的 4 套预设之一复制到自定义列表中继续增删修改。

### 核心特性

- **Unity 6 / URP 17+ 原生 Render Graph**：全面采用 `AddRasterRenderPass` 与 `RenderGraphUtils.AddBlitPass`，无需回退 Compatibility Mode。
- **严谨的后处理时序拆分**：`OutlinePass` 位于 `BeforeRenderingPostProcessing` 阶段以采样全分辨率深度和法线；`PixelAndPalettePass` 位于 `AfterRenderingPostProcessing` 阶段，确保色调映射（Tonemapping）与泛光（Bloom）不会污染最终的复古色板色彩。
- **防掠射角条纹伪影**：采用距离无关的拉普拉斯深度边缘检测并结合世界空间法线折角检测，避免斜视平地面时出现斑马纹，兼容透视与正交相机。
- **Oklab 感知色板量化**：在 Björn Ottosson 提出的 Oklab 感知色彩空间内查找最近双色并加入死区保护，让纯色平面保持干净整洁。
- **中英双语总控面板（`EN / 中文`）**：首次打开自动识别编辑器语言，并可在面板右上角随时一键切换并保存偏好。

### 环境要求与安装

- **Unity 6000.0+** (`Unity 6`) 及 **URP 17.0+**（开启 Render Graph）
- 打开 `Window > Package Manager` → 点击左上角 `+` → `Add package from git URL...`：

```text
https://github.com/infamousssss/urp-retro-stylized-postfx.git
```

也可以直接添加到项目 `Packages/manifest.json`：

```json
{
  "dependencies": {
    "com.retrostylized.urp-postfx": "https://github.com/infamousssss/urp-retro-stylized-postfx.git"
  }
}
```

### 快速上手

1. 在菜单栏点击 **`Tools > Retro Stylized PostFX > Setup Active URP Renderer & Camera`** 完成一键装配。
2. 选中 **`Main Camera`** 检查 `RetroStylizedPostFXController` 组件，或打开 **`Tools > Retro Stylized PostFX > Control Panel`** 弹出独立可停靠控制窗口。

> 自定义 Shader 提示：如果场景中有自定义的植被或地形 Shader，请确保包含 `DepthOnly` 与 `DepthNormals` Pass，以便描边正确包络其轮廓并遮挡背景线条。

---

## Package Layout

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
│   ├── RetroPaletteImporter.cs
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

## Credits & License

- Perceptual color quantization uses the **Oklab** color space designed by Björn Ottosson.
- Released under the [MIT License](LICENSE).
