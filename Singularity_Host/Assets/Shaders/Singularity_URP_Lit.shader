Shader "Singularity/URP_ZZZ_Ultimate_Clean"
{
    Properties
    {
        _MainTex ("Albedo Texture", 2D) = "white" {}
        [HDR] _BaseColor ("Base Color", Color) = (1,1,1,1)

        _ShadowThreshold ("Shadow Cutoff", Range(0.0, 1.0)) = 0.5
        _ShadowSmoothness ("Shadow Softness", Range(0.0, 0.5)) = 0.05
        _ShadowColor ("Shadow Tint", Color) = (0.2, 0.2, 0.5, 1)

        _SpecularSize ("Specular Size", Range(0.0, 1.0)) = 0.1
        _SpecularSoftness ("Specular Softness", Range(0.0, 0.5)) = 0.02
        _SpecularIntensity ("Specular Intensity", Range(0, 10)) = 5.0

        [HDR] _RimColor ("Rim Color", Color) = (0, 0.8, 1, 1)
        _RimPower ("Rim Power", Range(0.1, 20)) = 5.0
        _RimThreshold ("Rim Cutoff", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags 
        { 
            "RenderType"="Opaque" 
            "RenderPipeline" = "UniversalPipeline" 
            "Queue"="Geometry" 
        }
        
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile_instancing
            #pragma instancing_options procedural:setup

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct RenderData
            {
                float3 position;
                float3 scale;
                float4 color;
            };

            #ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
                StructuredBuffer<RenderData> _RenderBuffer;
            #endif

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float2 uv           : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float3 positionWS   : TEXCOORD0;
                float3 normalWS     : TEXCOORD1;
                float2 uv           : TEXCOORD2;
                float4 color        : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _MainTex_ST;
                float4 _ShadowColor;
                float4 _RimColor;
                float _ShadowThreshold;
                float _ShadowSmoothness;
                float _SpecularSize;
                float _SpecularSoftness;
                float _SpecularIntensity;
                float _RimPower;
                float _RimThreshold;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            void setup()
            {
                #ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
                    uint id = unity_InstanceID;
                    RenderData data = _RenderBuffer[id];

                    unity_ObjectToWorld._11_21_31_41 = float4(data.scale.x, 0, 0, 0);
                    unity_ObjectToWorld._12_22_32_42 = float4(0, data.scale.y, 0, 0);
                    unity_ObjectToWorld._13_23_33_43 = float4(0, 0, data.scale.z, 0);
                    unity_ObjectToWorld._14_24_34_44 = float4(data.position.x, data.position.y, data.position.z, 1);

                    unity_WorldToObject = unity_ObjectToWorld;
                    unity_WorldToObject._14_24_34 *= -1;
                    unity_WorldToObject._11_22_33 = 1.0f / unity_ObjectToWorld._11_22_33;
                #endif
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);

                #ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
                    output.color = _RenderBuffer[unity_InstanceID].color * _BaseColor;
                #else
                    output.color = _BaseColor;
                #endif

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float3 N = normalize(input.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);

                Light mainLight = GetMainLight(); 
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;

                float NdotL = dot(N, L);
                float shadowRamp = smoothstep(_ShadowThreshold - _ShadowSmoothness, _ShadowThreshold + _ShadowSmoothness, NdotL);
                float3 diffuseTerm = lerp(_ShadowColor.rgb, mainLight.color, shadowRamp);

                float NdotH = saturate(dot(N, H));
                float specularTerm = pow(NdotH, 100.0 * (1.0 - _SpecularSize)); 
                specularTerm = smoothstep(0.5, 0.5 + _SpecularSoftness, specularTerm) * _SpecularIntensity;
                float3 specularColor = specularTerm * mainLight.color;

                float fresnel = 1.0 - saturate(dot(N, V));
                float rimTerm = pow(fresnel, _RimPower);
                rimTerm = smoothstep(_RimThreshold, _RimThreshold + 0.1, rimTerm);
                rimTerm *= saturate(NdotL + 0.5); 
                float3 rimColor = rimTerm * _RimColor.rgb;

                float3 finalRGB = albedo.rgb * (diffuseTerm + 0.1) + specularColor + rimColor;

                return half4(finalRGB, albedo.a);
            }
            ENDHLSL
        }
    }
}