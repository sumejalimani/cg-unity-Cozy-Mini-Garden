Shader "CozyGarden/WetRiverStone_BlinnPhong"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.34, 0.36, 0.38, 1.0)
        _BaseMap ("Base Map", 2D) = "white" {}
        _SpecColor ("Specular Color", Color) = (0.85, 0.92, 1.0, 1.0)
        _Shininess ("Blinn-Phong Shininess", Range(4, 256)) = 96.0
        _Wetness ("Wet Sheen Strength", Range(0, 2)) = 1.0
        _AmbientStrength ("Ambient Strength", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float4 _SpecColor;
                float _Shininess;
                float _Wetness;
                float _AmbientStrength;
            CBUFFER_END

            // Transforms object-space vertex attributes to world and clip space.
            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            // Computes Lambert diffuse plus Blinn-Phong specular lighting for wet river stones.
            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                half4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = texColor.rgb * _BaseColor.rgb;

                // Subtle darkening to suggest a damp stone surface.
                albedo *= lerp(1.0, 0.78, saturate(_Wetness * 0.5));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                // Lambert diffuse term: max(dot(N, L), 0)
                float NdotL = saturate(dot(N, L));
                half3 diffuse = albedo * mainLight.color * NdotL * mainLight.shadowAttenuation;

                // Blinn-Phong specular term: pow(max(dot(N, H), 0), shininess)
                float NdotH = saturate(dot(N, H));
                float specPower = pow(NdotH, _Shininess);
                half3 specular = _SpecColor.rgb * mainLight.color * specPower * _Wetness * mainLight.shadowAttenuation;

                // Additional point/spot lights (e.g. lantern and garden spotlight).
                #ifdef _ADDITIONAL_LIGHTS
                uint extraLightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < extraLightCount; i++)
                {
                    Light extraLight = GetAdditionalLight(i, input.positionWS);
                    float3 extraL = normalize(extraLight.direction);
                    float3 extraH = normalize(extraL + V);
                    float extraNdotL = saturate(dot(N, extraL));
                    float extraNdotH = saturate(dot(N, extraH));
                    float attenuation = extraLight.distanceAttenuation * extraLight.shadowAttenuation;

                    diffuse += albedo * extraLight.color * extraNdotL * attenuation;
                    specular += _SpecColor.rgb * extraLight.color * pow(extraNdotH, _Shininess) * _Wetness * attenuation;
                }
                #endif

                half3 ambient = SampleSH(N) * albedo * _AmbientStrength;
                half3 finalColor = ambient + diffuse + specular;
                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        // Shadow caster pass so wet river stones cast real-time shadows cleanly in URP.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
    FallBack "Universal Render Pipeline/Lit"
}
