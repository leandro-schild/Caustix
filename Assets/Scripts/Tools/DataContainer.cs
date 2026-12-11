using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DataContainer", menuName = "Simulation/DataContainer")]
public class DataContainer : ScriptableObject
{
    public List<string> modelNames = new List<string>();
    public List<MeshData> meshDatas = new List<MeshData>();

    public void AddMeshData(string modelName, MeshData meshData)
    {
        modelNames.Add(modelName);
        meshDatas.Add(meshData);
    }
    public void RemoveMeshData(string modelName)
    {
        if (modelNames.Contains(modelName))
        {
            meshDatas.RemoveAt(modelNames.IndexOf(modelName));
            modelNames.Remove(modelName);
        }
    }
    public MeshData GetMeshData(string modelName)
    {
        return meshDatas[modelNames.IndexOf(modelName)];
    }
}
