Shader "Grow/RootTipGlow"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (0.45, 1.0, 0.62, 0.92)
        [HDR] _EmissionColor ("Emission", Color) = (0.4, 1.2, 0.65, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 1.8
        _Pulse ("Pulse", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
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

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EmissionColor;
                half _FresnelPower;
                half _Pulse;
            CBUFFER_END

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
                float fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(input.normalOS);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = nrm.normalWS;
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 normalWS = normalize(i.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float fresnel = GrowRim(normalWS, viewDirWS, _FresnelPower);
                float pulse = 0.85 + 0.15 * sin(_Time.y * 4.0);

                half3 color = _BaseColor.rgb * 0.45h;
                color += _EmissionColor.rgb * _Pulse * (half)(0.75 + fresnel * 1.4) * (half)pulse;
                color = MixFog(color, i.fogFactor);

                half alpha = saturate(_BaseColor.a * (0.65h + (half)fresnel * 0.35h));
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
