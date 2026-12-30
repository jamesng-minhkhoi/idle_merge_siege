Shader "IMS/ToyLit"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Flash ("Flash", Range(0, 1)) = 0
        _Grey ("Grey", Range(0, 1)) = 0
        _WarmLight ("Warm Light Tint", Color) = (1.0, 0.96, 0.88, 1)
        _CoolShadow ("Cool Shadow Tint", Color) = (0.60, 0.66, 0.80, 1)
        _RimColor ("Rim Color", Color) = (1.0, 0.97, 0.90, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.1
        _Wrap ("Diffuse Wrap", Range(0, 1)) = 0.45
        _TopColor ("Colour lying on top (snow), alpha = how much", Color) = (1, 1, 1, 0)
        _TopFrom ("Slope from which it lies", Range(0, 1)) = 0.55
        _Land ("Tint of the land, kept when _Tint changes", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half _Flash;
            half _Grey;
            half4 _WarmLight;
            half4 _CoolShadow;
            half4 _RimColor;
            half _RimStrength;
            half _Wrap;
            half4 _TopColor;
            half _TopFrom;
            half4 _Land;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                // All vertex colours are stored as sRGB. Alpha 0 marks a glowing face.
                output.color = half4(SRGBToLinear(input.color.rgb), input.color.a);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS);
                half3 viewDirWS = (half3)GetWorldSpaceNormalizeViewDir(input.positionWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half ndl = dot(normalWS, (half3)mainLight.direction);
                half wrap = saturate((ndl + _Wrap) / (1.0h + _Wrap));
                half shadow = (half)(mainLight.shadowAttenuation * mainLight.distanceAttenuation);
                half lit = wrap * lerp(0.35h, 1.0h, shadow);

                half3 lightTint = lerp(_CoolShadow.rgb * half3(0.94h, 0.98h, 1.04h), _WarmLight.rgb * 1.07h * (half3)mainLight.color, lit);
                half3 albedo = saturate(input.color.rgb * _Tint.rgb * _Land.rgb);
                albedo = lerp(albedo, _TopColor.rgb, smoothstep(_TopFrom, _TopFrom + 0.25h, normalWS.y) * _TopColor.a);
                half3 col = albedo * lightTint;
                col = lerp(albedo * 1.15h, col, input.color.a);

                // Soft rim highlight (default 0.1).
                half ndv = saturate(dot(normalWS, viewDirWS));
                half rim = pow(1.0h - ndv, 3.0h) * _RimStrength;
                col += _RimColor.rgb * rim * input.color.a;

                // Desaturate towards soft grey when defeated/disabled.
                half luma = dot(col, half3(0.2126h, 0.7152h, 0.0722h));
                col = lerp(col, luma.xxx * 0.85h, _Grey);

                // Hit flash towards white.
                col = lerp(col, half3(1.0h, 1.0h, 1.0h), _Flash);

                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
