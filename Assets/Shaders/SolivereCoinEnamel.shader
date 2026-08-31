Shader "Solivere/Coin Enamel"
{
    Properties
    {
        _FaceTex ("Face", 2D) = "white" {}
        _Gold ("Gold", Color) = (1, 0.78, 0.19, 1)
        _GoldDeep ("Gold Deep", Color) = (0.79, 0.44, 0.03, 1)
        _GoldHighlight ("Gold Highlight", Color) = (1, 0.93, 0.66, 1)
        _LightDirection ("Light Direction", Vector) = (-0.57, 0.74, 0.35, 0)
        _FaceBlend ("Face Blend", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Opaque"
            "Queue"="Geometry"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_FaceTex);
            SAMPLER(sampler_FaceTex);
            float4 _FaceTex_ST;
            float4 _Gold;
            float4 _GoldDeep;
            float4 _GoldHighlight;
            float4 _LightDirection;
            float _FaceBlend;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _FaceTex);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 light = normalize(_LightDirection.xyz);
                float ndotl = saturate(dot(normalize(input.normalWS), light));
                float wrap = saturate(ndotl * 0.72 + 0.28);
                float spec = pow(ndotl, 28.0) * 0.55;
                float4 enamel = lerp(_GoldDeep, _Gold, wrap);
                enamel.rgb = lerp(enamel.rgb, _GoldHighlight.rgb, spec);
                enamel.a = 1;

                if (_FaceBlend > 0.85)
                {
                    float4 face = SAMPLE_TEXTURE2D(_FaceTex, sampler_FaceTex, input.uv);
                    clip(face.a - 0.12);
                    return face;
                }

                if (_FaceBlend > 0.5)
                {
                    float4 face = SAMPLE_TEXTURE2D(_FaceTex, sampler_FaceTex, input.uv);
                    clip(face.a - 0.12);
                    face.rgb *= lerp(0.78, 1.06, wrap);
                    face.rgb = lerp(face.rgb, _GoldHighlight.rgb, spec * 0.22);
                    return face;
                }

                return enamel;
            }
            ENDHLSL
        }
    }

    Fallback Off
}
