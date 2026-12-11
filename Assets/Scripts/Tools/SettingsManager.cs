using NaughtyAttributes;
using UnityEngine;

public class SettingsManager : MonoBehaviour
{
    public MainSettings settings;

    //debug
    [Foldout("Debug")]
    public ViewMode viewMode;
    [Foldout("Debug")]
    public float debugFloat1;
    [Foldout("Debug")]
    public float debugFloat2;
    [Foldout("Debug")]
    public float debugFloat3;
    [Foldout("Debug")]
    public float debugFloat4;
    [Foldout("Debug")]
    public int debugInt1;
    [Foldout("Debug")]
    public int debugInt2;
    [Foldout("Debug")]
    public int debugInt3;
    [Foldout("Debug")]
    public bool debugBool1;
    [Foldout("Debug")]
    public bool debugBool2;
    [Foldout("Debug")]
    public bool debugBool3;
    [Foldout("Debug")]
    public Vector3 debugVector1;
    [Foldout("Debug")]
    public Vector3 debugVector2;
}
