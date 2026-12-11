using System.Collections;
using System.IO;
using NaughtyAttributes;
using NaughtyAttributes.Test;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using static TMPro.SpriteAssetUtilities.TexturePacker_JsonArray;

public enum ImagingStatus
{
    RenderingImage,
    Idle
}
public enum SamplingMode
{
    NumSamples,
    RenderTime
}
public class ImageManager : MonoBehaviour
{
    public string imageName;
    public SamplingMode samplingMode;
    [ShowIf("samplingMode", SamplingMode.NumSamples)]
    public int numSamplesPerPixel;
    [ShowIf("samplingMode", SamplingMode.RenderTime)]
    public float renderTime;
    public Vector2Int screenResolution;
    [ReadOnly]
    public ImagingStatus imagingStatus;
    [ReadOnly]
    public int sampleIndex;
    [ReadOnly]
    public float elapsedTime;

    //objects
    private MainSettings settings;
    public ImageEffectManager imageEffectManager;
    public RenderManager renderManager;
    public ImageEffectEditor imageEffectEditor;
    [HideInInspector]
    public Texture2D currentPlaybackFrame;
    //variables
    private MainSettings imageSettings;
    private Vector2Int oldResolution;
    private float elapsedTimeFloat;

    //main loops
    [Button]
    public void RenderImage()
    {
        if (imagingStatus == ImagingStatus.RenderingImage)
        {
            //end rendering image
            Debug.Log("Ended Rendering Image");
            imagingStatus = ImagingStatus.Idle;
            return;
        }

        if (imagingStatus == ImagingStatus.Idle)
        {
            //create directory
            if (!Directory.Exists($"Assets/Images/{imageName}"))
            {
                //create new image directory
                Debug.Log("Created new Image Directory");
                Directory.CreateDirectory($"Assets/Images/{imageName}");
            }

            //handle image settings
            string imageSettingsPath = $"Assets/Images/{imageName}/ImageSettings.asset";
            imageSettings = AssetDatabase.LoadAssetAtPath<MainSettings>(imageSettingsPath);

            if (imageSettings != null)
            {
                AssetDatabase.DeleteAsset(imageSettingsPath);
            }
            imageSettings = Instantiate(settings);
            AssetDatabase.CreateAsset(imageSettings, imageSettingsPath);

            settings.accumulateFrames = true;
            settings.numSamplesPerFrame = 1;

            oldResolution = renderManager.screenResolution;
            renderManager.screenResolution = screenResolution;

            //start rendering image
            Debug.Log("Started Rendering Image");
            imagingStatus = ImagingStatus.RenderingImage;

            //delete old frames
            AssetDatabase.DeleteAsset($"Assets/Images/{imageName}/Image.png");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            elapsedTime = 0;
            sampleIndex = 0;
            renderManager.sampleIndex = 0;

            StopAllCoroutines();
            StartCoroutine(RenderImageCoroutine());
        }
    }
    private IEnumerator RenderImageCoroutine()
    {
        while (true)
        {
            yield return new WaitForEndOfFrame();

            sampleIndex++;
            elapsedTimeFloat += Time.deltaTime;
            elapsedTime = Mathf.FloorToInt(elapsedTimeFloat);

            if (samplingMode == SamplingMode.NumSamples && (sampleIndex >= numSamplesPerPixel) || samplingMode == SamplingMode.RenderTime && (elapsedTimeFloat >= renderTime))
            {
                //save frame
                RenderTexture frameRT = imageEffectManager.finalRender;
                //RenderTexture SDImageRT = RenderTexture.GetTemporary(frameRT.width, frameRT.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                //Graphics.Blit(frameRT, SDImageRT);

                if (frameRT == null)
                {
                    Debug.LogError("Frame Render Texture is null");
                    imagingStatus = ImagingStatus.Idle;
                    yield break;
                }

                RenderTexture previousActive = RenderTexture.active;
                //RenderTexture.active = SDImageRT;
                RenderTexture.active = frameRT;

                Texture2D image = new Texture2D(frameRT.width, frameRT.height, TextureFormat.RGBAFloat, false, false);
                image.ReadPixels(new Rect(0, 0, frameRT.width, frameRT.height), 0, 0);
                image.Apply();

                image.name = imageName;

                //byte[] pngData = frame.EncodeToPNG();
                byte[] exrData = image.EncodeToEXR(Texture2D.EXRFlags.OutputAsFloat);

                //File.WriteAllBytes($"Assets/Images/{imageName}/Image.png", pngData);
                File.WriteAllBytes($"Assets/Images/{imageName}/Image.exr", exrData);

                RenderTexture.active = previousActive;
                //RenderTexture.ReleaseTemporary(SDImageRT);

                Debug.Log($"Finished Rendering Image");
                StopAllCoroutines();
                sampleIndex = 0;
                imageEffectEditor.selectedTexture = image; 
                imageEffectEditor.imageName = imageName;

                imagingStatus = ImagingStatus.Idle;

                renderManager.screenResolution = oldResolution;

                //save image
                EditorUtility.SetDirty(image);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                yield break;
            }
        }
    }
    private void Start()
    {
        settings = renderManager.settingsManager.settings;
        imagingStatus = ImagingStatus.Idle;
    }
    private void OnDisable()
    {
        imagingStatus = ImagingStatus.Idle;
    }
}
