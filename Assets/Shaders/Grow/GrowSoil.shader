Shader "Grow/Soil"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (0.96, 0.94, 0.88, 1)
        _DirtColor ("Dirt Tint", Color) = (0.55, 0.4, 0.24, 1)
        _GrassColor ("Grass Tint", Color) = (0.5, 0.78, 0.38, 1)
        _MossColor ("Moss Tint", Color) = (0.35, 0.55, 0.28, 1)
        _NoiseScale ("Noise Scale", Range(0.2, 8)) = 1.8
        _Wrap ("Light Wrap", Range(0, 1)) = 0.35
        _RimColor ("Rim Color", Color) = (0.7, 0.65, 0.5, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.5
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.18
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 0)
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
            Cull Back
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
                half4 _DirtColor;
                half4 _GrassColor;
                half4 _MossColor;
                half _NoiseScale;
                half _Wrap;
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
                half4 map = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                float n1 = GrowWorldNoise(i.positionWS, _NoiseScale);
                float n2 = GrowWorldNoise(i.positionWS + 17.3, _NoiseScale * 2.3);
                float pebble = step(0.92, n2);

                // Blend dirt / grass / moss patches like concept garden soil.
                half3 soil = lerp(_DirtColor.rgb, _GrassColor.rgb, (half)smoothstep(0.35, 0.72, n1));
                soil = lerp(soil, _MossColor.rgb, (half)smoothstep(0.78, 0.95, n1) * 0.55h);
                soil = lerp(soil, soil * 0.7h + 0.15h, (half)pebble);

                half3 albedo = map.rgb * _BaseColor.rgb * soil;
                // Soften so texture doesn't overpower stylized color
                albedo = lerp(soil * _BaseColor.rgb, albedo, 0.55h);

                float3 normalWS = normalize(i.normalWS);
                // Micro-bump from noise (visual only via lighting tilt)
                normalWS = normalize(normalWS + float3(n2 - 0.5, 0.0, n1 - 0.5) * 0.12);

                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 color = (half3)GrowMainLightDiffuse(
                    normalWS, viewDirWS, albedo, _Wrap,
                    _DirtColor.rgb * 0.6h, 0.12h,
                    _RimColor.rgb, _RimPower, _RimStrength);

                color += albedo * 0.06h;
                color += _EmissionColor.rgb;
                color = MixFog(color, i.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

    }
    FallBack Off
}
