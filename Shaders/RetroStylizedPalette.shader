Shader "Hidden/RetroStylizedPostFX/RetroPalette"
{
    Properties
    {
        _PaletteCount ("Palette Color Count", Float) = 64
        _PaletteStrength ("Palette Blend Strength", Range(0, 1)) = 1.0
        _DitherStrength ("Ordered Dither Strength", Range(0, 1)) = 0.45
        _ProtectHue ("Protect Chromatic Hues", Float) = 1.0
        _PixelSize ("Pixel Grid Alignment Size", Float) = 3.0
        _TargetTexelSize ("Target Texel Size", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "RetroStylizedPalettePass"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // Declared outside UnityPerMaterial CBUFFER for clean Material.SetVectorArray support in URP 17
            float4 _PaletteLinear[64];
            float4 _PaletteOklab[64]; // L, a, b, chroma

            CBUFFER_START(UnityPerMaterial)
                float _PaletteCount;
                float _PaletteStrength;
                float _DitherStrength;
                float _ProtectHue;
                float _PixelSize;
                float4 _TargetTexelSize;
            CBUFFER_END

            // Keep the matrices and input clamp identical to RetroPalettePresets.cs.
            float3 LinearRGBToOklab(float3 c)
            {
                float r = max(c.r, 0.0);
                float g = max(c.g, 0.0);
                float b = max(c.b, 0.0);

                float l = 0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b;
                float m = 0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b;
                float s = 0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b;

                float l_ = (l > 0.0) ? pow(l, 1.0 / 3.0) : 0.0;
                float m_ = (m > 0.0) ? pow(m, 1.0 / 3.0) : 0.0;
                float s_ = (s > 0.0) ? pow(s, 1.0 / 3.0) : 0.0;

                return float3(
                    0.2104542553 * l_ + 0.7936177850 * m_ - 0.0040720468 * s_,
                    1.9779984951 * l_ - 2.4285922050 * m_ + 0.4505937099 * s_,
                    0.0259040371 * l_ + 0.7827717662 * m_ - 0.8086757660 * s_);
            }

            bool SameDitherRamp(float4 first, float4 second)
            {
                if (length(first.xyz - second.xyz) > 0.20)
                    return false;
                if (max(first.w, second.w) < 0.038)
                    return true;
                return min(first.w, second.w) >= 0.022
                    && dot(first.yz, second.yz) >= 0.89 * first.w * second.w;
            }

            float GetBayer4x4(uint2 cell)
            {
                static const float kBayer[16] = {
                     0.0,  8.0,  2.0, 10.0,
                    12.0,  4.0, 14.0,  6.0,
                     3.0, 11.0,  1.0,  9.0,
                    15.0,  7.0, 13.0,  5.0
                };
                uint idx = ((cell.y & 3u) << 2u) | (cell.x & 3u);
                return (kBayer[idx] + 0.5) / 16.0;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;

                float3 source = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb;
                int count = min(64, (int)round(_PaletteCount));
                if (_PaletteStrength <= 0.001 || count < 1)
                    return half4(source, 1.0);

                float3 srcLin = source;
                #if defined(UNITY_COLORSPACE_GAMMA)
                    srcLin = SRGBToLinear(max(source, 0.0));
                #endif
                // Fit HDR values with a shared scale to retain RGB ratios before matching.
                float peak = max(srcLin.r, max(srcLin.g, srcLin.b));
                float3 lab = LinearRGBToOklab(srcLin / max(peak, 1.0));
                float chroma = length(lab.yz);
                float hueGuard = _ProtectHue * smoothstep(0.025, 0.055, chroma) * smoothstep(0.17, 0.30, lab.x);
                float chromaFloor = min(0.055, chroma * 0.55);
                float highlightGuard = _ProtectHue * smoothstep(0.91, 0.98, lab.x)
                    * (1.0 - smoothstep(0.018, 0.038, chroma));

                int idx1 = 0;
                int idx2 = 0;
                float bestDist1 = 1e9;
                float bestDist2 = 1e9;

                UNITY_LOOP
                for (int i = 0; i < count; i++)
                {
                    float4 candidate = _PaletteOklab[i];
                    float3 diff = (lab - candidate.xyz) * float3(1.0, 1.25, 1.25);
                    float d2 = dot(diff, diff);
                    bool inHue = candidate.w >= chromaFloor
                        && dot(lab.yz, candidate.yz) >= 0.62 * chroma * candidate.w
                        && candidate.x >= lab.x - 0.19;
                    d2 += inHue ? 0.0 : 0.35 * hueGuard;
                    d2 += candidate.x >= 0.9 && candidate.w < 0.035 ? 0.0 : 0.30 * highlightGuard;

                    if (d2 < bestDist1)
                    {
                        bestDist2 = bestDist1;
                        idx2 = idx1;
                        bestDist1 = d2;
                        idx1 = i;
                    }
                    else if (d2 < bestDist2)
                    {
                        bestDist2 = d2;
                        idx2 = i;
                    }
                }

                float3 chosen = _PaletteLinear[idx1].rgb;
                if (count > 1 && _DitherStrength > 0.001)
                {
                    float dist1 = sqrt(bestDist1);
                    float dist2 = sqrt(bestDist2);
                    float ratio = dist1 / max(dist1 + dist2, 1e-5);
                    float deadzone = lerp(0.50, 0.16, saturate(_DitherStrength));
                    float ditherT = saturate((ratio - deadzone) / max(0.50 - deadzone, 1e-4));

                    if (ditherT > 0.001 && SameDitherRamp(_PaletteOklab[idx1], _PaletteOklab[idx2]))
                    {
                        float px = max(1.0, round(_PixelSize));
                        float2 screenSize = (_TargetTexelSize.z > 0.5) ? _TargetTexelSize.zw : _ScreenParams.xy;
                        uint2 cell = (uint2)floor(uv * screenSize / px);
                        float bayer01 = GetBayer4x4(cell);
                        if (ditherT * 0.5 > bayer01)
                            chosen = _PaletteLinear[idx2].rgb;
                    }
                }

                #if defined(UNITY_COLORSPACE_GAMMA)
                    chosen = LinearToSRGB(chosen);
                #endif
                return half4(lerp(source, chosen, _PaletteStrength), 1.0);
            }
            ENDHLSL
        }
    }
}
