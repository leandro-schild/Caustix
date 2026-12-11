using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "PathRecordingData", menuName = "Simulation/PathRecordingData")]
[System.Serializable]
public class PathRecordingData : ScriptableObject
{
    public List<Vector3> cameraPositions = new List<Vector3>();
    public List<Vector3> cameraDirections = new List<Vector3>();
    public float fps;
}
