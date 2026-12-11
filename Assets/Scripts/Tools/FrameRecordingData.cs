using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "FrameRecordingData", menuName = "Simulation/FrameRecordingData")]
[System.Serializable]
public class FrameRecordingData : ScriptableObject
{
    public List<Texture2D> frames = new List<Texture2D>();
}
