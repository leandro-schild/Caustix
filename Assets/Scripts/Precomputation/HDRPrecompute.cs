using UnityEngine;
using NaughtyAttributes;
using System.IO;
using UnityEditor;

public class HDRPrecompute : MonoBehaviour
{
    public Texture2D HDRTexture;
    public Texture2D PDFTexture;
    public Texture2D marginalPDFTexture;
    public Texture2D conditionalPDFTexture;
    public Texture2D marginalCDFTexture;
    public Texture2D conditionalCDFTexture;
    public Texture2D solidAnglePDFTexture;

    [Header("Options")]
    public bool upperHemisphere;
    [Button("Computes Textures")]
    public void CreatePDFTexture()
    {
        if (PDFTexture != null)
        {
            PDFTexture = null;
        }
        if (marginalPDFTexture != null)
        {
            marginalPDFTexture = null;
        }
        if (conditionalPDFTexture != null)
        {
            conditionalPDFTexture = null;
        }
        if (marginalCDFTexture != null)
        {
            marginalCDFTexture = null;
        }
        if (marginalCDFTexture != null)
        {
            marginalCDFTexture = null;
        }
        if (solidAnglePDFTexture != null)
        {
            solidAnglePDFTexture = null;
        }

        int height = (int)(HDRTexture.height);

        int numPixels = HDRTexture.width * height;
        //get total luminance
        float totalProbability = GetTotalProbability(height);

        //init PDF texture
        PDFTexture = new Texture2D(HDRTexture.width, height, TextureFormat.RFloat, 0, true);

        //set PDF texture
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < HDRTexture.width; x++)
            {
                Color pixelColor;
                if (upperHemisphere && y <= HDRTexture.height * 0.5 - 1)
                {
                    //lower hemisphere
                    pixelColor = Color.black;
                }
                else
                {
                    pixelColor = HDRTexture.GetPixel(x, y);
                }
                float luminance = Vector3.Dot(new Vector3(pixelColor.r, pixelColor.g, pixelColor.b), new Vector3(0.2126f, 0.7152f, 0.0722f));

                float v = ((float)y + 0.5f) / (float)height;
                float theta = v * Mathf.PI;

                float probability = luminance * Mathf.Sin(theta) / totalProbability;

                PDFTexture.SetPixel(x, y, new Color(probability, 0, 0, 1));
            }
        }
        PDFTexture.Apply();

        //init marginal PDF texture
        marginalPDFTexture = new Texture2D(height, 1, TextureFormat.RFloat, 0, true);

        //set marginal PDF texture
        for (int y = 0; y < height; y++)
        {
            float rowProbabilitySum = 0;

            for (int x = 0; x < HDRTexture.width; x++)
            {
                rowProbabilitySum += PDFTexture.GetPixel(x, y).r;
            }
            marginalPDFTexture.SetPixel(y, 0, new Color(rowProbabilitySum, 0, 0, 1));
        }
        marginalPDFTexture.Apply();

        //init conditional PDF texture
        conditionalPDFTexture = new Texture2D(HDRTexture.width, height, TextureFormat.RFloat, 0, true);

        //set conditional PDF texture
        for (int y = 0; y < height; y++)
        {
            float rowTotalProbability = marginalPDFTexture.GetPixel(y, 0).r;

            for (int x = 0; x < HDRTexture.width; x++)
            {
                float probability = PDFTexture.GetPixel(x, y).r / rowTotalProbability;

                conditionalPDFTexture.SetPixel(x, y, new Color(probability, 0, 0, 1));
            }
        }
        conditionalPDFTexture.Apply();

        //init marginal CDF texture
        marginalCDFTexture = new Texture2D(height, 1, TextureFormat.RFloat, 0, true);

        //set marginal CDF texture
        float marginalPDFSum = 0;
        for (int y = 0; y < height; y++)
        {
            marginalPDFSum += marginalPDFTexture.GetPixel(y, 0).r;

            marginalCDFTexture.SetPixel(y, 0, new Color(marginalPDFSum, 0, 0, 1));
        }
        marginalCDFTexture.Apply();

        //init conditional CDF texture
        conditionalCDFTexture = new Texture2D(HDRTexture.width, height, TextureFormat.RFloat, 0, true);

        //set conditonal CDF texture
        for (int y = 0; y < height; y++)
        {
            float rowConditionalPDFSum = 0;

            for (int x = 0; x < HDRTexture.width; x++)
            {
                rowConditionalPDFSum += conditionalPDFTexture.GetPixel(x, y).r;

                conditionalCDFTexture.SetPixel(x, y, new Color(rowConditionalPDFSum, 0, 0, 1));
            }
            //Debug.Log(rowConditionalPDFSum);
        }
        conditionalCDFTexture.Apply();

        //init solid angle PDF texture
        solidAnglePDFTexture = new Texture2D(HDRTexture.width, height, TextureFormat.RFloat, 0, true);

        //set solid angle PDF texture
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < HDRTexture.width; x++)
            {
                float probability = PDFTexture.GetPixel(x, y).r;

                float v = ((float)y + 0.5f) / (float)height;
                float theta = v * Mathf.PI;

                float solidAngle = Mathf.Sin(theta) * 2 * Mathf.PI * Mathf.PI / numPixels;

                float solidAngleProbability = probability / solidAngle;

                solidAnglePDFTexture.SetPixel(x, y, new Color(solidAngleProbability, 0, 0, 1));
            }
        }
        solidAnglePDFTexture.Apply();
    }
    public float GetTotalProbability(int height)
    {
        float totalProbability = 0;

        //loop through pixels
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < HDRTexture.width; x++)
            {
                Color pixelColor;
                if (upperHemisphere && y <= HDRTexture.height * 0.5 - 1)
                {
                    //lower hemisphere
                    pixelColor = Color.black;
                }
                else
                {
                    pixelColor = HDRTexture.GetPixel(x, y);
                }
                float luminance = Vector3.Dot(new Vector3(pixelColor.r, pixelColor.g, pixelColor.b), new Vector3(0.2126f, 0.7152f, 0.0722f));

                float v = ((float)y + 0.5f) / (float)height;
                float theta = v * Mathf.PI;

                totalProbability += luminance * Mathf.Sin(theta);
            }
        }
        return totalProbability;
    }

    [Button("Save Textures")]
    public void SaveTextures()
    {
        string folderPath = $"Assets/Precomputing/Precomputed HDR Textures/{HDRTexture.name}";

        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        //save marginalCDFTexture
        string marginalCDFTexturePath = $"{folderPath}/marginalCDFTexture.asset";
        AssetDatabase.DeleteAsset(marginalCDFTexturePath);
        AssetDatabase.CreateAsset(marginalCDFTexture, marginalCDFTexturePath);

        //save conditionalCDF texture
        string conditionalCDFTexturePath = $"{folderPath}/conditionalCDFTexture.asset";
        AssetDatabase.DeleteAsset(conditionalCDFTexturePath);
        AssetDatabase.CreateAsset(conditionalCDFTexture, conditionalCDFTexturePath);

        //save solid angle PDF texture
        string solidAnglePDFTexturePath = $"{folderPath}/solidAnglePDFTexture.asset";
        AssetDatabase.DeleteAsset(solidAnglePDFTexturePath);
        AssetDatabase.CreateAsset(solidAnglePDFTexture, solidAnglePDFTexturePath);

        AssetDatabase.SaveAssets();
    }
    [Button("Check accuracy")]
    public void CheckAccuracy()
    {
        /*Debug.Log(marginalCDFTexture.GetPixel(0, HDRTexture.height - 1).r);

        for (int y = 0; y <  HDRTexture.height; y++)
        {
            Debug.Log(conditionalCDFTexture.GetPixel(HDRTexture.width - 1, y).r);
        }*/
        int height = (int)(HDRTexture.height);
        float solidAngleIntegral = 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < HDRTexture.width; x++)
            {
                float v = ((float)y + 0.5f) / (float)height;
                float theta = v * Mathf.PI;

                float solidAngle = Mathf.Sin(theta) * 2 * Mathf.PI * Mathf.PI / (HDRTexture.width * HDRTexture.height);

                solidAngleIntegral += solidAnglePDFTexture.GetPixel(x, y).r * solidAngle;
            }
        }
        Debug.Log(solidAngleIntegral);
    }
}
