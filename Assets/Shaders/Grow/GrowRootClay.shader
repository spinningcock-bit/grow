Shader "Grow/RootClay"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (0.92, 0.82, 0.68, 1)
        _Wrap ("Light Wrap", Range(0, 1)) = 0.55
        _SssColor ("Subsurface Color", Color) = (1.0, 0.75, 0.45, 1)
        _SssStrength ("Subsurface Strength", Range(0, 1.5)) = 0.55
        _RimColor ("Rim Color", Color) = (1.0, 0.9, 0.7, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.2
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.4
        _VeinContrast ("Vein Contrast", Range(0, 0.5)) = 0.12
        [HDR] _EmissionColor ("Emission", Color) = (0.08, 0.05, 0.02, 1)
        _Cull ("Cull", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "GrowStylizedCommon.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Wrap;
                half4 _SssColor;
                half _SssStrength;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
                half _VeinContrast;
                half4 _EmissionColor;
            CBUFFER_END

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
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(input.normalOS);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = nrm.normalWS;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 albedoSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                // Soft root veins along length (UV.y) + world flecks
                float vein = abs(sin(i.uv.y * 18.0 + i.uv.x * 3.0));
                float fleck = GrowWorldNoise(i.positionWS, 4.5);
                half3 albedo = albedoSample.rgb;
                albedo = lerp(albedo, albedo * 0.78h, (half)vein * _VeinContrast);
                albedo = lerp(albedo, albedo * 1.08h, (half)fleck * 0.15h);

                float3 normalWS = normalize(i.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(i.positionWS);

                half3 color = (half3)GrowMainLightDiffuse(
                    normalWS, viewDirWS, albedo, _Wrap,
                    _SssColor.rgb, _SssStrength,
                    _RimColor.rgb, _RimPower, _RimStrength);

                // Underground fill — roots stay readable in dark soil
                color += albedo * 0.12h;
                color += _EmissionColor.rgb;
                color = MixFog(color, i.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

    }
    FallBack Off
}
