using UnityEngine;
using UnityEditor;
using NaughtyAttributes;
using System.Collections.Generic;
using System.Linq;
using System.IO;

public class MeshDataPrecompute : MonoBehaviour
{
    [BoxGroup("Object")]
    public string objectFolderName;
    [BoxGroup("Object")]
    public bool applyToAllSubObjects;
    [BoxGroup("Object")]
    [HideIf("applyToAllSubObjects")]
    public string modelName;
    [BoxGroup("Mesh Data")]
    public bool useInitialGameobjectTransform;
    [BoxGroup("Mesh Data")]
    public bool reverseVAxis;
    [BoxGroup("Mesh Data")]
    public bool precomputeEmissionTriangleIndices;

    [Button("Precompute Mesh Data")]
    public async void PrecomputeMeshData()
    {
        DataContainer dataContainer = Camera.main.GetComponent<RenderManager>().dataContainer;

        string sourceFolderPath = $"Assets/Objects/{objectFolderName}/Source";
        string[] parentGameObjectGUIDs = AssetDatabase.FindAssets("t:GameObject", new string[] { sourceFolderPath });
        if (parentGameObjectGUIDs.Length != 0)
        {
            //loop over mesh datas
            foreach (string parentGameObjectGUID in parentGameObjectGUIDs)
            {
                MaterialManager.meshEmissionTriangleMask.Clear();

                string parentGameObjectPath = AssetDatabase.GUIDToAssetPath(parentGameObjectGUID);
                GameObject parentGameObject = AssetDatabase.LoadAssetAtPath<GameObject>(parentGameObjectPath);

                //load mesh data
                if (applyToAllSubObjects || parentGameObject.name == modelName)
                {
                    MaterialManager.materialAttributeIndicesDictionary.Clear();

                    //load mesh data
                    string meshDataPath = $"Assets/Objects/{objectFolderName}/MeshData/{parentGameObject.name}.asset";
                    
                    dataContainer.RemoveMeshData(parentGameObject.name);
                    AssetDatabase.DeleteAsset(meshDataPath);

                    //create new meshdata
                    MeshData meshData = ScriptableObject.CreateInstance<MeshData>();

                    List<Vector3> BVHVertices = new List<Vector3>();
                    List<Vector3> BVHNormals = new List<Vector3>();
                    List<Vector2> uvs = new List<Vector2>();
                    List<int> originalTriangles = new List<int>();
                    List<int> originalMaterialIndices = new List<int>();
                    List<MaterialAttribute> materialAttributes = new List<MaterialAttribute>();

                    GameObject hierarchyGameObject = null;
                    //set bvh local to world matrix
                    if (useInitialGameobjectTransform)
                    {
                        GameObjectSettings[] gameObjectSettings = Object.FindObjectsByType<GameObjectSettings>();
                        //find object with current mesh
                        meshData.BVHLocalToWorldMatrix = Matrix4x4.identity;
                        foreach (GameObjectSettings gameObjectSetting in gameObjectSettings)
                        {
                            hierarchyGameObject = gameObjectSetting.gameObject;
                            if (hierarchyGameObject.activeInHierarchy)
                            {
                                if (gameObjectSetting.objectFolderName == objectFolderName)
                                {
                                    meshData.BVHLocalToWorldMatrix = hierarchyGameObject.transform.localToWorldMatrix;
                                    break;
                                }
                            }
                        }
                    }
                    else
                    {
                        meshData.BVHLocalToWorldMatrix = Matrix4x4.identity;
                        GameObjectSettings[] gameObjectSettings = Object.FindObjectsByType<GameObjectSettings>();
                        //find object with current mesh
                        meshData.BVHLocalToWorldMatrix = Matrix4x4.identity;
                        foreach (GameObjectSettings gameObjectSetting in gameObjectSettings)
                        {
                            hierarchyGameObject = gameObjectSetting.gameObject;
                            if (hierarchyGameObject.activeInHierarchy)
                            {
                                if (gameObjectSetting.objectFolderName == objectFolderName)
                                {
                                    break;
                                }
                            }
                        }
                    }

                    //loop over child game objects & create data for bvh precomputation
                    MeshRenderer[] meshRenderers = hierarchyGameObject.GetComponentsInChildren<MeshRenderer>();

                    foreach (MeshRenderer meshRenderer in meshRenderers)
                    {
                        GameObject childGameObject = meshRenderer.gameObject;
                        Mesh mesh = childGameObject.GetComponent<MeshFilter>().sharedMesh;

                        //add parent vertices
                        int firstParentVertex = BVHVertices.Count;
                        foreach (Vector3 localVertex in mesh.vertices)
                        {
                            Vector3 worldVertex = childGameObject.transform.TransformPoint(localVertex);
                            //Vector3 parentVertex = parentGameObject.transform.InverseTransformPoint(worldVertex);
                            //Vector3 BVHVertex = meshData.BVHLocalToWorldMatrix.MultiplyPoint3x4(parentVertex);

                            BVHVertices.Add(worldVertex);
                        }
                        //add parent normals
                        foreach (Vector3 localNormal in mesh.normals)
                        {
                            Matrix4x4 normalLocalToWorld = childGameObject.transform.localToWorldMatrix.transpose.inverse;
                            Vector3 worldNormal = normalLocalToWorld.MultiplyVector(localNormal);
                            //Vector3 worldNormal = childGameObject.transform.TransformDirection(localNormal);
                            //Vector3 parentNormal = parentGameObject.transform.InverseTransformDirection(worldNormal);
                            //Vector3 BVHNormal = meshData.BVHLocalToWorldMatrix.MultiplyVector(parentNormal);

                            BVHNormals.Add(worldNormal.normalized);
                        }
                        //add uvs
                        bool hasValidUVs = mesh.uv != null && mesh.uv.Length == mesh.vertices.Length;
                        if (!hasValidUVs)
                        {
                            for (int i = 0; i < mesh.vertices.Length; i++)
                            {
                                uvs.Add(Vector2.zero);
                            }
                        }
                        else
                        {
                            if (reverseVAxis)
                            {
                                //reverse v axis
                                foreach (Vector2 uv in mesh.uv)
                                {
                                    uvs.Add(new Vector2(uv.x, 1 - uv.y));
                                }
                            }
                            else
                            {
                                uvs.AddRange(mesh.uv);
                            }
                        }

                        Material[] materials = meshRenderer.sharedMaterials;
                        //loop through sub meshes
                        for (int i = 0; i < mesh.subMeshCount; i++)
                        {
                            //add original triangles
                            int[] originalNewTriangles = mesh.GetTriangles(i);
                            originalTriangles.AddRange(originalNewTriangles.Select(i => i + firstParentVertex));

                            //update material indices dictionary
                            Material subMaterial = materials[i];

                            //load material attribute
                            string parentMaterialAttributeFolderPath = $"Assets/Objects/{objectFolderName}/MaterialAttributes";
                            string[] materialAttributeFolderPaths = Directory.GetDirectories(parentMaterialAttributeFolderPath);
                            MaterialAttribute materialAttribute = null;
                            if (materialAttributeFolderPaths.Length != 0)
                            {
                                //loop over material attribute folders
                                foreach (string materialAttributeFolderPath in materialAttributeFolderPaths)
                                {
                                    string materialAttributePath = $"{materialAttributeFolderPath}/{subMaterial.name}.asset";
                                    MaterialAttribute attribute = AssetDatabase.LoadAssetAtPath<MaterialAttribute>(materialAttributePath);
                                    if (attribute != null)
                                    {
                                        materialAttribute = attribute;
                                        break;
                                    }
                                }
                            }
                            else
                            {
                                string materialAttributePath = $"{parentMaterialAttributeFolderPath}/{subMaterial.name}.asset";
                                materialAttribute = AssetDatabase.LoadAssetAtPath<MaterialAttribute>(materialAttributePath);
                            }
                            if (materialAttribute == null)
                            {
                                Debug.LogError("Material attribute is null");
                            }
                            if (!MaterialManager.materialAttributeIndicesDictionary.ContainsKey(materialAttribute))
                            {
                                //new material attribute
                                MaterialManager.materialAttributeIndicesDictionary[materialAttribute] = materialAttributes.Count;
                                materialAttributes.Add(materialAttribute);
                            }

                            //add original material indices
                            int materialIndex = MaterialManager.materialAttributeIndicesDictionary[materialAttribute];
                            for (int j = 0; j < (int)((float)originalNewTriangles.Length / 3); j++)
                            {
                                originalMaterialIndices.Add(materialIndex);
                            }

                            //mesh emission triangle indices
                            MaterialManager.UpdateMeshEmissionTriangleIndices(materialAttribute, (int)(originalNewTriangles.Length / 3), objectFolderName);
                        }
                    }
                    //set mesh data
                    meshData.BVHVertices = BVHVertices.ToArray();
                    meshData.uvs = uvs.ToArray();
                    meshData.materialAttributes = materialAttributes.ToArray();
                    meshData.BVHNormals = BVHNormals.ToArray();

                    //precompute bvh
                    await BVHBuilder.ConstructBVH(BVHVertices.ToArray(), originalTriangles.ToArray());
                    
                    //create compute nodes
                    List<ComputeGeometryNode> computeNodes = new List<ComputeGeometryNode>();
                    foreach (GeometryNode node in BVHBuilder.nodes)
                    {
                        ComputeGeometryNode computeNode = new ComputeGeometryNode();
                    
                        computeNode.minBound = node.boundingBox.minBound;
                        computeNode.maxBound = node.boundingBox.maxBound;
                    
                    if (node.childAIndex == 0)
                    {
                      //leaf node
                      computeNode.index = node.minTriangleIndex;
                      computeNode.triangleCount = node.numTriangles;
                    }
                    else
                    {
                      //parent node
                      computeNode.index = node.childAIndex;
                      computeNode.triangleCount = -1;
                    }
                    computeNodes.Add(computeNode);
                    }
                    meshData.computeGeometryNodes = computeNodes.ToArray();
                    
                    List<int> triangles = new List<int>();
                    List<int> materialIndices = new List<int>();
                    List<int> emissionTriangleIndices = new List<int>();
                    //sort triangles & material indices
                    for (int i = 0; i < BVHBuilder.triangleIndices.Length; i++)
                    {
                        int originalTriangleIndex = BVHBuilder.triangleIndices[i][0];
                    
                        triangles.Add(originalTriangles[3 * originalTriangleIndex + 0]);
                        triangles.Add(originalTriangles[3 * originalTriangleIndex + 1]);
                        triangles.Add(originalTriangles[3 * originalTriangleIndex + 2]);
                        materialIndices.Add(originalMaterialIndices[originalTriangleIndex]);
                    
                        if (MaterialManager.meshEmissionTriangleMask[originalTriangleIndex])
                        {
                            emissionTriangleIndices.Add(i);
                        }
                    }
                    Debug.Log(MaterialManager.meshEmissionTriangleMask.Count);
                    
                    meshData.triangles = triangles.ToArray();
                    meshData.materialIndices = materialIndices.ToArray();
                    meshData.emissionTriangleIndices = emissionTriangleIndices.ToArray();
                    
                    //save mesh data
                    Selection.activeObject = null;
                        
                    EditorUtility.SetDirty(meshData);
                    AssetDatabase.CreateAsset(meshData, meshDataPath);
                    
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    
                    dataContainer.AddMeshData(parentGameObject.name, meshData);
                }
            }
        }
        else
        {
            Debug.LogError("No Objects Found");
        }
    }
    [Button("Clear Progress Bar")]
    public void ClearProgressBar()
    {
        EditorUtility.ClearProgressBar();
    }
}
