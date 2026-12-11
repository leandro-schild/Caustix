using UnityEngine;
using NaughtyAttributes;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using JetBrains.Annotations;

public class MaterialAttributeInitializer : MonoBehaviour
{
    [Header("Settings")]
    public string objectName;
    public bool useAlphaAsMask;
    public bool useAlphaAsRoughness;

    [Button("Initialize Material Attributes")]
    public void InitializeMaterialAttributes()
    {
        string parentMaterialFolderPath = $"Assets/Objects/{objectName}/Materials";

        //get folder paths in parent material folder
        if (Directory.Exists(parentMaterialFolderPath))
        {
            string[] materialFolderPaths;
            materialFolderPaths = Directory.GetDirectories(parentMaterialFolderPath);

            if (materialFolderPaths.Length != 0)
            {
                //loop through folder paths in parent material folder
                foreach (string materialFolderPath in materialFolderPaths)
                {
                    string materialFolderName = Path.GetFileName(materialFolderPath);
                    //get materials in material folder
                    string[] guids = AssetDatabase.FindAssets("t:Material", new[] { materialFolderPath });
                    foreach (string guid in guids)
                    {
                        string materialPath = AssetDatabase.GUIDToAssetPath(guid);

                        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

                        if (material != null)
                        {
                            //save material attribute
                            string materialAttributePath = $"Assets/Objects/{objectName}/MaterialAttributes/{materialFolderName}/{material.name}.asset";

                            MaterialAttribute materialAttribute = null;
                            if (!AssetDatabase.AssetPathExists(materialAttributePath))
                            {
                                //create material attribute
                                materialAttribute = ScriptableObject.CreateInstance<MaterialAttribute>();
                                materialAttribute.name = material.name;

                                UpdateMaterialAttribute(ref materialAttribute, material);

                                AssetDatabase.CreateAsset(materialAttribute, materialAttributePath);
                            }
                            else
                            {
                                //load material attribute
                                materialAttribute = AssetDatabase.LoadAssetAtPath<MaterialAttribute>(materialAttributePath);

                                UpdateMaterialAttribute(ref materialAttribute, material);
                            }
                        }
                        else
                        {
                            Debug.LogError("Material is null");
                        }
                    }
                }
            }
            else
            {
                //loop through materials in parent material folder
                string[] guids = AssetDatabase.FindAssets("t:Material", new[] { parentMaterialFolderPath });
                foreach (string guid in guids)
                {
                    string materialPath = AssetDatabase.GUIDToAssetPath(guid);

                    Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

                    if (material != null)
                    {
                        string materialAttributePath = $"Assets/Objects/{objectName}/MaterialAttributes/{material.name}.asset";

                        MaterialAttribute materialAttribute = null;
                        if (!AssetDatabase.AssetPathExists(materialAttributePath))
                        {
                            //create material attribute
                            materialAttribute = ScriptableObject.CreateInstance<MaterialAttribute>();
                            materialAttribute.name = material.name;

                            UpdateMaterialAttribute(ref materialAttribute, material);

                            AssetDatabase.CreateAsset(materialAttribute, materialAttributePath);
                        }
                        else
                        {
                            //load material attribute
                            materialAttribute = AssetDatabase.LoadAssetAtPath<MaterialAttribute>(materialAttributePath);

                            UpdateMaterialAttribute(ref materialAttribute, material);
                        }
                    }
                    else
                    {
                        Debug.LogError("Material is null");
                    }
                }
            }
            AssetDatabase.SaveAssets();
        }
        else
        {
            Debug.LogError("Parent material folder does not exist");
        }
    }
    public void UpdateMaterialAttribute(ref MaterialAttribute materialAttribute, Material material)
    {
        //set material attribute data
        materialAttribute.name = material.name;
        //geometry
        materialAttribute.baseMask = null;
        materialAttribute.thinVolume = false;
        materialAttribute.normalMap = material.GetTexture("_BumpMap") as Texture2D;
        materialAttribute.relativeNormalMappingStrength = 1;
        materialAttribute.displacementMap = material.GetTexture("_ParallaxMap") as Texture2D;
        materialAttribute.relativeDisplacementStrength = 1;
        materialAttribute.normalMapTilingFrequency = new Vector2(1, 1);
       
        //clear coat
        materialAttribute.clearCoat = false;
        materialAttribute.clearCoatWeight = 0.5f;
        materialAttribute.clearCoatRoughness = 0.05f;
        materialAttribute.clearCoatRefractiveIndex = 1.5f;
        materialAttribute.clearCoatTint = Color.white;

        //sheen
        materialAttribute.sheen = false;
        materialAttribute.sheenWeight = 0.5f;
        materialAttribute.sheenRoughness = 0.5f;
        materialAttribute.sheenTint = material.color;

        //base surface
        materialAttribute.baseRoughness = 1 - material.GetFloat("_Glossiness");
        materialAttribute.baseDielectricRefractiveIndex = 1.5f;
        string shaderName = material.shader.name;
        if (shaderName == "Standard" || shaderName == "Autodesk Interactive")
        {
            //metallic setup
            materialAttribute.channelMode = ChannelMode.Metallic;
            materialAttribute.metallic = material.GetFloat("_Metallic");
            materialAttribute.metallicMap = material.GetTexture("_MetallicGlossMap") as Texture2D;

            materialAttribute.baseSpecularColor = Color.white * 0.04f;
        }
        else
        {
            //specular setup
            materialAttribute.channelMode = ChannelMode.Specular;
            materialAttribute.metallic = 0;

            materialAttribute.baseSpecularColor = material.GetColor("_SpecColor");
            materialAttribute.baseSpecularColorMap = material.GetTexture("_SpecGlossMap") as Texture2D;
        }

        /*if (shaderName == "Autodesk Interactive")
        {
            //autodesk interactive additions
            materialAttribute.baseRoughnessMap = material.GetTexture("_RoughnessMap") as Texture2D;
        }*/

        materialAttribute.useAlphaAsRoughness = useAlphaAsRoughness;
        materialAttribute.baseSpecularColorMapTilingFrequency = new Vector2(1, 1);

        //base substrate volume
        materialAttribute.baseColor = material.color;
        materialAttribute.baseDiffuseColor = material.color;
        if (shaderName == "Standard" || shaderName == "Autodesk Interactive")
        {
            //metallic setup
            materialAttribute.baseColorMap = material.GetTexture("_MainTex") as Texture2D;
        }
        else
        {
            //specular setup
            materialAttribute.baseDiffuseColorMap = material.GetTexture("_MainTex") as Texture2D;
        }
        materialAttribute.useAlphaAsMask = useAlphaAsMask;
        materialAttribute.tranmissionWeight = 0.5f;
        materialAttribute.diffuseTranmissionWeight = 0.5f;

        materialAttribute.isEmissive = material.IsKeywordEnabled("_EMISSION");
        if (materialAttribute.isEmissive)
        {
            //Color unscaledEmissionColor = material.GetColor("_EmissionColor");
            //float relativeEmissionStrength = Mathf.Max(unscaledEmissionColor.r, Mathf.Max(unscaledEmissionColor.g, unscaledEmissionColor.b));
            //float relativeEmissionStrength = 1;
            materialAttribute.emissionColor = material.GetColor("_EmissionColor");
            materialAttribute.relativeEmissionStrength = 1;
            materialAttribute.emissionColorMap = material.GetTexture("_EmissionMap") as Texture2D;
        }
        else
        {
            materialAttribute.emissionColor = material.color;
            materialAttribute.relativeEmissionStrength = 1;
        }
        materialAttribute.baseDiffuseColorMapTilingFrequency = new Vector2(1, 1);
    }
}