#ifndef COMMON_INCLUDED
#define COMMON_INCLUDED

//structs
struct Ray
{
    float3 origin;
    float3 direction;
    float3 throughput;
    float3 radiance;
    bool inMedium;
    int radianceType;
};
struct Material
{
    //geometry
    int thinVolume;
    int hasBaseMask;
    int2 normalMapIndex;
    float relativeNormalMappingStrength;
    int2 displacementMapIndex;
    float relativeDisplacementStrength;
    float2 normalMapTilingFrequency;
    //clear coat
    float clearCoatWeight;
    float clearCoatRoughness;
    float clearCoatRefractiveIndex;
    float3 clearCoatTint;
    //sheen
    float sheenWeight;
    float sheenRoughness;
    float3 sheenTint;
    //base surface
    float baseRoughness;
    int hasBaseRoughnessMap;
    float3 baseSpecularColor;
    int2 baseSpecularColorMapIndex;
    float2 baseSpecularColorMapTilingFrequency;
    //base substrate volume
    float3 baseDiffuseColor;
    int2 baseDiffuseColorMapIndex;
    float transmissionWeight;
    float diffuseTransmissionWeight;
    int isTransparent;
    float relativeEmissionStrength;
    float3 emissionColor;
    int2 emissionColorMapIndex;
    float2 baseDiffuseColorMapTilingFrequency;
};
struct Object
{
    int rootGeometryNodeIndex;
    int rootLightNodeIndex;
    float4x4 worldToLocalMatrix;
    float4x4 localToWorldMatrix;
};
struct LightNode
{
    float3 center;
    float boundingSphereRadius;
    float3 axis;
    float thetaO;
    float thetaE;
    float radiantPower;
    int index;
    int isLeaf;
};

//variables
//general
int numParentObjects;
int numVertices;
int numTriangles;
int numMaterials;
int numRootNodes;
int numLightNodes;
int sampleIndex;
float4x4 cameraToWorldMatrix;
float4x4 previousCameraToWorldMatrix;
float4x4 inverseProjectionMatrix;
float4 textureResolutions;
float seed;
float2 pixelOffset;
//post processing
int viewMode;
int numSamplesPerFrame;
int numMaxRayBounces;
int numMaxTransparentRayBounces;
float minSurvivalProbability;
//scene
bool ground;
bool fog;
float3 fogExtinction;
float3 fogInScattering;
float fogAnisotropy;
//materials
bool normalMapping;
float normalMappingStrength;
bool clearCoats;
bool sheen;
bool transparentMedia;
bool thinSurfaces;
float3 chlorophyllTint;
float raySurfaceOffset;
bool lightTreeMIS;
//light sources
float relativeSkyboxIntensity;
bool skyboxRays;
float skyboxRotation;
float relativeLightSourceEmission;
bool lightRays;
//camera effects
bool depthOfField;
float focusDistance;
float defocusStrength;
//debug
float debugFloat1;
float debugFloat2;
float debugFloat3;
float debugFloat4;
int debugInt1;
int debugInt2;
int debugInt3;
bool debugBool1;
bool debugBool2;
bool debugBool3;
float3 debugVector1;
float3 debugVector2;
//buffers
StructuredBuffer<float3> vertices;
StructuredBuffer<float3> normals;
StructuredBuffer<float2> uvs;
StructuredBuffer<int> triangles;
StructuredBuffer<int> materialIndices;
StructuredBuffer<Material> materialData;
StructuredBuffer<LightNode> lightNodes;
StructuredBuffer<int> binaryPaths;
StructuredBuffer<Object> objects;

//methods
float RandomFloat(inout uint x)
{
    uint state = x * 747796405u + 2891336453u;

    uint word = ((state >> ((state >> 28u) + 4u)) ^ state) * 277803737u;
    x = (word >> 22u) ^ word;
    
    return (x >> 8) * (1.0 / 16777216.0);
}
float3 Slerp(float3 v0, float3 v1, float t)
{
    float dotProduct = dot(v0, v1);
    dotProduct = clamp(dotProduct, -1.0f, 1.0f);
    
    const float EPSILON = 1e-6f;
    
    if (abs(dotProduct) > 1.0f - EPSILON)
    {
        return normalize(lerp(v0, v1, t));
    }
    
    float theta = acos(dotProduct);
    float sinTheta = sin(theta);
    
    float weight0 = sin((1.0f - t) * theta) / sinTheta;
    float weight1 = sin(t * theta) / sinTheta;
    
    return v0 * weight0 + v1 * weight1;
}
float2 GetRandomPointInCircle(inout uint seedState)
{
    float phi = 6.28318530718f * RandomFloat(seedState);
    float2 offset = float2(cos(phi), sin(phi)) * sqrt(RandomFloat(seedState));
    
    return offset;
}
#endif