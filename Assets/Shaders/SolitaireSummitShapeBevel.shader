Shader "SolitaireSummit/Shape Bevel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BevelStrength ("Bevel Strength", Range(0, 1)) = 0.78
        _GlossStrength ("Gloss Strength", Range(0, 1)) = 0.58
        _EdgeDarkness ("Edge Darkness", Range(0, 1)) = 0.58
        _SurfaceStrength ("Surface Strength", Range(0, 1)) = 0.72
        _SpecularStrength ("Specular Strength", Range(0, 1)) = 0.62
        _SampleScale ("Sample Scale", Range(0.5, 6)) = 2.8
        _LightDirection ("Light Direction", Vector) = (-0.65, 0.82, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            sampler2D _NormalMap;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            float _BevelStrength;
            float _GlossStrength;
            float _EdgeDarkness;
            float _SurfaceStrength;
            float _SpecularStrength;
            float _SampleScale;
            float4 _LightDirection;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, IN.texcoord) * IN.color;
                float alpha = tex.a;
                clip(alpha - 0.01);

                float2 texel = _MainTex_TexelSize.xy * _SampleScale;
                float alphaLeft = tex2D(_MainTex, IN.texcoord - float2(texel.x, 0)).a;
                float alphaRight = tex2D(_MainTex, IN.texcoord + float2(texel.x, 0)).a;
                float alphaDown = tex2D(_MainTex, IN.texcoord - float2(0, texel.y)).a;
                float alphaUp = tex2D(_MainTex, IN.texcoord + float2(0, texel.y)).a;

                float2 normal = float2(alphaLeft - alphaRight, alphaDown - alphaUp);
                float edge = saturate(length(normal) * 3.1);
                float2 lightDir = normalize(_LightDirection.xy);
                float bevel = dot(normalize(normal + 0.0001), lightDir);

                float highlight = saturate(bevel) * edge * _BevelStrength;
                float shadow = saturate(-bevel) * edge * _EdgeDarkness;
                float3 bakedNormal = tex2D(_NormalMap, IN.texcoord).xyz * 2.0 - 1.0;
                bakedNormal = normalize(float3(bakedNormal.xy, max(0.24, bakedNormal.z)));
                float3 light3 = normalize(float3(-0.72, 0.82, 0.90));
                float normalLight = saturate(dot(bakedNormal, light3));
                float normalShade = saturate(dot(bakedNormal, normalize(float3(0.68, -0.76, 0.58))));

                float2 centered = IN.texcoord - 0.5;
                float broadLight = saturate(dot(centered, float2(-0.9, 0.98)) + 0.60);
                float broadShade = saturate(dot(centered, float2(0.82, -0.92)) + 0.54);

                float2 dome = centered * float2(1.05, 1.25);
                float domeMask = saturate(1.0 - dot(dome, dome) * 1.35);
                float rimDome = saturate(1.0 - domeMask);
                float surfaceLight = broadLight * (0.42 + domeMask * 0.72) * _SurfaceStrength;
                float surfaceShade = broadShade * (0.48 + rimDome * 0.82) * _SurfaceStrength;

                float2 glossCenter = IN.texcoord - float2(0.30, 0.72);
                glossCenter = float2(glossCenter.x * 1.42, glossCenter.y * 0.58);
                float gloss = saturate(1.0 - dot(glossCenter, glossCenter) * 12.5) * _GlossStrength;
                gloss *= smoothstep(0.12, 0.92, alpha);

                float2 sparkleCenter = IN.texcoord - float2(0.35, 0.66);
                sparkleCenter = float2(sparkleCenter.x * 1.90, sparkleCenter.y * 0.92);
                float specular = saturate(1.0 - dot(sparkleCenter, sparkleCenter) * 22.0) * _SpecularStrength;
                specular *= smoothstep(0.18, 0.98, alpha);

                float diagonal = abs((IN.texcoord.y - 0.64) + (IN.texcoord.x - 0.34) * 0.52);
                float ribbon = smoothstep(0.074, 0.000, diagonal);
                ribbon *= smoothstep(0.08, 0.40, IN.texcoord.x) * smoothstep(0.98, 0.52, IN.texcoord.x);
                ribbon *= smoothstep(0.24, 0.64, IN.texcoord.y) * smoothstep(0.96, 0.66, IN.texcoord.y);
                ribbon *= smoothstep(0.16, 0.96, alpha) * _GlossStrength;

                float3 color = tex.rgb;
                float luminance = dot(color, float3(0.299, 0.587, 0.114));
                color = lerp(float3(luminance, luminance, luminance), color, 1.34);
                color *= 1.16;

                color *= 0.72 + normalLight * 0.50;
                color *= 1.0 - normalShade * 0.28;
                color *= 1.0 - surfaceShade * 0.34;
                color += surfaceLight * 0.24;
                color *= 1.0 - shadow * 0.48;
                color += highlight * 0.36 + gloss * 0.30 + specular * 0.50 + ribbon * 0.26;
                color = saturate(color);

                return fixed4(color * alpha, alpha);
            }
            ENDCG
        }
    }

    Fallback "Sprites/Default"
}
