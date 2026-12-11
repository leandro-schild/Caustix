#ifndef TEXTURE_SAMPLING_INCLUDED
#define TEXTURE_SAMPLING_INCLUDED

#include "Common.hlsl"

//textures
Texture2D<float4> skybox;
//normal maps
Texture2DArray<float4> normalMaps16k;
Texture2DArray<float4> normalMaps8k;
Texture2DArray<float4> normalMaps4k1;
Texture2DArray<float4> normalMaps4k2;
Texture2DArray<float4> normalMaps2k;
Texture2DArray<float4> normalMaps1k;
Texture2DArray<float4> normalMaps512;
Texture2DArray<float4> normalMaps256;
Texture2DArray<float4> normalMaps128;
Texture2DArray<float4> normalMaps64;
Texture2DArray<float4> normalMaps32;
//displacement maps
Texture2DArray<float> displacementMaps16k;
Texture2DArray<float> displacementMaps8k;
Texture2DArray<float> displacementMaps4k;
Texture2DArray<float> displacementMaps2k;
Texture2DArray<float> displacementMaps1k;
Texture2DArray<float> displacementMaps512;
Texture2DArray<float> displacementMaps256;
Texture2DArray<float> displacementMaps128;
Texture2DArray<float> displacementMaps64;
Texture2DArray<float> displacementMaps32;
//base specular color maps
Texture2DArray<float4> baseSpecularColorMaps16k;
Texture2DArray<float4> baseSpecularColorMaps8k;
Texture2DArray<float4> baseSpecularColorMaps4k1;
Texture2DArray<float4> baseSpecularColorMaps4k2;
Texture2DArray<float4> baseSpecularColorMaps2k1;
Texture2DArray<float4> baseSpecularColorMaps2k2;
Texture2DArray<float4> baseSpecularColorMaps1k;
Texture2DArray<float4> baseSpecularColorMaps512;
Texture2DArray<float4> baseSpecularColorMaps256;
Texture2DArray<float4> baseSpecularColorMaps128;
Texture2DArray<float4> baseSpecularColorMaps64;
Texture2DArray<float4> baseSpecularColorMaps32;
//base diffuse color maps
Texture2DArray<float4> baseDiffuseColorMaps16k;
Texture2DArray<float4> baseDiffuseColorMaps8k;
Texture2DArray<float4> baseDiffuseColorMaps4k;
Texture2DArray<float4> baseDiffuseColorMaps2k;
Texture2DArray<float4> baseDiffuseColorMaps1k;
Texture2DArray<float4> baseDiffuseColorMaps512;
Texture2DArray<float4> baseDiffuseColorMaps256;
Texture2DArray<float4> baseDiffuseColorMaps128;
Texture2DArray<float4> baseDiffuseColorMaps64;
Texture2DArray<float4> baseDiffuseColorMaps32;
//emission color maps
Texture2DArray<float4> emissionColorMaps16k;
Texture2DArray<float4> emissionColorMaps8k;
Texture2DArray<float4> emissionColorMaps4k;
Texture2DArray<float4> emissionColorMaps2k;
Texture2DArray<float4> emissionColorMaps1k;
Texture2DArray<float4> emissionColorMaps512;
Texture2DArray<float4> emissionColorMaps256;
Texture2DArray<float4> emissionColorMaps128;
Texture2DArray<float4> emissionColorMaps64;
Texture2DArray<float4> emissionColorMaps32;

//samplerstates
SamplerState sampler_skybox;
SamplerState sampler_Linear_Repeat;

float3 GetSkyboxColor(Ray ray)
{
    float skyboxWidth = textureResolutions.z;
    float skyboxHeight = textureResolutions.w;
                
    float phi = atan2(ray.direction.x, ray.direction.z) + skyboxRotation;
    float theta = acos(clamp(ray.direction.y, -0.999, 0.999));
                
    float2 uv = float2(frac(phi * 0.15915494309f + 0.5), 1 - theta * 0.31830988618f);

    float3 skyboxColor = skybox.SampleLevel(sampler_skybox, uv, 0).xyz;
    return skyboxColor * relativeSkyboxIntensity;
}
float4 SampleNormalMaps(float2 uv, int2 normalMapIndex, float2 normalMapTilingFrequency)
{
    float2 tileUV = frac(uv * normalMapTilingFrequency);
    
    switch (normalMapIndex.x)
    {
        case 5:
            return normalMaps1k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, normalMapIndex.y), 0);
        case 4:
            return normalMaps512.SampleLevel(sampler_Linear_Repeat, float3(tileUV, normalMapIndex.y), 0);
        case 6:
            return normalMaps2k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, normalMapIndex.y), 0);
        case 3:
            return normalMaps256.SampleLevel(sampler_Linear_Repeat, float3(tileUV, normalMapIndex.y), 0);
        case 2:
            return normalMaps128.SampleLevel(sampler_Linear_Repeat, float3(tileUV, normalMapIndex.y), 0);
        case 7:
            if (normalMapIndex.y < 15)
            {
                return normalMaps4k1.SampleLevel(sampler_Linear_Repeat, float3(tileUV, normalMapIndex.y), 0);
            }
            else
            {
                return normalMaps4k2.SampleLevel(sampler_Linear_Repeat, float3(tileUV, normalMapIndex.y - 15), 0);
            }
        case 1:
            return normalMaps64.SampleLevel(sampler_Linear_Repeat, float3(tileUV, normalMapIndex.y), 0);
        case 0:
            return normalMaps32.SampleLevel(sampler_Linear_Repeat, float3(tileUV, normalMapIndex.y), 0);
        case 8:
            return normalMaps8k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, normalMapIndex.y), 0);
        case 9:
            return normalMaps16k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, normalMapIndex.y), 0);
    };
    return 0;
}
float SampleDisplacementMaps(float2 uv, int2 displacementMapIndex, float2 normalMapTilingFrequency)
{
    float2 tileUV = frac(uv * normalMapTilingFrequency);
    
    switch (displacementMapIndex.x)
    {
        case 5:
            return displacementMaps1k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, displacementMapIndex.y), 0);
        case 4:
            return displacementMaps512.SampleLevel(sampler_Linear_Repeat, float3(tileUV, displacementMapIndex.y), 0);
        case 6:
            return displacementMaps2k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, displacementMapIndex.y), 0);
        case 3:
            return displacementMaps256.SampleLevel(sampler_Linear_Repeat, float3(tileUV, displacementMapIndex.y), 0);
        case 2:
            return displacementMaps128.SampleLevel(sampler_Linear_Repeat, float3(tileUV, displacementMapIndex.y), 0);
        case 7:
            return displacementMaps4k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, displacementMapIndex.y), 0);
        case 1:
            return displacementMaps64.SampleLevel(sampler_Linear_Repeat, float3(tileUV, displacementMapIndex.y), 0);
        case 0:
            return displacementMaps32.SampleLevel(sampler_Linear_Repeat, float3(tileUV, displacementMapIndex.y), 0);
        case 8:
            return displacementMaps8k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, displacementMapIndex.y), 0);
        case 9:
            return displacementMaps16k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, displacementMapIndex.y), 0);
    };
    return 0;
}
float4 SampleBaseSpecularColorMaps(float2 uv, int2 baseSpecularColorMapIndex, float2 baseSpecularColorMapTilingFrequency)
{
    float2 tileUV = frac(uv * baseSpecularColorMapTilingFrequency);
    
    switch (baseSpecularColorMapIndex.x)
    {
        case 5:
            return baseSpecularColorMaps1k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseSpecularColorMapIndex.y), 0);
        case 4:
            return baseSpecularColorMaps512.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseSpecularColorMapIndex.y), 0);
        case 6:
            if (baseSpecularColorMapIndex.y < 20)
            {
                return baseSpecularColorMaps2k1.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseSpecularColorMapIndex.y), 0);
            }
            else
            {
                return baseSpecularColorMaps2k2.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseSpecularColorMapIndex.y - 20), 0);
            }
        case 3:
            return baseSpecularColorMaps256.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseSpecularColorMapIndex.y), 0);
        case 2:
            return baseSpecularColorMaps128.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseSpecularColorMapIndex.y), 0);
        case 7:
            if (baseSpecularColorMapIndex.y < 5)
            {
                return baseSpecularColorMaps4k1.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseSpecularColorMapIndex.y), 0);
            }
            else
            {
                return baseSpecularColorMaps4k2.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseSpecularColorMapIndex.y - 5), 0);
            }
        case 1:
            return baseSpecularColorMaps64.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseSpecularColorMapIndex.y), 0);

            return baseSpecularColorMaps32.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseSpecularColorMapIndex.y), 0);
        case 8:
            return baseSpecularColorMaps8k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseSpecularColorMapIndex.y), 0);
        case 9:
            return baseSpecularColorMaps16k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseSpecularColorMapIndex.y), 0);
    };
    return 0;
}
float4 SampleBaseDiffuseColorMaps(float2 uv, int2 baseDiffuseColorMapIndex, float2 baseDiffuseColorMapTilingFrequency)
{
    float2 tileUV = frac(uv * baseDiffuseColorMapTilingFrequency);
    
    switch (baseDiffuseColorMapIndex.x)
    {
        case 5:
            return baseDiffuseColorMaps1k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseDiffuseColorMapIndex.y), 0);
        case 4:
            return baseDiffuseColorMaps512.SampleLevel(sampler_Linear_Repeat, float3(uv, baseDiffuseColorMapIndex.y), 0);
        case 6:
            return baseDiffuseColorMaps2k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseDiffuseColorMapIndex.y), 0);
        case 3:
            return baseDiffuseColorMaps256.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseDiffuseColorMapIndex.y), 0);
        case 2:
            return baseDiffuseColorMaps128.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseDiffuseColorMapIndex.y), 0);
        case 7:
            return baseDiffuseColorMaps4k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseDiffuseColorMapIndex.y), 0);
        case 1:
            return baseDiffuseColorMaps64.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseDiffuseColorMapIndex.y), 0);
        case 0:
            return baseDiffuseColorMaps32.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseDiffuseColorMapIndex.y), 0);
        case 8:
            return baseDiffuseColorMaps8k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseDiffuseColorMapIndex.y), 0);
        case 9:
            return baseDiffuseColorMaps16k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, baseDiffuseColorMapIndex.y), 0);
    };
    return 0;
}
float3 SampleEmissionColorMaps(float2 uv, int2 emissionColorMapIndex, float2 baseDiffuseColorMapTilingFrequency)
{
    float2 tileUV = frac(uv * baseDiffuseColorMapTilingFrequency);
    
    switch (emissionColorMapIndex.x)
    {
        case 5:
            return emissionColorMaps1k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, emissionColorMapIndex.y), 0).xyz;
        case 4:
            return emissionColorMaps512.SampleLevel(sampler_Linear_Repeat, float3(tileUV, emissionColorMapIndex.y), 0).xyz;
        case 6:
            return emissionColorMaps2k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, emissionColorMapIndex.y), 0).xyz;
        case 3:
            return emissionColorMaps256.SampleLevel(sampler_Linear_Repeat, float3(tileUV, emissionColorMapIndex.y), 0).xyz;
        case 2:
            return emissionColorMaps128.SampleLevel(sampler_Linear_Repeat, float3(tileUV, emissionColorMapIndex.y), 0).xyz;
        case 7:
            return emissionColorMaps4k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, emissionColorMapIndex.y), 0).xyz;
        case 1:
            return emissionColorMaps64.SampleLevel(sampler_Linear_Repeat, float3(tileUV, emissionColorMapIndex.y), 0).xyz;
        case 0:
            return emissionColorMaps32.SampleLevel(sampler_Linear_Repeat, float3(tileUV, emissionColorMapIndex.y), 0).xyz;
        case 8:
            return emissionColorMaps8k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, emissionColorMapIndex.y), 0).xyz;
        case 9:
            return emissionColorMaps16k.SampleLevel(sampler_Linear_Repeat, float3(tileUV, emissionColorMapIndex.y), 0).xyz;
    };
    return 0;
}
float3 GetNormalFromNormalMap(float3 surfaceNormal, float2 uv, Material material)
{
    float4 packedNormal = SampleNormalMaps(uv, material.normalMapIndex, material.normalMapTilingFrequency);
    
    float2 xy = packedNormal.ag * 2.0 - 1.0;
    float z = sqrt(max(0.0, 1.0 - dot(xy, xy)));
    float3 localNormal = float3(xy, z);

    // Normal Map Stärke korrekt auf die lokale Normale anwenden
    float strength = normalMappingStrength * material.relativeNormalMappingStrength;
    localNormal = normalize(lerp(float3(0.0, 0.0, 1.0), localNormal, strength));

    // Standard TBN-Basis aufbauen
    float3 up = abs(surfaceNormal.y) < 0.999 ? float3(0, 1, 0) : float3(1, 0, 0);
    float3 tangent = normalize(cross(up, surfaceNormal));
    float3 bitangent = cross(surfaceNormal, tangent);

    // Standard-Zuordnung: Tangente = X, Bitangente = Y, Normal = Z
    float3 worldNormal = normalize(tangent * localNormal.x + bitangent * localNormal.y + surfaceNormal * localNormal.z);

    return worldNormal;
}

#endif