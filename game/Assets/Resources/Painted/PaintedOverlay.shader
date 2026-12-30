Shader "IMS/PaintedOverlay"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 1)
        _EdgeColor ("Edge Color", Color) = (1, 1, 1, 0)
        _Softness ("Softness", Range(0.005, 0.5)) = 0.14
        _Corner ("Corner Radius", Range(0.01, 0.5)) = 0.16
        _Mode ("Mode", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent-10"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            Name "PaintedOverlay"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half4 _EdgeColor;
                half _Softness;
                half _Corner;
                half _Mode;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return output;
            }

            half RoundedBoxSdf(half2 p, half2 b, half r)
            {
                half2 q = abs(p) - b + r;
                return length(max(q, 0.0h)) + min(max(q.x, q.y), 0.0h) - r;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half2 uv = (half2)input.uv;
                half2 p = uv - half2(0.5h, 0.5h);

                if (_Mode > 2.5h)
                {
                    // Mode 3: Textured overlay (lock icon, crack graphic, banner).
                    half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                    return half4(tex.rgb * _Color.rgb, tex.a * _Color.a);
                }

                if (_Mode > 1.5h)
                {
                    // Mode 2: Soft radial ellipse (contact shadow / reserve earth patch).
                    half d = length(p) * 2.0h;
                    half a = 1.0h - smoothstep(1.0h - _Softness * 2.0h, 1.0h, d);
                    return half4(_Color.rgb, _Color.a * a);
                }

                half d = RoundedBoxSdf(p, half2(0.47h, 0.47h), _Corner);

                if (_Mode > 0.5h)
                {
                    // Mode 1: Darken & desaturate overlay for closed/blocked tile.
                    half a = 1.0h - smoothstep(-_Softness, 0.03h, d);
                    return half4(_Color.rgb, _Color.a * a);
                }

                // Mode 0: Soft glowing four-corner tile highlight (gentle fill + bright soft rim).
                half inside = 1.0h - smoothstep(-_Softness * 0.4h, 0.04h, d);
                half rimBand = (1.0h - smoothstep(0.0h, _Softness * 1.1h, abs(d + _Softness * 0.38h))) * inside;
                half3 col = lerp(_Color.rgb, _EdgeColor.rgb, rimBand);
                half a = max(_Color.a * inside, _EdgeColor.a * rimBand);
                return half4(col, a);
            }
            ENDHLSL
        }
    }

    FallBack "Sprites/Default"
}
