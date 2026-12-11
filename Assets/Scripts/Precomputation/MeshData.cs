using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
[System.Serializable]
public struct ComputeGeometryNode
{
    public Vector3 minBound;
    public Vector3 maxBound;
    public int index;
    public int triangleCount;
}
[System.Serializable]
public struct ComputeLightNode
{
    public Vector3 center;
    public float boundingSphereRadius;
    public Vector3 axis;
    public float thetaO;
    public float thetaE;
    public float radiantPower;
    public int index;
    public int isLeaf;
}
[PreferBinarySerialization]
public class MeshData : ScriptableObject
{
    public Vector3[] BVHVertices;
    public Vector3[] BVHNormals;
    public Vector2[] uvs;
    public int[] triangles;
    public int[] materialIndices;
    public int[] emissionTriangleIndices;
    public int[] binaryPaths;
    public ComputeGeometryNode[] computeGeometryNodes;
    public ComputeLightNode[] computeLightNodes;
    public MaterialAttribute[] materialAttributes;
    public Matrix4x4 BVHLocalToWorldMatrix;
}
