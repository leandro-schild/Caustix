using UnityEditor;
using UnityEngine;

public class ImageEffectManager : MonoBehaviour
{
    //objects
    public Shader fireFlyFilter;
    public Shader aTrousWaveletFilter;
    public Shader bloom;
    public Shader toneMapping;
    public Shader chromaticAberration;
    public Shader vignette;
    public Shader simpleOperations;
    public Shader temporalFilter;
    private MainSettings settings;
    public RenderManager renderManager;
    public ImageEffectEditor imageEffectEditor;
    public ImageManager imageManager;
    [HideInInspector]
    public RenderTexture finalRender;
    private RenderTexture previousDepthTexture;
    private RenderTexture previousDiffuseRadianceTexture;
    private RenderTexture previousSpecularRadianceTexture;
    private Matrix4x4 previousProjectionMatrix;
    private Matrix4x4 previousWorldToCameraMatrix;

    [HideInInspector]
    public Material fireFlyFilterMaterial;
    private Material aTrousWaveletFilterMaterial;
    private Material bloomMaterial;
    private Material toneMappingMaterial;
    private Material chromaticAberrationMaterial;
    private Material vignetteMaterial;
    private Material simpleOperationsMaterial;
    private Material temporalFilterMaterial;

    //custom methods
    public void UpdateRenderTextures()
    {
        //update final render
        if (finalRender == null || finalRender.width != renderManager.screenResolution.x || finalRender.height != renderManager.screenResolution.y)
        {
            if (finalRender != null) finalRender.Release();

            finalRender = new RenderTexture(renderManager.screenResolution.x, renderManager.screenResolution.y, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            finalRender.enableRandomWrite = true;
            finalRender.Create();
        }

        //update previous depth texture
        if (previousDepthTexture == null || previousDepthTexture.width != renderManager.screenResolution.x || previousDepthTexture.height != renderManager.screenResolution.y)
        {
            if (previousDepthTexture != null) previousDepthTexture.Release();

            previousDepthTexture = new RenderTexture(renderManager.screenResolution.x, renderManager.screenResolution.y, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            previousDepthTexture.enableRandomWrite = true;
            previousDepthTexture.Create();
        }

        //update previous previous diffuse radiance texture
        if (previousDiffuseRadianceTexture == null || previousDiffuseRadianceTexture.width != renderManager.screenResolution.x || previousDiffuseRadianceTexture.height != renderManager.screenResolution.y)
        {
            if (previousDiffuseRadianceTexture != null) previousDiffuseRadianceTexture.Release();

            previousDiffuseRadianceTexture = new RenderTexture(renderManager.screenResolution.x, renderManager.screenResolution.y, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            previousDiffuseRadianceTexture.enableRandomWrite = true;
            previousDiffuseRadianceTexture.Create();
        }

        //update previous previous specular radiance texture
        if (previousSpecularRadianceTexture == null || previousDiffuseRadianceTexture.width != renderManager.screenResolution.x || previousSpecularRadianceTexture.height != renderManager.screenResolution.y)
        {
            if (previousSpecularRadianceTexture != null) previousSpecularRadianceTexture.Release();

            previousSpecularRadianceTexture = new RenderTexture(renderManager.screenResolution.x, renderManager.screenResolution.y, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            previousSpecularRadianceTexture.enableRandomWrite = true;
            previousSpecularRadianceTexture.Create();
        }
    }
    //main loops
    private void Start()
    {
        //init materials
        fireFlyFilterMaterial = new Material(fireFlyFilter);
        aTrousWaveletFilterMaterial = new Material(aTrousWaveletFilter);
        bloomMaterial = new Material(bloom);
        toneMappingMaterial = new Material(toneMapping);
        chromaticAberrationMaterial = new Material(chromaticAberration);
        vignetteMaterial = new Material(vignette); 
        simpleOperationsMaterial = new Material(simpleOperations);
        temporalFilterMaterial = new Material(temporalFilter);

        //init render textures
        //finalRender = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
        //previousDepthTexture = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear);
        //previousDiffuseRadianceTexture = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
        //previousSpecularRadianceTexture = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);

        //init variables
        settings = renderManager.settingsManager.settings;
    }
    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        //display selected texture if it exists
        /*if (imageEffectEditor.selectedTexture != null)
        {
            Graphics.Blit(imageEffectEditor.selectedTexture, renderManager.specularRadianceTexture);
        }

        //rendering image
        if (imageManager.imagingStatus == ImagingStatus.RenderingImage)
        {
            Graphics.Blit(renderManager.specularRadianceTexture, finalRender);
            Graphics.Blit(finalRender, destination);
            return;
        }*/

        UpdateRenderTextures();

        RenderTexture currentSource = renderManager.baseColorTexture;

        if (renderManager.settingsManager.viewMode == ViewMode.PathTracing)
        {
            //temporal filter
            if (settings.temporalFilter)
            {
                //diffuse filter
                RenderTexture filteredDiffuseRadianceTexture = new RenderTexture(currentSource.width, currentSource.height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
                filteredDiffuseRadianceTexture.enableRandomWrite = true;
                filteredDiffuseRadianceTexture.Create();

                temporalFilterMaterial.SetTexture("depthTexture", renderManager.depthTexture);
                temporalFilterMaterial.SetMatrix("inverseProjectionMatrix", renderManager.inverseProjectionMatrix);
                temporalFilterMaterial.SetMatrix("cameraToWorldMatrix", renderManager.cameraToWorldMatrix);

                temporalFilterMaterial.SetTexture("previousDepthTexture", previousDepthTexture);
                temporalFilterMaterial.SetTexture("previousRadianceTexture", previousDiffuseRadianceTexture);
                temporalFilterMaterial.SetMatrix("previousProjectionMatrix", previousProjectionMatrix);
                temporalFilterMaterial.SetMatrix("previousWorldToCameraMatrix", previousWorldToCameraMatrix);

                temporalFilterMaterial.SetFloat("alpha", settings.diffuseAlpha);
                temporalFilterMaterial.SetFloat("minDepthDifference", settings.minDepthDifference);

                Graphics.Blit(renderManager.diffuseRadianceTexture, filteredDiffuseRadianceTexture, temporalFilterMaterial);

                renderManager.diffuseRadianceTexture.Release();

                renderManager.diffuseRadianceTexture = filteredDiffuseRadianceTexture;

                //specular filter
                RenderTexture filteredSpecularRadianceTexture = new RenderTexture(currentSource.width, currentSource.height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
                filteredSpecularRadianceTexture.enableRandomWrite = true;
                filteredSpecularRadianceTexture.Create();

                temporalFilterMaterial.SetTexture("previousRadianceTexture", previousSpecularRadianceTexture);

                Graphics.Blit(renderManager.specularRadianceTexture, filteredSpecularRadianceTexture, temporalFilterMaterial);

                renderManager.specularRadianceTexture.Release();

                renderManager.specularRadianceTexture = filteredSpecularRadianceTexture;
            }
        
            //a trous wavelet filter
            if (settings.spatialFilter)
            {
                //diffuse filter
                RenderTexture filteredDiffuseRadianceTexture = null;
                RenderTexture diffuseRt1 = null;
                RenderTexture specularRt1 = null;
                //firefly filter
                if (settings.fireFlyFilter && settings.spatialFilter)
                {
                    //diffuse filter
                    RenderTexture filteredDiffuseRadianceTexture2 = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
                    RenderTexture filteredSpecularRadianceTexture2 = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);

                    fireFlyFilterMaterial.SetFloat("minFireFlyLuminance", settings.minFireFlyLuminance);
                    fireFlyFilterMaterial.SetFloat("maxLuminanceDivergence", settings.maxLuminanceDivergence);

                    Graphics.Blit(renderManager.diffuseRadianceTexture, filteredDiffuseRadianceTexture2, fireFlyFilterMaterial);
                    Graphics.Blit(renderManager.specularRadianceTexture, filteredSpecularRadianceTexture2, fireFlyFilterMaterial);

                    diffuseRt1 = filteredDiffuseRadianceTexture2;
                    specularRt1 = filteredSpecularRadianceTexture2;
                }
                else
                {
                    diffuseRt1 = RenderTexture.GetTemporary(renderManager.diffuseRadianceTexture.width, renderManager.diffuseRadianceTexture.height, 0, renderManager.diffuseRadianceTexture.format, RenderTextureReadWrite.Linear);
                    Graphics.Blit(renderManager.diffuseRadianceTexture, diffuseRt1);
                    specularRt1 = RenderTexture.GetTemporary(renderManager.specularRadianceTexture.width, renderManager.specularRadianceTexture.height, 0, renderManager.specularRadianceTexture.format, RenderTextureReadWrite.Linear);
                    Graphics.Blit(renderManager.specularRadianceTexture, specularRt1);
                }
                RenderTexture diffuseRt2 = RenderTexture.GetTemporary(diffuseRt1.width, diffuseRt1.height, 0, diffuseRt1.format, RenderTextureReadWrite.Linear);
                if (settings.diffuseNumIterations != 0)
                {
                    //set parameters for diffuse a trous wavelet filter 
                    //aTrousWaveletFilterMaterial.SetInt("fireFlyFilter", (enableAdvancedSettings ? advancedSettings.fireFlyFilter : settings.fireFlyFilter) ? 1 : 0);
                    aTrousWaveletFilterMaterial.SetInt("fireFlyFilter", 0);
                    aTrousWaveletFilterMaterial.SetFloat("minFireFlyLuminance", settings.minFireFlyLuminance);
                    aTrousWaveletFilterMaterial.SetFloat("maxLuminanceDivergence", settings.maxLuminanceDivergence);

                    aTrousWaveletFilterMaterial.SetInt("diffusePixelRange", settings.diffusePixelRange);
                    aTrousWaveletFilterMaterial.SetFloat("diffuseNormalSigma", settings.diffuseNormalSigma);
                    aTrousWaveletFilterMaterial.SetFloat("diffuseDepthSigma", settings.diffuseDepthSigma);
                    aTrousWaveletFilterMaterial.SetFloat("diffuseLuminanceSigma", settings.diffuseLuminanceSigma);
                    aTrousWaveletFilterMaterial.SetFloat("diffuseFireFlyLuminanceSigma", settings.diffuseFireFlyLuminanceSigma);
                    aTrousWaveletFilterMaterial.SetFloat("diffuseRoughnessSigma", settings.diffuseRoughnessSigma);
                    aTrousWaveletFilterMaterial.SetTexture("normalTexture", renderManager.normalTexture);
                    aTrousWaveletFilterMaterial.SetTexture("depthTexture", renderManager.depthTexture);
                    aTrousWaveletFilterMaterial.SetTexture("roughnessTexture", renderManager.roughnessTexture);

                    //diffuse trous wavelet filter
                    RenderTexture diffuseReadRT = diffuseRt1;
                    RenderTexture diffuseWriteRT = diffuseRt2;

                    for (int i = 0; i < settings.diffuseNumIterations; i++)
                    {
                        int stepSize = 1 << i;
                        aTrousWaveletFilterMaterial.SetInt("stepSize", stepSize);

                        Graphics.Blit(diffuseReadRT, diffuseWriteRT, aTrousWaveletFilterMaterial, 0);

                        RenderTexture temp = diffuseReadRT;
                        diffuseReadRT = diffuseWriteRT;
                        diffuseWriteRT = temp;
                    }
                    filteredDiffuseRadianceTexture = diffuseReadRT;
                }
                else
                {
                    filteredDiffuseRadianceTexture = diffuseRt1;
                }

                //specular filter
                RenderTexture filteredSpecularRadianceTexture = null;
                RenderTexture specularRt2 = RenderTexture.GetTemporary(specularRt1.width, specularRt1.height, 0, specularRt1.format, RenderTextureReadWrite.Linear);
                if (settings.specularNumIterations != 0)
                {
                    //set parameters for specular a trous wavelet filter 
                    //aTrousWaveletFilterMaterial.SetInt("fireFlyFilter", (enableAdvancedSettings ? advancedSettings.fireFlyFilter : settings.fireFlyFilter) ? 1 : 0);
                    aTrousWaveletFilterMaterial.SetFloat("minFireFlyLuminance", settings.minFireFlyLuminance);
                    aTrousWaveletFilterMaterial.SetInt("fireFlyFilter", 0);
                    aTrousWaveletFilterMaterial.SetFloat("maxLuminanceDivergence", settings.maxLuminanceDivergence);

                    aTrousWaveletFilterMaterial.SetInt("specularPixelRange", settings.specularPixelRange);
                    aTrousWaveletFilterMaterial.SetFloat("specularNormalSigma", settings.specularNormalSigma);
                    aTrousWaveletFilterMaterial.SetFloat("specularDepthSigma", settings.specularDepthSigma);
                    aTrousWaveletFilterMaterial.SetFloat("specularLuminanceSigma", settings.specularLuminanceSigma);
                    aTrousWaveletFilterMaterial.SetFloat("specularFireFlyLuminanceSigma", settings.specularFireFlyLuminanceSigma);
                    aTrousWaveletFilterMaterial.SetFloat("specularRoughnessSigma", settings.specularRoughnessSigma);
                    aTrousWaveletFilterMaterial.SetFloat("specularBlurSigma", settings.specularBlurSigma);
                    aTrousWaveletFilterMaterial.SetTexture("normalTexture", renderManager.normalTexture);
                    aTrousWaveletFilterMaterial.SetTexture("depthTexture", renderManager.depthTexture);
                    aTrousWaveletFilterMaterial.SetTexture("roughnessTexture", renderManager.roughnessTexture);

                    //specular trous wavelet filter
                    RenderTexture specularReadRT = specularRt1;
                    RenderTexture specularWriteRT = specularRt2;

                    for (int i = 0; i < settings.specularNumIterations; i++)
                    {
                        int stepSize = 1 << i;
                        aTrousWaveletFilterMaterial.SetInt("stepSize", stepSize);

                        Graphics.Blit(specularReadRT, specularWriteRT, aTrousWaveletFilterMaterial, 1);

                        RenderTexture temp = specularReadRT;
                        specularReadRT = specularWriteRT;
                        specularWriteRT = temp;
                    }
                    filteredSpecularRadianceTexture = specularReadRT;
                }
                else
                {
                    filteredSpecularRadianceTexture = specularRt1;
                }

                //set parameters for reconstruction filter
                aTrousWaveletFilterMaterial.SetTexture("filteredDiffuseRadianceTexture", filteredDiffuseRadianceTexture);
                aTrousWaveletFilterMaterial.SetTexture("filteredSpecularRadianceTexture", filteredSpecularRadianceTexture);
                aTrousWaveletFilterMaterial.SetTexture("directRadianceTexture", renderManager.directRadianceTexture);
                aTrousWaveletFilterMaterial.SetFloat("brightness", settings.brightness);

                RenderTexture currentTarget = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);
                Graphics.Blit(currentSource, currentTarget, aTrousWaveletFilterMaterial, 2);

                if (currentSource != renderManager.baseColorTexture)
                {
                    RenderTexture.ReleaseTemporary(currentSource);
                }
                currentSource = currentTarget;

                RenderTexture.ReleaseTemporary(diffuseRt1);
                RenderTexture.ReleaseTemporary(diffuseRt2);

                RenderTexture.ReleaseTemporary(specularRt1);
                RenderTexture.ReleaseTemporary(specularRt2);
            }
            else
            {
                RenderTexture diffuseRadianceTexture = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);
                RenderTexture specularRadianceTexture = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);
                //fire fly filter
                if (settings.fireFlyFilter)
                {
                    fireFlyFilterMaterial.SetFloat("minFireFlyLuminance", settings.minFireFlyLuminance);
                    fireFlyFilterMaterial.SetFloat("maxLuminanceDivergence", settings.maxLuminanceDivergence);
                
                    Graphics.Blit(renderManager.diffuseRadianceTexture, diffuseRadianceTexture, fireFlyFilterMaterial);
                    Graphics.Blit(renderManager.specularRadianceTexture, specularRadianceTexture, fireFlyFilterMaterial);
                }
                else
                {
                    Graphics.Blit(renderManager.diffuseRadianceTexture, diffuseRadianceTexture);
                    Graphics.Blit(renderManager.specularRadianceTexture, specularRadianceTexture);
                }
                //set parameters for reconstruction filter
                aTrousWaveletFilterMaterial.SetTexture("filteredDiffuseRadianceTexture", diffuseRadianceTexture);
                aTrousWaveletFilterMaterial.SetTexture("filteredSpecularRadianceTexture", specularRadianceTexture);
                aTrousWaveletFilterMaterial.SetTexture("directRadianceTexture", renderManager.directRadianceTexture);
                aTrousWaveletFilterMaterial.SetFloat("brightness", settings.brightness);

                RenderTexture currentTarget = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);
                Graphics.Blit(currentSource, currentTarget, aTrousWaveletFilterMaterial, 2);

                if (currentSource != renderManager.baseColorTexture)
                {
                    RenderTexture.ReleaseTemporary(currentSource);
                }
                currentSource = currentTarget;

                RenderTexture.ReleaseTemporary(diffuseRadianceTexture);
                RenderTexture.ReleaseTemporary(specularRadianceTexture);
            }

            //bloom1
            if (settings.bloom1 || settings.grayScaleFilter)
            {
                //bright pass
                RenderTexture filteredTexture = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);

                bloomMaterial.SetFloat("bloomThreshold", settings.bloomThreshold1);
                bloomMaterial.SetFloat("bloomThresholdSoftness", settings.bloomThresholdSoftness1);

                Graphics.Blit(currentSource, filteredTexture, bloomMaterial, 0);

                //bloom y
                RenderTexture bloomYTexture = RenderTexture.GetTemporary(filteredTexture.width, filteredTexture.height, 0, filteredTexture.format, RenderTextureReadWrite.Linear);

                RenderTexture readRT = filteredTexture;
                RenderTexture writeRT = bloomYTexture;

                for (int i = 0; i < settings.numBloomIterations1; i++)
                {
                    int bloomSize = 1 << i;
                    bloomMaterial.SetFloat("bloomSize", bloomSize);

                    Graphics.Blit(readRT, writeRT, bloomMaterial, 1);

                    RenderTexture temp = readRT;
                    readRT = writeRT;
                    writeRT = temp;
                }

                RenderTexture.ReleaseTemporary(writeRT); //filtered texture

                //bloom x
                bloomMaterial.SetTexture("_BloomYTex", readRT); 

                RenderTexture bloomXTexture = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);

                writeRT = bloomXTexture;

                for (int i = 0; i < settings.numBloomIterations1; i++)
                {
                    int bloomSize = 1 << i;
                    bloomMaterial.SetFloat("bloomSize", bloomSize);

                    Graphics.Blit(readRT, writeRT, bloomMaterial, 2);

                    RenderTexture temp = readRT;
                    readRT = writeRT;
                    writeRT = temp;
                }

                RenderTexture.ReleaseTemporary(writeRT); //bloom y texture

                //add blured color to normal color
                bloomMaterial.SetFloat("bloomIntensity", settings.bloomIntensity1);
                bloomMaterial.SetTexture("_BloomXTex", readRT);
                bloomMaterial.SetInt("grayScaleFilter", settings.grayScaleFilter ? 1 : 0);

                RenderTexture currentTarget = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);
                Graphics.Blit(currentSource, currentTarget, bloomMaterial, 3);

                RenderTexture.ReleaseTemporary(readRT); //bloom x texture

                if (currentSource != renderManager.baseColorTexture)
                {
                    RenderTexture.ReleaseTemporary(currentSource);
                }
                currentSource = currentTarget;
            }

            //bloom2
            if (settings.bloom2)
            {
                //bright pass
                RenderTexture filteredTexture = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);

                bloomMaterial.SetFloat("bloomThreshold", settings.bloomThreshold2);
                bloomMaterial.SetFloat("bloomThresholdSoftness", settings.bloomThresholdSoftness2);

                Graphics.Blit(currentSource, filteredTexture, bloomMaterial, 0);

                //bloom y
                RenderTexture bloomYTexture = RenderTexture.GetTemporary(filteredTexture.width, filteredTexture.height, 0, filteredTexture.format, RenderTextureReadWrite.Linear);

                RenderTexture readRT = filteredTexture;
                RenderTexture writeRT = bloomYTexture;

                for (int i = 0; i < settings.numBloomIterations2; i++)
                {
                    int bloomSize = 1 << i;
                    bloomMaterial.SetFloat("bloomSize", bloomSize);

                    Graphics.Blit(readRT, writeRT, bloomMaterial, 1);

                    RenderTexture temp = readRT;
                    readRT = writeRT;
                    writeRT = temp;
                }

                RenderTexture.ReleaseTemporary(writeRT); //filtered texture

                //bloom x
                bloomMaterial.SetTexture("_BloomYTex", readRT);

                RenderTexture bloomXTexture = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);

                writeRT = bloomXTexture;

                for (int i = 0; i < settings.numBloomIterations2; i++)
                {
                    int bloomSize = 1 << i;
                    bloomMaterial.SetFloat("bloomSize", bloomSize);

                    Graphics.Blit(readRT, writeRT, bloomMaterial, 2);

                    RenderTexture temp = readRT;
                    readRT = writeRT;
                    writeRT = temp;
                }

                RenderTexture.ReleaseTemporary(writeRT); //bloom y texture

                //add blured color to normal color
                bloomMaterial.SetFloat("bloomIntensity", settings.bloomIntensity2);
                bloomMaterial.SetTexture("_BloomXTex", readRT);

                RenderTexture currentTarget = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);
                Graphics.Blit(currentSource, currentTarget, bloomMaterial, 3);

                RenderTexture.ReleaseTemporary(readRT); //bloom x texture
                if (currentSource != renderManager.baseColorTexture)
                {
                    RenderTexture.ReleaseTemporary(currentSource);
                }
                currentSource = currentTarget;
            }

            //tone mapping
            if (settings.toneMapping)
            {
                RenderTexture currentTarget = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);
                Graphics.Blit(currentSource, currentTarget, toneMappingMaterial);

                if (currentSource != renderManager.baseColorTexture)
                {
                    RenderTexture.ReleaseTemporary(currentSource);
                }
                currentSource = currentTarget;
            }

            //chromatic aberration
            if (settings.chromaticAberration)
            {
                chromaticAberrationMaterial.SetFloat("chromaticAberrationStrength", settings.chromaticAberrationStrength);
                chromaticAberrationMaterial.SetFloat("numChromaticAberrationSamples", settings.numChromaticAberrationSamples);

                RenderTexture currentTarget = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);
                Graphics.Blit(currentSource, currentTarget, chromaticAberrationMaterial);

                if (currentSource != renderManager.baseColorTexture)
                {
                    RenderTexture.ReleaseTemporary(currentSource);
                }
                currentSource = currentTarget;
            }

            //vignette
            if (settings.vignette)
            {
                vignetteMaterial.SetFloat("vignetteIntensity", settings.vignetteIntensity);
                vignetteMaterial.SetFloat("vignetteRadius", settings.vignetteRadius);
                vignetteMaterial.SetFloat("vignetteSoftness", settings.vignetteSoftness);

                Graphics.Blit(currentSource, finalRender, vignetteMaterial);
            }
            else
            {
                Graphics.Blit(currentSource, finalRender);
            }
        }
        else
        {
            if (renderManager.settingsManager.viewMode == ViewMode.BaseColor)
            {
                Graphics.Blit(currentSource, finalRender);
            }
            else if (renderManager.settingsManager.viewMode == ViewMode.DiffuseRadiance)
            {
                aTrousWaveletFilterMaterial.SetTexture("filteredDiffuseRadianceTexture", renderManager.diffuseRadianceTexture);
                RenderTexture zeroTexture = RenderTexture.GetTemporary(currentSource.width, currentSource.height, 0, currentSource.format, RenderTextureReadWrite.Linear);
                Graphics.Blit(Texture2D.blackTexture, zeroTexture);
                aTrousWaveletFilterMaterial.SetTexture("filteredSpecularRadianceTexture", zeroTexture);
                aTrousWaveletFilterMaterial.SetTexture("directRadianceTexture", zeroTexture);
                aTrousWaveletFilterMaterial.SetFloat("brightness", settings.brightness);
                Graphics.Blit(currentSource, finalRender, aTrousWaveletFilterMaterial, 2);
                RenderTexture.ReleaseTemporary(zeroTexture);
            }
            else if (renderManager.settingsManager.viewMode == ViewMode.SpecularRadiance)
            {
                Graphics.Blit(renderManager.specularRadianceTexture, finalRender);
            }
            else if (renderManager.settingsManager.viewMode == ViewMode.DirectRadiance || renderManager.settingsManager.viewMode == ViewMode.IntersectionTests)
            {
                Graphics.Blit(renderManager.directRadianceTexture, finalRender);
            }
            else if (renderManager.settingsManager.viewMode == ViewMode.Normal)
            {
                Graphics.Blit(renderManager.normalTexture, finalRender, simpleOperationsMaterial, 0);
            }
            else if (renderManager.settingsManager.viewMode == ViewMode.Depth)
            {
                simpleOperationsMaterial.SetFloat("exponentFactor", renderManager.settingsManager.debugFloat1);
                Graphics.Blit(renderManager.depthTexture, finalRender, simpleOperationsMaterial, 1);
            }
            else if (renderManager.settingsManager.viewMode == ViewMode.Roughness)
            {
                Graphics.Blit(renderManager.roughnessTexture, finalRender);
            }
            else if (renderManager.settingsManager.viewMode == ViewMode.Specular)
            {
                Graphics.Blit(renderManager.specularTexture, finalRender);
            }
        }

        //set previous data
        if (settings.temporalFilter)
        {
            Graphics.Blit(renderManager.depthTexture, previousDepthTexture);
            Graphics.Blit(renderManager.diffuseRadianceTexture, previousDiffuseRadianceTexture);
            Graphics.Blit(renderManager.specularRadianceTexture, previousSpecularRadianceTexture);
            previousProjectionMatrix = renderManager.inverseProjectionMatrix.inverse;
            previousWorldToCameraMatrix = renderManager.cameraToWorldMatrix.inverse;
        }

        if (currentSource != renderManager.baseColorTexture)
        {
            RenderTexture.ReleaseTemporary(currentSource);
        }

        Graphics.Blit(finalRender, destination);
    }

    private async void BuildButtonClicked(Vector3[] vertices, int[] intTriangles)
    {
        await BVHBuilder.ConstructBVH(vertices, intTriangles);
    }

    private void OnDisable()
    {
        //materials
        if (fireFlyFilterMaterial != null) DestroyImmediate(fireFlyFilterMaterial);
        if (aTrousWaveletFilterMaterial != null) DestroyImmediate(aTrousWaveletFilterMaterial);
        if (bloomMaterial != null) DestroyImmediate(bloomMaterial);
        if (toneMappingMaterial != null) DestroyImmediate(toneMappingMaterial);
        if (chromaticAberrationMaterial != null) DestroyImmediate(chromaticAberrationMaterial);
        if (vignetteMaterial != null) DestroyImmediate(vignetteMaterial);
        if (simpleOperationsMaterial != null) DestroyImmediate(simpleOperationsMaterial);
        if (temporalFilterMaterial != null) DestroyImmediate(temporalFilterMaterial);

        //render textures
        if (finalRender != null) finalRender.Release();
        if (previousDepthTexture != null) previousDepthTexture.Release();
        if (previousDiffuseRadianceTexture != null) previousDiffuseRadianceTexture.Release();
        if (previousSpecularRadianceTexture != null) previousSpecularRadianceTexture.Release();
    }
}
