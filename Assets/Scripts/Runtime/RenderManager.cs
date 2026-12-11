using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using static UnityEngine.Mesh;

public class RenderManager : MonoBehaviour
{
    //objects
    public ComputeShader renderShader;
    public SettingsManager settingsManager;
    public ImageEffectManager imageEffectManager;
    private MainSettings settings;
    public DataContainer dataContainer;
    public RecordingManager recordingManager;
    public Shader channelPacking;
    private Material channelPackingMaterial;
    //textures
    [HideInInspector]
    public RenderTexture baseColorTexture;
    [HideInInspector]
    public RenderTexture diffuseRadianceTexture;
    [HideInInspector]
    public RenderTexture specularRadianceTexture;
    [HideInInspector]
    public RenderTexture directRadianceTexture;
    [HideInInspector]
    public RenderTexture depthTexture;
    [HideInInspector]
    public RenderTexture normalTexture;
    [HideInInspector]
    public RenderTexture roughnessTexture;
    [HideInInspector]
    public RenderTexture specularTexture;
    private Texture2D marginalCDFTexture;
    private Texture2D conditionalCDFTexture;
    private Texture2D solidAnglePDFTexture;
    //variables
    private int numParentObjects;
    private int numVertices;
    private int numTriangles;
    private int numMaterials;
    private int numGeometryNodes;
    private int numLightNodes;
    private int numRootNodes;
    private Vector3 lastCameraPosition;
    private Quaternion lastCameraRotation;
    [HideInInspector]
    public int sampleIndex;
    [HideInInspector]
    public Vector2Int screenResolution;
    [HideInInspector]
    public Matrix4x4 inverseProjectionMatrix;
    [HideInInspector]
    public Matrix4x4 cameraToWorldMatrix;
    [HideInInspector]
    public Matrix4x4 previousCameraToWorldMatrix;
    //lists
    private List<Vector3> vertices = new List<Vector3>();
    private List<Vector3> normals = new List<Vector3>();
    private List<Vector2> uvs = new List<Vector2>();
    private List<int> meshTriangles = new List<int>();
    private List<int> triangles = new List<int>();
    private List<int> materialIndices = new List<int>();
    private List<ComputeLightNode> lightNodes = new List<ComputeLightNode>();
    private List<int> binaryPaths = new List<int>();
    private List<ComputeGeometryNode> geometryNodes = new List<ComputeGeometryNode>();
    private List<GameObject> parentGameObjects = new List<GameObject>();
    private List<MeshData> meshDatas = new List<MeshData>();
    private List<ComputeObject> objects = new List<ComputeObject>();
    //buffers
    private ComputeBuffer verticesBuffer;
    private ComputeBuffer trianglesBuffer;
    private ComputeBuffer normalsBuffer;
    private ComputeBuffer uvsBuffer;
    private ComputeBuffer materialIndicesBuffer;
    private ComputeBuffer materialDataBuffer;
    private ComputeBuffer geometryNodesBuffer;
    private ComputeBuffer objectsBuffer;
    private ComputeBuffer lightNodesBuffer;
    private ComputeBuffer binaryPathsBuffer;
    //structs
    private struct ComputeRayBounceSettings
    {
        public float numSkyboxRays;
        public float numLightRays;
        public float minLuminance;
        public float minLuminanceProbability;
        public float maxLuminance;
    }
    private struct ComputeObject
    {
        public int rootGeometryNode;
        public int rootLightNode;
        public Matrix4x4 worldToLocalMatrix;
        public Matrix4x4 localToWorldMatrix;
    }
    //methods
    /*private void UpdateObjectPositions()
    {
        for (int i = 0; i < objects.Count; i++)
        {
            ComputeObject computeObject = objects[i];

            BVHData savedBVHData = parentGameObjects[i].GetComponent<BVHPrecompute>().savedBVHData;
            computeObject.worldToLocalMatrix = savedBVHData.localToWorldMatrix * parentGameObjects[i].transform.worldToLocalMatrix;
            computeObject.localToWorldMatrix = computeObject.worldToLocalMatrix.inverse;

            objects[i] = computeObject;
        }

        objectsBuffer.SetData(objects);
    }*/
    private void InitMeshLists()
    {
        parentGameObjects.Clear();
        vertices.Clear();
        normals.Clear();
        uvs.Clear();
        meshTriangles.Clear();
        triangles.Clear();
        materialIndices.Clear();
        lightNodes.Clear();
        binaryPaths.Clear();
        geometryNodes.Clear();
        parentGameObjects.Clear();
        meshDatas.Clear();
        objects.Clear();

        MaterialManager.meshMaterialIndices.Clear();
        MaterialManager.materialData.Clear();
        MaterialManager.meshEmissionTriangleMask.Clear();
        MaterialManager.materialAttributeIndicesDictionary.Clear();

        MaterialManager.normalMaps.Clear();
        MaterialManager.normalMapIndices.Clear();
        MaterialManager.displacementMaps.Clear();
        MaterialManager.displacementMapIndices.Clear();
        MaterialManager.baseDiffuseColorMaps.Clear();
        MaterialManager.baseDiffuseColorMapIndices.Clear();
        MaterialManager.baseSpecularColorMaps.Clear();
        MaterialManager.baseSpecularColorMapIndices.Clear();
        MaterialManager.emissionColorMaps.Clear();
        MaterialManager.emissionColorMapIndices.Clear();

        parentGameObjects = Object.FindObjectsByType<GameObjectSettings>()
        .Select(x => x.gameObject)
        .Where(x => x.activeInHierarchy)
        .ToList();

        //loop through parent gameobjects
        for (int h = 0; h < parentGameObjects.Count; h++)
        {
            GameObject parentGameObject = parentGameObjects[h];

            GameObjectSettings gameObjectSettings = parentGameObject.GetComponent<GameObjectSettings>();

            //load mesh data
            MeshData meshData = dataContainer.GetMeshData(gameObjectSettings.modelName);

            int startNumTriangles = materialIndices.Count;
            int startNumGeometryNodes = geometryNodes.Count;
            int startNumLightNodes = lightNodes.Count;
 
            ProcessObjectMesh(parentGameObject, meshData, startNumTriangles);

            //geometry nodes
            for (int i = 0; i < meshData.computeGeometryNodes.Length; i++)
            {
                ComputeGeometryNode computeGeometryNode = meshData.computeGeometryNodes[i];

                if (computeGeometryNode.triangleCount == -1)
                {
                    //parent node
                    computeGeometryNode.index += startNumGeometryNodes;
                }
                else
                {
                    //leaf node
                    computeGeometryNode.index += startNumTriangles;
                }
                geometryNodes.Add(computeGeometryNode);
            }

            //light nodes
            for (int i = 0; i < meshData.computeLightNodes.Length; i++)
            {
                ComputeLightNode computeLightNode = meshData.computeLightNodes[i];

                if (computeLightNode.isLeaf == 0)
                {
                    //parent node
                    computeLightNode.index += startNumLightNodes;
                }
                else
                {
                    //leaf node
                    computeLightNode.index += startNumTriangles;
                }
                lightNodes.Add(computeLightNode);
            }

            //add parent object
            ComputeObject computeObject = new ComputeObject();
            computeObject.rootGeometryNode = startNumGeometryNodes;
            if (startNumGeometryNodes - geometryNodes.Count == 0)
                computeObject.rootGeometryNode = -1;
            computeObject.rootLightNode = startNumLightNodes;
            if (startNumLightNodes - lightNodes.Count == 0)
                computeObject.rootLightNode = -1;
            computeObject.worldToLocalMatrix = meshData.BVHLocalToWorldMatrix * parentGameObject.transform.worldToLocalMatrix;
            computeObject.localToWorldMatrix = computeObject.worldToLocalMatrix.inverse;

            objects.Add(computeObject);
        }

        numParentObjects = parentGameObjects.Count;
        numVertices = vertices.Count;
        numTriangles = materialIndices.Count;
        numMaterials = MaterialManager.materialAttributeIndicesDictionary.Count;
        numGeometryNodes = geometryNodes.Count;
        numLightNodes = lightNodes.Count;
        numRootNodes = objects.Count;
    }
    private void ProcessObjectMesh(GameObject parentGameObject, MeshData meshData, int startNumTriangles)
    {
        //vertices
        int firstVertexIndex = vertices.Count;

        vertices.AddRange(meshData.BVHVertices);

        //normals
        normals.AddRange(meshData.BVHNormals);

        //uvs
        uvs.AddRange(meshData.uvs);

        //mesh triangles
        triangles.AddRange(meshData.triangles.Select(i => i + firstVertexIndex));

        //material data
        foreach (MaterialAttribute materialAttribute in meshData.materialAttributes)
        {
            MaterialManager.ProcessMaterial(materialAttribute, parentGameObject, channelPackingMaterial, settings);
        }

        //mesh material indices
        for (int i = 0; i < meshData.materialIndices.Length; i++)
        {
            MaterialAttribute materialAttribute = meshData.materialAttributes[meshData.materialIndices[i]];

            materialIndices.Add(MaterialManager.materialAttributeIndicesDictionary[materialAttribute]);
        }

        //binary paths
        binaryPaths.AddRange(meshData.binaryPaths);
    }
    /*private void UpdateObjects()
    {
        GameObject[] currentParentGameObjects = Object.FindObjectsByType<GameObjectSettings>().Select(x => x.gameObject).ToArray();

        foreach (GameObject currentParentGameObject in currentParentGameObjects)
        {
            if (!currentParentGameObject.activeInHierarchy) continue;

            if (!parentGameObjects.Contains(currentParentGameObject))
            {
                parentGameObjects.Add(currentParentGameObject);

                MeshData meshData = dataContainer.GetMeshData(currentParentGameObject.GetComponent<GameObjectSettings>().modelName);
                if (meshDatas.Contains(meshData))
                {
                    //old model
                    instanceDataIndices.Add(meshDatas.IndexOf(meshData));
                }
                else
                {
                    //new model
                    instanceDataIndices.Add(meshDatas.Count);
                    meshDatas.Add(meshData);
                    InstanceData instanceData = new InstanceData();
                    instanceDatas.Add(instanceData);

                }
                Debug.Log("new object");
            }
        }
        for (int i = 0; i < parentGameObjects.Count; i++)
        {
            if (i >= parentGameObjects.Count) break;

            GameObject parentGameObject = parentGameObjects[i];

            if (!currentParentGameObjects.Contains(parentGameObject) || !parentGameObject.activeInHierarchy)
            {
                int objectIndex = parentGameObjects.IndexOf(parentGameObject);
                parentGameObjects.RemoveAt(objectIndex);
                instanceDataIndices.RemoveAt(objectIndex);
                meshDatas.RemoveAt(objectIndex);
                instanceDatas.RemoveAt(objectIndex);
                objects.RemoveAt(objectIndex);
                Debug.Log("remove object");
            }
        }
    }*/

    private void InitComputeBuffers()
    {
        if (verticesBuffer != null) verticesBuffer.Release();
        if (trianglesBuffer != null) trianglesBuffer.Release();
        if (normalsBuffer != null) normalsBuffer.Release();
        if (uvsBuffer != null) uvsBuffer.Release();
        if (materialIndicesBuffer != null) materialIndicesBuffer.Release();
        if (materialDataBuffer != null) materialDataBuffer.Release();
        if (geometryNodesBuffer != null) geometryNodesBuffer.Release();
        if (objectsBuffer != null) objectsBuffer.Release();
        if (lightNodesBuffer != null) lightNodesBuffer.Release();
        if (binaryPathsBuffer != null) binaryPathsBuffer.Release();

        verticesBuffer = new ComputeBuffer(numVertices, 12);
        verticesBuffer.SetData(vertices);

        trianglesBuffer = new ComputeBuffer(numTriangles * 3, 4);
        trianglesBuffer.SetData(triangles);

        normalsBuffer = new ComputeBuffer(numVertices, 12);
        normalsBuffer.SetData(normals);

        uvsBuffer = new ComputeBuffer(numVertices, 8);
        uvsBuffer.SetData(uvs);

        materialIndicesBuffer = new ComputeBuffer(numTriangles, 4);
        materialIndicesBuffer.SetData(materialIndices);

        materialDataBuffer = new ComputeBuffer(numMaterials, System.Runtime.InteropServices.Marshal.SizeOf<ComputeMaterial>());
        materialDataBuffer.SetData(MaterialManager.materialData);

        geometryNodesBuffer = new ComputeBuffer(numGeometryNodes, System.Runtime.InteropServices.Marshal.SizeOf<ComputeGeometryNode>());
        geometryNodesBuffer.SetData(geometryNodes);

        objectsBuffer = new ComputeBuffer(objects.Count, System.Runtime.InteropServices.Marshal.SizeOf<ComputeObject>());
        objectsBuffer.SetData(objects);

        if (lightNodes == null || lightNodes.Count == 0)
        {
            LightNode[] tempLightNodesArray = { new LightNode() };
            lightNodesBuffer = new ComputeBuffer(1, System.Runtime.InteropServices.Marshal.SizeOf<ComputeLightNode>());
            lightNodesBuffer.SetData(tempLightNodesArray);
        }
        else 
        {
            lightNodesBuffer = new ComputeBuffer(numLightNodes, System.Runtime.InteropServices.Marshal.SizeOf<ComputeLightNode>());
            lightNodesBuffer.SetData(lightNodes);
        }
        if (binaryPaths == null || binaryPaths.Count == 0)
        {
            int[] tempInt = { 0 };
            binaryPathsBuffer = new ComputeBuffer(1, 4);
            binaryPathsBuffer.SetData(tempInt);
        }
        else
        {
            binaryPathsBuffer = new ComputeBuffer(binaryPaths.Count, 4);
            binaryPathsBuffer.SetData(binaryPaths);
        }
    }
    private void SendConstantData()
    {
        renderShader.SetInt("numParentObjects", numParentObjects);
        renderShader.SetInt("numVertices", numVertices);
        renderShader.SetInt("numTriangles", numTriangles);
        renderShader.SetInt("numMaterials", numMaterials);
        renderShader.SetInt("numRootNodes", numRootNodes);
        renderShader.SetInt("numLightNodes", numLightNodes);
        renderShader.SetFloat("seed", Random.value);

        //skybox
        Texture2D skyboxTexture = settings.skyboxTexture;
        renderShader.SetTexture(0, "skybox", skyboxTexture);
        string folderPath = $"Assets/Precomputing/Precomputed HDR Textures/{skyboxTexture.name}";
        marginalCDFTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folderPath}/marginalCDFTexture.asset");
        renderShader.SetTexture(0, "marginalCDF", marginalCDFTexture);
        conditionalCDFTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folderPath}/conditionalCDFTexture.asset");
        renderShader.SetTexture(0, "conditionalCDF", conditionalCDFTexture);
        solidAnglePDFTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folderPath}/solidAnglePDFTexture.asset");
        renderShader.SetTexture(0, "solidAnglePDF", solidAnglePDFTexture);

        renderShader.SetBuffer(0, "vertices", verticesBuffer);
        renderShader.SetBuffer(0, "triangles", trianglesBuffer);
        renderShader.SetBuffer(0, "normals", normalsBuffer);
        renderShader.SetBuffer(0, "uvs", uvsBuffer);
        renderShader.SetBuffer(0, "materialIndices", materialIndicesBuffer);
        renderShader.SetBuffer(0, "materialData", materialDataBuffer);
        renderShader.SetBuffer(0, "geometryNodes", geometryNodesBuffer);
        renderShader.SetBuffer(0, "objects", objectsBuffer);
        renderShader.SetBuffer(0, "lightNodes", lightNodesBuffer);
        renderShader.SetBuffer(0, "binaryPaths", binaryPathsBuffer);

        //normal maps
        Texture2DArray normalMapArray16k = MaterialManager.BuildNormalMapArray(16384, 0, -1, settings);
        Texture2DArray normalMapArray8k = MaterialManager.BuildNormalMapArray(8192, 0, -1, settings);
        Texture2DArray normalMapArray4k1 = MaterialManager.BuildNormalMapArray(4096, 0, 15, settings);
        Texture2DArray normalMapArray4k2 = MaterialManager.BuildNormalMapArray(4096, 15, -1, settings);
        Texture2DArray normalMapArray2k = MaterialManager.BuildNormalMapArray(2048, 0, -1, settings);
        Texture2DArray normalMapArray1k = MaterialManager.BuildNormalMapArray(1024, 0, -1, settings);
        Texture2DArray normalMapArray512k = MaterialManager.BuildNormalMapArray(512, 0, -1, settings);
        Texture2DArray normalMapArray256k = MaterialManager.BuildNormalMapArray(256, 0, -1, settings);
        Texture2DArray normalMapArray128k = MaterialManager.BuildNormalMapArray(128, 0, -1, settings);
        Texture2DArray normalMapArray64k = MaterialManager.BuildNormalMapArray(64, 0, -1, settings);
        Texture2DArray normalMapArray32k = MaterialManager.BuildNormalMapArray(32, 0, -1, settings);
        
        renderShader.SetTexture(0, "normalMaps16k", normalMapArray16k);
        renderShader.SetTexture(0, "normalMaps8k", normalMapArray8k);
        renderShader.SetTexture(0, "normalMaps4k1", normalMapArray4k1);
        renderShader.SetTexture(0, "normalMaps4k2", normalMapArray4k2);
        renderShader.SetTexture(0, "normalMaps2k", normalMapArray2k);
        renderShader.SetTexture(0, "normalMaps1k", normalMapArray1k);
        renderShader.SetTexture(0, "normalMaps512", normalMapArray512k);
        renderShader.SetTexture(0, "normalMaps256", normalMapArray256k);
        renderShader.SetTexture(0, "normalMaps128", normalMapArray128k);
        renderShader.SetTexture(0, "normalMaps64", normalMapArray64k);
        renderShader.SetTexture(0, "normalMaps32", normalMapArray32k);
        
        //displacement maps
        Texture2DArray displacementMapArray16k = MaterialManager.BuildDisplacementMapArray(16384, settings);
        Texture2DArray displacementMapArray8k = MaterialManager.BuildDisplacementMapArray(8192, settings);
        Texture2DArray displacementMapArray4k = MaterialManager.BuildDisplacementMapArray(4096, settings);
        Texture2DArray displacementMapArray2k = MaterialManager.BuildDisplacementMapArray(2048, settings);
        Texture2DArray displacementMapArray1k = MaterialManager.BuildDisplacementMapArray(1024, settings);
        Texture2DArray displacementMapArray512k = MaterialManager.BuildDisplacementMapArray(512, settings);
        Texture2DArray displacementMapArray256k = MaterialManager.BuildDisplacementMapArray(256, settings);
        Texture2DArray displacementMapArray128k = MaterialManager.BuildDisplacementMapArray(128, settings);
        Texture2DArray displacementMapArray64k = MaterialManager.BuildDisplacementMapArray(64, settings);
        Texture2DArray displacementMapArray32k = MaterialManager.BuildDisplacementMapArray(32, settings);

        renderShader.SetTexture(0, "displacementMaps16k", displacementMapArray16k);
        renderShader.SetTexture(0, "displacementMaps8k", displacementMapArray8k);
        renderShader.SetTexture(0, "displacementMaps4k", displacementMapArray4k);
        renderShader.SetTexture(0, "displacementMaps2k", displacementMapArray2k);
        renderShader.SetTexture(0, "displacementMaps1k", displacementMapArray1k);
        renderShader.SetTexture(0, "displacementMaps512", displacementMapArray512k);
        renderShader.SetTexture(0, "displacementMaps256", displacementMapArray256k);
        renderShader.SetTexture(0, "displacementMaps128", displacementMapArray128k);
        renderShader.SetTexture(0, "displacementMaps64", displacementMapArray64k);
        renderShader.SetTexture(0, "displacementMaps32", displacementMapArray32k);
        
        //base diffuse color maps
        Texture2DArray baseDiffuseColorMapArray16k = MaterialManager.BuildBaseDiffuseColorMapArray(16384, settings);
        Texture2DArray baseDiffuseColorMapArray8k = MaterialManager.BuildBaseDiffuseColorMapArray(8192, settings);
        Texture2DArray baseDiffuseColorMapArray4k = MaterialManager.BuildBaseDiffuseColorMapArray(4096, settings);
        Texture2DArray baseDiffuseColorMapArray2k = MaterialManager.BuildBaseDiffuseColorMapArray(2048, settings);
        Texture2DArray baseDiffuseColorMapArray1k = MaterialManager.BuildBaseDiffuseColorMapArray(1024, settings);
        Texture2DArray baseDiffuseColorMapArray512 = MaterialManager.BuildBaseDiffuseColorMapArray(512, settings);
        Texture2DArray baseDiffuseColorMapArray256 = MaterialManager.BuildBaseDiffuseColorMapArray(256, settings);
        Texture2DArray baseDiffuseColorMapArray128 = MaterialManager.BuildBaseDiffuseColorMapArray(128, settings);
        Texture2DArray baseDiffuseColorMapArray64 = MaterialManager.BuildBaseDiffuseColorMapArray(64, settings);
        Texture2DArray baseDiffuseColorMapArray32 = MaterialManager.BuildBaseDiffuseColorMapArray(32, settings);

        renderShader.SetTexture(0, "baseDiffuseColorMaps16k", baseDiffuseColorMapArray16k);
        renderShader.SetTexture(0, "baseDiffuseColorMaps8k", baseDiffuseColorMapArray8k);
        renderShader.SetTexture(0, "baseDiffuseColorMaps4k", baseDiffuseColorMapArray4k);
        renderShader.SetTexture(0, "baseDiffuseColorMaps2k", baseDiffuseColorMapArray2k);
        renderShader.SetTexture(0, "baseDiffuseColorMaps1k", baseDiffuseColorMapArray1k);
        renderShader.SetTexture(0, "baseDiffuseColorMaps512", baseDiffuseColorMapArray512);
        renderShader.SetTexture(0, "baseDiffuseColorMaps256", baseDiffuseColorMapArray256);
        renderShader.SetTexture(0, "baseDiffuseColorMaps128", baseDiffuseColorMapArray128);
        renderShader.SetTexture(0, "baseDiffuseColorMaps64", baseDiffuseColorMapArray64);
        renderShader.SetTexture(0, "baseDiffuseColorMaps32", baseDiffuseColorMapArray32);

        //base specular color maps
        Texture2DArray baseSpecularColorMapArray16k = MaterialManager.BuildBaseSpecularColorMapArray(16384, 0, -1, settings);
        Texture2DArray baseSpecularColorMapArray8k = MaterialManager.BuildBaseSpecularColorMapArray(8192, 0, -1, settings);
        Texture2DArray baseSpecularColorMapArray4k1 = MaterialManager.BuildBaseSpecularColorMapArray(4096, 0, 5, settings);
        Texture2DArray baseSpecularColorMapArray4k2 = MaterialManager.BuildBaseSpecularColorMapArray(4096, 5, -1, settings);
        Texture2DArray baseSpecularColorMapArray2k1 = MaterialManager.BuildBaseSpecularColorMapArray(2048, 0, 20, settings);
        Texture2DArray baseSpecularColorMapArray2k2 = MaterialManager.BuildBaseSpecularColorMapArray(2048, 20, -1, settings);
        Texture2DArray baseSpecularColorMapArray1k = MaterialManager.BuildBaseSpecularColorMapArray(1024, 0, -1, settings);
        Texture2DArray baseSpecularColorMapArray512 = MaterialManager.BuildBaseSpecularColorMapArray(512, 0, -1, settings);
        Texture2DArray baseSpecularColorMapArray256 = MaterialManager.BuildBaseSpecularColorMapArray(256, 0, -1, settings);
        Texture2DArray baseSpecularColorMapArray128 = MaterialManager.BuildBaseSpecularColorMapArray(128, 0, -1, settings);
        Texture2DArray baseSpecularColorMapArray64 = MaterialManager.BuildBaseSpecularColorMapArray(64, 0, -1, settings);
        Texture2DArray baseSpecularColorMapArray32 = MaterialManager.BuildBaseSpecularColorMapArray(32, 0, -1, settings);

        renderShader.SetTexture(0, "baseSpecularColorMaps16k", baseSpecularColorMapArray16k);
        renderShader.SetTexture(0, "baseSpecularColorMaps8k", baseSpecularColorMapArray8k);
        renderShader.SetTexture(0, "baseSpecularColorMaps4k1", baseSpecularColorMapArray4k1);
        renderShader.SetTexture(0, "baseSpecularColorMaps4k2", baseSpecularColorMapArray4k2);
        renderShader.SetTexture(0, "baseSpecularColorMaps2k1", baseSpecularColorMapArray2k1);
        renderShader.SetTexture(0, "baseSpecularColorMaps2k2", baseSpecularColorMapArray2k2);
        renderShader.SetTexture(0, "baseSpecularColorMaps1k", baseSpecularColorMapArray1k);
        renderShader.SetTexture(0, "baseSpecularColorMaps512", baseSpecularColorMapArray512);
        renderShader.SetTexture(0, "baseSpecularColorMaps256", baseSpecularColorMapArray256);
        renderShader.SetTexture(0, "baseSpecularColorMaps128", baseSpecularColorMapArray128);
        renderShader.SetTexture(0, "baseSpecularColorMaps64", baseSpecularColorMapArray64);
        renderShader.SetTexture(0, "baseSpecularColorMaps32", baseSpecularColorMapArray32);

        //emission maps
        Texture2DArray emissionColorMapArray16k = MaterialManager.BuildEmissionColorMapArray(16384, settings);
        Texture2DArray emissionColorMapArray8k = MaterialManager.BuildEmissionColorMapArray(8192, settings);
        Texture2DArray emissionColorMapArray4k = MaterialManager.BuildEmissionColorMapArray(4096, settings);
        Texture2DArray emissionColorMapArray2k = MaterialManager.BuildEmissionColorMapArray(2048, settings);
        Texture2DArray emissionColorMapArray1k = MaterialManager.BuildEmissionColorMapArray(1024, settings);
        Texture2DArray emissionColorMapArray512 = MaterialManager.BuildEmissionColorMapArray(512, settings);
        Texture2DArray emissionColorMapArray256 = MaterialManager.BuildEmissionColorMapArray(256, settings);
        Texture2DArray emissionColorMapArray128 = MaterialManager.BuildEmissionColorMapArray(128, settings);
        Texture2DArray emissionColorMapArray64 = MaterialManager.BuildEmissionColorMapArray(64, settings);
        Texture2DArray emissionColorMapArray32 = MaterialManager.BuildEmissionColorMapArray(32, settings);

        renderShader.SetTexture(0, "emissionColorMaps16k", emissionColorMapArray16k);
        renderShader.SetTexture(0, "emissionColorMaps8k", emissionColorMapArray8k);
        renderShader.SetTexture(0, "emissionColorMaps4k", emissionColorMapArray4k);
        renderShader.SetTexture(0, "emissionColorMaps2k", emissionColorMapArray2k);
        renderShader.SetTexture(0, "emissionColorMaps1k", emissionColorMapArray1k);
        renderShader.SetTexture(0, "emissionColorMaps512", emissionColorMapArray512);
        renderShader.SetTexture(0, "emissionColorMaps256", emissionColorMapArray256);
        renderShader.SetTexture(0, "emissionColorMaps128", emissionColorMapArray128);
        renderShader.SetTexture(0, "emissionColorMaps64", emissionColorMapArray64);
        renderShader.SetTexture(0, "emissionColorMaps32", emissionColorMapArray32); 
    }

    private void UpdateRenderTextures()
    {
        //base color texture
        if (baseColorTexture == null || baseColorTexture.width != screenResolution.x || baseColorTexture.height != screenResolution.y)
        {
            if (baseColorTexture != null) baseColorTexture.Release();

            baseColorTexture = new RenderTexture(screenResolution.x, screenResolution.y, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            baseColorTexture.enableRandomWrite = true;
            baseColorTexture.Create();
        }
        //diffuse radiance texture
        if (diffuseRadianceTexture == null || diffuseRadianceTexture.width != screenResolution.x || diffuseRadianceTexture.height != screenResolution.y)
        {
            if (diffuseRadianceTexture != null) diffuseRadianceTexture.Release();

            diffuseRadianceTexture = new RenderTexture(screenResolution.x, screenResolution.y, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            diffuseRadianceTexture.enableRandomWrite = true;
            diffuseRadianceTexture.Create();
        }
        //specular radiance texture
        if (specularRadianceTexture == null || specularRadianceTexture.width != screenResolution.x || specularRadianceTexture.height != screenResolution.y)
        {
            if (specularRadianceTexture != null) specularRadianceTexture.Release();

            specularRadianceTexture = new RenderTexture(screenResolution.x, screenResolution.y, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            specularRadianceTexture.enableRandomWrite = true;
            specularRadianceTexture.Create();
        }
        //direct radiance texture
        if (directRadianceTexture == null || directRadianceTexture.width != screenResolution.x || directRadianceTexture.height != screenResolution.y)
        {
            if (directRadianceTexture != null) directRadianceTexture.Release();

            directRadianceTexture = new RenderTexture(screenResolution.x, screenResolution.y, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            directRadianceTexture.enableRandomWrite = true;
            directRadianceTexture.Create();
        }
        //depth texture
        if (depthTexture == null || depthTexture.width != screenResolution.x || depthTexture.height != screenResolution.y)
        {
            if (depthTexture != null) depthTexture.Release();

            depthTexture = new RenderTexture(screenResolution.x, screenResolution.y, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear);
            depthTexture.enableRandomWrite = true;
            depthTexture.Create();
        }
        //normal texture
        if (normalTexture == null || normalTexture.width != screenResolution.x || normalTexture.height != screenResolution.y)
        {
            if (normalTexture != null) normalTexture.Release();

            normalTexture = new RenderTexture(screenResolution.x, screenResolution.y, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            normalTexture.enableRandomWrite = true;
            normalTexture.Create();
        }
        //roughness texture
        if (roughnessTexture == null || roughnessTexture.width != screenResolution.x || roughnessTexture.height != screenResolution.y)
        {
            if (roughnessTexture != null) roughnessTexture.Release();

            roughnessTexture = new RenderTexture(screenResolution.x, screenResolution.y, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear);
            roughnessTexture.enableRandomWrite = true;
            roughnessTexture.Create();
        }
        //specular texture
        if (specularTexture == null || specularTexture.width != screenResolution.x || specularTexture.height != screenResolution.y)
        {
            if (specularTexture != null) specularTexture.Release();

            specularTexture = new RenderTexture(screenResolution.x, screenResolution.y, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            specularTexture.enableRandomWrite = true;
            specularTexture.Create();
        }
    }
    private void SendDynamicData()
    {
        //general
        renderShader.SetTexture(0, "baseColorTexture", baseColorTexture);
        renderShader.SetTexture(0, "diffuseRadianceTexture", diffuseRadianceTexture);
        renderShader.SetTexture(0, "specularRadianceTexture", specularRadianceTexture);
        renderShader.SetTexture(0, "directRadianceTexture", directRadianceTexture);
        renderShader.SetTexture(0, "depthTexture", depthTexture);
        renderShader.SetTexture(0, "normalTexture", normalTexture);
        renderShader.SetTexture(0, "roughnessTexture", roughnessTexture);
        renderShader.SetTexture(0, "specularTexture", specularTexture);
        cameraToWorldMatrix = Camera.main.cameraToWorldMatrix;
        renderShader.SetMatrix("cameraToWorldMatrix", cameraToWorldMatrix);
        renderShader.SetMatrix("previousCameraToWorldMatrix", previousCameraToWorldMatrix);
        inverseProjectionMatrix = Camera.main.projectionMatrix.inverse;
        renderShader.SetMatrix("inverseProjectionMatrix", inverseProjectionMatrix);
        renderShader.SetInt("sampleIndex", sampleIndex);

        Texture2D skyboxTexture = settings.skyboxTexture;

        renderShader.SetVector("textureResolutions", new Vector4(screenResolution.x, screenResolution.y, settings.skyboxTexture.width, settings.skyboxTexture.height));
        Vector2 pixelOffset;
        if (settings.antiAliasing && settings.accumulateFrames)
        {
            pixelOffset = new Vector2(Random.value, Random.value);
        }
        else
        {
            pixelOffset = Vector2.zero;
        }
        renderShader.SetVector("pixelOffset", pixelOffset);

        //post processing
        renderShader.SetInt("viewMode", (int)settingsManager.viewMode);
        renderShader.SetInt("numSamplesPerFrame",settings.numSamplesPerFrame);
        renderShader.SetInt("numMaxRayBounces", settings.numMaxRayBounces);
        renderShader.SetInt("numMaxTransparentRayBounces", settings.numMaxRayBounces + (settings.transparentMedia ? 1 : 0) * settings.numMaxTransparentRayBounces);
        renderShader.SetFloat("minSurvivalProbability", settings.minSurvivalProbability);

        //scene
        renderShader.SetBool("ground", settings.ground);
        renderShader.SetBool("fog", settings.fog);
        renderShader.SetVector("fogExtinction", settings.fogExtinction);
        renderShader.SetVector("fogInScattering", settings.fogInScattering);
        renderShader.SetFloat("fogAnisotropy", settings.fogAnisotropy);

        //materials
        renderShader.SetBool("normalMapping", settings.normalMapping);
        renderShader.SetFloat("normalMappingStrength", settings.normalMappingStrength);
        renderShader.SetBool("clearCoats", settings.clearCoats);
        renderShader.SetBool("sheen", settings.sheen);
        renderShader.SetBool("transparentMedia", settings.transparentMedia);
        renderShader.SetBool("thinSurfaces", settings.thinSurfaces);
        renderShader.SetVector("chlorophyllTint", settings.chlorophyllTint);
        renderShader.SetFloat("raySurfaceOffset", settings.raySurfaceOffset);
        renderShader.SetBool("lightTreeMis", settings.lightTreeMIS);

        //light sources
        renderShader.SetFloat("relativeSkyboxIntensity", settings.relativeSkyboxIntensity);
        renderShader.SetBool("skyboxRays", settings.skyboxRays);
        renderShader.SetFloat("skyboxRotation", settings.skyboxRotation * Mathf.Deg2Rad);
        renderShader.SetFloat("relativeLightSourceEmission", settings.relativeLightSourceEmission);
        renderShader.SetBool("lightRays", settings.lightRays);

        //camera effects
        renderShader.SetBool("depthOfField", settings.depthOfField);
        renderShader.SetFloat("focusDistance", settings.focusDistance);
        renderShader.SetFloat("defocusStrength", settings.defocusStrength);

        //debug
        renderShader.SetFloat("debugFloat1", settingsManager.debugFloat1);
        renderShader.SetFloat("debugFloat2", settingsManager.debugFloat2);
        renderShader.SetFloat("debugFloat3", settingsManager.debugFloat3);
        renderShader.SetFloat("debugFloat4", settingsManager.debugFloat4);
        renderShader.SetInt("debugInt1", settingsManager.debugInt1);
        renderShader.SetInt("debugInt2", settingsManager.debugInt2);
        renderShader.SetInt("debugInt3", settingsManager.debugInt3);
        renderShader.SetBool("debugBool1", settingsManager.debugBool1);
        renderShader.SetBool("debugBool2", settingsManager.debugBool2);
        renderShader.SetBool("debugBool3", settingsManager.debugBool3);
        renderShader.SetVector("debugVector1", settingsManager.debugVector1);
        renderShader.SetVector("debugVector2", settingsManager.debugVector2);
    }

    //main loops
    void Start()
    {
        //init variables
        sampleIndex = 0;
        lastCameraPosition = Camera.main.transform.position;
        lastCameraRotation = Camera.main.transform.rotation;
        channelPackingMaterial = new Material(channelPacking);
        screenResolution = new Vector2Int(Screen.width, Screen.height);
        settings = settingsManager.settings;
        //Debug.Log(Time.time);
        InitMeshLists();

        //Debug.Log(Time.time);

        /*Debug.Log($"numParentObjects: {numParentObjects}");
        Debug.Log($"numTriangles: {numTriangles}");
        Debug.Log($"numVertices: {numVertices}");
        Debug.Log($"numNodes: {numNodes}");
        Debug.Log($"numMaterials: {numMaterials}");
        Debug.Log($"numRootNodes: {numRootNodes}");
        Debug.Log($"numEmissionTriangleIndices: {emissionTriangleIndices.Count}");*/
        /*foreach (ComputeMaterial mat in MaterialManager.materialData)
        {
            Debug.Log($"{mat.baseRoughness}, {mat.baseSpecularColor}, {mat.baseDiffuseColorMapIndex}");
        }*/

        /*foreach (ComputeObject obj in objects)
        {
            Debug.Log(obj.rootNodeIndex);
            Debug.Log(obj.firstEmissionTriangleIndex);
            Debug.Log(obj.numEmissionTriangleIndices);
            Debug.Log(obj.localToWorldMatrix);
            Debug.Log(obj.worldToLocalMatrix);
        }*/
        InitComputeBuffers();
        //Debug.Log(Time.time);
        SendConstantData();
        //Debug.Log(Time.time);
        /*LogNumTextures(32);
        LogNumTextures(64);
        LogNumTextures(128);
        LogNumTextures(256);
        LogNumTextures(512);
        LogNumTextures(1024);
        LogNumTextures(2048);
        LogNumTextures(4096);
        LogNumTextures(8192);
        LogNumTextures(16384);*/
    }
    void OnRenderImage(RenderTexture src, RenderTexture dest)
    {
        //update material data
        if (settings.updateMaterials)
        {
            MaterialManager.UpdateMaterialData();
            materialDataBuffer.SetData(MaterialManager.materialData);
        }
        //update objects
        /*if (settings.updateObjects && Time.time - objectUpdateCooldown > settings.cycleTime)
        {
            UpdateObjects();
            objectUpdateCooldown = Time.time;
        }*/

        //UpdateObjectPositions();

        //update render textures
        UpdateRenderTextures();

        if (baseColorTexture == null || !baseColorTexture.IsCreated())
        {
            Debug.LogError("baseColorTexture wurde nicht korrekt erstellt.");
            Graphics.Blit(src, dest);
            return;
        }


        SendDynamicData();

        renderShader.Dispatch(0, Mathf.CeilToInt(screenResolution.x / 8.0f), Mathf.CeilToInt(screenResolution.y / 8.0f), 1);

        //Graphics.Blit(baseColorTexture, imageEffectManager.finalRender);

        sampleIndex++;

        //check for camera movement
        if (!settings.accumulateFrames || lastCameraPosition != Camera.main.transform.position || lastCameraRotation != Camera.main.transform.rotation)
        {
            sampleIndex = 0;
            lastCameraPosition = Camera.main.transform.position;
            lastCameraRotation = Camera.main.transform.rotation;
        }

        if (recordingManager.recordingStatus != RecordingStatus.RenderingRecording)
        {
            previousCameraToWorldMatrix = cameraToWorldMatrix;
        }
    }
    void OnDisable()
    {
        //destroy materials
        if (channelPackingMaterial != null) DestroyImmediate(channelPackingMaterial);

        //release render textures
        if (baseColorTexture != null) baseColorTexture.Release();
        if (diffuseRadianceTexture != null) diffuseRadianceTexture.Release();
        if (specularRadianceTexture != null) specularRadianceTexture.Release();
        if (directRadianceTexture != null) directRadianceTexture.Release();
        if (depthTexture != null) depthTexture.Release();
        if (normalTexture != null) normalTexture.Release();
        if (roughnessTexture != null) roughnessTexture.Release();
        if (specularTexture != null) specularTexture.Release();

        //release buffers
        if (verticesBuffer != null)
        {
            verticesBuffer.Release();
            verticesBuffer = null;
        }
        if (trianglesBuffer != null)
        {
            trianglesBuffer.Release();
            trianglesBuffer = null;
        }
        if (normalsBuffer != null)
        {
            normalsBuffer.Release();
            normalsBuffer = null;
        }
        if (uvsBuffer != null)
        {
            uvsBuffer.Release();
            uvsBuffer = null;
        }
        if (materialIndicesBuffer != null)
        {
            materialIndicesBuffer.Release();
            materialIndicesBuffer = null;
        }
        if (materialDataBuffer != null)
        {
            materialDataBuffer.Release();
            materialDataBuffer = null;
        }
        if (geometryNodesBuffer != null)
        {
            geometryNodesBuffer.Release();
            geometryNodesBuffer = null;
        }
        if (objectsBuffer != null)
        {
            objectsBuffer.Release();
            objectsBuffer = null;
        }
        if (lightNodesBuffer != null)
        {
            lightNodesBuffer.Release();
            lightNodesBuffer = null;
        }
        if (binaryPathsBuffer != null)
        {
            binaryPathsBuffer.Release();
            binaryPathsBuffer = null;
        }
    }
}
