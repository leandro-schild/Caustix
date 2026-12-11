#include "Common.hlsl"

//structs
struct GeometryNode
{
    float3 minBound;
    float3 maxBound;
    int index;
    int triangleCount;
};
//buffers
StructuredBuffer<GeometryNode> geometryNodes;

//methods
float IntersectBox(float3 origin, float3 direction, float3 minBounds, float3 maxBounds)
{
    float3 invDir = 1.0f / direction;

    float3 t0 = (minBounds - origin) * invDir;
    float3 t1 = (maxBounds - origin) * invDir;

    float3 tMin = min(t0, t1);
    float3 tMax = max(t0, t1);

    float tEnter = max(max(tMin.x, tMin.y), tMin.z);
    float tExit = min(min(tMax.x, tMax.y), tMax.z);

    return (tExit >= max(tEnter, 0.0)) ? max(tEnter, 0.0) : 999999;
}
bool IntersectTriangle(float3 origin, float3 direction, int triangleIndex, out float t, out float3 barycentricCoordinates)
{
    t = 9999999;
    barycentricCoordinates = float3(0, 0, 0);
    
    float3 V0 = vertices[triangles[3 * triangleIndex]].xyz;
    float3 V1 = vertices[triangles[3 * triangleIndex + 1]].xyz;
    float3 V2 = vertices[triangles[3 * triangleIndex + 2]].xyz;
    //calculate edges
    float3 E1 = V1 - V0;
    float3 E2 = V2 - V0;
    //calculate determinant
    float3 P = cross(direction, E2);
    float determinant = dot(E1, P);
    if (abs(determinant) < 1e-8f)
        return false;
    //calculate u
    float inverseDeterminant = 1 / determinant;
    float3 T = origin - V0;
    float u = dot(T, P) * inverseDeterminant;
    if (u < 0.0 || u > 1.0)
        return false;
    //calculate v
    float3 Q = cross(T, E1);
    float v = dot(direction, Q) * inverseDeterminant;
    if (v < 0.0 || u + v > 1.0)
        return false;
    //calculate t
    t = dot(E2, Q) * inverseDeterminant;
    
    barycentricCoordinates = float3(u, v, 1 - u - v);
    
    return true;
}
bool IntersectScene(Ray ray, out float minT, out int nearestTriangleIndex, out float3 barycentricCoordinates, inout int triTests, inout int boxTests, inout int objectIndex, int type, float lightDistance)
{
    minT = 99999.0f;
    barycentricCoordinates = float3(0, 0, 0);
    nearestTriangleIndex = -1;
    objectIndex = 0;
    bool hitAnyTriangle = false;

    int nodeStack[32];
    int stackIndex = 0;
    
    //set root node indices
    for (int j = 0; j < numRootNodes; j++)
    {
        Object object = objects[j];
        int rootNodeIndex = object.rootGeometryNodeIndex;
        if (rootNodeIndex == -1)
            continue;
        GeometryNode rootNode = geometryNodes[rootNodeIndex];
        
        //transform ray to local object space
        float4x4 worldToLocalMatrix = object.worldToLocalMatrix;
        float3 localOrigin = mul(worldToLocalMatrix, float4(ray.origin, 1)).xyz;
        float3 localDirection = mul((float3x3) worldToLocalMatrix, ray.direction);
        
        boxTests++;
        if (IntersectBox(localOrigin, localDirection, rootNode.minBound, rootNode.maxBound) < 999999)
        {
            //hit root box
            //loop through child
            nodeStack[stackIndex++] = rootNodeIndex;
            [loop]
            while (stackIndex > 0)
            {
                int nodeIndex = nodeStack[--stackIndex];
                GeometryNode node = geometryNodes[nodeIndex];
                //triTests++;
                if (node.triangleCount > 0)
                {
                    //is leaf
                    for (int i = node.index; i < node.index + node.triangleCount; i++)
                    {
                        float t = 0.0f;
                        float3 bary = float3(0, 0, 0);
                        triTests++;
                        if (IntersectTriangle(localOrigin, localDirection, i, t, bary))
                        {
                            if (t < minT && t > 0.00001)
                            {
                                Material material = materialData[materialIndices[i]];
                                if (material.hasBaseMask)
                                {
                                    float2 uv = uvs[triangles[3 * i]] * bary.z + uvs[triangles[3 * i + 1]] * bary.x + uvs[triangles[3 * i + 2]] * bary.y;
                                    float4 baseDiffuseColor = SampleBaseDiffuseColorMaps(uv, material.baseDiffuseColorMapIndex, material.baseDiffuseColorMapTilingFrequency);
                                
                                    if (baseDiffuseColor.w > 0.5)
                                    {
                                        if (type == 1)
                                            return true;
                                        if (type == 2 && t < lightDistance && material.isTransparent == 0)
                                            return true;
                                
                                        minT = t;
                                        barycentricCoordinates = bary;
                                        nearestTriangleIndex = i;
                                        hitAnyTriangle = true;
                                        objectIndex = j;
                                    }
                                }
                                else
                                {
                                    if (type == 1)
                                        return true;
                                    if (type == 2 && t < lightDistance && material.isTransparent == 0)
                                        return true;
                                
                                    minT = t;
                                    barycentricCoordinates = bary;
                                    nearestTriangleIndex = i;
                                    hitAnyTriangle = true;
                                    objectIndex = j;
                                }
                            }
                        }
                    }
                }
                else
                {
                    GeometryNode childA = geometryNodes[node.index + 0];
                    GeometryNode childB = geometryNodes[node.index + 1];
                    boxTests += 2;
                    float dstA = IntersectBox(localOrigin, localDirection, childA.minBound, childA.maxBound);
                    float dstB = IntersectBox(localOrigin, localDirection, childB.minBound, childB.maxBound);

                    if (dstA > dstB)
                    {
                        if (dstA < minT)
                            nodeStack[stackIndex++] = node.index;
                        if (dstB < minT)
                            nodeStack[stackIndex++] = node.index + 1;
                    }
                    else
                    {
                        if (dstB < minT)
                            nodeStack[stackIndex++] = node.index + 1;
                        if (dstA < minT)
                            nodeStack[stackIndex++] = node.index;
                    }
                }
            }
        }
    }
    if (type == 0)
    {
        return hitAnyTriangle;
    }
    else
    {
        return false;
    }
}