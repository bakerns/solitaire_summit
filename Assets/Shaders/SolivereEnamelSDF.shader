Shader "Solivere/Enamel SDF"
{
    Properties
    {
        _FaceTex ("Face Texture", 2D) = "white" {}
        _FaceUVSpeedX ("Face UV Speed X", Range(-5, 5)) = 0
        _FaceUVSpeedY ("Face UV Speed Y", Range(-5, 5)) = 0
        _FaceColor ("Face Color", Color) = (1,1,1,1)
        _FaceDilate ("Face Dilate", Range(-1,1)) = 0

        _OutlineColor ("Rim Color", Color) = (0.659,0.416,0.063,1)
        _OutlineTex ("Outline Texture", 2D) = "white" {}
        _OutlineUVSpeedX ("Outline UV Speed X", Range(-5, 5)) = 0
        _OutlineUVSpeedY ("Outline UV Speed Y", Range(-5, 5)) = 0
        _OutlineWidth ("Rim Thickness", Range(0, 1)) = 0.24
        _OutlineSoftness ("Rim Softness", Range(0,1)) = 0.02

        _Bevel ("Enamel Dome", Range(0,1)) = 0.82
        _BevelOffset ("Bevel Offset", Range(-0.5,0.5)) = 0
        _BevelWidth ("Bevel Width", Range(-0.5,0.5)) = 0
        _BevelClamp ("Bevel Clamp", Range(0,1)) = 0
        _BevelRoundness ("Bevel Roundness", Range(0,1)) = 1

        _LightAngle ("Light Angle", Range(0.0, 6.2831853)) = 2.18166
        _LightDir ("Light Direction", Vector) = (-0.5736, 0.8192, 0.85, 0)
        _SpecularColor ("Specular", Color) = (1,0.89,0.541,0.85)
        _SpecularPower ("Specular", Range(0,4)) = 3.2
        _Reflectivity ("Reflectivity", Range(5.0,15.0)) = 10
        _Diffuse ("Diffuse", Range(0,1)) = 0.55
        _Ambient ("Ambient", Range(1,0)) = 0.48

        _BumpMap ("Normal map", 2D) = "bump" {}
        _BumpOutline ("Bump Outline", Range(0,1)) = 0
        _BumpFace ("Bump Face", Range(0,1)) = 0
        _ReflectFaceColor ("Reflection Color", Color) = (0,0,0,1)
        _ReflectOutlineColor ("Reflection Color", Color) = (0,0,0,1)
        _Cube ("Reflection Cubemap", Cube) = "black" {}
        _EnvMatrixRotation ("Texture Rotation", Vector) = (0,0,0,0)

        _UnderlayColor ("Border Color", Color) = (0,0,0,0)
        _UnderlayOffsetX ("Border OffsetX", Range(-1,1)) = 0
        _UnderlayOffsetY ("Border OffsetY", Range(-1,1)) = 0
        _UnderlayDilate ("Border Dilate", Range(-1,1)) = 0
        _UnderlaySoftness ("Border Softness", Range(0,1)) = 0

        _GlowColor ("Glow Color", Color) = (0,1,0,0)
        _GlowOffset ("Glow Offset", Range(-1,1)) = 0
        _GlowInner ("Glow Inner", Range(0,1)) = 0.05
        _GlowOuter ("Glow Outer", Range(0,1)) = 0.05
        _GlowPower ("Glow Falloff", Range(1, 0)) = 0.75

        _WeightNormal ("Weight Normal", Float) = 0
        _WeightBold ("Weight Bold", Float) = 0.5
        _ShaderFlags ("Flags", Float) = 0
        _ScaleRatioA ("Scale RatioA", Float) = 1
        _ScaleRatioB ("Scale RatioB", Float) = 1
        _ScaleRatioC ("Scale RatioC", Float) = 1

        _MainTex ("Font Atlas", 2D) = "white" {}
        _TextureWidth ("Texture Width", Float) = 512
        _TextureHeight ("Texture Height", Float) = 512
        _GradientScale ("Gradient Scale", Float) = 5
        _ScaleX ("Scale X", Float) = 1
        _ScaleY ("Scale Y", Float) = 1
        _PerspectiveFilter ("Perspective Correction", Range(0, 1)) = 0
        _Sharpness ("Sharpness", Range(-1,1)) = 1

        _VertexOffsetX ("Vertex OffsetX", Float) = 0
        _VertexOffsetY ("Vertex OffsetY", Float) = 0

        _MaskCoord ("Mask Coordinates", Vector) = (0, 0, 32767, 32767)
        _ClipRect ("Clip Rect", Vector) = (-32767, -32767, 32767, 32767)
        _MaskSoftnessX ("Mask SoftnessX", Float) = 0
        _MaskSoftnessY ("Mask SoftnessY", Float) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _CullMode ("Cull Mode", Float) = 0
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull [_CullMode]
        ZWrite Off
        Lighting Off
        Fog { Mode Off }
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile __ UNITY_UI_CLIP_RECT
            #pragma multi_compile __ UNITY_UI_ALPHACLIP
            #pragma multi_compile __ SOLIVERE_WORLD_CLIP_Y
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            sampler2D _FaceTex;
            float4 _FaceTex_ST;
            float4 _ClipRect;
            float2 _SolivereWorldClipY;
            float _FaceUVSpeedX;
            float _FaceUVSpeedY;
            fixed4 _FaceColor;
            float _FaceDilate;
            fixed4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineSoftness;
            float _Bevel;
            float _WeightNormal;
            float _WeightBold;
            float _ScaleRatioA;
            float _ScaleRatioC;
            float _GradientScale;
            float _TextureWidth;
            float _TextureHeight;
            float _ScaleX;
            float _ScaleY;
            float _PerspectiveFilter;
            float _Sharpness;
            float _VertexOffsetX;
            float _VertexOffsetY;
            float _MaskSoftnessX;
            float _MaskSoftnessY;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            int _UIVertexColorAlwaysGammaSpace;
            float4 _LightDir;
            fixed4 _SpecularColor;
            float _SpecularPower;
            float _Diffuse;
            float _Ambient;
            fixed4 _UnderlayColor;
            float _UnderlayOffsetX;
            float _UnderlayOffsetY;
            float _UnderlayDilate;
            float _UnderlaySoftness;

            struct appdata
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float4 texcoord0 : TEXCOORD0;
                float2 texcoord1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float2 atlas : TEXCOORD0;
                float4 param : TEXCOORD1;
                float4 mask : TEXCOORD2;
                float worldY : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f Vert(appdata input)
            {
                v2f output;
                UNITY_INITIALIZE_OUTPUT(v2f, output);
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float bold = step(input.texcoord0.w, 0);
                float4 vert = input.position;
                vert.x += _VertexOffsetX;
                vert.y += _VertexOffsetY;
                float4 clipPos = UnityObjectToClipPos(vert);

                float2 pixelSize = clipPos.w;
                pixelSize /= float2(_ScaleX, _ScaleY) * abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float scale = rsqrt(dot(pixelSize, pixelSize));
                scale *= abs(input.texcoord0.w) * _GradientScale * (_Sharpness + 1);
                if (UNITY_MATRIX_P[3][3] == 0)
                {
                    scale = lerp(abs(scale) * (1 - _PerspectiveFilter), scale, abs(dot(UnityObjectToWorldNormal(input.normal.xyz), normalize(WorldSpaceViewDir(vert)))));
                }

                float weight = lerp(_WeightNormal, _WeightBold, bold) / 4.0;
                weight = (weight + _FaceDilate) * _ScaleRatioA * 0.5;
                float bias = (0.5 - weight) + (0.5 / scale);

                if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace())
                {
                    input.color.rgb = GammaToLinearSpace(input.color.rgb);
                }

                float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
                const half2 maskSoftness = half2(max(_UIMaskSoftnessX, _MaskSoftnessX), max(_UIMaskSoftnessY, _MaskSoftnessY));

                output.position = clipPos;
                output.color = input.color;
                output.atlas = input.texcoord0.xy;
                output.param = float4(0, scale, bias, weight);
                output.mask = half4(vert.xy * 2 - clampedRect.xy - clampedRect.zw, 0.25 / (0.25 * maskSoftness + pixelSize.xy));
                output.worldY = mul(unity_ObjectToWorld, vert).y;
                return output;
            }

            fixed4 Frag(v2f input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float c = tex2D(_MainTex, input.atlas).a;
                float scale = input.param.y;
                float bias = input.param.z;
                float sd = (bias - c) * scale;
                float aa = max(fwidth(sd), 0.65);

                float outline = max(0.72, _OutlineWidth * _ScaleRatioA * scale);
                float softness = _OutlineSoftness * _ScaleRatioA * scale;
                float faceAlpha = 1.0 - saturate((sd - outline * 0.5 + softness * 0.5) / (1.0 + softness));
                float outlineAlpha = saturate(sd + outline * 0.5) * sqrt(min(1.0, outline));

                float2 sdGrad = float2(ddx(sd), ddy(sd) * _ProjectionParams.x);
                float2 outward = sdGrad / (length(sdGrad) + 1e-4);
                float facing = dot(outward, normalize(_LightDir.xy));
                float inside = max(0.0, -sd);
                float hairline = saturate(1.0 - inside / 1.35);

                float3 fill = input.color.rgb * _FaceColor.rgb;
                float hi = saturate(facing) * hairline;
                float lo = saturate(-facing) * hairline;
                fill = lerp(fill, fill * 0.86, lo * 0.48);
                fill = lerp(fill, lerp(fill, _SpecularColor.rgb, 0.38), hi * 0.62);

                float3 rim = _OutlineColor.rgb;
                float3 enamel = lerp(fill, rim, outlineAlpha);
                float enamelA = saturate(faceAlpha) * input.color.a * _FaceColor.a;

                float2 uOff = float2(
                    -(_UnderlayOffsetX * _ScaleRatioC) * _GradientScale / max(_TextureWidth, 1.0),
                    -(_UnderlayOffsetY * _ScaleRatioC) * _GradientScale / max(_TextureHeight, 1.0));
                float cU = tex2D(_MainTex, input.atlas + uOff).a;
                float sdU = (bias - cU) * scale;
                float uDilate = _UnderlayDilate * _ScaleRatioC * scale;
                float uSoft = _UnderlaySoftness * _ScaleRatioC * scale;
                float shadowA = saturate(0.5 - (sdU - uDilate) / max(aa + uSoft, 0.85)) * _UnderlayColor.a;
                float3 shadow = _UnderlayColor.rgb;

                float alpha = enamelA + shadowA * (1.0 - enamelA);
                float3 color = enamel * enamelA + shadow * shadowA * (1.0 - enamelA);
                clip(alpha - 0.001);

                #if UNITY_UI_CLIP_RECT
                half2 m = saturate((_ClipRect.zw - _ClipRect.xy - abs(input.mask.xy)) * input.mask.zw);
                alpha *= m.x * m.y;
                color *= m.x * m.y;
                #endif

                #if SOLIVERE_WORLD_CLIP_Y
                float clipY = saturate(min(input.worldY - _SolivereWorldClipY.x, _SolivereWorldClipY.y - input.worldY) * 24.0);
                alpha *= clipY;
                color *= clipY;
                #endif

                #if UNITY_UI_ALPHACLIP
                clip(alpha - 0.001);
                #endif

                return fixed4(color, alpha);
            }
            ENDCG
        }
    }

    Fallback "TextMeshPro/Mobile/Distance Field"
}
