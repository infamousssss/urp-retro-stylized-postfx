# URP Retro Stylized PostFX — 特性总览与演进归档 (Feature Archive)

## [当前状态] Play Mode 窗口状态丢失与一键装配按钮修复

- **修改文件**：[RetroStylizedPostFXWindow.cs](Editor/RetroStylizedPostFXWindow.cs)、[RetroStylizedPostFXSetup.cs](Editor/RetroStylizedPostFXSetup.cs)
- **窗口生命周期**：`OnEnable()` 防重复订阅 `EditorApplication.playModeStateChanged`，新增 `OnDisable()` 退订；进入/退出 Play Mode（`EnteredPlayMode` / `EnteredEditMode`）时清空 `m_Controller` 与 `m_SerializedController`，随后 `RefreshTarget()` + `Repaint()`。
- **目标重绑定**：`RefreshTarget()` 通过 `Object.FindAnyObjectByType<RetroStylizedPostFXController>()` 查找；未找到时显式置空两个字段，避免 Unity 伪空比较跳过清理；目标变化、`SerializedObject` 为空或 `targetObject` 失效时重建并重绘。
- **一键装配**：兜底面板按钮调用 `SetupActiveURPRendererAndCamera()` 后立即 `RefreshTarget()` + `Repaint()`；装配函数保留 `void` 签名（兼容 `[MenuItem]` 与现有调用方），无可用相机时输出明确 `Debug.LogWarning` 且不再打印成功日志。
- **验证结果**：Unity 6000.6.6f1 附带 Roslyn 编译全部 9 个 C# 文件 **0 错 0 警**。

> **包名**: `com.retrostylized.urp-postfx` (Unity 6000.0+ / URP 17.0+)
> **当前版本**: `1.3.0`
> **定位**: 完全解耦、零外部依赖的 Unity 6 / URP 17+ Render Graph 三段式风格化后处理管线：**像素化前描边 → 保描边像素化 → 64 色 Oklab 复古色板量化与像素对齐有序抖动**。
> **文档约定**: 本文件仅记录 `urp-retro-stylized-postfx` 滤镜插件自身的功能、参数与版本演进，与体素方块包及其他项目严格隔离。

---

## 一、核心渲染管线架构

三阶段严格按顺序通过 URP 17+ 原生 `RenderGraph` 执行（无需开启 Compatibility Mode，零每帧 GC 分配）：

1. **阶段 1 — 像素化前描边（[RetroStylizedOutline.shader](Shaders/RetroStylizedOutline.shader)，`BeforeRenderingPostProcessing`）**：
   - 全分辨率采样深度与世界法线缓冲，结合距离无关拉普拉斯深度与法线折痕检测。
   - 使用倒数眼空间深度抑制掠射角斜平面误出斑马纹/黑边。
   - 支持描边墨色（`outlineColor`）、不透明度（`outlineOpacity`）与物体表面原色融合比例（`outlineColorTintMix`）。
2. **阶段 2 — 保描边像素化（[RetroStylizedPixelation.shader](Shaders/RetroStylizedPixelation.shader)，`AfterRenderingPostProcessing`）**：
   - 屏幕空间按 `pixelSize`（`1 ~ 16`）分格降采样。
   - 结合描边墨色相似度与亮度加权保留细线条（`preserveOutlineInPixelation`），既能在粗像素颗粒下维持轮廓不断裂，又避免深水与白沫等高对比色块交界被误当作墨线加粗。
3. **阶段 3 — 64 色 Oklab 复古色板 + 像素对齐抖动（[RetroStylizedPalette.shader](Shaders/RetroStylizedPalette.shader)，`AfterRenderingPostProcessing`）**：
   - 位于 URP Post-Processing 之后，避免 Tonemapping / Bloom 污染最终量化颜色。
   - 双 `64 × float4` 缓冲区（`_PaletteLinear` / `_PaletteOklab`）在 Björn Ottosson Oklab 感知空间搜索最近双色，并叠加像素对齐 Bayer 4×4 有序抖动（带死区保护与同色阶校验，防止纯色面起噪或运动闪烁）。
   - 内置鲜艳色相保护（`_ProtectHue`）、高光纯白保护、HDR 峰值等比缩放归一化与纯黑 `pow(0)` 防 NaN 保护，确保水面、花草、冰雪等鲜艳或高亮色域在开启复古色板后不发黑、不发灰。

---

## 二、内置色板体系与自定义提取（上限 64 色）

核心数据位于 [RetroPalettePresets.cs](Runtime/RetroPalettePresets.cs)（`MaxColors = 64`），控制栏分为清晰三区，同时完整保留旧枚举值 `0..4` 兼容已有场景资产：

| 档位分组 | 枚举值 | 预设名称 | 色数 | 视觉定位 |
| :--- | :---: | :--- | :---: | :--- |
| **多色复古（保真 · 48~64 色）** | `0` | `Fantasy`（四季奇幻，默认） | **64 色** | 覆盖青蓝清透水体、冷白冰雪、四季草木、樱粉/枫红的高保真复古 RPG 色域 |
| **多色复古（保真 · 48~64 色）** | `2` | `CozyVintage`（怀旧暖阳） | **56 色** | 胶片绘本暖调，同时保留清爽溪水与四季层次 |
| **多色复古（保真 · 48~64 色）** | `1` | `RetroSciFi`（复古科幻） | **48 色** | PC-98 / 复古赛博霓虹青紫与暖金高对比 |
| **硬核复古（限色 · 8~32 色）** | `5` | `HardcoreFantasy`（硬核奇幻） | **32 色** | 经典 16-bit 主机高浓缩色板，仍保留清晰水体蓝青色阶 |
| **硬核复古（限色 · 8~32 色）** | `6` | `HardcoreVintage`（硬核暖阳） | **32 色** | 强限色暖调复古绘本风 |
| **硬核复古（限色 · 8~32 色）** | `3` | `ClassicHandheld`（经典掌机） | **8 色** | 经典 8 阶橄榄绿掌机 LCD 风格 |
| **自定义色板** | `4` | `Custom`（自定义色板） | **1~64 色** | 一键画面抽色 / Lospec 文件导入 / 贴图提取 / 预设复制 / 8 列色块逐格编辑 |

### 自定义色板四大来源
1. **一键从当前画面提取复古色板（[RetroPaletteSceneExtractor.cs](Editor/RetroPaletteSceneExtractor.cs)）**：
   - 可选提取 **8 / 16 / 32 / 48 / 64 色**，优先捕获当前 SceneView（兜底 `Camera.main`）。
   - 捕获时通过 `RetroStylizedPostFXFeature.BypassForCapture` 临时旁路滤镜（零资产脏写、`finally` 必然恢复），兼容 URP 17 `StandardRequest` 与 `camera.Render()` 兜底。
   - 使用色相/彩度加权 Oklab k-means++ 聚类，保护水面、花朵等小面积鲜艳色不被大面积背景吞没，并按色相明度自动排序写入自定义色板。
2. **Lospec 与通用色板文件导入（[RetroPaletteImporter.cs](Editor/RetroPaletteImporter.cs)）**：支持 `.hex`、`.gpl`、`.pal` 及 `.png` / `.jpg` 色板文件，上限同步扩至 **64 色**。
3. **贴图拖拽提取（`customPaletteTexture`）**：支持直接拖入任意 `Texture2D`（无需勾选 *Read/Write Enabled*），自动均匀采样提取最多 64 色。
4. **预设复制与 8 列可视化编辑**：支持一键复制任一内置预设至自定义色板，在 8 列色块网格中逐色修改、新增、删除与重置（完整支持 `Undo` 与实时刷新 Scene/Game 视图）。

---

## 三、控制器与编辑器参数汇总

入口组件：[RetroStylizedPostFXController.cs](Runtime/RetroStylizedPostFXController.cs)；一键装配：[RetroStylizedPostFXSetup.cs](Editor/RetroStylizedPostFXSetup.cs)；独立控制窗口与 Inspector：[RetroStylizedPostFXWindow.cs](Editor/RetroStylizedPostFXWindow.cs) / [RetroStylizedPostFXControllerEditor.cs](Editor/RetroStylizedPostFXControllerEditor.cs)；双语本地化（`EN / 中文`）：[RetroStylizedPostFXLocalization.cs](Editor/RetroStylizedPostFXLocalization.cs)。

| 分组 | 字段 / 参数 | 范围 / 类型 | 默认值 | 说明 |
| :--- | :--- | :--- | :---: | :--- |
| **阶段开关** | `enableOutline` / `enablePixelation` / `enableRetroPalette` | `bool` | `true` | 三个处理阶段独立开关 |
| **描边** | `outlineThickness` | `0.0 – 8.0` | `2.0` | 像素化前描边宽度 |
| **描边** | `outlineOpacity` | `0.0 – 1.0` | `0.78` | 描边不透明度 |
| **描边** | `outlineColor` | `Color` | `(0.14, 0.11, 0.10)` | 基础墨色 |
| **描边** | `outlineColorTintMix` | `0.0 – 1.0` | `0.35` | 描边与物体表面色调混合比例 |
| **描边** | `depthSensitivity` / `normalSensitivity` | `0–5` / `0–3` | `1.25` / `0.85` | 外轮廓深度与内部折角法线灵敏度 |
| **像素化** | `pixelSize` | `1 – 16` | `3` | 屏幕像素网格尺寸（`1` = 原生分辨率） |
| **像素化** | `preserveOutlineInPixelation` | `0.0 – 1.0` | `0.65` | 粗像素下保留深色描边强度 |
| **复古色板** | `palettePreset` | `RetroPalettePreset (0..6)` | `Fantasy (64)` | 多色/硬核双档预设或 `Custom` |
| **复古色板** | `paletteStrength` | `0.0 – 1.0` | `1.0` | 向复古色板靠拢的混合比例 |
| **复古色板** | `ditherStrength` | `0.0 – 1.0` | `0.45` | 像素对齐 Bayer 4×4 有序抖动强度 |
| **自定义色板** | `customPalette` / `customPaletteTexture` | `Color[<=64]` / `Texture2D` | 起始 8 色 | 自定义色板数组与来源贴图 |
| **预览** | `applyInSceneView` | `bool` | `true` | 控制 Scene 视图是否同步显示滤镜 |

---

## 四、变更日志 (Changelog)

- **未发版修复（Play Mode 窗口状态刷新）**：修复进入/退出 Play Mode 后控制窗口可能停留在「一键挂载并配置...」兜底面板且按钮无响应的问题；补充 `playModeStateChanged` 安全订阅/退订、销毁对象包装显式清理与目标重绑定，完善一键装配无相机场景的告警日志。
- **v1.3.0（64 色复古色板升级、多色/硬核双档控制栏、水体防发黑修复与一键画面抽色）**：
  - **64 色容量与水体保色修复**：[RetroPalettePresets.cs](Runtime/RetroPalettePresets.cs) 与 [RetroStylizedPalette.shader](Shaders/RetroStylizedPalette.shader) 容量从 32 色扩至 **64 色**（`_PaletteLinear[64]` / `_PaletteOklab[64]`），加入色相保护（`_ProtectHue`）、高光纯白保护、HDR 峰值等比归一化与纯黑防 NaN 保护；[RetroStylizedOutline.shader](Shaders/RetroStylizedOutline.shader) 改用倒数眼空间深度修掠射角误描边；[RetroStylizedPixelation.shader](Shaders/RetroStylizedPixelation.shader) 加入墨色与亮度加权，防止深水与白沫边缘被误加粗。
  - **多色/硬核双档预设与向下兼容**：保留原枚举 `0..4` 不变，重构 `Fantasy (64)`、`CozyVintage (56)`、`RetroSciFi (48)` 组成**多色复古档**，新增 `HardcoreFantasy = 5 (32)`、`HardcoreVintage = 6 (32)` 并同 `ClassicHandheld (8)` 组成**硬核复古档**；在 `RetroPalettePresets` 中提供统一分组元数据与色数查询接口。
  - **零依赖通用一键画面提取色板**：新增 [RetroPaletteSceneExtractor.cs](Editor/RetroPaletteSceneExtractor.cs)（对其他包 0 依赖）与 `RetroStylizedPostFXFeature.BypassForCapture` 无脏写临时旁路，支持按 `8 / 16 / 32 / 48 / 64` 色一键提取当前视图复古色板；同步将 [RetroPaletteImporter.cs](Editor/RetroPaletteImporter.cs) 的 `.hex/.gpl/.pal/.png` 与 `Texture2D` 导入上限提升至 64 色。
  - **双语控制栏与 8 列可视化编辑网格**：[RetroStylizedPostFXControllerEditor.cs](Editor/RetroStylizedPostFXControllerEditor.cs)、[RetroStylizedPostFXWindow.cs](Editor/RetroStylizedPostFXWindow.cs) 与 [RetroStylizedPostFXLocalization.cs](Editor/RetroStylizedPostFXLocalization.cs) 升级为三区布局（多色复古 / 硬核复古 / 一键提取与自定义色板），补齐多行色带预览、预设快捷复制、8 列可增删改重置色块网格及完整 `Undo` 与即时视图重绘。
  - **GitHub 图文展示全套重制（[README.md](README.md) & `Documentation~/images/`）**：在同一座四季微缩岛场景（含青蓝水池、2×2 瀑布、春樱、夏草、秋枫与冬雪冰川）下重拍全部 7 张旧静态图，新增 `preset_hardcore_fantasy.png`、`preset_hardcore_vintage.png` 与 `feature_scene_extract.png`（原图 vs 一键提取 48 色 vs 16 色含实采色带），完整呈现多色复古、硬核复古与一键画面抽色能力（保留原 `motion_preview.gif`）。
  - **验证结果**：Unity 6000.6.6f1 / URP 17.6.0 下 Roslyn 编译全部 9 个 C# 文件 **0 错 0 警**，D3DCompiler 编译 12 组 Shader 变体全过；独立 Unity 6000.6 真机 D3D11 GPU 验收 **31/31 项全通过**（3 个 Shader 零报错、6 组预设色数与解析全过、64 色贴图导入通过、`Fantasy 64` / `HardcoreFantasy 32` / 一键画面抽色下水面均保持自然青蓝不发黑不发灰、`BypassForCapture` 正确复位）。
- **v1.2.1（自定义色板即时重绘与文档完善）**：修复自定义色板提取/导入/复制按钮点击后未即时刷新视图的问题；完善中英文 README、动态预览 GIF、Lospec 导入说明与兼容性指引。
- **v1.0.0 – v1.2.0（初始发布与双语面板）**：建立 Unity 6 / URP 17+ Render Graph 三段式描边/像素化/Oklab 色板管线、一键 URP 装配工具、中英双语总控面板与 Lospec `.hex/.gpl/.pal/.png` 色板导入。
