using System;
using UnityEngine;
using NaughtyAttributes;

public enum TransmissionModel
{
    BeerLambertMicrofacet
}
public enum DiffuseModel
{
    LambertDiffuse,
    BurleyDiffuse,
    BeerLambert
}
public enum ChannelMode
{
    Metallic,
    Specular
}
[CreateAssetMenu(fileName = "MaterialAttribute", menuName = "Simulation/MaterialAttribute")]
[PreferBinarySerialization]
public class MaterialAttribute : ScriptableObject
{
    public bool DisableMask() => useAlphaAsMask && baseColorMap != null;
    public bool DisableDisplacementStrength() => relativeDisplacementStrength == 0 || thinVolume == true;
    public bool EnableNormalMapTilingFrequency() => normalMap != null || displacementMap != null;

    public bool DisableBaseRoughnessMap() => useAlphaAsRoughness && baseSpecularColorMap != null;
    public bool HideMetallic() => channelMode == ChannelMode.Specular;
    public bool DisableMetallic() => metallicMap != null;
    public bool HideBaseSpecularColor() => channelMode == ChannelMode.Metallic;
    public bool DisableBaseSpecularColor() => baseSpecularColorMap != null;
    public bool EnableBaseSpecularColorMapTilingFrequency() => channelMode == ChannelMode.Metallic && metallicMap != null || channelMode == ChannelMode.Specular && baseSpecularColorMap != null || baseRoughnessMap != null;
    public bool EnableBaseDiffuseColorMapTilingFrequency() => channelMode == ChannelMode.Metallic && baseColorMap || channelMode == ChannelMode.Specular && baseDiffuseColorMap != null || emissionColorMap != null;

    public bool DisableBaseColor() => baseColorMap != null;
    public bool DisableDiffuseColor() => baseDiffuseColorMap != null;
    public bool DisableEmissionColor() => relativeEmissionStrength == 0 && emissionColorMap != null;
    public bool DisableRelativeEmissionStrength() => emissionColor.r == 0 && emissionColor.g == 0 && emissionColor.b == 0;
    public bool DisableEmissionColorMap() => relativeEmissionStrength == 0;

    //geometry
    [Header("Geometry")]
    [DisableIf("DisableMask")]
    public Texture2D baseMask;
    public Texture2D normalMap;
    public float relativeNormalMappingStrength;
    public Texture2D displacementMap;
    [DisableIf("DisableDisplacementStrength")]
    public float relativeDisplacementStrength;
    [EnableIf("EnableNormalMapTilingFrequency")]
    public Vector2 normalMapTilingFrequency;

    //clear coat
    [Header("Clear Coat")]
    public bool clearCoat;
    [ShowIf("clearCoat")]
    [Range(0, 1)]
    public float clearCoatWeight;
    [ShowIf("clearCoat")]
    [Range(0, 1)]
    public float clearCoatRoughness;
    [ShowIf("clearCoat")]
    [Range(1, 4)]
    public float clearCoatRefractiveIndex;
    [ShowIf("clearCoat")]
    public Color clearCoatTint;

    //sheen
    [Header("Sheen")]
    public bool sheen;
    [ShowIf("sheen")]
    [Range(0, 1)]
    public float sheenWeight;
    [ShowIf("sheen")]
    [Range(0, 1)]
    public float sheenRoughness;
    [ShowIf("sheen")]
    public Color sheenTint;

    //base surface
    [Header("Base Surface")]
    [Range(0, 1)]
    public float baseRoughness;
    [DisableIf("DisableBaseRoughnessMap")]
    public Texture2D baseRoughnessMap;
    public ChannelMode channelMode;
    [HideIf("HideMetallic")]
    [DisableIf("DisableMetallic")]
    [Range(0, 1)]
    public float metallic;
    [HideIf("HideMetallic")]
    public Texture2D metallicMap;
    [HideIf("HideMetallic")]
    [Range(1, 4)]
    public float baseDielectricRefractiveIndex;
    [HideIf("HideBaseSpecularColor")]
    [DisableIf("DisableBaseSpecularColor")]
    public Color baseSpecularColor;
    [HideIf("HideBaseSpecularColor")]
    public Texture2D baseSpecularColorMap;
    [HideIf("HideBaseSpecularColor")]
    public bool useAlphaAsRoughness;
    [EnableIf("EnableBaseSpecularColorMapTilingFrequency")]
    public Vector2 baseSpecularColorMapTilingFrequency;

    //base substrate volume
    [Header("Base Substrate Volume")]
    [DisableIf("DisableBaseColor")]
    [HideIf("HideMetallic")]
    public Color baseColor;
    [HideIf("HideMetallic")]
    public Texture2D baseColorMap;
    [Header("Base Substrate Volume")]
    [ShowIf("HideMetallic")]
    [DisableIf("DisableDiffuseColor")]
    public Color baseDiffuseColor;
    [ShowIf("HideMetallic")]
    public Texture2D baseDiffuseColorMap;
    public bool useAlphaAsMask;
    public bool thinVolume;
    [ShowIf("thinVolume")]
    [Range(0, 1)]
    public float tranmissionWeight;
    [ShowIf("thinVolume")]
    [Range(0, 1)]
    public float diffuseTranmissionWeight;
    public bool isTransparent;
    public bool isEmissive;
    [ShowIf("isEmissive")]
    [DisableIf("DisableEmissionColor")]
    public Color emissionColor;
    [ShowIf("isEmissive")]
    [DisableIf("DisableRelativeEmissionStrength")]
    public float relativeEmissionStrength;
    [ShowIf("isEmissive")]
    [DisableIf("DisableEmissionColorMap")]
    public Texture2D emissionColorMap;
    [EnableIf("EnableBaseDiffuseColorMapTilingFrequency")]
    public Vector2 baseDiffuseColorMapTilingFrequency;
}