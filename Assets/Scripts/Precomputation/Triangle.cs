using UnityEngine;

public class Triangle
{
    public Vector3 vertexA;
    public Vector3 vertexB;
    public Vector3 vertexC;
    public Vector3 center;

    public Triangle(Vector3 vertexA, Vector3 vertexB, Vector3 vertexC)
    {
        this.vertexA = vertexA;
        this.vertexB = vertexB;
        this.vertexC = vertexC;

        center = (vertexA + vertexB + vertexC) / 3f;
    }
    public float GetSurfaceArea()
    {
        Vector3 edgeA = vertexB - vertexA;
        Vector3 edgeB = vertexC - vertexA;

        return 0.5f * Vector3.Cross(edgeA, edgeB).magnitude;
    }
}
