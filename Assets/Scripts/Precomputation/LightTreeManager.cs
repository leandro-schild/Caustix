using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NaughtyAttributes;
using UnityEditor;
using UnityEngine;
using System;
using static UnityEngine.Mesh;
using Unity.VisualScripting;

public class LightTreeManager : MonoBehaviour
{
    //settings
    [BoxGroup("Object")]
    public string objectFolderName;
    [BoxGroup("Object")]
    public bool applyToAllSubObjects;
    [BoxGroup("Object")]
    [HideIf("applyToAllSubObjects")]
    public string modelName;

    //variables
    private List<LightNode> nodes = new List<LightNode>();
    private int[] binaryPaths;
    private LightNode[] leafNodes;
    private bool[] triangleBelongsToA;
    private Vector3Int[] triangleIndices;
    private Vector3 regularizationFactors;

    private readonly object nodesLock = new object();

    private long completedNodes;
    private long completedWork;
    private int activeNodes;

    private int parallelThreshold = 2048;
    private int maxParallelDepth = 12;

    private readonly ParallelOptions parallelOptions = new ParallelOptions{ MaxDegreeOfParallelism = 24 };

    //main methods
#if UNITY_EDITOR
    public async Task SplitLightNodeWithProgressAsync(LightNode rootNode, Triangle[] triangles)
    {
        Interlocked.Exchange(ref completedNodes, 0);
        Interlocked.Exchange(ref completedWork, 0);
        Interlocked.Exchange(ref activeNodes, 0);

        long estimatedTotalWork = Math.Max(1L, (long)(triangles.Length * Math.Max(1.0, Math.Log(Math.Max(2, triangles.Length), 2)) * 6));

        try
        {
            EditorUtility.DisplayProgressBar("Light Tree Construction", "Starting split...", 0f);

            await Task.Yield();

            Task splitTask = Task.Run(() => SplitNode(rootNode, 0));

            while (!splitTask.IsCompleted)
            {
                long work = Interlocked.Read(ref completedWork);
                long completed = Interlocked.Read(ref completedNodes);
                int active = Volatile.Read(ref activeNodes);

                // Nur eine Schätzung, kein exakter Fertigstellungsgrad.
                float estimate = Mathf.Clamp((float)(work / (double)estimatedTotalWork), 0f, 0.99f);

                EditorUtility.DisplayProgressBar("Light Tree Construction", $"Nodes: {completed:N0} | " + $"Active: {active:N0} | " + $"SAOH work: {work:N0} | " + $"Estimated: {estimate:P1}", estimate);

                await Task.Delay(100);
            }

            // Wirft auch eventuelle Fehler aus dem Worker-Task.
            await splitTask;

            EditorUtility.DisplayProgressBar("Light Tree Construction", $"Completed: {Interlocked.Read(ref completedNodes):N0} nodes", 1f);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }
#endif

    [Button]
    public async void PrecomputeLightTree()
    {
        DataContainer dataContainer = Camera.main.GetComponent<RenderManager>().dataContainer;

        string sourceFolderPath = $"Assets/Objects/{objectFolderName}/Source";
        string[] parentGameObjectGUIDs = AssetDatabase.FindAssets("t:GameObject", new string[] { sourceFolderPath });
        if (parentGameObjectGUIDs.Length != 0)
        {
            //loop mesh datas
            foreach (string parentGameObjectGUID in parentGameObjectGUIDs)
            {
                string parentGameObjectPath = AssetDatabase.GUIDToAssetPath(parentGameObjectGUID);
                GameObject parentGameObject = AssetDatabase.LoadAssetAtPath<GameObject>(parentGameObjectPath);

                //load mesh data
                if (applyToAllSubObjects || parentGameObject.name == modelName)
                {
                    //load mesh data
                    string meshDataPath = $"Assets/Objects/{objectFolderName}/MeshData/{parentGameObject.name}.asset";

                    if (!AssetDatabase.AssetPathExists(meshDataPath))
                    {
                        Debug.LogError($"Mesh Data at {meshDataPath} not found");
                        return;
                    }
                    MeshData meshData = AssetDatabase.LoadAssetAtPath<MeshData>(meshDataPath);

                    //construct light tree
                    await ConstructLightTree(meshData.BVHVertices, meshData.triangles, meshData.emissionTriangleIndices, meshData.BVHNormals, meshData.materialIndices, meshData.materialAttributes);

                    List<int> sortedEmissionTriangleIndices = new List<int>();
                    //sort emission triangle indices
                    for (int i = 0; i < triangleIndices.Length; i++)
                    {
                        int originalTriangleIndex = triangleIndices[i][0];

                        sortedEmissionTriangleIndices.Add(meshData.emissionTriangleIndices[originalTriangleIndex]);
                    }
                    //replace with real triangle indices
                    for (int i = 0; i < nodes.Count; i++)
                    {
                        LightNode node = nodes[i];

                        node.minTriangleIndex = sortedEmissionTriangleIndices[node.minTriangleIndex];
                    }

                    //initialize binary paths
                    binaryPaths = new int[meshData.materialIndices.Length];
                    for (int i = 0; i < nodes.Count; i++)
                    {
                        LightNode node = nodes[i];
                        if (node.numTriangles == 1)
                        {
                            int triangleIndex = node.minTriangleIndex;
                            binaryPaths[triangleIndex] = (int)node.binaryPath;
                        }
                    }
                    meshData.binaryPaths = binaryPaths;

                    //create compute nodes
                    List<ComputeLightNode> computeNodes = new List<ComputeLightNode>();
                    foreach (LightNode node in nodes)
                    {
                        ComputeLightNode computeNode = new ComputeLightNode();

                        computeNode.center = node.boundingBox.GetCenter();
                        computeNode.boundingSphereRadius = node.boundingBox.GetSize().magnitude * 0.5f;

                        computeNode.axis = node.boundingCone.axis;
                        computeNode.thetaO = node.boundingCone.thetaO;
                        computeNode.thetaE = node.boundingCone.thetaE;

                        computeNode.radiantPower = node.radiantPower;

                        if (node.childAIndex == 0)
                        {
                            //leaf node
                            computeNode.isLeaf = 1;
                            computeNode.index = node.minTriangleIndex;
                        }
                        else
                        {
                            //parent node
                            computeNode.isLeaf = 0;
                            computeNode.index = node.childAIndex;
                        }

                        computeNodes.Add(computeNode);
                    }
                    meshData.computeLightNodes = computeNodes.ToArray();

                    meshData.emissionTriangleIndices = sortedEmissionTriangleIndices.ToArray();

                    //save mesh data
                    Selection.activeObject = null;

                    EditorUtility.SetDirty(meshData);

                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                }
            }
        }
        else
        {
            Debug.LogError("No Objects Found");
        }
    }

    public async Task ConstructLightTree(Vector3[] BVHVertices, int[] intTriangles, int[] emissionTriangleIndices, Vector3[] BVHNormals, int[] materialIndices, MaterialAttribute[] materialAttributes)
    {
        nodes.Clear();

        try
        {
            //get triangles
            EditorUtility.DisplayProgressBar("Light Tree Construction", "Getting triangles", 0f);
            Triangle[] triangles = GetTriangles(BVHVertices, intTriangles, emissionTriangleIndices);

            //sort triangles
            EditorUtility.DisplayProgressBar("Light Tree Construction", "Sorting triangles", 0.01f);
            triangleIndices = BVHBuilder.SortTriangles(triangles);

            //compute leaf nodes
            EditorUtility.DisplayProgressBar("Light Tree Construction", "Computing Leaf Nodes", 0.02f);
            ComputeLeafNodes(triangles, BVHNormals, BVHVertices, intTriangles, materialIndices, materialAttributes, emissionTriangleIndices);

            //get root bounds
            EditorUtility.DisplayProgressBar("Light Tree Construction", "Getting root bounds", 0.05f);
            BoundingBox rootBoundingBox = BVHBuilder.GetRootBoundingBox(triangles);
            BoundingCone rootBoundingCone = GetRootBoundingCone();
            float rootRadiantPower = GetRootRadiantPower();

            LightNode rootNode = new LightNode { boundingBox = rootBoundingBox, boundingCone = rootBoundingCone, radiantPower = rootRadiantPower, minTriangleIndex = 0, numTriangles = triangles.Length, binaryPath = 1u };

            nodes.Add(rootNode);

            //calculate regularization factor
            Vector3 rootNodeSize = rootNode.boundingBox.GetSize();
            float maxRootNodeSize = Mathf.Max(rootNodeSize.x, Mathf.Max(rootNodeSize.y, rootNodeSize.z));
            regularizationFactors = new Vector3(maxRootNodeSize / Mathf.Max(rootNodeSize.x, 1e-6f), maxRootNodeSize / Mathf.Max(rootNodeSize.y, 1e-6f), maxRootNodeSize / Mathf.Max(rootNodeSize.z, 1e-6f));

            triangleBelongsToA = new bool[triangleIndices.Length];

            await SplitLightNodeWithProgressAsync(rootNode, triangles);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }
    public Triangle[] GetTriangles(Vector3[] vertices, int[] intTriangles, int[] emissionTriangleIndices)
    {
        Triangle[] triangles = new Triangle[emissionTriangleIndices.Length];

        for (int i = 0; i < emissionTriangleIndices.Length; i++)
        {
            int triangleIndex = emissionTriangleIndices[i];

            Triangle triangle = new Triangle(vertices[intTriangles[triangleIndex * 3]], vertices[intTriangles[triangleIndex * 3 + 1]], vertices[intTriangles[triangleIndex * 3 + 2]]);

            triangles[i] = triangle;
        }
        return triangles;
    }
    public void ComputeLeafNodes(Triangle[] triangles, Vector3[] BVHNormals, Vector3[] BVHVertices, int[] intTriangles, int[] materialIndices, MaterialAttribute[] materialAttributes, int[] emissionTriangleIndices)
    {
        leafNodes = new LightNode[triangles.Length];
        
        //loop over triangles
        for (int i = 0; i < triangles.Length; i++)
        { 
            Triangle triangle = triangles[i];

            BoundingBox boundingBox = new BoundingBox();
            boundingBox.GrowToIncludeTriangle(triangle);

            int triangleIndex = emissionTriangleIndices[i];
            Vector3 BVHNormal = ((BVHNormals[intTriangles[3 * triangleIndex]] + BVHNormals[intTriangles[3 * triangleIndex + 1]] + BVHNormals[intTriangles[3 * triangleIndex + 2]] ) / 3f).normalized;
            BoundingCone boundingCone = new BoundingCone{axis = BVHNormal, thetaO = 0, thetaE = Mathf.PI * 0.5f };

            //calculate radiant power
            MaterialAttribute materialAttribute = materialAttributes[materialIndices[emissionTriangleIndices[i]]];
            Vector3 emissionColor = new Vector3(materialAttribute.baseDiffuseColor.r, materialAttribute.baseDiffuseColor.g, materialAttribute.baseDiffuseColor.b);
            float radiantPower = Mathf.PI * triangle.GetSurfaceArea() * materialAttribute.relativeEmissionStrength * Vector3.Dot(new Vector3(0.2126f, 0.7152f, 0.0722f), emissionColor);

            LightNode leafNode = new LightNode { boundingBox = boundingBox, boundingCone = boundingCone, radiantPower = radiantPower, minTriangleIndex = i, numTriangles = 1 };

            leafNodes[i] = leafNode;
        }
    }
    public BoundingCone GetRootBoundingCone()
    {
        BoundingCone rootBoundingCone = leafNodes[0].boundingCone.Copy();

        for (int i = 1; i < leafNodes.Length; i++)
        {
            LightNode leafNode = leafNodes[i];

            rootBoundingCone.GrowToIncludeCone(leafNode.boundingCone);
        }
        return rootBoundingCone;
    }
    public float GetRootRadiantPower()
    {
        float rootRadiantPower = 0;
        for (int i = 0; i < leafNodes.Length; i++)
        {
            LightNode leafNode = leafNodes[i];

            rootRadiantPower += leafNode.radiantPower;
        }
        return rootRadiantPower;
    }

    public void SplitNode(LightNode parentNode, int depth)
    {
        Interlocked.Increment(ref activeNodes);

        try
        {
            LightNode childNodeA;
            LightNode childNodeB;

            if (parentNode.numTriangles == 1)
                return;

            //leaf nodes
            if (parentNode.numTriangles == 2)  
            {
                lock (nodesLock)
                {
                    childNodeA = leafNodes[triangleIndices[parentNode.minTriangleIndex][0]];
                    childNodeA.minTriangleIndex = parentNode.minTriangleIndex;
                    childNodeA.binaryPath = parentNode.binaryPath << 1;
                    childNodeB = leafNodes[triangleIndices[parentNode.minTriangleIndex + 1][0]];
                    childNodeB.minTriangleIndex = parentNode.minTriangleIndex + 1;
                    childNodeB.binaryPath = (parentNode.binaryPath << 1) | 1u;

                    parentNode.childAIndex = nodes.Count;

                    nodes.Add(childNodeA);
                    nodes.Add(childNodeB);
                }
                return;
            }

            (int splitAxis, BoundingBox childABoundingBox, BoundingBox childBBoundingBox, BoundingCone childABoundingCone, BoundingCone childBBoundingCone, int childANumTriangles, int childBNumTriangles, float childARadiantPower, float childBRadiantPower) = GetSplit(parentNode);

            Interlocked.Add(ref completedWork, 6L * parentNode.numTriangles);

            Interlocked.Increment(ref completedNodes);

            //repartition triangle indices
            int nonSplitAxis1 = (splitAxis + 1) % 3;
            RepartitionTriangleIndices(parentNode, splitAxis, childANumTriangles, childBNumTriangles, nonSplitAxis1);
            int nonSplitAxis2 = (splitAxis + 2) % 3;
            RepartitionTriangleIndices(parentNode, splitAxis, childANumTriangles, childBNumTriangles, nonSplitAxis2);

            //create children nodes
            childNodeA = new LightNode { boundingBox = childABoundingBox, boundingCone = childABoundingCone, radiantPower = childARadiantPower, minTriangleIndex = parentNode.minTriangleIndex, numTriangles = childANumTriangles, binaryPath = parentNode.binaryPath << 1};
            childNodeB = new LightNode { boundingBox = childBBoundingBox, boundingCone = childBBoundingCone, radiantPower = childBRadiantPower, minTriangleIndex = parentNode.minTriangleIndex + childANumTriangles, numTriangles = childBNumTriangles, binaryPath = (parentNode.binaryPath << 1) | 1u };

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
                    Parallel.Invoke(parallelOptions, () => SplitNode(childNodeA, depth + 1), () => SplitNode(childNodeB, depth + 1));
                }
                else
                {
                    SplitNode(childNodeA, depth + 1);
                    SplitNode(childNodeB, depth + 1);
                }
            }
        }
        finally
        {
            Interlocked.Decrement(ref activeNodes);
        }
    }
    public (int splitAxis, BoundingBox childABoundingBox, BoundingBox childBBoundingBox, BoundingCone childABoundingCone, BoundingCone childBBoundingCone, int childANumTriangles, int childBNumTriangles, float childARadiantPower, float childBRadiantPower) GetSplit(LightNode parentNode)
    {
        int splitAxis = 0;
        float relativeCost = float.PositiveInfinity;
        BoundingBox childABoundingBox = new BoundingBox();
        BoundingBox childBBoundingBox = new BoundingBox();
        BoundingCone childABoundingCone = new BoundingCone();
        BoundingCone childBBoundingCone = new BoundingCone();
        int childANumTriangles = 0;
        int childBNumTriangles = 0;
        float childARadiantPower = 0;
        float childBRadiantPower = 0;

        float[] childBPartialCosts = new float[parentNode.numTriangles];
        BoundingBox[] childBBoundingBoxes = new BoundingBox[parentNode.numTriangles];
        BoundingCone[] childBBoundingCones = new BoundingCone[parentNode.numTriangles];
        float[] childBRadiantPowers = new float[parentNode.numTriangles];

        for (int i = 0; i < 3; i++)
        {
            float regularizationFactor = regularizationFactors[i];

            //right to left
            BoundingBox currentChildBBoundingBox = new BoundingBox();
            BoundingCone currentChildBBoundingCone = new BoundingCone();
            float currentChildBRadiantPower = 0;

            for (int j = parentNode.numTriangles + parentNode.minTriangleIndex - 1; j > parentNode.minTriangleIndex; j--)
            {
                //get sorted leaf node
                LightNode sortedNode = leafNodes[triangleIndices[j][i]];

                //grow bounding box
                currentChildBBoundingBox.GrowToIncludeBoundingBox(sortedNode.boundingBox);
                float childBHalfSurfaceArea = currentChildBBoundingBox.GetHalfSurfaceArea();

                //grow bounding cone
                currentChildBBoundingCone.GrowToIncludeCone(sortedNode.boundingCone);
                float childBSolidAngle = currentChildBBoundingCone.GetSolidAngle();

                //increase power
                currentChildBRadiantPower += sortedNode.radiantPower;

                childBPartialCosts[j - parentNode.minTriangleIndex] = currentChildBRadiantPower * childBHalfSurfaceArea * childBSolidAngle;

                childBBoundingBoxes[j - parentNode.minTriangleIndex] = currentChildBBoundingBox.Copy();
                childBBoundingCones[j - parentNode.minTriangleIndex] = currentChildBBoundingCone.Copy();

                childBRadiantPowers[j - parentNode.minTriangleIndex] = currentChildBRadiantPower;
            }

            //left to right
            BoundingBox currentChildABoundingBox = new BoundingBox();
            BoundingCone currentChildABoundingCone = new BoundingCone();
            float currentChildARadiantPower = 0;

            for (int j = parentNode.minTriangleIndex; j < parentNode.numTriangles + parentNode.minTriangleIndex - 1; j++)
            {
                //get sorted leaf node
                LightNode sortedNode = leafNodes[triangleIndices[j][i]];

                //grow bounding box
                currentChildABoundingBox.GrowToIncludeBoundingBox(sortedNode.boundingBox);
                float childAHalfSurfaceArea = currentChildABoundingBox.GetHalfSurfaceArea();

                //grow bounding cone
                currentChildABoundingCone.GrowToIncludeCone(sortedNode.boundingCone);
                float childASolidAngle = currentChildABoundingCone.GetSolidAngle();

                //increase radiant power
                currentChildARadiantPower += sortedNode.radiantPower;

                float childAPartialCost = currentChildARadiantPower * childAHalfSurfaceArea * childASolidAngle;
                float childBPartialCost = childBPartialCosts[j - parentNode.minTriangleIndex + 1];

                float currentRelativeCost = (childAPartialCost + childBPartialCost) * regularizationFactor;

                if (currentRelativeCost < relativeCost)
                {
                    relativeCost = currentRelativeCost;
                    splitAxis = i;
                    childABoundingBox = currentChildABoundingBox.Copy();
                    childBBoundingBox = childBBoundingBoxes[j - parentNode.minTriangleIndex + 1];
                    childABoundingCone = currentChildABoundingCone.Copy();
                    childBBoundingCone = childBBoundingCones[j - parentNode.minTriangleIndex + 1];
                    childANumTriangles = j - parentNode.minTriangleIndex + 1;
                    childBNumTriangles = parentNode.numTriangles - childANumTriangles;
                    childARadiantPower = currentChildARadiantPower;
                    childBRadiantPower = childBRadiantPowers[j - parentNode.minTriangleIndex + 1];
                }
            }
        }

        return (splitAxis, childABoundingBox, childBBoundingBox, childABoundingCone, childBBoundingCone, childANumTriangles, childBNumTriangles, childARadiantPower, childBRadiantPower);
    }
    public void RepartitionTriangleIndices(LightNode parentNode, int splitAxis, int childANumTriangles, int childBNumTriangles, int nonSplitAxis)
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

    [Button]
    public void ClearProgressBar()
    {
        EditorUtility.ClearProgressBar();
    }
}
