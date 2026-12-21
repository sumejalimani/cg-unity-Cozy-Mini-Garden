Shader "CozyGarden/GlassFresnel"
{
    Properties
    {
        _BaseColor ("Glass Tint", Color) = (0.78, 0.92, 1.0, 0.14)
        _RimColor ("Fresnel Rim Color", Color) = (0.70, 0.95, 1.0, 1.0)
        _FresnelPower ("Fresnel Power", Range(0.5, 8.0)) = 3.2
        _RimStrength ("Rim Alpha Strength", Range(0.0, 1.5)) = 0.72
        _EmissionStrength ("Rim Emission Strength", Range(0.0, 2.0)) = 0.45
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "GlassFresnelPass"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _RimColor;
                float _FresnelPower;
                float _RimStrength;
                float _EmissionStrength;
            CBUFFER_END

            // Transforms object-space glass vertices and normals into world/clip space.
            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                return output;
            }

            // Computes a transparent Fresnel tint with subtle emissive edge glow.
            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Fresnel term: brighter and more opaque at grazing angles.
                float ndotv = saturate(dot(N, V));
                float fresnel = pow(1.0 - ndotv, _FresnelPower);

                half3 color = lerp(_BaseColor.rgb, _RimColor.rgb, fresnel);
                color += _RimColor.rgb * fresnel * _EmissionStrength;

                half alpha = saturate(_BaseColor.a + fresnel * _RimStrength);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
