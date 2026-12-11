#ifndef SHADING_INCLUDED
#define SHADING_INCLUDED

#include "Common.hlsl"
#include "TextureSampling.hlsl"
#include "ImportanceSampling.hlsl"
#include "BSDF.hlsl"
#include "Geometry.hlsl"

//methods
void SkyboxRay(inout Ray ray, float3 geoNormal, float3 shadingNormal, Material material, inout uint seedState, float clearCoatProbability, float sheenProbability, float surfaceSpecularProbability, float surfaceDiffuseProbability, float volumeSpecularProbability, float volumeDiffuseProbability)
{
    float2 skyboxUV = float2(0, 0);
    float3 skyboxDirection = SampleSkybox(skyboxUV, seedState);
    
    if (dot(skyboxDirection, shadingNormal) > 0.001)
    {
        Ray skyboxRay;
        skyboxRay.origin = ray.origin + raySurfaceOffset * geoNormal;
        skyboxRay.direction = skyboxDirection;
        skyboxRay.throughput = float3(1, 1, 1);
        skyboxRay.radiance = float3(0, 0, 0);
        skyboxRay.radianceType = 0;
        
        float minT = 999999;
        int nearestTriangleIndex = -1;
        float3 barycentricCoordinates = float3(0, 0, 0);
        int triTests = 0;
        int boxTests = 0;
        int objectIndex = 0;
        bool hitScene = IntersectScene(skyboxRay, minT, nearestTriangleIndex, barycentricCoordinates, triTests, boxTests, objectIndex, 1, 0);

        if (!hitScene)
        {
            float3 bsdf = BSDF(shadingNormal, -ray.direction, skyboxRay.direction, material);
            
            float skyboxPDF = solidAnglePDF[int2(skyboxUV * textureResolutions.zw)];
            
            float skyboxPDFSquared = skyboxPDF * skyboxPDF;
            float materialPDF = GetMaterialPDF(0, shadingNormal, -ray.direction, skyboxRay.direction, material, clearCoatProbability, sheenProbability, surfaceSpecularProbability, surfaceDiffuseProbability, volumeSpecularProbability, volumeDiffuseProbability);
            float materialPDFSquared = materialPDF * materialPDF;
            float skyboxRayWeight = skyboxPDFSquared / (materialPDFSquared + skyboxPDFSquared);
            
            float3 directLighting = bsdf * dot(skyboxRay.direction, shadingNormal) / skyboxPDF;
            
            float3 skyboxColor = GetSkyboxColor(skyboxRay);
            ray.radiance += ray.throughput * directLighting * skyboxColor * skyboxRayWeight;
        }
    }
    return;
}
void LightRay(inout Ray ray, float3 geoNormal, float3 shadingNormal, float rayMinT, Object object, inout uint seedState, Material material, out bool hitLight, float clearCoatProbability, float sheenProbability, float surfaceSpecularProbability, float surfaceDiffuseProbability, float volumeSpecularProbability, float volumeDiffuseProbability)
{

    hitLight = false;
    //create light ray
    Ray lightRay;
    lightRay.origin = ray.origin + raySurfaceOffset * geoNormal;
    lightRay.direction = float3(0, 0, 0);
    lightRay.throughput = float3(1, 1, 1);
    lightRay.radiance = float3(0, 0, 0);
    lightRay.radianceType = 0;
    
    //traverse light tree
    //set node to root node
    Object randomObject = objects[floor(RandomFloat(seedState) * numParentObjects)];
    
    if (randomObject.rootLightNodeIndex == -1)
        return;
    LightNode node = lightNodes[randomObject.rootLightNodeIndex];
    
    float4x4 worldToLocalMatrix = randomObject.worldToLocalMatrix;
    float4x4 localToWorldMatrix = randomObject.localToWorldMatrix;

    float3 localOrigin = mul(worldToLocalMatrix, float4(lightRay.origin, 1)).xyz;
    float3 localShadingNormal = normalize(mul(worldToLocalMatrix, float4(shadingNormal, 0)).xyz);

    int triangleIndex = -1;
    float traversingProbability = 1.0f / numParentObjects;
    
    for (int i = 0; i < 32; i++)
    {
        if (node.isLeaf)
        {
            //leaf
            triangleIndex = node.index;
            break;
        }
        else
        {
            //parent
            LightNode childNodeA = lightNodes[node.index];
            LightNode childNodeB = lightNodes[node.index + 1];
            
            //child node A importance
            float3 vectorToChildA = childNodeA.center - localOrigin;
            float sqrDistanceToChildNodeA = dot(vectorToChildA, vectorToChildA);
            float distanceToChildNodeA = sqrt(sqrDistanceToChildNodeA);
            float3 directionToChildNodeA = vectorToChildA / distanceToChildNodeA;
            
            float childAThetaU = distanceToChildNodeA > childNodeA.boundingSphereRadius ? atan(childNodeA.boundingSphereRadius / distanceToChildNodeA) : 3.14159265;
            
            float childATheta = acos(clamp(dot(-directionToChildNodeA, childNodeA.axis), -1.0, 1.0));
            float childAThetaBar = max(childATheta - childNodeA.thetaO - childAThetaU, 0);
            
            float childAImportance = 0;
            if (childAThetaBar > childNodeA.thetaE)
            {
                childAImportance = 0;
            }
            else
            {
                float childAThetaI = max(acos(clamp(dot(localShadingNormal, directionToChildNodeA), -1.0, 1.0)), 0);
                float childAThetaIBar = max(childAThetaI - childAThetaU, 0);
                
                childAImportance = max(cos(childAThetaIBar), 0) * max(cos(childAThetaBar), 0) * childNodeA.radiantPower / sqrDistanceToChildNodeA;
            }
            
            //child node B importance
            float3 vectorToChildB = childNodeB.center - localOrigin;
            float sqrDistanceToChildNodeB = dot(vectorToChildB, vectorToChildB);
            float distanceToChildNodeB = sqrt(sqrDistanceToChildNodeB);
            float3 directionToChildNodeB = vectorToChildB / distanceToChildNodeB;
            
            float childBThetaU = distanceToChildNodeB > childNodeB.boundingSphereRadius ? atan(childNodeB.boundingSphereRadius / distanceToChildNodeB) : 3.14159265;
            
            float childBTheta = acos(clamp(dot(-directionToChildNodeB, childNodeB.axis), -1.0, 1.0));
            float childBThetaBar = max(childBTheta - childNodeB.thetaO - childBThetaU, 0);

            
            float childBImportance = 0;
            if (childBThetaBar > childNodeB.thetaE)
            {
                childBImportance = 0;
            }
            else
            {
                float childBThetaI = acos(clamp(dot(localShadingNormal, directionToChildNodeB), -1.0, 1.0));
                float childBThetaIBar = max(childBThetaI - childBThetaU, 0);
                
                childBImportance = max(cos(childBThetaIBar), 0) * max(cos(childBThetaBar), 0) * childNodeB.radiantPower / sqrDistanceToChildNodeB;
            }
            
            float importanceSum = childAImportance + childBImportance;
            if (importanceSum < 1e-18)
                return;
           
            float childAProbability = childAImportance / importanceSum;

            float u = RandomFloat(seedState);
            
            if (u < childAProbability)
            {
                node = childNodeA;
                traversingProbability *= childAProbability;
            }
            else
            {
                node = childNodeB;
                traversingProbability *= 1 - childAProbability;
            }
        }
    }
    //traversing not finished
    if (triangleIndex == -1)
        return;
    
    float distanceToLightPoint;
    float u;
    float v;
    float w;
    float3 pointA;
    float3 pointB;
    float3 pointC;
    
    //get random point on triangle
    float sqrtR1 = sqrt(RandomFloat(seedState));
    u = 1 - sqrtR1;
    v = RandomFloat(seedState) * sqrtR1;
    w = 1 - u - v;
        
    pointA = vertices[triangles[triangleIndex * 3]];
    pointB = vertices[triangles[triangleIndex * 3 + 1]];
    pointC = vertices[triangles[triangleIndex * 3 + 2]];
        
    float3 BVHVertexPosition = pointA * w + pointB * u + pointC * v;
    float3 vertexPosition = mul(localToWorldMatrix, float4(BVHVertexPosition, 1)).xyz;
        
    float3 localVertexPosition = vertexPosition - lightRay.origin;
    distanceToLightPoint = length(localVertexPosition);
       
    lightRay.direction = localVertexPosition / distanceToLightPoint;

    //intersect triangle & shader ray
    float lightRayMinT = 0;
    int nearestTriangleIndex = -1;
    float3 barycentricCoordinates = float3(0, 0, 0);
    int triTests = 0;
    int boxTests = 0;
    int objectIndex = 0;
    bool hitScene = IntersectScene(lightRay, lightRayMinT, nearestTriangleIndex, barycentricCoordinates, triTests, boxTests, objectIndex, 2, distanceToLightPoint - 0.01);
    
    if (!hitScene)
    {
        float3 bsdf = BSDF(shadingNormal, -ray.direction, lightRay.direction, material);
        float triangleArea = 0.5 * length(cross(pointB - pointA, pointC - pointA));
        float areaProbability = traversingProbability / triangleArea;
        
        float3 localLightSourceNormal = normalize((normals[triangles[3 * triangleIndex]] + normals[triangles[3 * triangleIndex + 1]] + normals[triangles[3 * triangleIndex + 2]]) / 3);
        float3 lightSourceNormal = normalize(mul(localToWorldMatrix, float4(localLightSourceNormal, 0)).xyz);
        float lightPDF = areaProbability / max(dot(-lightRay.direction, lightSourceNormal), 0.0001) * distanceToLightPoint * distanceToLightPoint;
        
        float2 uv = uvs[triangles[3 * triangleIndex]] * w + uvs[triangles[3 * triangleIndex + 1]] * u + uvs[triangles[3 * triangleIndex + 2]] * v;
        
        Material lightSourceMaterial = materialData[materialIndices[triangleIndex]];
        
        if (lightSourceMaterial.emissionColorMapIndex.x > -1)
        {
            lightSourceMaterial.emissionColor *= SampleEmissionColorMaps(uv, lightSourceMaterial.emissionColorMapIndex, lightSourceMaterial.baseDiffuseColorMapTilingFrequency);
        }
               
        if (lightTreeMIS)
        {
            float lightPDFSquared = lightPDF * lightPDF;
            float materialPDF = GetMaterialPDF(0, shadingNormal, -ray.direction, lightRay.direction, material, clearCoatProbability, sheenProbability, surfaceSpecularProbability, surfaceDiffuseProbability, volumeSpecularProbability, volumeDiffuseProbability);
            float materialPDFSquared = materialPDF * materialPDF;
            float lightRayWeight = lightPDFSquared / (materialPDFSquared + lightPDFSquared);
            
            //ray.radiance += ray.throughput * bsdf * max(dot(shadingNormal, lightRay.direction), 0.0001) / lightPDF * lightSourceMaterial.emissionColor * relativeLightSourceEmission * lightRayWeight * lightSourceMaterial.relativeEmissionStrength;
        }
        else
        {
            //ray.radiance += ray.throughput * bsdf * max(dot(shadingNormal, lightRay.direction), 0.0001) / lightPDF * lightSourceMaterial.emissionColor * relativeLightSourceEmission * lightSourceMaterial.relativeEmissionStrength;
        }
        //ray.radiance += ray.throughput * bsdf * max(dot(shadingNormal, lightRay.direction), 0.0001) / lightPDF * lightSourceMaterial.baseDiffuseColor * relativeLightSourceEmission * lightRayWeight * lightSourceMaterial.relativeEmissionStrength;
        //ray.radiance += ray.throughput * bsdf * max(dot(shadingNormal, lightRay.direction), 0.0001) / lightPDF * lightSourceMaterial.baseDiffuseColor * relativeLightSourceEmission * lightSourceMaterial.relativeEmissionStrength;
        
        hitLight = true;
    }
    return;
}

#endif