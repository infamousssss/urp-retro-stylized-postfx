Shader "Hidden/RetroStylizedPostFX/Outline"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.14, 0.11, 0.10, 1)
        _OutlineThickness ("Outline Thickness", Float) = 2.0
        _OutlineOpacity ("Outline Opacity", Float) = 0.78
        _ColorTintMix ("Color Tint Mix", Float) = 0.35
        _DepthSensitivity ("Depth Sensitivity", Float) = 1.25
        _NormalSensitivity ("Normal Sensitivity", Float) = 0.85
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
            Name "RetroStylizedOutlinePass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineThickness;
                float _OutlineOpacity;
                float _ColorTintMix;
                float _DepthSensitivity;
                float _NormalSensitivity;
                float4 _TargetTexelSize;
            CBUFFER_END

            float GetEyeDepth(float2 uv, out bool isSky)
            {
                float raw = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    isSky = raw <= 1e-5;
                    float orthoRaw = 1.0 - raw;
                #else
                    isSky = raw >= (1.0 - 1e-5);
                    float orthoRaw = raw;
                #endif

                if (unity_OrthoParams.w > 0.5)
                    return lerp(_ProjectionParams.y, _ProjectionParams.z, orthoRaw);
                return LinearEyeDepth(raw, _ZBufferParams);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;

                half3 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
                if (_OutlineThickness <= 0.001 || _OutlineOpacity <= 0.001)
                    return half4(col, 1.0);

                float2 texel = (_TargetTexelSize.x > 0.0) ? _TargetTexelSize.xy : _BlitTexture_TexelSize.xy;
                if (texel.x <= 0.0)
                    texel = rcp(_ScreenParams.xy);

                float r = max(0.5, _OutlineThickness * 0.5);

                float2 offsets[4] = {
                    float2(r, 0.0) * texel,
                    float2(0.0, r) * texel,
                    float2(r, r) * texel,
                    float2(r, -r) * texel
                };

                bool skyC;
                float dC = GetEyeDepth(uv, skyC);
                float3 nC = SampleSceneNormals(uv);
                bool hasNormalC = dot(nC, nC) > 0.01;
                if (hasNormalC)
                    nC = normalize(nC);

                float maxDepthDiff = 0.0;
                float maxNormDiff = 0.0;
                bool allSky = skyC;

                UNITY_UNROLL
                for (int i = 0; i < 4; i++)
                {
                    float2 uvA = clamp(uv + offsets[i], texel * 0.5, 1.0 - texel * 0.5);
                    float2 uvB = clamp(uv - offsets[i], texel * 0.5, 1.0 - texel * 0.5);

                    bool skyA, skyB;
                    float dA = GetEyeDepth(uvA, skyA);
                    float dB = GetEyeDepth(uvB, skyB);
                    allSky = allSky && skyA && skyB;

                    if (!(skyC && skyA && skyB))
                    {
                        bool anySkyMismatch = (skyC != skyA) || (skyC != skyB);
                        // Reciprocal eye depth is affine across a projected plane.
                        float planeDepth = unity_OrthoParams.w > 0.5
                            ? 0.5 * (dA + dB)
                            : (2.0 * dA * dB) / max(dA + dB, 1e-5);
                        float metric = anySkyMismatch
                            ? 10.0
                            : (abs(planeDepth - dC) / (1.0 + dC * 0.035));
                        maxDepthDiff = max(maxDepthDiff, metric);
                    }

                    if (hasNormalC)
                    {
                        float3 nA = SampleSceneNormals(uvA);
                        float3 nB = SampleSceneNormals(uvB);
                        if (dot(nA, nA) > 0.01)
                        {
                            nA = normalize(nA);
                            maxNormDiff = max(maxNormDiff, 1.0 - dot(nC, nA));
                        }
                        if (dot(nB, nB) > 0.01)
                        {
                            nB = normalize(nB);
                            maxNormDiff = max(maxNormDiff, 1.0 - dot(nC, nB));
                        }
                    }
                }

                float depthEdge = allSky ? 0.0 : smoothstep(0.30, 0.62, maxDepthDiff * _DepthSensitivity);
                float normalEdge = smoothstep(0.38, 0.80, maxNormDiff * _NormalSensitivity);
                float edge = saturate(max(depthEdge, normalEdge));

                half3 ink = lerp(_OutlineColor.rgb, col * _OutlineColor.rgb * 1.45, (half)_ColorTintMix);
                half3 outCol = lerp(col, ink, (half)(edge * _OutlineOpacity));
                return half4(outCol, 1.0);
            }
            ENDHLSL
        }
    }
}
