using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class GeometryNode
{
    public BoundingBox boundingBox;
    public int minTriangleIndex;
    public int numTriangles;
    public int childAIndex = 0;
}
