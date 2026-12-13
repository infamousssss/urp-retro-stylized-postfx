Shader "Hidden/RetroStylizedPostFX/RetroPalette"
{
    Properties
    {
        _PaletteCount ("Palette Color Count", Float) = 30
        _PaletteStrength ("Palette Blend Strength", Range(0, 1)) = 1.0
        _DitherStrength ("Ordered Dither Strength", Range(0, 1)) = 0.45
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
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // Declared outside UnityPerMaterial CBUFFER for clean Material.SetVectorArray support in URP 17
            float4 _PaletteLinear[32];
            float4 _PaletteOklab[32];

            CBUFFER_START(UnityPerMaterial)
                float _PaletteCount;
                float _PaletteStrength;
                float _DitherStrength;
                float _PixelSize;
                float4 _TargetTexelSize;
            CBUFFER_END

            float SafeCbrt(float x)
            {
                return (x >= 0.0) ? pow(max(x, 1e-7), 1.0 / 3.0) : -pow(max(-x, 1e-7), 1.0 / 3.0);
            }

            float3 LinearRGBToOklab(float3 c)
            {
                float r = max(c.r, 0.0);
                float g = max(c.g, 0.0);
                float b = max(c.b, 0.0);

                float l = 0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b;
                float m = 0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b;
                float s = 0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b;

                float l_ = SafeCbrt(l);
                float m_ = SafeCbrt(m);
                float s_ = SafeCbrt(s);

                return float3(
                    0.2104542553 * l_ + 0.7936177850 * m_ - 0.0040720468 * s_,
                    1.9779984951 * l_ - 2.4285922050 * m_ + 0.4505937099 * s_,
                    0.0259040371 * l_ + 0.7827717662 * m_ - 0.8086757660 * s_);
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

                float3 srcLin = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb;
                int count = min(32, (int)round(_PaletteCount));
                if (_PaletteStrength <= 0.001 || count < 1)
                    return half4(srcLin, 1.0);

                float3 lab = LinearRGBToOklab(srcLin);

                int idx1 = 0;
                int idx2 = 0;
                float bestDist1 = 1e9;
                float bestDist2 = 1e9;

                for (int i = 0; i < 32; i++)
                {
                    if (i >= count)
                        break;

                    float3 diff = (lab - _PaletteOklab[i].xyz) * float3(1.0, 1.15, 1.15);
                    float d2 = dot(diff, diff);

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

                    float pairDist = length(_PaletteOklab[idx1].xyz - _PaletteOklab[idx2].xyz);
                    if (ditherT > 0.001 && pairDist < 0.38)
                    {
                        float px = max(1.0, round(_PixelSize));
                        float2 screenSize = (_TargetTexelSize.z > 0.5) ? _TargetTexelSize.zw : _ScreenParams.xy;
                        uint2 cell = (uint2)floor(uv * screenSize / px);
                        float bayer01 = GetBayer4x4(cell);
                        if (ditherT * 0.5 > bayer01)
                            chosen = _PaletteLinear[idx2].rgb;
                    }
                }

                return half4(lerp(srcLin, chosen, _PaletteStrength), 1.0);
            }
            ENDHLSL
        }
    }
}
