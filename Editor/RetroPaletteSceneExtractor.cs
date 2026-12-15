using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Rendering;

namespace RetroStylizedPostFX.Editor
{
    internal static class RetroPaletteSceneExtractor
    {
        private const int HueGroups = 12;
        private const int LloydIterations = 14;

        private struct ColorBin
        {
            public Vector3 linearSum;
            public int count;
        }

        private struct Sample
        {
            public Vector3 lab;
            public float weight;
            public int hueGroup;
        }

        internal static int ExtractInto(RetroStylizedPostFXController controller, int count, Camera camera = null)
        {
            if (controller == null)
                throw new ArgumentNullException(nameof(controller));

            camera = camera != null ? camera : FindCaptureCamera();
            if (camera == null)
                throw new InvalidOperationException(RetroStylizedPostFXLocalization.NoCaptureCamera);

            Color[] palette = Quantize(Capture(camera), count, QualitySettings.activeColorSpace);
            if (palette.Length == 0)
                throw new InvalidOperationException(RetroStylizedPostFXLocalization.NoCapturePixels);

            Undo.RecordObject(controller, RetroStylizedPostFXLocalization.ExtractPaletteUndo);
            controller.customPalette = palette;
            controller.palettePreset = RetroPalettePreset.Custom;
            PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
            EditorUtility.SetDirty(controller);
            RepaintPreviews();
            return palette.Length;
        }

        [InitializeOnLoadMethod]
        private static void RegisterUndoRepaint()
        {
            Undo.undoRedoPerformed += RepaintPreviews;
        }

        internal static void QueueExtraction(RetroStylizedPostFXController controller, int count)
        {
            EditorApplication.delayCall += () =>
            {
                if (controller == null)
                    return;

                try
                {
                    ExtractInto(controller, count);
                }
                catch (Exception exception)
                {
                    EditorUtility.DisplayDialog(RetroStylizedPostFXLocalization.ExtractionFailed,
                        exception.Message, RetroStylizedPostFXLocalization.Confirm);
                }
            };
        }

        internal static void RepaintPreviews()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
            InternalEditorUtility.RepaintAllViews();
        }

        private static Camera FindCaptureCamera()
        {
            SceneView view = SceneView.lastActiveSceneView;
            if (view == null && SceneView.sceneViews.Count > 0)
                view = SceneView.sceneViews[0] as SceneView;
            return view != null && view.camera != null ? view.camera : Camera.main;
        }

        private static Color[] Capture(Camera camera)
        {
            float aspect = Mathf.Max(0.01f, camera.aspect);
            int width = Mathf.Clamp(Mathf.RoundToInt(180f * aspect), 1, 320);
            int height = Mathf.Clamp(Mathf.RoundToInt(width / aspect), 1, 180);
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            CameraType previousType = camera.cameraType;
            bool previousBypass = RetroStylizedPostFXFeature.BypassForCapture;
            RenderTexture renderTarget = null;
            Texture2D readback = null;
            try
            {
                renderTarget = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                readback = new Texture2D(width, height, TextureFormat.RGBAHalf, false, true);
                var request = new RenderPipeline.StandardRequest { destination = renderTarget };
                RetroStylizedPostFXFeature.BypassForCapture = true;
                if (RenderPipeline.SupportsRenderRequest(camera, request))
                {
                    RenderPipeline.SubmitRenderRequest(camera, request);
                }
                else
                {
                    camera.targetTexture = renderTarget;
                    camera.Render();
                }

                RenderTexture.active = renderTarget;
                readback.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                return readback.GetPixels();
            }
            finally
            {
                RetroStylizedPostFXFeature.BypassForCapture = previousBypass;
                if (camera != null)
                {
                    if (camera.targetTexture != previousTarget)
                        camera.targetTexture = previousTarget;
                    if (camera.cameraType != previousType)
                        camera.cameraType = previousType;
                }
                RenderTexture.active = previousActive;
                if (renderTarget != null)
                    RenderTexture.ReleaseTemporary(renderTarget);
                if (readback != null)
                    UnityEngine.Object.DestroyImmediate(readback);
            }
        }

        internal static Color[] Quantize(Color[] pixels, int count, ColorSpace colorSpace)
        {
            var bins = new Dictionary<int, ColorBin>();
            foreach (Color pixel in pixels)
            {
                // Capture reads a floating-point target with no hardware sRGB conversion.
                Color linear = colorSpace == ColorSpace.Linear ? pixel : pixel.linear;
                if (!(linear.r < float.PositiveInfinity && linear.g < float.PositiveInfinity && linear.b < float.PositiveInfinity))
                    continue;

                float peak = Mathf.Max(1f, Mathf.Max(linear.r, Mathf.Max(linear.g, linear.b)));
                linear = new Color(Mathf.Clamp01(linear.r / peak), Mathf.Clamp01(linear.g / peak), Mathf.Clamp01(linear.b / peak));
                Color srgb = linear.gamma;
                int key = (Mathf.RoundToInt(srgb.r * 63f) << 12)
                    | (Mathf.RoundToInt(srgb.g * 63f) << 6)
                    | Mathf.RoundToInt(srgb.b * 63f);
                bins.TryGetValue(key, out ColorBin bin);
                bin.linearSum += new Vector3(linear.r, linear.g, linear.b);
                bin.count++;
                bins[key] = bin;
            }

            if (bins.Count == 0)
                return Array.Empty<Color>();

            var samples = new List<Sample>(bins.Count);
            var hueMass = new float[HueGroups + 1];
            int shadow = 0;
            int highlight = 0;
            float darkest = float.PositiveInfinity;
            float brightestNeutral = float.NegativeInfinity;
            foreach (ColorBin bin in bins.Values)
            {
                Vector3 rgb = bin.linearSum / bin.count;
                Vector3 lab = RetroPalettePresets.LinearRGBToOklab(rgb.x, rgb.y, rgb.z);
                float chroma = Chroma(lab);
                float weight = Mathf.Sqrt(bin.count) * (1f + 12f * chroma);
                int group = HueGroup(lab);
                hueMass[group] += weight;
                if (lab.x < darkest)
                {
                    darkest = lab.x;
                    shadow = samples.Count;
                }
                float highlightScore = lab.x - 0.9f * chroma;
                if (highlightScore > brightestNeutral)
                {
                    brightestNeutral = highlightScore;
                    highlight = samples.Count;
                }
                samples.Add(new Sample { lab = lab, weight = weight, hueGroup = group });
            }

            // Temper large color families so tiny saturated regions can compete for centers.
            for (int i = 0; i < samples.Count; i++)
            {
                Sample sample = samples[i];
                sample.weight /= Mathf.Sqrt(hueMass[sample.hueGroup]);
                samples[i] = sample;
            }

            int centerCount = Mathf.Min(Mathf.Clamp(count, 1, RetroPalettePresets.MaxColors), samples.Count);
            var centers = new Vector3[centerCount];
            if (centerCount == samples.Count)
            {
                for (int i = 0; i < centerCount; i++)
                    centers[i] = samples[i].lab;
            }
            else
            {
                int fixedCount = SeedCenters(samples, centers, shadow, highlight);
                RefineCenters(samples, centers, fixedCount);
            }

            Array.Sort(centers, CompareSwatches);
            var palette = new Color[centerCount];
            for (int i = 0; i < centerCount; i++)
                palette[i] = ToSrgb(centers[i]);
            return palette;
        }

        private static int SeedCenters(List<Sample> samples, Vector3[] centers, int shadow, int highlight)
        {
            if (centers.Length == 1)
            {
                centers[0] = samples[highlight].lab;
                return 0;
            }

            centers[0] = samples[shadow].lab;
            int seeded = 1;
            if (highlight != shadow)
                centers[seeded++] = samples[highlight].lab;

            int fixedCount = seeded;
            var nearest = new float[samples.Count];
            for (int i = 0; i < nearest.Length; i++)
            {
                Vector3 lab = samples[i].lab;
                nearest[i] = Mathf.Min(Distance(lab, centers[0]), Distance(lab, centers[seeded - 1]));
            }

            var random = new System.Random(62413);
            for (; seeded < centers.Length; seeded++)
            {
                double total = 0;
                for (int i = 0; i < nearest.Length; i++)
                    total += nearest[i] * samples[i].weight;

                double threshold = random.NextDouble() * total;
                int selected = samples.Count - 1;
                for (int i = 0; i < nearest.Length; i++)
                {
                    threshold -= nearest[i] * samples[i].weight;
                    if (threshold < 0)
                    {
                        selected = i;
                        break;
                    }
                }

                centers[seeded] = samples[selected].lab;
                for (int i = 0; i < nearest.Length; i++)
                    nearest[i] = Mathf.Min(nearest[i], Distance(samples[i].lab, centers[seeded]));
            }
            return fixedCount;
        }

        private static void RefineCenters(List<Sample> samples, Vector3[] centers, int fixedCount)
        {
            var sums = new Vector3[centers.Length];
            var weights = new float[centers.Length];
            for (int iteration = 0; iteration < LloydIterations; iteration++)
            {
                Array.Clear(sums, 0, sums.Length);
                Array.Clear(weights, 0, weights.Length);
                foreach (Sample sample in samples)
                {
                    int best = 0;
                    float bestDistance = Distance(sample.lab, centers[0]);
                    for (int i = 1; i < centers.Length; i++)
                    {
                        float distance = Distance(sample.lab, centers[i]);
                        if (distance < bestDistance)
                        {
                            best = i;
                            bestDistance = distance;
                        }
                    }
                    sums[best] += sample.lab * sample.weight;
                    weights[best] += sample.weight;
                }

                float movement = 0f;
                for (int i = fixedCount; i < centers.Length; i++)
                {
                    if (weights[i] <= 0f)
                        continue;

                    Vector3 next = sums[i] / weights[i];
                    movement = Mathf.Max(movement, Distance(next, centers[i]));
                    centers[i] = next;
                }

                if (movement < 1e-8f)
                    break;
            }
        }

        private static float Distance(Vector3 a, Vector3 b)
        {
            Vector3 delta = a - b;
            return delta.x * delta.x + 1.65f * (delta.y * delta.y + delta.z * delta.z);
        }

        private static float Chroma(Vector3 lab) => Mathf.Sqrt(lab.y * lab.y + lab.z * lab.z);

        private static int HueGroup(Vector3 lab)
        {
            if (Chroma(lab) < 0.027f)
                return 0;
            float sector = Mathf.Atan2(lab.z, lab.y) * (HueGroups / (2f * Mathf.PI));
            return 1 + (Mathf.FloorToInt(sector + 0.5f) + HueGroups) % HueGroups;
        }

        private static int CompareSwatches(Vector3 first, Vector3 second)
        {
            int byHue = HueGroup(first).CompareTo(HueGroup(second));
            return byHue != 0 ? byHue : first.x.CompareTo(second.x);
        }

        private static Color ToSrgb(Vector3 lab)
        {
            Color linear = RetroPalettePresets.OklabToLinearRGB(lab);
            if (!InGamut(linear))
            {
                float low = 0f;
                float high = 1f;
                for (int i = 0; i < 10; i++)
                {
                    float scale = (low + high) * 0.5f;
                    Color candidate = RetroPalettePresets.OklabToLinearRGB(new Vector3(lab.x, lab.y * scale, lab.z * scale));
                    if (InGamut(candidate))
                        low = scale;
                    else
                        high = scale;
                }
                linear = RetroPalettePresets.OklabToLinearRGB(new Vector3(lab.x, lab.y * low, lab.z * low));
            }
            return new Color(Mathf.Clamp01(linear.r), Mathf.Clamp01(linear.g), Mathf.Clamp01(linear.b)).gamma;
        }

        private static bool InGamut(Color rgb)
        {
            return rgb.r >= 0f && rgb.r <= 1f && rgb.g >= 0f && rgb.g <= 1f && rgb.b >= 0f && rgb.b <= 1f;
        }
    }
}
