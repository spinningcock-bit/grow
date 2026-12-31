Shader "Grow/PlantClay"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (0.55, 0.88, 0.42, 1)
        _BumpScale ("Detail Noise", Range(0, 0.5)) = 0.12
        _Wrap ("Light Wrap", Range(0, 1)) = 0.45
        _SssColor ("Subsurface Color", Color) = (0.75, 1.0, 0.45, 1)
        _SssStrength ("Subsurface Strength", Range(0, 1.5)) = 0.45
        _RimColor ("Rim Color", Color) = (0.85, 1.0, 0.6, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.8
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.55
        [HDR] _EmissionColor ("Emission", Color) = (0.2, 0.45, 0.12, 1)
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
                half _BumpScale;
                half _Wrap;
                half4 _SssColor;
                half _SssStrength;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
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
                float noise = GrowWorldNoise(i.positionWS, 2.4);
                half3 albedo = albedoSample.rgb * lerp(0.92h, 1.08h, (half)noise * _BumpScale * 2.0h + (1.0h - _BumpScale));

                float3 normalWS = normalize(i.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(i.positionWS);

                // Soft plant clay lighting
                half3 color = (half3)GrowMainLightDiffuse(
                    normalWS, viewDirWS, albedo, _Wrap,
                    _SssColor.rgb, _SssStrength,
                    _RimColor.rgb, _RimPower, _RimStrength);

                // Extra fill so leaves never go pure black in shade
                color += albedo * 0.08h;

                color += _EmissionColor.rgb;
                color = MixFog(color, i.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

    }
    FallBack Off
}
