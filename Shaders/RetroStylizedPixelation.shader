Shader "Hidden/RetroStylizedPostFX/Pixelation"
{
    Properties
    {
        _PixelSize ("Pixel Grain Size", Float) = 3.0
        _PreserveOutline ("Preserve Outline Strength", Float) = 0.65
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
                float4 _TargetTexelSize;
            CBUFFER_END

            half Luminance709(half3 c)
            {
                return dot(c, half3(0.2126h, 0.7152h, 0.0722h));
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

                half3 c0 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv0).rgb;
                half3 c1 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv1).rgb;
                half3 c2 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv2).rgb;
                half3 c3 = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv3).rgb;

                half3 avgCol = (c0 + c1 + c2 + c3) * 0.25h;
                half lAvg = Luminance709(avgCol);

                half3 darkCol = c0;
                half lMin = Luminance709(c0);

                half l1 = Luminance709(c1);
                if (l1 < lMin) { lMin = l1; darkCol = c1; }

                half l2 = Luminance709(c2);
                if (l2 < lMin) { lMin = l2; darkCol = c2; }

                half l3 = Luminance709(c3);
                if (l3 < lMin) { lMin = l3; darkCol = c3; }

                half contrast = saturate((lAvg - lMin) * 4.5h);
                half3 finalCol = lerp(avgCol, darkCol, (half)_PreserveOutline * contrast);
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }
    }
}
