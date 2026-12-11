using UnityEngine;
using NaughtyAttributes;

public enum ViewMode
{
    PathTracing,
    BaseColor,
    DiffuseRadiance,
    SpecularRadiance,
    DirectRadiance,
    Normal,
    Depth,
    Roughness,
    Specular,
    IntersectionTests
}
[CreateAssetMenu(fileName = "MainSettings", menuName = "Simulation/MainSettings")]
public class MainSettings : ScriptableObject
{
    public bool enableDiffuseFilter => diffuseNumIterations != 0;
    public bool enableSpecularFilter => specularNumIterations != 0;
    public bool showFocusCycleTime => depthOfField && autoFocus;

    //post processing
    [Foldout("Post processing")]
    public bool accumulateFrames;
    [Foldout("Post processing")]
    public bool antiAliasing;
    [Foldout("Post processing")]
    public int numSamplesPerFrame;
    [Foldout("Post processing")]
    public int numMaxRayBounces;
    [Foldout("Post processing")]
    public float minSurvivalProbability;

    //scene
    [Foldout("Scene")]
    public bool updateObjects;
    [Foldout("Scene")]
    [ShowIf("updateObjects")]
    public float cycleTime;
    [Foldout("Scene")]
    public bool ground;
    [Foldout("Scene")]
    public bool fog;
    [Foldout("Scene")]
    [ShowIf("fog")]
    public Vector3 fogExtinction;
    [Foldout("Scene")]
    [ShowIf("fog")]
    public Vector3 fogInScattering;
    [Foldout("Scene")]
    [ShowIf("fog")]
    public float fogAnisotropy;

    //materials
    [Foldout("Materials")]
    public bool updateMaterials;
    [Foldout("Materials")]
    public bool normalMapping;
    [Foldout("Materials")]
    [ShowIf("normalMapping")]
    public float normalMappingStrength;
    [Foldout("Materials")]
    public bool clearCoats;
    [Foldout("Materials")]
    public bool sheen;
    [Foldout("Materials")]
    public bool transparentMedia;
    [Foldout("Materials")]
    [ShowIf("transparentMedia")]
    public int numMaxTransparentRayBounces;
    [Foldout("Materials")]
    public bool thinSurfaces;
    [Foldout("Materials")]
    [ShowIf("thinSurfaces")]
    public Vector3 chlorophyllTint;
    [Foldout("Materials")]
    public float raySurfaceOffset;
    [Foldout("Materials")]
    public bool lightTreeMIS;
    [Foldout("Materials")]
    public ResolutionId maxNormalMapResolution;
    [Foldout("Materials")]
    public ResolutionId maxDisplacementMapResolution;
    [Foldout("Materials")]
    public ResolutionId maxBaseSpecularColorMapResolution;
    [Foldout("Materials")]
    public ResolutionId maxBaseDiffuseColorMapResolution;
    [Foldout("Materials")]
    public ResolutionId maxEmissionColorMapResolution;

    //light sources
    [Foldout("Light Sources")]
    public Texture2D skyboxTexture;
    [Foldout("Light Sources")]
    public float relativeSkyboxIntensity;
    [Foldout("Light Sources")]
    public float skyboxRotation;
    [Foldout("Light Sources")]
    public bool skyboxRays;
    [Foldout("Light Sources")]
    public float relativeLightSourceEmission;
    [Foldout("Light Sources")]
    public bool lightRays;

    //denoising filter
    [Foldout("Denoising")]
    public bool fireFlyFilter;
    [Foldout("Denoising")]
    [ShowIf("fireFlyFilter")]
    public float minFireFlyLuminance;
    [Foldout("Denoising")]
    [ShowIf("fireFlyFilter")]
    public float maxLuminanceDivergence;
    [Foldout("Denoising")]
    public bool temporalFilter;
    [Foldout("Denoising")]
    [ShowIf("temporalFilter")]
    public float minDepthDifference;
    [Foldout("Denoising")]
    [ShowIf("temporalFilter")]
    public float diffuseAlpha;
    [Foldout("Denoising")]
    [ShowIf("temporalFilter")]
    public float specularAlpha;
    [Foldout("Denoising")]
    public bool spatialFilter;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [Range(0, 10)]
    public int diffuseNumIterations;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableDiffuseFilter")]
    [Range(1, 3)]
    public int diffusePixelRange;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableDiffuseFilter")]
    public float diffuseNormalSigma;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableDiffuseFilter")]
    public float diffuseDepthSigma;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableDiffuseFilter")]
    public float diffuseLuminanceSigma;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableDiffuseFilter")]
    public float diffuseFireFlyLuminanceSigma;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableDiffuseFilter")]
    public float diffuseRoughnessSigma;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [Range(0, 10)]
    public int specularNumIterations;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableSpecularFilter")]
    [Range(1, 3)]
    public int specularPixelRange;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableSpecularFilter")]
    public float specularNormalSigma;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableSpecularFilter")]
    public float specularDepthSigma;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableSpecularFilter")]
    public float specularLuminanceSigma;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableSpecularFilter")]
    public float specularFireFlyLuminanceSigma;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableSpecularFilter")]
    public float specularRoughnessSigma;
    [Foldout("Denoising")]
    [ShowIf("spatialFilter")]
    [EnableIf("enableSpecularFilter")]
    public float specularBlurSigma;

    //light perception
    [Foldout("Light Perception")]
    public float brightness;
    [Foldout("Light Perception")]
    public bool toneMapping;
    [Foldout("Light Perception")]
    public bool bloom1;
    [Foldout("Light Perception")]
    [ShowIf("bloom1")]
    public float bloomIntensity1;
    [Foldout("Light Perception")]
    [ShowIf("bloom1")]
    public float bloomThreshold1;
    [Foldout("Light Perception")]
    [ShowIf("bloom1")]
    public float bloomThresholdSoftness1;
    [Foldout("Light Perception")]
    [ShowIf("bloom1")]
    public float numBloomIterations1;
    [Foldout("Light Perception")]
    public bool bloom2;
    [Foldout("Light Perception")]
    [ShowIf("bloom2")]
    public float bloomIntensity2;
    [Foldout("Light Perception")]
    [ShowIf("bloom2")]
    public float bloomThreshold2;
    [Foldout("Light Perception")]
    [ShowIf("bloom2")]
    public float bloomThresholdSoftness2;
    [Foldout("Light Perception")]
    [ShowIf("bloom2")]
    public float numBloomIterations2;

    //camera effects
    [Foldout("Camera Effects")]
    public bool depthOfField;
    [Foldout("Camera Effects")]
    [ShowIf("depthOfField")]
    public float focusDistance;
    [Foldout("Camera Effects")]
    [ShowIf("depthOfField")]
    public bool autoFocus;
    [Foldout("Camera Effects")]
    [ShowIf("showFocusCycleTime")]
    public float focusCycleTime;
    [Foldout("Camera Effects")]
    [ShowIf("depthOfField")]
    public float defocusStrength;
    [Foldout("Camera Effects")]
    public bool chromaticAberration;
    [Foldout("Camera Effects")]
    [ShowIf("chromaticAberration")]
    public float chromaticAberrationStrength;
    [Foldout("Camera Effects")]
    [ShowIf("chromaticAberration")]
    public int numChromaticAberrationSamples;
    [Foldout("Camera Effects")]
    public bool vignette;
    [Foldout("Camera Effects")]
    [ShowIf("vignette")]
    public float vignetteIntensity;
    [Foldout("Camera Effects")]
    [ShowIf("vignette")]
    public float vignetteRadius;
    [Foldout("Camera Effects")]
    [ShowIf("vignette")]
    public float vignetteSoftness;
    [Foldout("Camera Effects")]
    public bool grayScaleFilter;

    //movement
    [Foldout("Movement")]
    public float movementAcceleration;
    [Foldout("Movement")]
    public float movementDamping;
    [Foldout("Movement")]
    public float minVelocityThreshold;
    [Foldout("Movement")]
    public float sprintMultiplier;
    [Foldout("Movement")]
    public float mouseSensitivity;
    [Foldout("Movement")]
    public float angularRotationDamping;
    [Foldout("Movement")]
    public float minAngularVelocityThreshold;
    [Foldout("Movement")]
    public float maxPitch;
    [Foldout("Movement")]
    public Vector3 initialPosition;
    [Foldout("Movement")]
    public Vector2 initialRotation;
}
