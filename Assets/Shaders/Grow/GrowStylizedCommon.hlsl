// Shared soft-clay lighting helpers for Grow concept materials.
#ifndef GROW_STYLIZED_COMMON_INCLUDED
#define GROW_STYLIZED_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Soft wrap diffuse — clay/cartoon bodies, not hard Lambert.
float GrowWrapNdotL(float3 normalWS, float3 lightDirWS, float wrap)
{
    float ndotl = dot(normalWS, lightDirWS);
    return saturate((ndotl + wrap) / (1.0 + wrap));
}

// View-facing rim for soft clay edges.
float GrowRim(float3 normalWS, float3 viewDirWS, float power)
{
    float fresnel = 1.0 - saturate(dot(normalWS, viewDirWS));
    return pow(fresnel, max(0.01, power));
}

// Fake subsurface: light wraps through thin plant tissue / cream roots.
float3 GrowFakeSss(float3 normalWS, float3 lightDirWS, float3 viewDirWS, float3 sssColor, float strength)
{
    float back = saturate(dot(viewDirWS, -lightDirWS));
    float wrap = saturate(dot(normalWS, -lightDirWS) * 0.5 + 0.5);
    return sssColor * (back * wrap) * strength;
}

// Cheap triplanar-ish noise from world position (no texture required).
float GrowWorldNoise(float3 worldPos, float scale)
{
    float3 p = worldPos * scale;
    float n = sin(p.x * 1.7 + p.z * 1.3) * 0.5
            + sin(p.y * 2.1 + p.x * 0.9) * 0.35
            + sin((p.x + p.z) * 3.3) * 0.15;
    return n * 0.5 + 0.5;
}

float3 GrowAmbient(float3 normalWS)
{
    // Trilight / SH ambient for soft filled clay look.
    return SampleSH(normalWS);
}

float3 GrowMainLightDiffuse(float3 normalWS, float3 viewDirWS, float3 albedo, float wrap, float3 sssColor, float sssStrength, float3 rimColor, float rimPower, float rimStrength)
{
    Light mainLight = GetMainLight();
    float3 lightCol = mainLight.color * mainLight.distanceAttenuation * mainLight.shadowAttenuation;
    float wrapN = GrowWrapNdotL(normalWS, mainLight.direction, wrap);
    float3 diffuse = albedo * lightCol * wrapN;
    float3 sss = GrowFakeSss(normalWS, mainLight.direction, viewDirWS, sssColor, sssStrength) * lightCol;
    float rim = GrowRim(normalWS, viewDirWS, rimPower) * rimStrength;
    float3 rimTerm = rimColor * rim * (0.35 + 0.65 * wrapN);
    float3 ambient = GrowAmbient(normalWS) * albedo;
    return ambient + diffuse + sss + rimTerm;
}

#endif
