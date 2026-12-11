using UnityEngine;
using NaughtyAttributes;
using NaughtyAttributes.Test;
using UnityEditor;
using Unity.VisualScripting;
using UnityEngine.InputSystem;
using System.Collections;
using System.IO;

public enum RecordingStatus
{
    RecordingPath,
    ReviewingPathRecording,
    RenderingRecording,
    PlayingRecording,
    Idle
}
public enum PathRecordingMode
{
    EquiDistant,
    EquiTemporal
}
public class RecordingManager : MonoBehaviour
{
    public string recordingName;
    [ReadOnly]
    public PathRecordingData pathRecordingData;
    [ReadOnly]
    public FrameRecordingData frameRecordingData;
    public float fps;
    public SamplingMode samplingMode;
    [ShowIf("samplingMode", SamplingMode.NumSamples)]
    public int numSamplesPerFrame;
    [ShowIf("samplingMode", SamplingMode.RenderTime)]
    public float renderTime;
    public PathRecordingMode pathRecordingMode;
    [ReadOnly]
    public RecordingStatus recordingStatus;
    [ReadOnly]
    public int currentSample;
    [ReadOnly]
    public int currentFrame;
    [ReadOnly]
    public int numFramesToRender;

    //objects
    private MainSettings settings;
    public ImageEffectManager imageEffectManager;
    public RenderManager renderManager;
    [HideInInspector]
    public Texture2D currentPlaybackFrame;
    //variables
    private Vector3 lastCameraPosition;
    private float stepSize;
    private Vector3 initialCameraPosition;
    private Vector3 initialCameraDirection;
    private MainSettings settingsCopy;
    private float elapsedTime;

    [Button]
    public void GetRecordingData()
    {
        if (!Directory.Exists($"Assets/Recordings/{recordingName}"))
        {
            //create new recording directory
            Debug.Log("Created new Recording Directory");
            Directory.CreateDirectory($"Assets/Recordings/{recordingName}");
        }

        //handle path recording data
        string pathRecordingDataPath = $"Assets/Recordings/{recordingName}/PathRecordingData.asset";
        pathRecordingData = AssetDatabase.LoadAssetAtPath<PathRecordingData>(pathRecordingDataPath);

        if (pathRecordingData == null)
        {
            //create new path recording data
            Debug.Log("Created new Path Recording Data");
            pathRecordingData = ScriptableObject.CreateInstance<PathRecordingData>();
            pathRecordingData.name = "PathRecordingData";
            pathRecordingData.fps = fps;
            numFramesToRender = 0;
            AssetDatabase.CreateAsset(pathRecordingData, pathRecordingDataPath);
        }
        else
        {
            fps = pathRecordingData.fps;
            numFramesToRender = pathRecordingData.cameraPositions.Count;
        }

        //handle settings
        string settingsCopyPath = $"Assets/Recordings/{recordingName}/AdvancedSettings.asset";
        settingsCopy = AssetDatabase.LoadAssetAtPath<MainSettings>(settingsCopyPath);

        if (settingsCopyPath == null)
        {
            //copy & create advanced settings
            Debug.Log("Created new Settings Copy");
            settingsCopy = Instantiate(settings);
            AssetDatabase.CreateAsset(settingsCopy, settingsCopyPath);
        }
        else
        {
            renderManager.settingsManager.settings = settingsCopy;
        }
        renderManager.settingsManager.settings.accumulateFrames = true;
        renderManager.settingsManager.settings.numSamplesPerFrame = 1;

        //handle frame recording data
        string frameRecordingDataPath = $"Assets/Recordings/{recordingName}/FrameRecordingData.asset";
        frameRecordingData = AssetDatabase.LoadAssetAtPath<FrameRecordingData>(frameRecordingDataPath);

        if (frameRecordingData == null)
        {
            //create new frame recording data
            Debug.Log("Created new Frame Recording Data");
            frameRecordingData = ScriptableObject.CreateInstance<FrameRecordingData>();
            frameRecordingData.name = "FrameRecordingData";
            AssetDatabase.CreateAsset(frameRecordingData, frameRecordingDataPath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
    private void UpdatePathRecording()
    {
        Vector3 cameraPosition = Camera.main.transform.position;
        if (pathRecordingMode == PathRecordingMode.EquiDistant)
        {
            if ((cameraPosition - lastCameraPosition).magnitude > stepSize)
            {
                pathRecordingData.cameraPositions.Add(cameraPosition);
                Debug.Log(cameraPosition);
                pathRecordingData.cameraDirections.Add(Camera.main.transform.forward);

                lastCameraPosition = cameraPosition;
            }
        }
        else
        {
            if (pathRecordingMode == PathRecordingMode.EquiTemporal)
            {
                pathRecordingData.cameraPositions.Add(cameraPosition);
                pathRecordingData.cameraDirections.Add(Camera.main.transform.forward);
            }
        }
    }
    //main loops
    private void Update()
    {
        if (recordingStatus == RecordingStatus.RecordingPath)
        {
            if (Keyboard.current.tKey.wasPressedThisFrame)
            {
                //end path recording
                Debug.Log("Ended Recording Path");
                recordingStatus = RecordingStatus.Idle;

                Camera.main.transform.position = initialCameraPosition;
                Camera.main.transform.forward = initialCameraDirection;

                string recordingPathDataPath = $"Assets/Recordings/{recordingName}/PathRecordingData.asset";
                if (EditorUtility.IsPersistent(pathRecordingData))
                {
                    EditorUtility.SetDirty(pathRecordingData);
                }
                else
                {
                    AssetDatabase.CreateAsset(pathRecordingData, recordingPathDataPath);
                }
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            else
            {
                //update path recording
                UpdatePathRecording();
            }
            return;
        }

        if (recordingStatus == RecordingStatus.Idle && Keyboard.current.tKey.wasPressedThisFrame)
        {
            //start path recording
            Debug.Log("Started Recording Path");
            recordingStatus = RecordingStatus.RecordingPath;

            pathRecordingData.cameraPositions.Clear();
            pathRecordingData.cameraDirections.Clear();

            initialCameraPosition = Camera.main.transform.position;
            initialCameraDirection = Camera.main.transform.forward;
            lastCameraPosition = Camera.main.transform.position;
            stepSize = settings.movementAcceleration / fps;

            pathRecordingData.cameraPositions.Add(lastCameraPosition);
            pathRecordingData.cameraDirections.Add(Camera.main.transform.forward);
        }
    }
    [Button]
    public void ReviewPathRecording()
    {
        if (recordingStatus == RecordingStatus.Idle)
        {
            //start path recording review
            Debug.Log("Started Path Recording Review");
            recordingStatus = RecordingStatus.ReviewingPathRecording;
            initialCameraPosition = Camera.main.transform.position;
            initialCameraDirection = Camera.main.transform.forward;
            StopAllCoroutines();
            StartCoroutine(PlaybackRoutine());
        }
        else if (recordingStatus == RecordingStatus.ReviewingPathRecording)
        {
            //end path recording review
            Debug.Log("Ended Path Recording Review");
            recordingStatus = RecordingStatus.Idle;
            Camera.main.transform.position = initialCameraPosition;
            Camera.main.transform.forward = initialCameraDirection;
            StopAllCoroutines();
        }
    }
    [Button] 
    public void RenderRecording()
    {
        if (recordingStatus == RecordingStatus.RenderingRecording)
        {
            //end rendering recording
            Debug.Log("Ended Rendering Recording");
            recordingStatus = RecordingStatus.Idle;

            Camera.main.transform.position = initialCameraPosition;
            Camera.main.transform.forward = initialCameraDirection;
            return;
        }

        if (recordingStatus == RecordingStatus.Idle)
        {
            //start rendering recordingsssssssssssssssssssssssssssssssssssssus = RecordingStatus.RenderingRecording;

            //delete old frames
            Object[] oldFrames = AssetDatabase.LoadAllAssetsAtPath($"Assets/Recordings/{recordingName}/FrameRecordingData.asset");
            foreach (Object frame in oldFrames)
            {
                if (frame is Texture2D)
                {
                    DestroyImmediate(frame, true);
                }
            }
            EditorUtility.SetDirty(frameRecordingData);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            frameRecordingData.frames.Clear();

            initialCameraPosition = Camera.main.transform.position;
            initialCameraDirection = Camera.main.transform.forward;

            currentSample = 0;
            currentFrame = 0;
            elapsedTime = 0;

            Camera.main.transform.position = pathRecordingData.cameraPositions[0];
            Camera.main.transform.forward = pathRecordingData.cameraDirections[0];

            StopAllCoroutines();
            StartCoroutine(RenderFramesCoroutine());
        }
    }
    [Button]
    public void PlayRecording()
    {
        Debug.Log("Started Playing Recording");
        recordingStatus = RecordingStatus.PlayingRecording;

        StopAllCoroutines();
        StartCoroutine(PlayRecordingCoroutine());
    }
    private IEnumerator PlaybackRoutine()
    {
        for (int i = 0; i < pathRecordingData.cameraPositions.Count; i++)
        {
            Vector3 cameraPosition = pathRecordingData.cameraPositions[i];
            Vector3 cameraDirection = pathRecordingData.cameraDirections[i];
            Camera.main.transform.position = cameraPosition;
            Camera.main.transform.forward = cameraDirection;

            yield return new WaitForEndOfFrame();
        }
        Debug.Log("Finished Path Recording preview");
        Camera.main.transform.position = initialCameraPosition;
        Camera.main.transform.forward = initialCameraDirection;
        numFramesToRender = pathRecordingData.cameraPositions.Count;
        recordingStatus = RecordingStatus.Idle;
    }
    private IEnumerator RenderFramesCoroutine()
    {
        while (true)
        {
            yield return new WaitForEndOfFrame();

            currentSample++;
            elapsedTime += Time.deltaTime;

            if (samplingMode == SamplingMode.NumSamples && currentSample >= numSamplesPerFrame || samplingMode == SamplingMode.RenderTime && (elapsedTime >= renderTime))
            {
                renderManager.previousCameraToWorldMatrix = renderManager.cameraToWorldMatrix;
                //save frame
                RenderTexture frameRT = imageEffectManager.finalRender;
                RenderTexture SDFrameRT = RenderTexture.GetTemporary(frameRT.width, frameRT.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(frameRT, SDFrameRT);

                if (frameRT == null)
                {
                    Debug.LogError("Frame Render Texture is null");
                    recordingStatus = RecordingStatus.Idle;
                    yield break;
                }

                RenderTexture previousActive = RenderTexture.active;
                RenderTexture.active = SDFrameRT;

                Texture2D frame = new Texture2D(frameRT.width, frameRT.height, TextureFormat.RGBA32, false, false);
                frame.ReadPixels(new Rect(0, 0, frameRT.width, frameRT.height), 0, 0);
                frame.Apply();

                frame.Compress(true);

                AssetDatabase.AddObjectToAsset(frame, frameRecordingData);
                frameRecordingData.frames.Add(frame);

                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(SDFrameRT);

                Debug.Log($"Saved Frame {currentFrame}");

                currentFrame++;

                if (currentFrame >= pathRecordingData.cameraPositions.Count)
                {
                    //finish rendering recording
                    Debug.Log($"Finished Rendering Recording");
                    StopAllCoroutines();
                    currentSample = 0;
                    elapsedTime = 0;

                    recordingStatus = RecordingStatus.Idle;
                    Camera.main.transform.position = initialCameraPosition;
                    Camera.main.transform.forward = initialCameraDirection;

                    //save frame recording data
                    EditorUtility.SetDirty(frameRecordingData);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();

                    yield break;
                }

                currentSample = 0;
                elapsedTime = 0;

                Camera.main.transform.position = pathRecordingData.cameraPositions[currentFrame];
                Camera.main.transform.forward = pathRecordingData.cameraDirections[currentFrame];
            }
        }
    }
    private IEnumerator PlayRecordingCoroutine()
    {
        currentFrame = 0;

        for (int i = 0; i < frameRecordingData.frames.Count; i++)
        {
            //display frame on screen
            Texture2D frame = frameRecordingData.frames[i];
            currentPlaybackFrame = frame;

            yield return new WaitForEndOfFrame();

            renderManager.sampleIndex = 0;
            currentFrame++;
        }
        Debug.Log("Finished Playing Recording");
        recordingStatus = RecordingStatus.Idle;
    }
    private void Start()
    {
        settings = renderManager.settingsManager.settings;
        recordingStatus = RecordingStatus.Idle;
        //GetRecordingData();
    }
    private void OnDisable()
    {
        recordingStatus = RecordingStatus.Idle;
    }
}
