using System.Collections.Generic;
using System.IO;
using JetBrains.Annotations;
using NaughtyAttributes;
using Unity.VisualScripting;
using UnityEditor.Experimental.GraphView;
using UnityEditor.Sprites;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

//structs
public struct ComputeMaterial
{
    //geometry
    public int thinVolume;
    public int hasBaseMask;
    public Vector2Int normalMapIndex;
    public float relativeNormalMappingStrength;
    public Vector2Int displacementMapIndex;
    public float relativeDisplacementStrength;
    public Vector2 normalMapTilingFrequency;
    //clear coat
    public float clearCoatWeight;
    public float clearCoatRoughness;
    public float clearCoatRefractiveIndex;
    public Vector3 clearCoatTint;
    //sheen
    public float sheenWeight;
    public float sheenRoughness;
    public Vector3 sheenTint;

    //base surface
    public float baseRoughness;
    public int hasBaseRoughnessMap;
    public Vector3 baseSpecularColor;
    public Vector2Int baseSpecularColorMapIndex;
    public Vector2 baseSpecularColorMapTilingFrequency;

    //base substrate volume
    public Vector3 baseDiffuseColor;
    public Vector2Int baseDiffuseColorMapIndex;
    public float transmissionWeight;
    public float diffuseTransmissionWeight;
    public int isTransparent;
    public float relativeEmissionStrength;
    public Vector3 emissionColor;
    public Vector2Int emissionColorMapIndex;
    public Vector2 baseDiffuseColorMapTilingFrequency;
}
public struct SpecularColorMapComposition
{
    public Texture2D metallicMap;
    public Texture2D specularColorMap;
    public Texture2D roughnessMap;
}
public struct DiffuseColorMapComposition
{
    public Texture2D colorMap;
    public Texture2D diffuseColorMap;
    public Texture2D mask;
}
//enums
public enum ResolutionId
{
    _32,
    _64,
    _128,
    _256,
    _512,
    _1k,
    _2k,
    _4k,
    _8k,
    _16k
}
//methods
public static class MaterialManager
{
    //lists
    public static List<int> meshMaterialIndices = new List<int>();
    public static List<ComputeMaterial> materialData = new List<ComputeMaterial>();
    public static List<bool> meshEmissionTriangleMask = new List<bool>();
    //dictionaries
    public static Dictionary<MaterialAttribute, int> materialAttributeIndicesDictionary = new Dictionary<MaterialAttribute, int>();

    public static Dictionary<int, List<Texture2D>> normalMaps = new Dictionary<int, List<Texture2D>>();
    public static Dictionary<Texture2D, Vector2Int> normalMapIndices = new Dictionary<Texture2D, Vector2Int>();

    public static Dictionary<int, List<Texture2D>> displacementMaps = new Dictionary<int, List<Texture2D>>();
    public static Dictionary<Texture2D, Vector2Int> displacementMapIndices = new Dictionary<Texture2D, Vector2Int>();

    public static Dictionary<int, List<Texture2D>> baseSpecularColorMaps = new Dictionary<int, List<Texture2D>>();
    public static Dictionary<SpecularColorMapComposition, Vector2Int> baseSpecularColorMapIndices = new Dictionary<SpecularColorMapComposition, Vector2Int>();

    public static Dictionary<int, List<Texture2D>> baseDiffuseColorMaps = new Dictionary<int, List<Texture2D>>();
    public static Dictionary<DiffuseColorMapComposition, Vector2Int> baseDiffuseColorMapIndices = new Dictionary<DiffuseColorMapComposition, Vector2Int>();

    public static Dictionary<int, List<Texture2D>> emissionColorMaps = new Dictionary<int, List<Texture2D>>();
    public static Dictionary<Texture2D, Vector2Int> emissionColorMapIndices = new Dictionary<Texture2D, Vector2Int>();

    public static int GetResolution(ResolutionId resolutionId)
    {
        int resolution = (int)resolutionId switch
        {
            0 => 32,
            1 => 64,
            2 => 128,
            3 => 256,
            4 => 512,
            5 => 1024,
            6 => 2048,
            7 => 4096,
            8 => 8192,
            9 => 16384,
            _ => 0
        };
        return resolution;
    }
    public static int GetResolutionIndex(int resolution)
    {
        int resolutionIndex = Mathf.CeilToInt(Mathf.Log(resolution) / Mathf.Log(2));
        int clampedResolutionIndex = Mathf.Clamp(resolutionIndex - 5, 0, 9);
        return clampedResolutionIndex;
    }
    public static void ProcessMaterial(MaterialAttribute materialAttribute, GameObject parentGameObject, Material channelPackingMaterial, MainSettings settings)
    {
        if (!materialAttributeIndicesDictionary.ContainsKey(materialAttribute))
        {
            //new material
            materialAttributeIndicesDictionary[materialAttribute] = materialData.Count;

            ComputeMaterial computeMaterial = GetComputeMaterial(materialAttribute, parentGameObject, channelPackingMaterial, settings);

            materialData.Add(computeMaterial);
        }
    }
    public static ComputeMaterial GetComputeMaterial(MaterialAttribute materialAttribute, GameObject parentGameObject, Material channelPackingMaterial, MainSettings settings)
    {
        //create compute material
        ComputeMaterial computeMaterial = new ComputeMaterial();

        //initialize compute material
        //geometry
        computeMaterial.thinVolume = materialAttribute.thinVolume ? 1 : 0;
        //normal map
        Texture2D normalMap = materialAttribute.normalMap;
        if (normalMap != null)
        {
            if (!normalMapIndices.ContainsKey(normalMap))
            {
                //new texture
                int normalMapResolution = Mathf.Max(normalMap.width, normalMap.height);
                int normalMapResolutionIndex = GetResolutionIndex(normalMapResolution);

                if (!normalMaps.ContainsKey(normalMapResolution))
                {
                    normalMaps[normalMapResolution] = new List<Texture2D>();
                }
                computeMaterial.normalMapIndex = new Vector2Int(normalMapResolutionIndex, normalMaps[normalMapResolution].Count);

                normalMapIndices[normalMap] = computeMaterial.normalMapIndex;
                normalMaps[normalMapResolution].Add(normalMap);
            }
            else
            {
                //duplicate texture
                computeMaterial.normalMapIndex = normalMapIndices[normalMap];
            }
        }
        else
        {
            computeMaterial.normalMapIndex = new Vector2Int(-9999, -9999);
        }
        computeMaterial.relativeNormalMappingStrength = materialAttribute.relativeNormalMappingStrength;

        //displacement map
        Texture2D displacementMap = materialAttribute.displacementMap;
        if (displacementMap != null)
        {
            if (!displacementMapIndices.ContainsKey(displacementMap))
            {
                //new texture
                int displacementMapResolution = Mathf.Max(displacementMap.width, displacementMap.height);
                int displacementMapResolutionIndex = GetResolutionIndex(displacementMapResolution);

                if (!displacementMaps.ContainsKey(displacementMapResolution))
                {
                    displacementMaps[displacementMapResolution] = new List<Texture2D>();
                }
                computeMaterial.displacementMapIndex = new Vector2Int(displacementMapResolutionIndex, displacementMaps[displacementMapResolution].Count);

                displacementMapIndices[displacementMap] = computeMaterial.displacementMapIndex;
                displacementMaps[displacementMapResolution].Add(displacementMap);
            }
            else
            {
                //duplicate texture
                computeMaterial.displacementMapIndex = displacementMapIndices[displacementMap];
            }
        }
        else
        {
            computeMaterial.displacementMapIndex = new Vector2Int(-9999, -9999);
        }

        computeMaterial.relativeDisplacementStrength = materialAttribute.relativeDisplacementStrength;
        computeMaterial.normalMapTilingFrequency = materialAttribute.normalMapTilingFrequency;

        //clear coat
        computeMaterial.clearCoatWeight = (materialAttribute.clearCoat ? 1 : 0) * materialAttribute.clearCoatWeight;
        computeMaterial.clearCoatRoughness = materialAttribute.clearCoatRoughness;
        computeMaterial.clearCoatRefractiveIndex = materialAttribute.clearCoatRefractiveIndex;
        computeMaterial.clearCoatTint = new Vector3(materialAttribute.clearCoatTint.r, materialAttribute.clearCoatTint.g, materialAttribute.clearCoatTint.b);

        //sheen
        computeMaterial.sheenWeight = (materialAttribute.sheen ? 1 : 0) * materialAttribute.sheenWeight;
        computeMaterial.sheenRoughness = materialAttribute.sheenRoughness;
        computeMaterial.sheenTint = new Vector3(materialAttribute.sheenTint.r, materialAttribute.sheenTint.g, materialAttribute.sheenTint.b);

        //base substrate volume
        if (materialAttribute.channelMode == ChannelMode.Metallic)
        {
            //metallic setup
            computeMaterial.baseDiffuseColor = new Vector3(materialAttribute.baseColor.r, materialAttribute.baseColor.g, materialAttribute.baseColor.b) * (1 - materialAttribute.metallic);
        }
        else
        {
            //specular setup
            computeMaterial.baseDiffuseColor = new Vector3(materialAttribute.baseDiffuseColor.r, materialAttribute.baseDiffuseColor.g, materialAttribute.baseDiffuseColor.b);
        }
        //base diffuse color map
        Texture2D baseColorMap = materialAttribute.baseColorMap;
        Texture2D metallicMap = materialAttribute.metallicMap;
        Texture2D baseDiffuseColorMap = materialAttribute.baseDiffuseColorMap;
        Texture2D baseMask = materialAttribute.baseMask;
        bool hasBaseDiffuseColorMap = false;
        bool hasMetallicMap = false;
        int baseDiffuseColorMapResolution = 0;
        if (materialAttribute.channelMode == ChannelMode.Metallic)
        {
            if (baseColorMap != null)
            {
                hasBaseDiffuseColorMap = true;
                channelPackingMaterial.SetTexture("colorMap", baseColorMap);
                baseDiffuseColorMapResolution = Mathf.Max(baseDiffuseColorMapResolution, Mathf.Max(baseColorMap.width, baseColorMap.height));

                if (metallicMap != null)
                {
                    hasMetallicMap = true;
                    channelPackingMaterial.SetTexture("metallicMap", metallicMap);
                    baseDiffuseColorMapResolution = Mathf.Max(baseDiffuseColorMapResolution, Mathf.Max(metallicMap.width, metallicMap.height));
                }
                if (materialAttribute.useAlphaAsMask)
                {
                    Color32[] pixels = baseColorMap.GetPixels32();
                    bool hasMask = false;
                    foreach (Color32 pixel in pixels)
                    {
                        if (pixel.a < 255)
                        {
                            hasMask = true;
                            break;
                        }
                    }
                    if (hasMask)
                    {
                        computeMaterial.hasBaseMask = 1;
                    }
                }
            }
        }
        else
        {
            if (baseDiffuseColorMap != null)
            {
                hasBaseDiffuseColorMap = true;
                channelPackingMaterial.SetTexture("diffuseColorMap", baseDiffuseColorMap);
                baseDiffuseColorMapResolution = Mathf.Max(baseDiffuseColorMapResolution, Mathf.Max(baseDiffuseColorMap.width, baseDiffuseColorMap.height));

                if (materialAttribute.useAlphaAsMask)
                {
                    Color32[] pixels = baseDiffuseColorMap.GetPixels32();
                    bool hasMask = false;
                    foreach (Color32 pixel in pixels)
                    {
                        if (pixel.a < 255)
                        {
                            hasMask = true;
                            break;
                        }
                    }
                    if (hasMask)
                    {
                        computeMaterial.hasBaseMask = 1;
                    }
                }
            }
        }
        if (baseMask != null && !materialAttribute.useAlphaAsMask)
        {
            computeMaterial.hasBaseMask = 1;
            channelPackingMaterial.SetTexture("mask", baseMask);
            baseDiffuseColorMapResolution = Mathf.Max(baseDiffuseColorMapResolution, Mathf.Max(baseMask.width, baseMask.height));
        }

        if (hasBaseDiffuseColorMap || computeMaterial.hasBaseMask == 1)
        {
            DiffuseColorMapComposition baseDiffuseColorMapComposition = new DiffuseColorMapComposition { colorMap = baseColorMap, diffuseColorMap = baseDiffuseColorMap, mask = baseMask };
            if (!baseDiffuseColorMapIndices.ContainsKey(baseDiffuseColorMapComposition))
            {
                int baseDiffuseColorMapResolutionIndex = GetResolutionIndex(baseDiffuseColorMapResolution);

                channelPackingMaterial.SetInt("channelMode", (int)materialAttribute.channelMode);
                channelPackingMaterial.SetInt("hasDiffuseColorMap", hasBaseDiffuseColorMap ? 1 : 0);
                channelPackingMaterial.SetInt("hasMetallicMap", hasMetallicMap ? 1 : 0);
                channelPackingMaterial.SetFloat("metallic", materialAttribute.metallic);
                channelPackingMaterial.SetInt("hasMask", computeMaterial.hasBaseMask);
                channelPackingMaterial.SetInt("useAlphaAsMask", materialAttribute.useAlphaAsMask ? 1 : 0);

                int targetResolution = Mathf.Min(baseDiffuseColorMapResolution, MaterialManager.GetResolution(settings.maxBaseDiffuseColorMapResolution));

                RenderTexture baseDiffuseColorRT = RenderTexture.GetTemporary(targetResolution, targetResolution, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(null, baseDiffuseColorRT, channelPackingMaterial, 0);

                Texture2D packedBaseDiffuseColorMap = new Texture2D(baseDiffuseColorRT.width, baseDiffuseColorRT.height, TextureFormat.RGBA32, false);

                RenderTexture.active = baseDiffuseColorRT;
                packedBaseDiffuseColorMap.ReadPixels(new Rect(0, 0, baseDiffuseColorRT.width, baseDiffuseColorRT.height), 0, 0);
                packedBaseDiffuseColorMap.Apply();
                packedBaseDiffuseColorMap.Compress(true);

                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(baseDiffuseColorRT);

                if (!baseDiffuseColorMaps.ContainsKey(baseDiffuseColorMapResolution))
                {
                    baseDiffuseColorMaps[baseDiffuseColorMapResolution] = new List<Texture2D>();
                }
                computeMaterial.baseDiffuseColorMapIndex = new Vector2Int(baseDiffuseColorMapResolutionIndex, baseDiffuseColorMaps[baseDiffuseColorMapResolution].Count);

                baseDiffuseColorMapIndices[baseDiffuseColorMapComposition] = computeMaterial.baseDiffuseColorMapIndex;
                baseDiffuseColorMaps[baseDiffuseColorMapResolution].Add(packedBaseDiffuseColorMap);
            }
            else
            {
                //duplicate texture
                computeMaterial.baseDiffuseColorMapIndex = baseDiffuseColorMapIndices[baseDiffuseColorMapComposition];
            }
        }
        else
        {
            computeMaterial.baseDiffuseColorMapIndex = new Vector2Int(-9999, -9999);
        }

        computeMaterial.transmissionWeight = materialAttribute.tranmissionWeight;
        computeMaterial.diffuseTransmissionWeight = materialAttribute.diffuseTranmissionWeight;
        computeMaterial.isTransparent = materialAttribute.isTransparent ? 1 : 0;

        if (materialAttribute.isEmissive)
        {
            computeMaterial.relativeEmissionStrength = materialAttribute.relativeEmissionStrength;
        }
        else
        {
            computeMaterial.relativeEmissionStrength = 0;
        }
        computeMaterial.emissionColor = new Vector3(materialAttribute.emissionColor.r, materialAttribute.emissionColor.g, materialAttribute.emissionColor.b);

        //emission map
        Texture2D emissionColorMap = materialAttribute.emissionColorMap;
        if (emissionColorMap != null)
        {
            if (!emissionColorMapIndices.ContainsKey(emissionColorMap))
            {
                int emissionColorMapResolution = Mathf.Max(emissionColorMap.width, emissionColorMap.height);
                int emissionColorMapResolutionIndex = GetResolutionIndex(emissionColorMapResolution);

                if (!emissionColorMaps.ContainsKey(emissionColorMapResolution))
                {
                    emissionColorMaps[emissionColorMapResolution] = new List<Texture2D>();
                }
                computeMaterial.emissionColorMapIndex = new Vector2Int(emissionColorMapResolutionIndex, emissionColorMaps[emissionColorMapResolution].Count);

                emissionColorMapIndices[emissionColorMap] = computeMaterial.emissionColorMapIndex;
                emissionColorMaps[emissionColorMapResolution].Add(emissionColorMap);
            }
            else
            {
                //duplicate texture
                computeMaterial.emissionColorMapIndex = emissionColorMapIndices[emissionColorMap];
            }
        }
        else
        {
            computeMaterial.emissionColorMapIndex = new Vector2Int(-9999, -9999);
        }
        computeMaterial.baseDiffuseColorMapTilingFrequency = materialAttribute.baseDiffuseColorMapTilingFrequency;

        //base surface
        computeMaterial.baseRoughness = materialAttribute.baseRoughness;
        float baseDielectricSpecularColor = Mathf.Pow((materialAttribute.baseDielectricRefractiveIndex - 1) / (materialAttribute.baseDielectricRefractiveIndex + 1), 2);
        if (materialAttribute.channelMode == ChannelMode.Metallic)
        {
            //metallic setup
            computeMaterial.baseSpecularColor = Vector3.Lerp(Vector3.one * baseDielectricSpecularColor, new Vector3(materialAttribute.baseColor.r, materialAttribute.baseColor.g, materialAttribute.baseColor.b), materialAttribute.metallic);
        }
        else
        {
            //specular setup
            computeMaterial.baseSpecularColor = new Vector3(materialAttribute.baseSpecularColor.r, materialAttribute.baseSpecularColor.g, materialAttribute.baseSpecularColor.b);
        }
        //base specular color map
        Texture2D baseSpecularColorMap = materialAttribute.baseSpecularColorMap;

        bool hasBaseSpecularColorMap = false;
        int baseSpecularColorMapResolution = 0;

        if (materialAttribute.metallicMap != null && materialAttribute.channelMode == ChannelMode.Metallic)
        {
            hasBaseSpecularColorMap = true;
            channelPackingMaterial.SetTexture("metallicMap", metallicMap);
            channelPackingMaterial.SetTexture("colorMap", baseColorMap);
            baseSpecularColorMapResolution = Mathf.Max(baseSpecularColorMapResolution, Mathf.Max(metallicMap.width, metallicMap.height));
            baseSpecularColorMapResolution = Mathf.Max(baseSpecularColorMapResolution, Mathf.Max(baseColorMap.width,baseColorMap.height));
        }
        else if(materialAttribute.baseSpecularColorMap != null && materialAttribute.channelMode == ChannelMode.Specular)
        {
            hasBaseSpecularColorMap = true;
            channelPackingMaterial.SetTexture("specularColorMap", baseSpecularColorMap);
            baseSpecularColorMapResolution = Mathf.Max(baseSpecularColorMapResolution, Mathf.Max(baseSpecularColorMap.width, baseSpecularColorMap.height));
        }
        Texture2D baseRoughnessMap = materialAttribute.baseRoughnessMap;

        if (baseRoughnessMap != null)
        {
            computeMaterial.hasBaseRoughnessMap = 1;
            channelPackingMaterial.SetTexture("roughnessMap", baseRoughnessMap);
            baseSpecularColorMapResolution = Mathf.Max(baseSpecularColorMapResolution, Mathf.Max(baseRoughnessMap.width, baseRoughnessMap.height));
        }
        else if (materialAttribute.useAlphaAsRoughness && materialAttribute.baseSpecularColorMap != null)
        {
            computeMaterial.hasBaseRoughnessMap = 1;
            channelPackingMaterial.SetTexture("specularColorMap", baseSpecularColorMap);
            baseSpecularColorMapResolution = Mathf.Max(baseSpecularColorMapResolution, Mathf.Max(baseSpecularColorMap.width, baseSpecularColorMap.height));
        }
        if (hasBaseSpecularColorMap || computeMaterial.hasBaseRoughnessMap == 1)
        {
            SpecularColorMapComposition baseSpecularColorMapComposition = new SpecularColorMapComposition { metallicMap = metallicMap, specularColorMap = baseSpecularColorMap, roughnessMap = baseRoughnessMap };
            if (!baseSpecularColorMapIndices.ContainsKey(baseSpecularColorMapComposition))
            {
                int baseSpecularColorMapResolutionIndex = GetResolutionIndex(baseSpecularColorMapResolution);

                channelPackingMaterial.SetInt("channelMode", (int)materialAttribute.channelMode);
                channelPackingMaterial.SetInt("hasSpecularColorMap", hasBaseSpecularColorMap ? 1 : 0);
                channelPackingMaterial.SetInt("hasRoughnessMap", computeMaterial.hasBaseRoughnessMap);
                channelPackingMaterial.SetInt("useAlphaAsRoughness", materialAttribute.useAlphaAsRoughness ? 1 : 0);
                channelPackingMaterial.SetFloat("dielectricSpecularColor", baseDielectricSpecularColor);

                int targetResolution = Mathf.Min(baseSpecularColorMapResolution, MaterialManager.GetResolution(settings.maxBaseSpecularColorMapResolution));

                RenderTexture baseSpecularColorRenderTexture = RenderTexture.GetTemporary(targetResolution, targetResolution, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);

                Graphics.Blit(null, baseSpecularColorRenderTexture, channelPackingMaterial, 1);

                Texture2D packedBaseSpecularColorMap = new Texture2D(baseSpecularColorRenderTexture.width, baseSpecularColorRenderTexture.height, TextureFormat.RGBA32, false, true);

                RenderTexture.active = baseSpecularColorRenderTexture;
                packedBaseSpecularColorMap.ReadPixels(new Rect(0, 0, baseSpecularColorRenderTexture.width, baseSpecularColorRenderTexture.height), 0, 0);
                packedBaseSpecularColorMap.Apply();
                packedBaseSpecularColorMap.Compress(true);

                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(baseSpecularColorRenderTexture);

                if (!baseSpecularColorMaps.ContainsKey(baseSpecularColorMapResolution))
                {
                    baseSpecularColorMaps[baseSpecularColorMapResolution] = new List<Texture2D>();
                }
                computeMaterial.baseSpecularColorMapIndex = new Vector2Int(baseSpecularColorMapResolutionIndex, baseSpecularColorMaps[baseSpecularColorMapResolution].Count);

                baseSpecularColorMapIndices[baseSpecularColorMapComposition] = computeMaterial.baseSpecularColorMapIndex;
                baseSpecularColorMaps[baseSpecularColorMapResolution].Add(packedBaseSpecularColorMap);
            }
            else
            {
                //duplicate texture
                computeMaterial.baseSpecularColorMapIndex = baseSpecularColorMapIndices[baseSpecularColorMapComposition];
            }
        }
        else
        {
            computeMaterial.baseSpecularColorMapIndex = new Vector2Int(-9999, -9999);
        }
        computeMaterial.baseSpecularColorMapTilingFrequency = materialAttribute.baseSpecularColorMapTilingFrequency;

        return computeMaterial;
    }
    public static void UpdateMaterialData()
    {
        //loop through material attributes
        foreach (var pair in materialAttributeIndicesDictionary)
        {
            MaterialAttribute materialAttribute = pair.Key;
            int materialIndex = materialAttributeIndicesDictionary[materialAttribute];
            ComputeMaterial computeMaterial = materialData[materialIndex];

            computeMaterial.thinVolume = materialAttribute.thinVolume ? 1 : 0;
            computeMaterial.relativeNormalMappingStrength = materialAttribute.relativeNormalMappingStrength;
            computeMaterial.relativeDisplacementStrength = materialAttribute.relativeDisplacementStrength;
            computeMaterial.normalMapTilingFrequency = materialAttribute.normalMapTilingFrequency;

            //clear coat
            computeMaterial.clearCoatWeight = (materialAttribute.clearCoat ? 1 : 0) * materialAttribute.clearCoatWeight;
            computeMaterial.clearCoatRoughness = materialAttribute.clearCoatRoughness;
            computeMaterial.clearCoatRefractiveIndex = materialAttribute.clearCoatRefractiveIndex;
            computeMaterial.clearCoatTint = new Vector3(materialAttribute.clearCoatTint.r, materialAttribute.clearCoatTint.g, materialAttribute.clearCoatTint.b);

            //sheen
            computeMaterial.sheenWeight = (materialAttribute.sheen ? 1 : 0) * materialAttribute.sheenWeight;
            computeMaterial.sheenRoughness = materialAttribute.sheenRoughness;
            computeMaterial.sheenTint = new Vector3(materialAttribute.sheenTint.r, materialAttribute.sheenTint.g, materialAttribute.sheenTint.b);

            //base substrate volume
            if (materialAttribute.channelMode == ChannelMode.Metallic)
            {
                //metallic setup
                computeMaterial.baseDiffuseColor = new Vector3(materialAttribute.baseColor.r, materialAttribute.baseColor.g, materialAttribute.baseColor.b) * (1 - materialAttribute.metallic);
            }
            else
            {
                //specular setup
                computeMaterial.baseDiffuseColor = new Vector3(materialAttribute.baseDiffuseColor.r, materialAttribute.baseDiffuseColor.g, materialAttribute.baseDiffuseColor.b);
            }
            computeMaterial.transmissionWeight = materialAttribute.tranmissionWeight;
            computeMaterial.diffuseTransmissionWeight = materialAttribute.diffuseTranmissionWeight;
            computeMaterial.isTransparent = materialAttribute.isTransparent ? 1 : 0;

            if (materialAttribute.isEmissive)
            {
                computeMaterial.relativeEmissionStrength = materialAttribute.relativeEmissionStrength;
            }
            else
            {
                computeMaterial.relativeEmissionStrength = 0;
            }
            computeMaterial.emissionColor = new Vector3(materialAttribute.emissionColor.r, materialAttribute.emissionColor.g, materialAttribute.emissionColor.b);
            computeMaterial.baseSpecularColorMapTilingFrequency = materialAttribute.baseSpecularColorMapTilingFrequency;

            //base surface
            computeMaterial.baseRoughness = materialAttribute.baseRoughness;
            float baseDielectricSpecularColor = Mathf.Pow((materialAttribute.baseDielectricRefractiveIndex - 1) / (materialAttribute.baseDielectricRefractiveIndex + 1), 2);
            if (materialAttribute.channelMode == ChannelMode.Metallic)
            {
                //metallic setup
                computeMaterial.baseSpecularColor = Vector3.Lerp(Vector3.one * baseDielectricSpecularColor, new Vector3(materialAttribute.baseColor.r, materialAttribute.baseColor.g, materialAttribute.baseColor.b), materialAttribute.metallic);
            }
            else
            {
                //specular setup
                computeMaterial.baseSpecularColor = new Vector3(materialAttribute.baseSpecularColor.r, materialAttribute.baseSpecularColor.g, materialAttribute.baseSpecularColor.b);
            }
            computeMaterial.baseDiffuseColorMapTilingFrequency = materialAttribute.baseDiffuseColorMapTilingFrequency;

            materialData[materialIndex] = computeMaterial;
        }
    }

    public static void UpdateMeshMaterialIndices(MaterialAttribute materialAttribute, int numSubTriangles)
    {
        int materialIndex = materialAttributeIndicesDictionary[materialAttribute];
        for (int j = 0; j < numSubTriangles; j++)
        {
            meshMaterialIndices.Add(materialIndex);
        }
    }
    public static void UpdateMeshEmissionTriangleIndices(MaterialAttribute materialAttribute, int numSubTriangles, string objectFolderName)
    {
        bool isChildObjectEmissive = false;

        if (materialAttribute.isEmissive)
        {
            if (materialAttribute.relativeEmissionStrength != 0 && (materialAttribute.emissionColor != Color.black || materialAttribute.emissionColorMap != null))
            {
                isChildObjectEmissive = true;
            }
        }

        for (int i = 0; i < numSubTriangles; i++)
        {
            meshEmissionTriangleMask.Add(isChildObjectEmissive);
        }
    }

    public static Texture2DArray BuildNormalMapArray(int savedResolution, int minIndex, int maxIndex, MainSettings settings)
    {
        int targetResolution = Mathf.Min(savedResolution, MaterialManager.GetResolution(settings.maxNormalMapResolution));

        List<Texture2D> normalMaps;
        if (MaterialManager.normalMaps.ContainsKey(savedResolution))
        {
            if (minIndex < MaterialManager.normalMaps[savedResolution].Count)
            {
                if (maxIndex > MaterialManager.normalMaps[savedResolution].Count)
                {
                    maxIndex = MaterialManager.normalMaps[savedResolution].Count;
                }
                if (maxIndex == -1)
                {
                    maxIndex = MaterialManager.normalMaps[savedResolution].Count;
                }
                normalMaps = MaterialManager.normalMaps[savedResolution].GetRange(minIndex, maxIndex - minIndex);
            }
            else
            {
                Texture2DArray tempArray = new Texture2DArray(4, 4, 1, TextureFormat.RGBA32, false);
                Texture2D tempTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color[] blackPixels = new Color[16];
                for (int i = 0; i < blackPixels.Length; i++) blackPixels[i] = Color.black;
                tempTex.SetPixels(blackPixels);
                tempTex.Apply();
                Graphics.CopyTexture(tempTex, 0, 0, tempArray, 0, 0);
                Object.Destroy(tempTex);
                return tempArray;
            }
        }
        else
        {
            Texture2DArray tempArray = new Texture2DArray(4, 4, 1, TextureFormat.RGBA32, false);
            Texture2D tempTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] blackPixels = new Color[16];
            for (int i = 0; i < blackPixels.Length; i++) blackPixels[i] = Color.black;
            tempTex.SetPixels(blackPixels);
            tempTex.Apply();
            Graphics.CopyTexture(tempTex, 0, 0, tempArray, 0, 0);
            Object.Destroy(tempTex);
            return tempArray;
        }

        if (normalMaps == null || normalMaps.Count == 0) return null;

        Texture2DArray array = null;

        RenderTexture rt = RenderTexture.GetTemporary(targetResolution, targetResolution, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);

        Texture2D fallbackNormal = new Texture2D(2, 2, TextureFormat.ARGB32, false, true);

        Color flatNormalColor = new Color(0.5f, 0.5f, 1.0f, 0.5f);
        fallbackNormal.SetPixels(new Color[] { flatNormalColor, flatNormalColor, flatNormalColor, flatNormalColor });
        fallbackNormal.Apply();

        for (int i = 0; i < normalMaps.Count; i++)
        {
            Texture2D originalTex = normalMaps[i];

            if (originalTex == null)
            {
                originalTex = fallbackNormal;
            }

            Texture2D readableTex = new Texture2D(targetResolution, targetResolution, TextureFormat.RGBA32, false, true);

            Graphics.Blit(originalTex, rt);

            RenderTexture.active = rt;
            readableTex.ReadPixels(new Rect(0, 0, targetResolution, targetResolution), 0, 0);
            readableTex.Apply();

            readableTex.Compress(true);

            if (array == null)
            {
                array = new Texture2DArray(targetResolution, targetResolution, normalMaps.Count, readableTex.format, false, true);
            }

            Graphics.CopyTexture(readableTex, 0, array, i);

            Object.Destroy(readableTex);
        }

        RenderTexture.active = null;
        rt.Release();
        RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(fallbackNormal);

        return array;
    }
    public static Texture2DArray BuildDisplacementMapArray(int savedResolution, MainSettings settings)
    {
        int targetResolution = Mathf.Min(savedResolution, GetResolution(settings.maxDisplacementMapResolution));

        //find textures with appropiate resolution 
        List<Texture2D> displacementMaps;
        if (MaterialManager.displacementMaps.ContainsKey(savedResolution))
        {
            displacementMaps= MaterialManager.displacementMaps[savedResolution];
        }
        else
        {
            Texture2DArray tempArray = new Texture2DArray(1, 1, 1, TextureFormat.RFloat, 0, true);
            tempArray.SetPixels(new Color[] { Color.clear }, 0, 0);
            return tempArray;
        }

        if (displacementMaps == null || displacementMaps.Count == 0) return null;

        Texture2DArray array = new Texture2DArray(targetResolution, targetResolution, displacementMaps.Count, TextureFormat.RFloat, false, true);

        RenderTexture rt = RenderTexture.GetTemporary(targetResolution, targetResolution, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear);

        Texture2D readableTex = new Texture2D(targetResolution, targetResolution, TextureFormat.RFloat, false, true);

        for (int i = 0; i < displacementMaps.Count; i++)
        {
            Texture2D originalTex = displacementMaps[i];

            Graphics.Blit(originalTex, rt);

            RenderTexture.active = rt;
            readableTex.ReadPixels(new Rect(0, 0, targetResolution, targetResolution), 0, 0);
            readableTex.Apply();

            Graphics.CopyTexture(readableTex, 0, array, i);
        }

        Object.Destroy(readableTex);
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);

        return array;
    }
    public static Texture2DArray BuildBaseSpecularColorMapArray(int savedResolution, int minIndex, int maxIndex, MainSettings settings)
    {
        int targetResolution = Mathf.Min(savedResolution, GetResolution(settings.maxBaseSpecularColorMapResolution));

        List<Texture2D> specularMaps;
        if (baseSpecularColorMaps.ContainsKey(savedResolution))
        {
            if (minIndex < baseSpecularColorMaps[savedResolution].Count)
            {
                if (maxIndex > baseSpecularColorMaps[savedResolution].Count)
                {
                    maxIndex = baseSpecularColorMaps[savedResolution].Count;
                }
                if (maxIndex == -1)
                {
                    maxIndex = baseSpecularColorMaps[savedResolution].Count;
                }
                specularMaps = baseSpecularColorMaps[savedResolution].GetRange(minIndex, maxIndex - minIndex);
            }
            else
            {
                Texture2DArray tempArray = new Texture2DArray(4, 4, 1, TextureFormat.RGBA32, false);
                Texture2D tempTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color[] blackPixels = new Color[16];
                for (int i = 0; i < blackPixels.Length; i++) blackPixels[i] = Color.black;
                tempTex.SetPixels(blackPixels);
                tempTex.Apply();
                Graphics.CopyTexture(tempTex, 0, 0, tempArray, 0, 0);
                Object.Destroy(tempTex);
                return tempArray;
            }
        }
        else
        {
            Texture2DArray tempArray = new Texture2DArray(4, 4, 1, TextureFormat.RGBA32, false);
            Texture2D tempTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] blackPixels = new Color[16];
            for (int i = 0; i < blackPixels.Length; i++) blackPixels[i] = Color.black;
            tempTex.SetPixels(blackPixels);
            tempTex.Apply();
            Graphics.CopyTexture(tempTex, 0, 0, tempArray, 0, 0);
            Object.Destroy(tempTex);
            return tempArray;
        }

        if (specularMaps == null || specularMaps.Count == 0) return null;

        Texture2DArray array = null;

        for (int i = 0; i < specularMaps.Count; i++)
        {
            Texture2D originalTex = specularMaps[i] != null ? specularMaps[i] : Texture2D.blackTexture;

            if (array == null)
            {
                array = new Texture2DArray(targetResolution, targetResolution, specularMaps.Count, originalTex.format, false, true);
            }

            Graphics.CopyTexture(originalTex, 0, array, i);
        }

        return array;
    }
    public static Texture2DArray BuildBaseDiffuseColorMapArray(int savedResolution, MainSettings settings)
    {
        int targetResolution = Mathf.Min(savedResolution, GetResolution(settings.maxBaseDiffuseColorMapResolution));

        //find textures with appropiate resolution
        List<Texture2D> baseColorMaps;
        if (baseDiffuseColorMaps.ContainsKey(savedResolution))
        {
            baseColorMaps = baseDiffuseColorMaps[savedResolution];
        }
        else
        {
            Texture2DArray tempArray = new Texture2DArray(4, 4, 1, TextureFormat.ARGB32, 0, false);
            Texture2D tempTex = new Texture2D(4, 4, TextureFormat.ARGB32, false);
            tempTex = Texture2D.blackTexture;
            Graphics.CopyTexture(tempTex, 0, 0, tempArray, 0, 0);
            return tempArray;
        }

        if (baseColorMaps == null || baseColorMaps.Count == 0) return null;

        Texture2DArray array = null;

        for (int i = 0; i < baseColorMaps.Count; i++)
        {
            Texture2D originalTex = baseColorMaps[i] != null ? baseColorMaps[i] : Texture2D.blackTexture;

            if (array == null)
            {
                array = new Texture2DArray(targetResolution, targetResolution, baseColorMaps.Count, originalTex.format, false, false);
            }

            Graphics.CopyTexture(originalTex, 0, array, i);
        }

        return array;
    }
    public static Texture2DArray BuildEmissionColorMapArray(int savedResolution, MainSettings settings)
    {
        int targetResolution = Mathf.Min(savedResolution, GetResolution(settings.maxEmissionColorMapResolution));

        List<Texture2D> emissionMaps;
        if (emissionColorMaps.ContainsKey(savedResolution))
        {
            emissionMaps = emissionColorMaps[savedResolution];
        }
        else
        {
            Texture2DArray tempArray = new Texture2DArray(4, 4, 1, TextureFormat.RGBA32, 0, false);
            Texture2D tempTex = new Texture2D(4, 4, TextureFormat.RGBA32, 0, false);
            tempTex = Texture2D.blackTexture;
            Graphics.CopyTexture(tempTex, 0, 0, tempArray, 0, 0);
            return tempArray;
        }

        if (emissionMaps == null || emissionMaps.Count == 0) return null;

        Texture2DArray array = null;

        RenderTexture rt = RenderTexture.GetTemporary(targetResolution, targetResolution, 0, RenderTextureFormat.ARGB32);

        for (int i = 0; i < emissionMaps.Count; i++)
        {
            Texture2D originalTex = emissionMaps[i] != null ? emissionMaps[i] : Texture2D.blackTexture;

            Graphics.Blit(originalTex, rt);

            Texture2D readableTex = new Texture2D(targetResolution, targetResolution, TextureFormat.RGBA32, false, true);

            RenderTexture.active = rt;
            readableTex.ReadPixels(new Rect(0, 0, targetResolution, targetResolution), 0, 0);
            readableTex.Apply();
            readableTex.Compress(true);

            if (array == null)
            {
                array = new Texture2DArray(targetResolution, targetResolution, emissionMaps.Count, readableTex.format, false, false);
            }

            Graphics.CopyTexture(readableTex, 0, array, i);
            Object.Destroy(readableTex);
        }

        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);

        return array;
    }
}
