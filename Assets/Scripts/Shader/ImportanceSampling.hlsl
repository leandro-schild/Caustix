#include "Common.hlsl"
#include "BSDF.hlsl"

//textures
Texture1D<float> marginalCDF;
Texture2D<float> conditionalCDF;
Texture2D<float> solidAnglePDF;

//methods
//direction sampling strategies
float3 SampleSkybox(out float2 skyboxUV, inout uint seedState)
{
    int skyboxWidth = textureResolutions.z;
    int skyboxHeight = textureResolutions.w;
    
    float u1 = RandomFloat(seedState);
    
    //search for u1 in marginal CDF
    int min = skyboxHeight * 0.5;
    int max = skyboxHeight - 1;
    
    for (int i = 0; i < 11; i++)
    {
        int mid = (min + max) * 0.5;

        float marginalCDFValue = marginalCDF[mid];
        
        if (marginalCDFValue > u1)
        {
            //go back
            max = mid;
        }
        else
        {
            //go forward
            min = mid + 1;
        }
        if (min >= max)
        {
            break;
        }
    }
    int y = min;
    float v = (y + 0.5) / (float) skyboxHeight;
    
    float u2 = RandomFloat(seedState);
    //search for u2 in conditional CDF
    min = 0;
    max = skyboxWidth - 1;
    for (i = 0; i < 13; i++)
    {
        int mid = (min + max) * 0.5;

        float conditionalCDFValue = conditionalCDF[int2(mid, y)];
        
        if (conditionalCDFValue > u2)
        {
            //go back
            max = mid;
        }
        else
        {
            //go forward
            min = mid + 1;
        }
        if (min >= max)
        {
            break;
        }
    }
    float u = (min + 0.5) / (float) skyboxWidth;
    
    skyboxUV = float2(u, v);
   
    float theta = (1 - v) * 3.14159265359f;
    float phi = u * 6.28318530718f - skyboxRotation;
    
    float sinTheta = sin(theta);
    return float3(-sin(phi) * sinTheta, cos(theta), -cos(phi) * sinTheta);
}
float3 SampleHemisphere(float3 normal, inout uint seedState)
{
    float u1 = RandomFloat(seedState);
    float u2 = RandomFloat(seedState);

    // Gleichmäßige Verteilung auf der Halbkugel
    float phi = 6.28318530718f * u1;
    float z = u2;
    float r = sqrt(1.0 - z * z);

    float3 local = float3(
        r * cos(phi),
        r * sin(phi),
        z
    );

    // Orthonormale Basis
    float3 up = abs(normal.y) < 0.999 ? float3(0, 1, 0) : float3(1, 0, 0);
    float3 tangent = normalize(cross(up, normal));
    float3 bitangent = cross(normal, tangent);

    return normalize(
        tangent * local.x +
        bitangent * local.y +
        normal * local.z
    );
}
float3 SampleHemisphereCosine(float3 normal, inout uint seedState)
{
    float u1 = RandomFloat(seedState);
    float u2 = RandomFloat(seedState);

    // Cosine-weighted Verteilung auf der Halbkugel
    float phi = 6.28318530718f * u1;
    float z = sqrt(u2);
    float r = sqrt(1.0 - u2); // entspricht sqrt(1.0 - z * z)

    float3 local = float3(
        r * cos(phi),
        r * sin(phi),
        z
    );

    // Orthonormale Basis
    float3 up = abs(normal.y) < 0.999 ? float3(0, 1, 0) : float3(1, 0, 0);
    float3 tangent = normalize(cross(up, normal));
    float3 bitangent = cross(normal, tangent);

    return normalize(
        tangent * local.x +
        bitangent * local.y +
        normal * local.z
    );
}
float3 SampleVNDF(float3 v, float3 normal, Material material, inout uint seedState, bool clearCoat)
{
    float roughness = 1;
    if (clearCoat)
    {
        roughness = material.clearCoatRoughness;
    }
    else
    {
        roughness = material.baseRoughness;
    }
    float alpha = roughness * roughness;
  
    float3 up = abs(normal.y) < 0.999 ? float3(0, 1, 0) : float3(1, 0, 0);
    float3 tangent = normalize(cross(up, normal));
    float3 bitangent = cross(normal, tangent);
    
    float3 vLocal = normalize(float3(tangent.x * v.x + tangent.y * v.y + tangent.z * v.z, bitangent.x * v.x + bitangent.y * v.y + bitangent.z * v.z, normal.x * v.x + normal.y * v.y + normal.z * v.z));
    float3 stretchedV = normalize(float3(vLocal.x * alpha, vLocal.y * alpha, vLocal.z));
    
    float u1 = RandomFloat(seedState);
    float u2 = RandomFloat(seedState);
    
    float phi = 6.28318530718f * u1;
    float r = sqrt(u2);
    
    float p1 = r * cos(phi);
    float p2 = r * sin(phi);
    
    float s = 0.5f + stretchedV.z * 0.5f;
    
    float p2Bar = (1 - s) * sqrt(max(0, 1 - p1 * p1)) + s * p2;
    float p3 = sqrt(max(0, 1 - p1 * p1 - p2Bar * p2Bar));
    
    float lensq = stretchedV.x * stretchedV.x + stretchedV.y * stretchedV.y;
    float3 t1 = lensq > 0.0f ? float3(-stretchedV.y, stretchedV.x, 0.0f) / sqrt(lensq) : float3(1, 0, 0);
    float3 t2 = cross(stretchedV, t1);
    
    float3 hStretched = p1 * t1 + p2Bar * t2 + p3 * stretchedV;
    
    float3 hLocal = normalize(float3(hStretched.x * alpha, hStretched.y * alpha, max(0, hStretched.z)));
    
    float3 h = hLocal.x * tangent + hLocal.y * bitangent + hLocal.z * normal;
    
    float3 l = normalize(2.0f * dot(v, h) * h - v);
    
    return l;
}
float3 SampleCookTorranceTransmissive(float3 v, float3 n, Material material, inout uint seedState)
{
    float alpha = material.baseRoughness * material.baseRoughness;
    float alpha2 = alpha * alpha;
    
    float u1 = RandomFloat(seedState);
    float u2 = RandomFloat(seedState);
    
    float phi = 6.28318530718f * u1;
    float cosTheta = sqrt(max(0.0f, (1.0f - u2) / (1.0f + (alpha2 - 1.0f) * u2)));
    float sinTheta = sqrt(max(0.0f, 1.0f - cosTheta * cosTheta));
    
    float3 hLocal = float3(sinTheta * cos(phi), sinTheta * sin(phi), cosTheta);
    
    float3 up = abs(n.y) < 0.999f ? float3(0, 1, 0) : float3(1, 0, 0);
    float3 tangent = normalize(cross(up, n));
    float3 bitangent = cross(n, tangent);
    float3 h = normalize(tangent * hLocal.x + bitangent * hLocal.y + n * hLocal.z);
    
    float c = dot(v, h);
    if (c < 0.0f)
    {
        h = -h;
        c = -c;
    }
    
    // Spekulare Transmission durch dünne Oberflächen (h-rekombinierbar mit normalize(v - l))
    float3 l = v - 2.0f * c * h;
    return l;
}
float3 SampleCharlieSheen(float3 v, float3 n, float roughness, inout uint seedState)
{
    float alpha = roughness * roughness;
    
    float u1 = RandomFloat(seedState);
    float u2 = RandomFloat(seedState);
    
    float phi = 6.28318530718f * u1;
    float sinTheta = pow(u2, alpha / (2 * alpha + 1));
    float cosTheta = sqrt(1 - sinTheta * sinTheta);
    
    float3 hLocal = float3(sinTheta * cos(phi), sinTheta * sin(phi), cosTheta);
    
    float3 up = abs(n.y) < 0.999f ? float3(0, 1, 0) : float3(1, 0, 0);
    float3 tangent = normalize(cross(up, n));
    float3 bitangent = cross(n, tangent);
    float3 h = normalize(tangent * hLocal.x + bitangent * hLocal.y + n * hLocal.z);
    
    float3 l = normalize(2.0f * dot(v, h) * h - v);
    
    return l;
}
float3 SampleHenyeyGreenstein(float3 forward, inout uint seedState)
{
    float u = RandomFloat(seedState);
    float v = RandomFloat(seedState);
    
    float cosTheta;

    if (abs(fogAnisotropy) < 1e-3)
    {
        cosTheta = 1.0 - 2.0 * u;
    }
    else
    {
        float sqr = (1.0 - fogAnisotropy * fogAnisotropy) /
                    (1.0 - fogAnisotropy + 2.0 * fogAnisotropy * u);

        cosTheta = (1.0 + fogAnisotropy * fogAnisotropy - sqr * sqr) /
                   (2.0 * fogAnisotropy);

        cosTheta = clamp(cosTheta, -1.0, 1.0);
    }

    float sinTheta = sqrt(max(0.0, 1.0 - cosTheta * cosTheta));

    float phi = 6.28318530718f * v;

    float3 localDir = float3(
        sinTheta * cos(phi),
        sinTheta * sin(phi),
        cosTheta
    );

    // Construct orthonormal basis around forward
    float3 helper = abs(forward.z) < 0.999
        ? float3(0, 0, 1)
        : float3(1, 0, 0);

    float3 tangent = normalize(cross(helper, forward));
    float3 bitangent = cross(forward, tangent);

    float3 worldDir =
        tangent * localDir.x +
        bitangent * localDir.y +
        forward * localDir.z;

    return normalize(worldDir);
}
//combined direction sampling 
float3 GetSamplingDirection(out int samplingMethod, float3 shadingNormal, float3 v, Material material, inout uint seedState, float clearCoatProbability, float sheenProbability, float surfaceSpecularProbability, float surfaceDiffuseProbability, float volumeSpecularProbability)
{
    float p0 = clearCoatProbability;
    float p1 = p0 + sheenProbability;
    float p2 = p1 + surfaceSpecularProbability;
    float p3 = p2 + surfaceDiffuseProbability;
    float p4 = p3 + volumeSpecularProbability;

    float u = RandomFloat(seedState);
    samplingMethod = -1;
    
    if (u < p0)
    {
        //sample clear coat
        samplingMethod = 0;
        
        return SampleVNDF(v, shadingNormal, material, seedState, true);
    }
    if (u < p1)
    {
        //sample sheen
        samplingMethod = 1;
        return SampleCharlieSheen(v, shadingNormal, material.sheenRoughness, seedState);
    }
    else if (u < p2)
    {
        //sample surface specular
        samplingMethod = 2;
        
        return SampleVNDF(v, shadingNormal, material, seedState, false);
    }
    else if (u < p3)
    {
        //sample surface diffuse
        samplingMethod = 3;
        return SampleHemisphereCosine(shadingNormal, seedState);
    }
    else if (u < p4)
    {
        //sample volume specular
        samplingMethod = 4;
        return SampleCookTorranceTransmissive(v, shadingNormal, material, seedState);
    }
    else
    {
        //sample volume diffuse
        samplingMethod = 5;
        return SampleHemisphereCosine(-shadingNormal, seedState);
    }
    return 0;
}

//pdf strategies
float HenyeyGreensteinPDF(float3 incomingDir, float3 outgoingDir)
{
    float cosTheta = dot(
        normalize(incomingDir),
        normalize(outgoingDir)
    );

    float g2 = fogAnisotropy * fogAnisotropy;
    float denom = 1.0f + g2 - 2.0f * fogAnisotropy * cosTheta;

    return (1.0f - g2) /
        (12.5663706144f * denom * sqrt(denom));
}
float GetMaterialPDF(int samplingMethod, float3 shadingNormal, float3 v, float3 l, Material material, float clearCoatProbability, float sheenProbability, float surfaceSpecularProbability, float surfaceDiffuseProbability, float volumeSpecularProbability, float volumeDiffuseProbability)
{
    if (dot(shadingNormal, l) > 0)
    {
        //upper hemisphere  
        float3 h = normalize(l + v);
        float reflectiveCookTorrancePDF = 0;
        reflectiveCookTorrancePDF = D_CookTorrance(shadingNormal, h, material.baseRoughness) * G(shadingNormal, v, material.baseRoughness) / (4 * max(dot(shadingNormal, v), 0.00001f));
        float reflectiveLambertPDF = max(dot(shadingNormal, l), 0.0001) * 0.31830988618f;
        
        float totalPDF = reflectiveCookTorrancePDF * surfaceSpecularProbability + reflectiveLambertPDF * surfaceDiffuseProbability;
        
        if (material.clearCoatWeight != 0)
        {
            float specularClearCoatPDF = 0;
            specularClearCoatPDF = D_CookTorrance(shadingNormal, h, material.clearCoatRoughness) * G(shadingNormal, v, material.clearCoatRoughness) / (4 * max(dot(shadingNormal, v), 0.00001f));
            totalPDF += specularClearCoatPDF * clearCoatProbability;
        }
        if (material.sheenWeight != 0)
        {
            float charlieSheenPDF = D_Charlie(shadingNormal, h, material.sheenRoughness) * max(abs(dot(shadingNormal, h)), 0.00001f) / (4 * max(abs(dot(v, h)), 0.00001f));
            totalPDF += charlieSheenPDF * sheenProbability;
        }

        return totalPDF;
    }
    else if (material.thinVolume)
    {
        //lower hemisphere 
        float3 h = normalize(v - l);
        float transmissiveCookTorrancePDF = D_CookTorrance(shadingNormal, h, material.baseRoughness) * max(abs(dot(shadingNormal, h)), 0.00001f) / (4 * max(abs(dot(v, h)), 0.00001f));
        float transmissiveLambertPDF = max(abs(dot(shadingNormal, l)), 0.0001) * 0.31830988618f;
        return transmissiveCookTorrancePDF * volumeSpecularProbability + transmissiveLambertPDF * volumeDiffuseProbability;
    }
    
    return 0.0001f;
}