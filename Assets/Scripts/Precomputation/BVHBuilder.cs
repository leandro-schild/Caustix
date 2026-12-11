using System;
using System.Collections.Generic;
using NUnit.Framework.Constraints;
using UnityEditor;
using UnityEngine;
using System.Threading.Tasks;
using System.Threading;

public class BVHBuilder
{
    public const float traversingCost = 1.2f;
    public static List<GeometryNode> nodes = new List<GeometryNode>();
    public static Vector3Int[] triangleIndices;
    private static bool[] triangleBelongsToA;
    private static readonly object nodesLock = new object();

    private static long completedNodes;
    private static long completedWork;
    private static int activeNodes;

    private const int parallelThreshold = 2048;
    private const int maxParallelDepth = 12;

    private static readonly ParallelOptions parallelOptions = new ParallelOptions{ MaxDegreeOfParallelism = 24 };

#if UNITY_EDITOR
    public static async Task SplitGeometryNodeWithProgressAsync(GeometryNode rootNode, Triangle[] triangles)
    {
        Interlocked.Exchange(ref completedNodes, 0);
        Interlocked.Exchange(ref completedWork, 0);
        Interlocked.Exchange(ref activeNodes, 0);

        long estimatedTotalWork = Math.Max(1L, (long)(triangles.Length * Math.Max(1.0, Math.Log(Math.Max(2, triangles.Length), 2)) * 6));

        try
        {
            EditorUtility.DisplayProgressBar("BVH Construction", "Starting split...", 0f);

            await Task.Yield();

            Task splitTask = Task.Run(() => SplitNode(rootNode, triangles, 0));

            while (!splitTask.IsCompleted)
            {
                long work = Interlocked.Read(ref completedWork);
                long completed = Interlocked.Read(ref completedNodes);
                int active = Volatile.Read(ref activeNodes);

                // Nur eine Schätzung, kein exakter Fertigstellungsgrad.
                float estimate = Mathf.Clamp((float)(work / (double)estimatedTotalWork), 0f, 0.99f);

                EditorUtility.DisplayProgressBar("BVH Construction", $"Nodes: {completed:N0} | " + $"Active: {active:N0} | " + $"SAH work: {work:N0} | " + $"Estimated: {estimate:P1}", estimate);

                await Task.Delay(100);
            }

            // Wirft auch eventuelle Fehler aus dem Worker-Task.
            await splitTask;

            EditorUtility.DisplayProgressBar("BVH Construction", $"Completed: {Interlocked.Read(ref completedNodes):N0} nodes", 1f);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }
#endif
    public static async Task ConstructBVH(Vector3[] vertices, int[] intTriangles)
    {
        if (vertices == null)
            throw new ArgumentNullException(nameof(vertices));
        if (intTriangles == null)
            throw new ArgumentNullException(nameof(intTriangles));
        if (intTriangles.Length % 3 != 0)
            throw new ArgumentException(
                "Triangle index count must be divisible by 3.");

        nodes.Clear();

        if (intTriangles.Length == 0)
        {
            EditorUtility.ClearProgressBar();
            return;
        }

        try
        {
            EditorUtility.DisplayProgressBar("BVH Construction", "Getting triangles", 0f);

            Triangle[] triangles = GetTriangles(vertices, intTriangles);

            EditorUtility.DisplayProgressBar("BVH Construction", "Sorting triangles", 0.01f);

            triangleIndices = SortTriangles(triangles);

            EditorUtility.DisplayProgressBar("BVH Construction", "Getting root bounds", 0.05f);

            BoundingBox rootBoundingBox = GetRootBoundingBox(triangles);

            GeometryNode rootNode = new GeometryNode{ boundingBox = rootBoundingBox, minTriangleIndex = 0, numTriangles = triangles.Length };

            nodes.Add(rootNode);

            triangleBelongsToA = new bool[triangleIndices.Length];

            await SplitGeometryNodeWithProgressAsync(rootNode, triangles);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }
    public static Triangle[] GetTriangles(Vector3[] vertices, int[] intTriangles)
    {
        int numTriangles = Mathf.CeilToInt((float)intTriangles.Length / 3);
        Triangle[] triangles = new Triangle[numTriangles];

        for (int i = 0; i < numTriangles; i++)
        {
            Triangle triangle = new Triangle ( vertices[intTriangles[i * 3]], vertices[intTriangles[i * 3 + 1]], vertices[intTriangles[i * 3 + 2]] );

            triangles[i] = triangle;
        }
        return triangles;
    }
    public static BoundingBox GetRootBoundingBox(Triangle[] triangles)
    {
        BoundingBox rootBoundingBox = new BoundingBox { minBound = Vector3.one * float.PositiveInfinity, maxBound = Vector3.one * float.NegativeInfinity };

        for (int i = 0; i < triangles.Length; i++)
        {
            Triangle triangle = triangles[i];
            rootBoundingBox.GrowToIncludeTriangle(triangle);
        }
        return rootBoundingBox;
    }
    public static void SplitNode(GeometryNode parentNode, Triangle[] triangles, int depth)
    {
        Interlocked.Increment(ref activeNodes);

        try
        {
            (int splitAxis, float relativeCost, BoundingBox childABoundingBox, BoundingBox childBBoundingBox, int childANumTriangles, int childBNumTriangles) = GetSplit(parentNode, triangles);

            Interlocked.Add(ref completedWork, 6L * parentNode.numTriangles);

            Interlocked.Increment(ref completedNodes);


            float parentHalfSurfaceArea = parentNode.boundingBox.GetHalfSurfaceArea();
            float splitCost = traversingCost + relativeCost / parentHalfSurfaceArea;

            if (splitCost >= parentNode.numTriangles)
            {
                return;
            }

            //repartition triangle indices
            int nonSplitAxis1 = (splitAxis + 1) % 3;
            RepartitionTriangleIndices(parentNode, splitAxis, childANumTriangles, childBNumTriangles, nonSplitAxis1);
            int nonSplitAxis2 = (splitAxis + 2) % 3;
            RepartitionTriangleIndices(parentNode, splitAxis, childANumTriangles, childBNumTriangles, nonSplitAxis2);

            //create children nodes
            GeometryNode childNodeA = new GeometryNode { boundingBox = childABoundingBox, minTriangleIndex = parentNode.minTriangleIndex, numTriangles = childANumTriangles };
            GeometryNode childNodeB = new GeometryNode { boundingBox = childBBoundingBox, minTriangleIndex = parentNode.minTriangleIndex + childANumTriangles, numTriangles = childBNumTriangles };
            
            if (childNodeA.numTriangles > 0 && childNodeB.numTriangles > 0)
            {

                lock (nodesLock)
                {
                    parentNode.childAIndex = nodes.Count;

                    nodes.Add(childNodeA);
                    nodes.Add(childNodeB);
                }

                bool shouldParallelize =
                parentNode.numTriangles >= parallelThreshold &&
                depth < maxParallelDepth;

                if (shouldParallelize)
                {
                    Parallel.Invoke(parallelOptions, () => SplitNode(childNodeA, triangles, depth + 1), () => SplitNode(childNodeB, triangles, depth + 1));
                }
                else
                {
                    SplitNode(childNodeA, triangles, depth + 1);
                    SplitNode(childNodeB, triangles, depth + 1);
                }
            }
        }
        finally
        {
            Interlocked.Decrement(ref activeNodes);
        }
    }
    public static void RepartitionTriangleIndices(GeometryNode parentNode, int splitAxis, int childANumTriangles, int childBNumTriangles, int nonSplitAxis)
    {
        int[] childATriangleIndices = new int[childANumTriangles];
        int[] childBTriangleIndices = new int[childBNumTriangles];

        //set mask
        for (int i = parentNode.minTriangleIndex; i < parentNode.minTriangleIndex + parentNode.numTriangles; i++)
        {
            triangleBelongsToA[triangleIndices[i][nonSplitAxis]] = false;
        }
        for (int i = parentNode.minTriangleIndex; i < parentNode.minTriangleIndex + childANumTriangles; i++)
        {
            triangleBelongsToA[triangleIndices[i][splitAxis]] = true;
        }

        //sort triangle indices into temp arrays
        int j = 0;
        int k = 0;

        for (int i = parentNode.minTriangleIndex; i < parentNode.minTriangleIndex + parentNode.numTriangles; i++)
        {
            //sort triangles along non split axis 1
            int triangleIndex = triangleIndices[i][nonSplitAxis];

            if (!triangleBelongsToA[triangleIndex])
            {
                //triangle in child B bounding box
                childBTriangleIndices[k] = triangleIndex;
                k++;
            }
            else
            {
                //triangle in child A bounding box
                childATriangleIndices[j] = triangleIndex;
                j++;
            }
        }

        //overwrite triangle indices section
        //child A
        j = 0;
        for (int i = parentNode.minTriangleIndex; i < parentNode.minTriangleIndex + childANumTriangles; i++)
        {
            triangleIndices[i][nonSplitAxis] = childATriangleIndices[j];
            j++;
        }
        //child B
        j = 0;
        for (int i = parentNode.minTriangleIndex + childANumTriangles; i < parentNode.minTriangleIndex + parentNode.numTriangles; i++)
        {
            triangleIndices[i][nonSplitAxis] = childBTriangleIndices[j];
            j++;
        }
    }

    public static (int splitAxis, float relativeCost, BoundingBox childABoundingBox, BoundingBox childBBoundingBox, int childANumTriangles, int childBNumTriangles) GetSplit(GeometryNode parentNode, Triangle[] triangles)
    {
        int splitAxis = 0;
        float relativeCost = float.PositiveInfinity;
        BoundingBox childABoundingBox = new BoundingBox();
        BoundingBox childBBoundingBox = new BoundingBox();
        int childANumTriangles = 0;
        int childBNumTriangles = 0;

        float[] childBPartialCosts = new float[parentNode.numTriangles];
        BoundingBox[] childBBoundingBoxes = new BoundingBox[parentNode.numTriangles];

        for (int i = 0; i < 3; i++)
        {
            //right to left
            BoundingBox currentChildBBoundingBox = new BoundingBox();
            int k = 1;
            for (int j = parentNode.numTriangles + parentNode.minTriangleIndex - 1; j > parentNode.minTriangleIndex; j--)
            {
                //get sorted triangle
                Triangle sortedTriangle = triangles[triangleIndices[j][i]];
                currentChildBBoundingBox.GrowToIncludeTriangle(sortedTriangle);
                float childBHalfSurfaceArea = currentChildBBoundingBox.GetHalfSurfaceArea();

                childBPartialCosts[j - parentNode.minTriangleIndex] = childBHalfSurfaceArea * k;

                childBBoundingBoxes[j - parentNode.minTriangleIndex] = currentChildBBoundingBox.Copy();

                k++;
            }

            //left to right
            BoundingBox currentChildABoundingBox = new BoundingBox();

            for (int j = parentNode.minTriangleIndex; j < parentNode.numTriangles + parentNode.minTriangleIndex - 1; j++)
            {
                //get sorted triangle
                Triangle sortedTriangle = triangles[triangleIndices[j][i]];
                currentChildABoundingBox.GrowToIncludeTriangle(sortedTriangle);
                float childAHalfSurfaceArea = currentChildABoundingBox.GetHalfSurfaceArea();

                float childAPartialCost = childAHalfSurfaceArea * (j + 1 - parentNode.minTriangleIndex);
                float childBPartialCost = childBPartialCosts[j - parentNode.minTriangleIndex + 1];

                float currentRelativeCost = childAPartialCost + childBPartialCost;

                if (currentRelativeCost < relativeCost)
                {
                    relativeCost = currentRelativeCost;
                    splitAxis = i;
                    childABoundingBox = currentChildABoundingBox.Copy();
                    childBBoundingBox = childBBoundingBoxes[j - parentNode.minTriangleIndex + 1];
                    childANumTriangles = j - parentNode.minTriangleIndex + 1;
                    childBNumTriangles = parentNode.numTriangles - childANumTriangles;
                }
            }
        }

        return (splitAxis, relativeCost, childABoundingBox, childBBoundingBox, childANumTriangles, childBNumTriangles);
    }
    public static Vector3Int[] SortTriangles(Triangle[] triangles)
    {
        if (triangles == null)
            throw new ArgumentNullException(nameof(triangles));

        int n = triangles.Length;
        Vector3Int[] triangleIndices = new Vector3Int[n];

        if (n == 0)
            return triangleIndices;

        int[] indices = new int[n];
        int[] temp = new int[n];
        float[] keys = new float[n];

        for (int axis = 0; axis < 3; axis++)
        {
            // Centroid-Koordinaten vorbereiten.
            for (int i = 0; i < n; i++)
            {
                Vector3 c = triangles[i].center;

                keys[i] = axis == 0 ? c.x
                        : axis == 1 ? c.y
                        : c.z;

                indices[i] = i;
            }

            // Iterativer Merge Sort.
            int[] src = indices;
            int[] dst = temp;

            for (int width = 1; width < n;)
            {
                for (int left = 0; left < n;)
                {
                    int mid = (int)Math.Min((long)left + width, n);
                    int right = (int)Math.Min((long)mid + width, n);

                    int i = left;
                    int j = mid;
                    int k = left;

                    while (i < mid && j < right)
                    {
                        int a = src[i];
                        int b = src[j];

                        if (keys[a].CompareTo(keys[b]) <= 0)
                            dst[k++] = src[i++];
                        else
                            dst[k++] = src[j++];
                    }

                    while (i < mid)
                        dst[k++] = src[i++];

                    while (j < right)
                        dst[k++] = src[j++];

                    left = right;
                }

                int[] swap = src;
                src = dst;
                dst = swap;

                if (width > n / 2)
                    break;

                width *= 2;
            }

            // Sicherstellen, dass das Ergebnis in indices liegt.
            if (!ReferenceEquals(src, indices))
                Array.Copy(src, indices, n);

            // Sortierte Indizes in das Ergebnis schreiben.
            for (int i = 0; i < n; i++)
            {
                Vector3Int v = triangleIndices[i];

                if (axis == 0)
                    v.x = indices[i];
                else if (axis == 1)
                    v.y = indices[i];
                else
                    v.z = indices[i];

                triangleIndices[i] = v;
            }
        }

        return triangleIndices;
    }
}
