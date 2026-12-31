Shader "Grow/UndergroundSoil"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (0.28, 0.16, 0.1, 0.85)
        _DeepColor ("Deep Color", Color) = (0.08, 0.04, 0.02, 1)
        _WarmColor ("Warm Pocket", Color) = (0.45, 0.28, 0.14, 1)
        _NoiseScale ("Noise Scale", Range(0.2, 6)) = 1.2
        _Wrap ("Light Wrap", Range(0, 1)) = 0.5
        _RimColor ("Rim Color", Color) = (0.55, 0.35, 0.2, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.0
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.25
        _Alpha ("Opacity", Range(0, 1)) = 0.82
        [HDR] _EmissionColor ("Emission", Color) = (0.02, 0.01, 0.0, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "GrowStylizedCommon.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _DeepColor;
                half4 _WarmColor;
                half _NoiseScale;
                half _Wrap;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
                half _Alpha;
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
                float n2 = GrowWorldNoise(i.positionWS + 9.1, _NoiseScale * 1.7);
                float depthBias = saturate((-i.positionWS.y) * 0.08 + 0.35);

                half3 soil = lerp(_DeepColor.rgb, _BaseColor.rgb, (half)n1);
                soil = lerp(soil, _WarmColor.rgb, (half)smoothstep(0.55, 0.9, n2) * 0.35h);
                soil = lerp(soil, _DeepColor.rgb, (half)depthBias * 0.45h);
                soil *= map.rgb;

                float3 normalWS = normalize(i.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(i.positionWS);

                half3 color = (half3)GrowMainLightDiffuse(
                    normalWS, viewDirWS, soil, _Wrap,
                    _WarmColor.rgb, 0.2h,
                    _RimColor.rgb, _RimPower, _RimStrength);

                // Very low ambient so fog-of-war darkness still works
                color *= 0.55h;
                color += _EmissionColor.rgb;
                color = MixFog(color, i.fogFactor);

                half alpha = saturate(_Alpha * _BaseColor.a * map.a);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
