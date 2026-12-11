using UnityEngine;
using NaughtyAttributes;
using System.Collections.Generic;
using UnityEditor;
using System.IO;

public class TextureManager : MonoBehaviour
{
    [Header("Settings")]
    public string objectFolderName;
    public bool allowDuplicateUnusedTextures;

    [Button]
    public void FindDuplicateTextures()
    {
        List<Texture2D> pastTextures = new List<Texture2D>();
        List<string> pastTextureNames = new List<string>();

        string textureFolderPath = $"Assets/Objects/{objectFolderName}/Textures";

        string[] guids = AssetDatabase.FindAssets("t:Texture", new string[] { textureFolderPath });

        //loop through textures
        foreach (string guid in guids)
        {
            string texturePath = AssetDatabase.GUIDToAssetPath(guid);
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);

            if (pastTextureNames.Contains(texture.name))
            {
                string relativePathNew = Path.GetRelativePath(textureFolderPath, texturePath);

                Texture2D oldTexture = pastTextures[pastTextureNames.IndexOf(texture.name)];
                string oldTexturePath = AssetDatabase.GetAssetPath(oldTexture);
                string relativePathOld = Path.GetRelativePath(textureFolderPath, oldTexturePath);

                Debug.Log($"Duplicate Textures at {relativePathOld}, {relativePathNew}");
            }
            else
            {
                pastTextures.Add(texture);
                pastTextureNames.Add(texture.name);
            }
        }
    }
    [Button]
    public void FindDuplicateMaterialAttributes()
    {
        List<MaterialAttribute> pastMaterialAttributes = new List<MaterialAttribute>();
        List<string> pastMaterialAttributeNames = new List<string>();

        string materialAttributeFolderPath = $"Assets/Objects/{objectFolderName}/MaterialAttributes";

        string[] guids = AssetDatabase.FindAssets("t:MaterialAttribute", new string[] { materialAttributeFolderPath });

        //loop through material attributes
        foreach (string guid in guids)
        {
            string materialAttributePath = AssetDatabase.GUIDToAssetPath(guid);
            MaterialAttribute materialAttribute = AssetDatabase.LoadAssetAtPath<MaterialAttribute>(materialAttributePath);

            if (pastMaterialAttributeNames.Contains(materialAttribute.name))
            {
                string relativePathNew = Path.GetRelativePath(materialAttributeFolderPath, materialAttributePath);

                MaterialAttribute oldMaterialAttribute = pastMaterialAttributes[pastMaterialAttributeNames.IndexOf(materialAttribute.name)];
                string oldMaterialAttributePath = AssetDatabase.GetAssetPath(oldMaterialAttribute);
                string relativePathOld = Path.GetRelativePath(materialAttributeFolderPath, oldMaterialAttributePath);

                Debug.Log($"Duplicate Material Attributes at {relativePathOld}, {relativePathNew}");
            }
            else
            {
                pastMaterialAttributes.Add(materialAttribute);
                pastMaterialAttributeNames.Add(materialAttribute.name);
            }
        }
    }
    [Button]
    public void FindUnusedTextures()
    {
        List<string> usedTextureNames = new List<string>();

        string materialAttributeFolderPath = $"Assets/Objects/{objectFolderName}/MaterialAttributes";

        string[] materialAttributeGuids = AssetDatabase.FindAssets("t:MaterialAttribute", new string[] { materialAttributeFolderPath });

        //loop through material attributes
        foreach (string guid in materialAttributeGuids)
        {
            string materialAttributePath = AssetDatabase.GUIDToAssetPath(guid);
            MaterialAttribute materialAttribute = AssetDatabase.LoadAssetAtPath<MaterialAttribute>(materialAttributePath);

            if (materialAttribute.baseMask != null && !usedTextureNames.Contains(materialAttribute.baseMask.name))
                usedTextureNames.Add(materialAttribute.baseMask.name);
            if (materialAttribute.normalMap != null &&!usedTextureNames.Contains(materialAttribute.normalMap.name))
                usedTextureNames.Add(materialAttribute.normalMap.name);
            if (materialAttribute.displacementMap != null && !usedTextureNames.Contains(materialAttribute.displacementMap.name))
                usedTextureNames.Add(materialAttribute.displacementMap.name);
            if (materialAttribute.baseRoughnessMap != null && !usedTextureNames.Contains(materialAttribute.baseRoughnessMap.name))
                usedTextureNames.Add(materialAttribute.baseRoughnessMap.name);
            if (materialAttribute.baseSpecularColorMap != null && !usedTextureNames.Contains(materialAttribute.baseSpecularColorMap.name))
                usedTextureNames.Add(materialAttribute.baseSpecularColorMap.name);
            if (materialAttribute.baseDiffuseColorMap != null && !usedTextureNames.Contains(materialAttribute.baseDiffuseColorMap.name))
                usedTextureNames.Add(materialAttribute.baseDiffuseColorMap.name);
            if (materialAttribute.emissionColorMap != null && !usedTextureNames.Contains(materialAttribute.emissionColorMap.name))
                usedTextureNames.Add(materialAttribute.emissionColorMap.name);
        }


        List<string> pastTextureNames = new List<string>();

        string textureFolderPath = $"Assets/Objects/{objectFolderName}/Textures";
        string[] textureGuids = AssetDatabase.FindAssets("t:Texture", new string[] { textureFolderPath });

        //loop through textures
        foreach (string guid in textureGuids)
        {
            string texturePath = AssetDatabase.GUIDToAssetPath(guid);
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);

            if (!usedTextureNames.Contains(texture.name) && (allowDuplicateUnusedTextures || !pastTextureNames.Contains(texture.name)))
            {
                string relativePath = Path.GetRelativePath(textureFolderPath, texturePath);

                Debug.Log($"Unused Texture at {relativePath}");
            }
            pastTextureNames.Add(texture.name);
        }
    }
}
