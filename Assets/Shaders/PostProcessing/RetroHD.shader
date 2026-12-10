
/*
 * Author: Murillo Gomes Yonamine
 * Date: 09/12/2026
 * Description: Suavização de imagem e difusão luminosa.
 */

Shader "SenacJam/PostProcessing/RetroHD"
{
    Properties
    {
        _Softness ("Softness", Range(0, 1)) = 0.25
        _SoftRadius ("Softness Radius", Range(0, 3)) = 1

        _Diffusion ("Diffusion", Range(0, 1)) = 0.15
        _DiffusionRadius ("Diffusion Radius", Range(0, 12)) = 4
        _Threshold ("Diffusion Threshold", Range(0, 2)) = 0.5
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "RetroHD"

            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Softness;
                float _SoftRadius;
                float _Diffusion;
                float _DiffusionRadius;
                float _Threshold;
            CBUFFER_END

            float3 SampleColor(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(
                    _BlitTexture,
                    sampler_LinearClamp,
                    uv
                ).rgb;
            }

            float3 SampleHighlights(float2 uv)
            {
                float3 color = SampleColor(uv);

                float luminance = dot(
                    color,
                    float3(0.2126, 0.7152, 0.0722)
                );

                float weight = smoothstep(
                    _Threshold,
                    _Threshold + 0.5,
                    luminance
                );

                return color * weight;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                float2 texel = _BlitTexture_TexelSize.xy;

                float3 original = SampleColor(uv);

                // Soft Image Filter

                float2 s = texel * _SoftRadius;

                float3 soft = original * 4.0;

                soft += SampleColor(uv + float2(s.x, 0));
                soft += SampleColor(uv - float2(s.x, 0));
                soft += SampleColor(uv + float2(0, s.y));
                soft += SampleColor(uv - float2(0, s.y));

                soft /= 8.0;

                float3 color = lerp(original, soft, _Softness);

                // Diffusion Filter

                float2 d = texel * _DiffusionRadius;

                float3 diffusion = 0;

                diffusion += SampleHighlights(uv + float2(d.x, 0));
                diffusion += SampleHighlights(uv - float2(d.x, 0));
                diffusion += SampleHighlights(uv + float2(0, d.y));
                diffusion += SampleHighlights(uv - float2(0, d.y));

                diffusion += SampleHighlights(uv + d * 0.7071);
                diffusion += SampleHighlights(uv - d * 0.7071);

                diffusion += SampleHighlights(
                    uv + float2(d.x, -d.y) * 0.7071
                );

                diffusion += SampleHighlights(
                    uv + float2(-d.x, d.y) * 0.7071
                );

                diffusion /= 8.0;

                color += diffusion * _Diffusion;

                return half4(color, 1);
            }

            ENDHLSL
        }
    }
}
