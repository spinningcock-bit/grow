Shader "Grow/NutrientCrystal"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 0.92, 0.45, 0.85)
        _CoreColor ("Core Color", Color) = (1, 1, 0.85, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 2.4
        _FresnelBoost ("Fresnel Boost", Range(0, 3)) = 1.6
        _InternalGlow ("Internal Glow", Range(0, 2)) = 0.85
        [HDR] _EmissionColor ("Emission", Color) = (1.2, 0.9, 0.3, 1)
        _SparkleScale ("Sparkle Scale", Range(1, 20)) = 8
        _SparkleStrength ("Sparkle Strength", Range(0, 1)) = 0.35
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
            Cull Off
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
                half4 _CoreColor;
                half _FresnelPower;
                half _FresnelBoost;
                half _InternalGlow;
                half4 _EmissionColor;
                half _SparkleScale;
                half _SparkleStrength;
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
                float3 normalWS = normalize(i.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(i.positionWS);

                float fresnel = GrowRim(normalWS, viewDirWS, _FresnelPower);
                float sparkle = step(0.82, GrowWorldNoise(i.positionWS + _Time.y * 0.15, _SparkleScale));

                half3 gem = lerp(_CoreColor.rgb, _BaseColor.rgb, (half)saturate(fresnel + 0.25));
                gem *= map.rgb;

                Light mainLight = GetMainLight();
                float wrap = GrowWrapNdotL(normalWS, mainLight.direction, 0.6);
                half3 lit = gem * (half3)(mainLight.color * (0.35 + wrap * 0.75));
                lit += gem * (half3)GrowAmbient(normalWS) * 0.5h;

                half3 emission = _EmissionColor.rgb * (_InternalGlow + (half)fresnel * _FresnelBoost);
                emission += _EmissionColor.rgb * (half)sparkle * _SparkleStrength * 2.0h;
                // Edge glint
                emission += _CoreColor.rgb * (half)fresnel * 0.8h;

                half3 color = lit + emission;
                color = MixFog(color, i.fogFactor);

                half alpha = saturate(_BaseColor.a * map.a * (0.55h + (half)fresnel * 0.45h));
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
