Shader "Hidden/RetroStylizedPostFX/Pixelation"
{
    Properties
    {
        _PixelSize ("Pixel Grain Size", Float) = 3.0
        _PreserveOutline ("Preserve Outline Strength", Float) = 0.65
        _OutlineInk ("Outline Ink", Color) = (0.14, 0.11, 0.10, 1)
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
            Name "RetroStylizedPixelationPass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _PixelSize;
                float _PreserveOutline;
                float4 _OutlineInk;
                float4 _TargetTexelSize;
            CBUFFER_END

            float Luminance709(float3 c)
            {
                return dot(c, float3(0.2126, 0.7152, 0.0722));
            }

            float InkCoverage(float3 color)
            {
                // A dark water or foam-transition sample is not automatically outline ink.
                float3 ink = max(_OutlineInk.rgb, 0.0);
                float luma = Luminance709(color);
                float inkLuma = Luminance709(ink);
                float3 difference = color - ink * luma / max(inkLuma, 0.001);
                float hueError = length(difference) / max(luma, 0.01);
                return (1.0 - smoothstep(0.35, 0.9, hueError))
                    * (1.0 - smoothstep(inkLuma + 0.025, inkLuma + 0.10, luma));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;

                float px = max(1.0, round(_PixelSize));
                if (px <= 1.01)
                    return half4(SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb, 1.0);

                float2 screenSize = (_TargetTexelSize.z > 0.5) ? _TargetTexelSize.zw : _ScreenParams.xy;
                float2 texel = rcp(screenSize);

                float2 cellIdx = floor(uv * screenSize / px);
                float2 cellCenterUV = (cellIdx + 0.5) * px * texel;

                float2 subStep = 0.25 * px * texel;
                float2 uv0 = clamp(cellCenterUV + float2(-subStep.x, -subStep.y), texel * 0.5, 1.0 - texel * 0.5);
                float2 uv1 = clamp(cellCenterUV + float2( subStep.x, -subStep.y), texel * 0.5, 1.0 - texel * 0.5);
                float2 uv2 = clamp(cellCenterUV + float2(-subStep.x,  subStep.y), texel * 0.5, 1.0 - texel * 0.5);
                float2 uv3 = clamp(cellCenterUV + float2( subStep.x,  subStep.y), texel * 0.5, 1.0 - texel * 0.5);

                float3 c0 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv0).rgb;
                float3 c1 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv1).rgb;
                float3 c2 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv2).rgb;
                float3 c3 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv3).rgb;

                float3 avgCol = (c0 + c1 + c2 + c3) * 0.25;
                if (_PreserveOutline <= 0.001)
                    return half4(avgCol, 1.0);

                float3 darkCol = c0;
                float lMin = Luminance709(c0);

                float l1 = Luminance709(c1);
                if (l1 < lMin) { lMin = l1; darkCol = c1; }

                float l2 = Luminance709(c2);
                if (l2 < lMin) { lMin = l2; darkCol = c2; }

                float l3 = Luminance709(c3);
                if (l3 < lMin) { lMin = l3; darkCol = c3; }

                float contrast = saturate((Luminance709(avgCol) - lMin) * 4.5);
                float3 finalCol = lerp(avgCol, darkCol, _PreserveOutline * contrast * InkCoverage(darkCol));
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }
    }
}
