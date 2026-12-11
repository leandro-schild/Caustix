using JetBrains.Annotations;
using UnityEngine;

public class LightNode
{
    public BoundingBox boundingBox;
    public BoundingCone boundingCone;
    public float radiantPower;
    public int minTriangleIndex;
    public int numTriangles;
    public int childAIndex = 0;

    public uint binaryPath;
}
