using System.Drawing;
using UnityEngine;

[System.Serializable]
public class BoundingBox
{
    public Vector3 minBound = Vector3.one * float.PositiveInfinity;
    public Vector3 maxBound = Vector3.one * float.NegativeInfinity;
    //public Vector3 centre => (minBound + maxBound) * 0.5f;
    //public Vector3 size => maxBound - minBound;

    public BoundingBox Copy()
    {
        return new BoundingBox { minBound = minBound, maxBound = maxBound };
    }
    public void GrowToIncludeVertex(Vector3 point)
    {
        minBound = Vector3.Min(minBound, point);
        maxBound = Vector3.Max(maxBound, point);
    }

    public void GrowToIncludeTriangle(Triangle triangle)
    {
        GrowToIncludeVertex(triangle.vertexA);
        GrowToIncludeVertex(triangle.vertexB);
        GrowToIncludeVertex(triangle.vertexC);
    }
    public void GrowToIncludeBoundingBox(BoundingBox boundingBox)
    {
        minBound = Vector3.Min(minBound, boundingBox.minBound);
        maxBound = Vector3.Max(maxBound, boundingBox.maxBound);
    }
    public Vector3 GetSize()
    {
        return maxBound - minBound;
    }
    public Vector3 GetCenter()
    {
        return (maxBound + minBound) * 0.5f;
    }
    public float GetHalfSurfaceArea()
    {
        Vector3 size = GetSize();
        return size.x * (size.y + size.z) + size.y * size.z;
    }
}
