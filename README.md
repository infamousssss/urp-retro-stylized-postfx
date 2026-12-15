# URP Retro Stylized PostFX

[English](#english) | [中文说明](#中文说明)

---

<a id="english"></a>
## English

A standalone, zero-dependency **Unity 6 / URP 17+ Render Graph** post-processing package that chains three stylized stages in strict order:

> **1. Pre-Pixelation Outline (Depth + Normals)** → **2. Outline-Preserving Pixelation** → **3. Oklab Retro Palette Quantization + Pixel-Aligned Bayer 4×4 Dithering**

### Live Motion Preview

![Motion Stability Preview](Documentation~/images/motion_preview.gif)

### Pipeline Progression

Every stage can be toggled independently, and core parameters such as **Outline Thickness** (`0–8`) and **Pixel Grain Size** (`1–16`) can be tuned live in both Scene View and Game View.

| Original (No PostFX) | Stage 1: Outline Only (`Thickness = 2`) | Stage 2: Outline + Pixelation (`Grain Size = 3`) |
| :---: | :---: | :---: |
| ![Original](Documentation~/images/stage_0_original.png) | ![Outline Only](Documentation~/images/stage_1_outline.png) | ![Outline + Pixelation](Documentation~/images/stage_2_outline_pixel.png) |

### Stage 3 · Retro Palette Quantization

#### Multi-Color Retro (High-Fidelity · 48–64 Colors)

Oklab matching favors swatches of similar hue, chroma, and lightness for saturated colors, and protects bright neutral highlights. Dedicated blue and cyan ramps keep the pond and waterfall vivid, while foliage, blossoms, snow, and foam retain their own color and brightness ranges.

| Fantasy · 64 Colors | Cozy Vintage · 56 Colors | Retro Sci-Fi · 48 Colors |
| :---: | :---: | :---: |
| ![Fantasy 64 on the four-season island](Documentation~/images/preset_fantasy.png) | ![Cozy Vintage 56 on the four-season island](Documentation~/images/preset_cozyvintage.png) | ![Retro Sci-Fi 48 on the four-season island](Documentation~/images/preset_retroscifi.png) |

#### Hardcore Retro (Limited-Color · 8–32 Colors)

The 32-color presets use tighter color ramps for a console-era look with broader bands of color and stronger separation between light and shadow. Classic Handheld reduces the scene to eight colors for a classic portable-console look.

| Hardcore Fantasy · 32 Colors | Hardcore Vintage · 32 Colors | Classic Handheld · 8 Colors |
| :---: | :---: | :---: |
| ![Hardcore Fantasy 32 on the four-season island](Documentation~/images/preset_hardcore_fantasy.png) | ![Hardcore Vintage 32 on the four-season island](Documentation~/images/preset_hardcore_vintage.png) | ![Classic Handheld 8 on the four-season island](Documentation~/images/preset_handheld.png) |

#### 1-Click Scene Palette Extraction & Editable 64-Color Custom Palette

![Original island alongside the 48- and 16-color extracted renders, with their actual palette swatches](Documentation~/images/feature_scene_extract.png)

Extract **8, 16, 32, 48, or 64 colors** from the active Scene View or Main Camera with zero external dependencies. `BypassForCapture` temporarily skips PostFX without dirtying assets during capture. Hue- and chroma-weighted Oklab k-means++ gives small saturated details such as cyan water and pink blossoms a chance to keep a swatch. The result is written to **Custom**, where individual swatches can be edited in an eight-column grid with Undo. Lospec files and palette textures can also supply up to **64 colors**.

### Core Features

- **Native Unity 6 / URP 17+ Render Graph**: Built with `AddRasterRenderPass` and `RenderGraphUtils.AddBlitPass` without Compatibility Mode, avoiding legacy URP upgrade warnings.
- **Correct Ordering Around Post-Processing**: `OutlinePass` runs at `BeforeRenderingPostProcessing` (full-res depth/normals), while `PixelAndPalettePass` runs at `AfterRenderingPostProcessing` so URP Tone Mapping or Bloom never distorts quantized palette colors.
- **Grazing-Immune Outline & Outline-Preserving Pixelation**: Distance-invariant Laplacian depth + world-normal edge detection prevents zebra striping across flat tilted floors, and sub-cell luminance preservation keeps outlines solid at coarse pixel sizes.
- **Oklab Perceptual Quantization + Pixel-Aligned Bayer 4×4 Dither**: Nearest-2 matching in Björn Ottosson's Oklab space with a deadzone guard to keep flat surfaces clean and reduce motion shimmer.
- **Artist & Game Jam Friendly (`EN / 中文`)**: Zero HLSL required—1-click URP setup, dockable bilingual Control Panel, and instant **Lospec** palette compatibility (`.hex`, `.gpl`, `.pal`, `.png` / 1D swatch textures). Ideal for indie games, Game Jams, and rapid stylized prototyping.

### Adjustable Parameters

All switches and numeric parameters live in one unified panel on `RetroStylizedPostFXController` and `Tools > Retro Stylized PostFX > Control Panel`:

| Section | Parameter | Range / Type | Description |
| :--- | :--- | :--- | :--- |
| **Stage Toggles** | `Enable Outline`, `Enable Pixelation`, `Enable Retro Palette` | `bool` | Independently enable or bypass any stage |
| **Outline** | `Thickness` | `0.0 – 8.0` | Pre-pixelation outline width in pixel units |
| **Outline** | `Opacity` / `Ink Color` / `Surface Tint Mix` | `0.0 – 1.0` / `Color` | Ink opacity, base ink color, and surface hue harmony |
| **Outline** | `Depth Sensitivity` / `Normal Sensitivity` | `0–5` / `0–3` | Fine-tune outer silhouettes vs. interior creases |
| **Pixelation** | `Grain Size` (`pixelSize`) | `1 – 16` | Screen-space pixel grid size (`1` = native resolution) |
| **Pixelation** | `Preserve Outline` | `0.0 – 1.0` | Keeps dark outlines intact at coarse grain sizes |
| **Retro Palette** | `Preset` | `7 Options (2 Tiers + Custom)` | Multi-Color (`Fantasy 64`, `CozyVintage 56`, `RetroSciFi 48`), Hardcore (`HardcoreFantasy 32`, `HardcoreVintage 32`, `ClassicHandheld 8`), or `Custom` |
| **Retro Palette** | `Ordered Dither` | `0.0 – 1.0` | Pixel-aligned Bayer 4×4 dithering (`0` = flat bands) |
| **Retro Palette** | `Palette Blend` | `0.0 – 1.0` | Blend strength toward quantized palette colors |
| **Preview** | `Apply in Scene View` | `bool` | Toggle live effect preview in the Scene View viewport |

### Custom Palette, 1-Click Scene Extraction & Lospec Import

Switch `Preset` to **Custom** in the Control Panel (or extract directly from your live view) to supply up to **64 colors**, editable per swatch in an 8-column Undo-enabled grid:

1. **1-Click Extract from Current View (`8 / 16 / 32 / 48 / 64` colors)**: Temporarily bypasses PostFX cleanly (no asset dirtying), captures the active Scene View or Main Camera, and runs hue/chroma-weighted Oklab k-means++ clustering to preserve small vibrant accents (water, foliage, flowers).
2. **Texture Upload (`Palette Texture`)**: Drop any `.png` / `.jpg` palette strip or `Texture2D` (works even without *Read/Write Enabled* checked) to extract colors automatically.
3. **File Import (`Import File`)**: Import Lospec `.hex`, GIMP / Aseprite `.gpl`, JASC-PAL `.pal`, or `.png`/`.jpg` swatch files from disk.
4. **Clone Built-in Preset (`Copy Preset...`)**: Copy any of the 6 built-in presets into `Custom Colors` as a starting point.

> **64-Color Limit Behavior**: Text palettes (`.hex`, `.gpl`, `.pal`) deduplicate colors in order and keep the first **64** distinct colors. Image / `Texture2D` imports collect unique opaque colors and **uniformly sample down to 64 colors** when an image exceeds 64 distinct colors.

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
2. Adjust settings on **`Main Camera > RetroStylizedPostFXController`** or via **`Tools > Retro Stylized PostFX > Control Panel`**.

### Compatibility & Performance Notes

- **Rendering Path**: Built for URP 17+ Forward / Forward+ Render Graph (`Depth | Normal` input at `BeforeRenderingPostProcessing`, color blit at `AfterRenderingPostProcessing`). Deferred rendering has not been formally benchmarked.
- **MSAA**: Intermediate post-FX passes use `MSAASamples.None`; `OutlinePass` reads URP's resolved camera Depth/Normals buffers.
- **Zero Per-Frame Allocations**: Palette buffers (`64` entries) are pre-allocated on the Renderer Feature, with 3 lightweight fullscreen passes per frame.
- **Custom Shaders**: Ensure custom surface or foliage shaders include URP `DepthOnly` and `DepthNormals` passes so their silhouettes receive clean outlines and occlude background edges properly.

---

<a id="中文说明"></a>
## 中文说明

一套完全解耦、零外部依赖的 **Unity 6 / URP 17+ Render Graph** 风格化后处理插件，严格按以下三阶段顺序执行：

> **1. 像素化前描边（深度 + 法线）** → **2. 保描边像素化** → **3. Oklab 复古色板近似取色 + 像素对齐 Bayer 4×4 有序抖动**

### 动态实机演示

![动态实机演示](Documentation~/images/motion_preview.gif)

### 分阶段效果预览

每个阶段都可以独立开关；其中 **描边粗细（Outline Thickness `0–8`）** 与 **像素颗粒大小（Pixel Grain Size `1–16`）** 等核心参数均支持在 Scene 视图与 Game 视图中实时拖动调节。

| 原始画面（无后处理） | 阶段 1：仅开启描边（`粗细 = 2`） | 阶段 2：描边 + 像素化（`颗粒大小 = 3`） |
| :---: | :---: | :---: |
| ![原始画面](Documentation~/images/stage_0_original.png) | ![仅描边](Documentation~/images/stage_1_outline.png) | ![描边加像素化](Documentation~/images/stage_2_outline_pixel.png) |

### 阶段 3 · 复古色板量化

#### 多色复古（高保真 · 48–64 色）

Oklab 匹配优先为高彩度区域选取色相、彩度和明度相近的色块，并保护接近白色的高光。专门的蓝青色阶让池水与瀑布保持鲜亮，花叶、积雪和泡沫也能保留各自的色相与明暗层次。

| 四季奇幻 · 64 色 | 怀旧暖阳 · 56 色 | 复古科幻 · 48 色 |
| :---: | :---: | :---: |
| ![四季奇幻 64 色下的四季岛](Documentation~/images/preset_fantasy.png) | ![怀旧暖阳 56 色下的四季岛](Documentation~/images/preset_cozyvintage.png) | ![复古科幻 48 色下的四季岛](Documentation~/images/preset_retroscifi.png) |

#### 硬核复古（限色 · 8–32 色）

两套 32 色预设压缩了色阶，以更大块的颜色和更明确的明暗分界呈现经典主机风格。经典掌机仅用 8 色重绘场景，呈现早期掌机的限色观感。

| 硬核奇幻 · 32 色 | 硬核暖阳 · 32 色 | 经典掌机 · 8 色 |
| :---: | :---: | :---: |
| ![硬核奇幻 32 色下的四季岛](Documentation~/images/preset_hardcore_fantasy.png) | ![硬核暖阳 32 色下的四季岛](Documentation~/images/preset_hardcore_vintage.png) | ![经典掌机 8 色下的四季岛](Documentation~/images/preset_handheld.png) |

#### 一键场景色板提取与可编辑的 64 色自定义色板

![四季岛原图、48 色与 16 色提取结果对比，下方展示实际提取的色块](Documentation~/images/feature_scene_extract.png)

从当前 Scene 视图或主相机一键提取 **8、16、32、48 或 64 色**，无需外部依赖。`BypassForCapture` 仅在捕获时临时旁路后处理，捕获本身不会将资产标记为已修改。按色相和彩度加权的 Oklab k-means++ 聚类能照顾青蓝水体和粉色花朵等小面积鲜艳细节。结果写入 **自定义（`Custom`）** 色板，可在支持 Undo 的 8 列网格中逐个编辑。导入 Lospec 文件或色板贴图也支持最多 **64 色**。

### 核心特性

- **Unity 6 / URP 17+ 原生 Render Graph 支持**：基于 `AddRasterRenderPass` 与 `RenderGraphUtils.AddBlitPass` 构建，无需回退兼容模式，避免旧版插件升级 Unity 6 时的报错与过时警告。
- **严谨的后处理时序拆分**：`OutlinePass` 位于 `BeforeRenderingPostProcessing`（采样全分辨率深度和法线）；`PixelAndPalettePass` 位于 `AfterRenderingPostProcessing`，确保色调映射（Tonemapping）与泛光（Bloom）不会污染最终色板。
- **防掠射角条纹 + 保描边像素化**：距离无关的拉普拉斯深度结合世界空间法线检测，避免斜视平地面出现斑马纹；像素化阶段智能保留深色描边，大颗粒下线条不断裂。
- **Oklab 感知取色 + 像素对齐 Bayer 4×4 抖动**：在 Björn Ottosson 提出的 Oklab 空间内查找最近双色并加入死区保护，减少纯色平面噪点与运动闪烁。
- **对美术与独立开发者友好（`EN / 中文`）**：无需改写 HLSL 代码，支持一键装配、中英双语总控面板，并**直接兼容 Lospec 常见色板格式**（`.hex`、`.gpl`、`.pal`、`.png` / 1D 贴图），适合独立游戏、Game Jam 快速原型与风格化项目落地。

### 可调节参数汇总

所有开关、滑杆与预设已整合至相机组件 `RetroStylizedPostFXController` 与统一窗口 `Tools > Retro Stylized PostFX > Control Panel`：

| 分组 | 参数名称 | 取值范围 / 类型 | 功能说明 |
| :--- | :--- | :--- | :--- |
| **阶段开关** | `开启描边`、`开启像素化`、`开启复古色板` | `开关` | 任意独立启用或跳过三个阶段中的某一步 |
| **描边** | `描边粗细 (Thickness)` | `0.0 – 8.0` | 实时调节像素化前的描边线条宽度 |
| **描边** | `不透明度` / `墨色` / `混原色比例` | `0.0 – 1.0` / `颜色` | 调节描边浓度、基础墨色以及与物体表面色调的融合度 |
| **描边** | `深度敏感度` / `法线敏感度` | `0–5` / `0–3` | 分别微调外轮廓边缘与模型内部折角线 |
| **像素化** | `像素颗粒大小 (Grain Size)` | `1 – 16` | 实时调节屏幕像素块网格尺寸（`1` 表示原生分辨率） |
| **像素化** | `描边保留强度 (Preserve Outline)` | `0.0 – 1.0` | 在较大像素颗粒下保持深色描边清晰不断裂 |
| **复古色板** | `色板预设 (Preset)` | `7 种选项（双档 + 自定义）` | 多色复古（64/56/48 色）、硬核复古（32/32/8 色）与 `Custom` 自定义色板 |
| **复古色板** | `有序抖动强度 (Ordered Dither)` | `0.0 – 1.0` | 默认开启像素对齐 Bayer 4×4 有序抖动，`0` 为纯平涂过渡 |
| **复古色板** | `色板融合强度 (Palette Blend)` | `0.0 – 1.0` | 控制画面向近似复古色板靠拢的混合比例 |
| **预览设置** | `在 Scene 视图预览` | `开关` | 控制是否在编辑器 Scene 视图同步预览后处理效果 |

### 一键画面提取与自定义色板（上限 64 色）

在复古色板栏目中可随时使用 **一键提取** 或切换至 **自定义 (`Custom`)**，支持在 8 列色块网格中逐格微调、增删与重置（完整支持 `Undo` 撤销）：

1. **一键从当前画面提取复古色板（`8 / 16 / 32 / 48 / 64` 色）**：零外部依赖，捕获时临时旁路滤镜（不污染资产），使用色相/彩度加权 Oklab k-means++ 聚类保留水面与花草等鲜艳细节并自动排序写入自定义色板。
2. **拖拽贴图上传（`色板贴图上传`）**：直接将任意 `.png` / `.jpg` 色板条或 `Texture2D` 拖入槽位（无需勾选 *Read/Write Enabled*），插件会自动提取颜色写入自定义色板列表。
3. **从本地导入色板文件（`导入色板文件`）**：点击 **`导入色板文件 (.hex/.gpl/.pal/.png)`**，直接选择 Lospec `.hex`、GIMP / Aseprite `.gpl`、JASC `.pal` 或任意 `.png`/`.jpg` 色板图文件。
4. **从内置预设复制微调（`从预设复制...`）**：一键将内置的 6 套预设之一复制到自定义列表中继续增删修改。

> **超过 64 色时的处理逻辑**：导入 `.hex`、`.gpl`、`.pal` 文本色板时，会按顺序去重并截取前 **64** 种颜色；导入 `.png`/`.jpg` 图片或拖拽 `Texture2D` 时，若提取出的不透明唯一颜色超过 64 种，会自动**均匀采样缩减至 64 色**。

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

### 兼容性与性能说明

- **渲染路径**：面向 URP 17+ Forward / Forward+ Render Graph 设计（`BeforeRenderingPostProcessing` 声明 `Depth | Normal` 输入，`AfterRenderingPostProcessing` 执行像素化与色板量化）；Deferred 延迟渲染路径暂未做系统基准测试。
- **MSAA 行为**：后处理中间纹理使用 `MSAASamples.None`，`OutlinePass` 读取 URP 解析后的相机深度与法线缓冲。
- **零每帧 GC 分配**：色板缓冲（`64` 色数组）在 Renderer Feature 中预分配，每帧仅执行 3 个轻量全屏 Pass。
- **自定义 Shader 提示**：如果场景中有自定义的植被或地形 Shader，请确保包含 `DepthOnly` 与 `DepthNormals` Pass，以便描边正确包络其轮廓并遮挡背景线条。

---

## Package Layout

```text
urp-retro-stylized-postfx/
├── package.json
├── README.md
├── FEATURES_ARCHIVE.md
├── LICENSE
├── Runtime/
│   ├── RetroStylizedPostFX.Runtime.asmdef
│   ├── RetroPalettePresets.cs
│   ├── RetroStylizedPostFXController.cs
│   └── RetroStylizedPostFXFeature.cs
├── Editor/
│   ├── RetroStylizedPostFX.Editor.asmdef
│   ├── RetroPaletteImporter.cs
│   ├── RetroPaletteSceneExtractor.cs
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
