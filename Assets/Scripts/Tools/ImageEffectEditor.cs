using System.IO;
using NaughtyAttributes;
using UnityEditor;
using UnityEngine;
using static TMPro.SpriteAssetUtilities.TexturePacker_JsonArray;

public class ImageEffectEditor : MonoBehaviour
{
    [Header("Settings")]
    //textures
    public Texture2D selectedTexture;
    public string imageName;

    [Header("Objects")]
    //objects
    public ImageEffectManager imageEffectManager;

    //main methods
    [Button]
    public void SaveTexture()
    {
        if (imageEffectManager.finalRender != null)
        {
            //save texture to disk
            RenderTexture SDImageRT = RenderTexture.GetTemporary(imageEffectManager.finalRender.width, imageEffectManager.finalRender.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(imageEffectManager.finalRender, SDImageRT);

            RenderTexture.active = SDImageRT;
            Texture2D filteredTexture = new Texture2D(SDImageRT.width, SDImageRT.height, TextureFormat.RGBA32, false);
            filteredTexture.ReadPixels(new Rect(0, 0, SDImageRT.width, SDImageRT.height), 0, 0);
            filteredTexture.Apply();

            RenderTexture.ReleaseTemporary(SDImageRT);

            byte[] bytes = filteredTexture.EncodeToPNG();
            string texturePath = $"Assets/Images/{imageName}/FilteredImage.png";

            File.WriteAllBytes(texturePath, bytes);

            Debug.Log("Saved filtered image");

            EditorUtility.SetDirty(filteredTexture);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
} 
