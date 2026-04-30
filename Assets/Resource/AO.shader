Shader "Unlit/AO"
{
    Properties
    {
        [Header(Texture)]
        _BaseMap ("Texture", 2D) = "white" {}

        _BaseColor ("颜色", Color) = (1.0,1.0,1.0,1.0)

        [Header(Occlusion Outline)]
        _OutlineColor ("轮廓颜色",Color) = (1.0,1.0,1.0,1.0)
        _OutlineWidth ("轮廓宽度",Range(0,10)) = 1.0
        _OutlineIntensity ("轮廓强度",Range(0,10)) = 1.0
        _MinOutlineThreshold ("最小轮廓阈值",Range(0,0.99)) = 0.3
        _OutlineAlpha ("轮廓透明度",Range(0,1)) = 0.8

        [Header(Depth)]
        _DepthBias ("深度偏移", Range(0,0.1)) = 0

    }
    SubShader
    {
        Tags { "RenderType"="Transparent"
                "RenderPipeline" = "UniversalPipeline"
                "Queue" = "Transparent"}


        Pass
        {
            Name "MainPass"
            Tags{"LightMode" = "UniversalForward"}

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                half _OutlineWidth;
                half _OutlineIntensity;
                half _MinOutlineThreshold;
                half _OutlineAlpha;
                half _DepthBias;
                float4 _BaseMap_ST;
                float4 _BaseColor;

            CBUFFER_END

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct VertexInput{
                float4 posOS : POSITION;
                half2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
            };

            struct VertexOutput{
                float4 posCS : SV_POSITION;
                half2 uv : TEXCOORD0;
                float3 nDirWS : TEXCOORD1;
                float3 vDirWS : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
            };
        
            VertexOutput vert(VertexInput v){
                VertexOutput o;
                o.posCS = TransformObjectToHClip(v.posOS.xyz);
                float3 posWS = TransformObjectToWorld(v.posOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.nDirWS = TransformObjectToWorldNormal(v.normalOS);
                o.vDirWS = GetWorldSpaceViewDir(posWS);
                o.shadowCoord = TransformWorldToShadowCoord(posWS);
                o.screenPos = ComputeScreenPos(o.posCS);
                return o;
            }
                
            real4 frag(VertexOutput i) : SV_Target{
                //准备向量
                half3 nDirWS = normalize(i.nDirWS);
                half3 vDirWS = normalize(i.vDirWS);
                Light mainLight = GetMainLight(i.shadowCoord);
                half3 lDirWS = mainLight.direction;

                //中间量计算
                half ndotv = saturate(dot(nDirWS, vDirWS));

                //采样
                half4 var_BaseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 baseColor = var_BaseMap * _BaseColor.rgb;
                half2 screenUV = i.screenPos.xy / i.screenPos.w;

                half rowDepth = SampleSceneDepth(screenUV);
                half sceneDepth = LinearEyeDepth(rowDepth,_ZBufferParams);

                half surfaceDepth = -i.posCS.w;  // 直接用视图空间深度

                bool isOccluded = sceneDepth < surfaceDepth - _DepthBias;

                if (isOccluded)
                {
                    // ===== 被遮挡：只显示菲涅尔轮廓 =====
                    
                    // 菲涅尔计算：边缘处（NdotV小）值大，中心处值小
                    float fresnel = pow(1.0 - ndotv, _OutlineWidth);
                    
                    // 应用阈值，过滤掉非边缘区域
                    fresnel = smoothstep(_MinOutlineThreshold, 1.0, fresnel);
                    
                    // 轮廓颜色
                    half3 outlineColor = _OutlineColor.rgb * fresnel * _OutlineIntensity;
                    
                    // 输出：轮廓部分有颜色，非轮廓部分透明
                    return half4(outlineColor, fresnel * _OutlineAlpha);
                }
                else
                {
                    // ===== 未被遮挡：正常渲染 =====
                    
                    // Lambert漫反射
                    float NdotL = saturate(dot(nDirWS, lDirWS));
                    half3 diffuse = mainLight.color * NdotL * baseColor;
                    
                    // 环境光
                    half3 ambient = SampleSH(nDirWS) * baseColor * 0.3;
                    
                    // 阴影
                    half shadowAttenuation = mainLight.shadowAttenuation;
                    
                    // 最终颜色
                    half3 finalColor = (diffuse + ambient) * shadowAttenuation;
                    
                    return half4(finalColor, var_BaseMap.a * _BaseColor.a);
                }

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

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));

                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, positionCS.w * UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_Target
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
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

