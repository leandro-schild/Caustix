#ifndef BSDF_INCLUDED
#define BSDF_INCLUDED

#include "Common.hlsl"

//methods
float3 BurleyDiffuseBRDF(float3 n, float3 v, float3 l, float3 h, Material material)
{
    float L_h = max(dot(l, h), 0.00001f);
    float F_D90 = 0.5 + 2 * L_h * L_h * material.baseRoughness * material.baseRoughness;
    
    float cosTheta_v = max(dot(n, v), 0.00001f);
    float cosTheta_l = max(dot(n, l), 0.00001f);
    
    return material.baseDiffuseColor * 0.31830988618f * (1 + (F_D90 - 1) * pow(1 - cosTheta_l, 5)) * (1 + (F_D90 - 1) * pow(1 - cosTheta_v, 5));
}
float V(float3 n, float3 v, float3 l)
{
    float cosThetaIn = max(abs(dot(n, v)), 0.00001f);
    float cosThetaOut = max(abs(dot(n, l)), 0.00001f);
   
    return 0.25 / (cosThetaIn + cosThetaOut - cosThetaIn * cosThetaOut);
}
float D_Charlie(float3 n, float3 h, float roughness)
{
    float cosTheta = max(dot(n, h), 0.00001f);
    
    float alpha = roughness * roughness;
    
    return (0.5 + 0.25 / alpha) * 0.31830988618f * pow(abs((1 - cosTheta * cosTheta)), 0.5 / alpha);
}
float G(float3 n, float3 x, float roughness)
{
    float cosTheta = max(abs(dot(n, x)), 0.00001f);
    
    float alpha = roughness * roughness;
    
    return 2 * cosTheta / (cosTheta + sqrt(alpha * alpha + (1 - alpha * alpha) * cosTheta * cosTheta));
}
float D_CookTorrance(float3 n, float3 h, float roughness)
{
    float cosTheta = max(dot(n, h), 0.00001f);
    
    float alpha = roughness * roughness;
    
    return alpha * alpha / (3.14159265359f * pow(cosTheta * cosTheta * (alpha * alpha - 1) + 1, 2));
}
float3 Fresnel(float3 v, float3 n, float3 specularColor)
{
    if (all(specularColor < 0.1))
    {
        float n_0 = 1;
        float sqrtTerm = sqrt(specularColor.x);
        float n_1 = (1 + sqrtTerm) / (1 - sqrtTerm);
        
        float cosThetaIn = max(abs(dot(v, n)), 0.001f);

        float cosThetaOut = sqrt(1 - pow(n_0.x / n_1.x, 2) * (1 - cosThetaIn * cosThetaIn));

        float orthogonalReflection = pow((n_0.x * cosThetaIn - n_1.x * cosThetaOut) / (n_0.x * cosThetaIn + n_1.x * cosThetaOut), 2);
        float parallelReflection = pow((n_1.x * cosThetaIn - n_0.x * cosThetaOut) / (n_1.x * cosThetaIn + n_0.x * cosThetaOut), 2);
        
        return (orthogonalReflection + parallelReflection) * 0.5;
    }
    else
    {
        float cosTheta = max(abs(dot(v, n)), 0.001);
   
        return specularColor + (1 - specularColor) * pow(saturate(1 - cosTheta), 5);
    }
    return 0;
}
float3 BSDF(float3 n, float3 v, float3 l, Material material)
{
    if (dot(n, l) > 0)
    {
        //upper hemisphere
        float3 totalBSDF = 0;
        float3 h = normalize(v + l);
 
        float3 transmission = 1;
        if (material.clearCoatWeight != 0)
        {
            float clearCoatSpecular = pow((material.clearCoatRefractiveIndex - 1) / (material.clearCoatRefractiveIndex + 1), 2);
            float3 clearCoatFresnel = Fresnel(v, h, clearCoatSpecular);
            float3 clearCoatReflectiveCookTorranceBRDF = D_CookTorrance(n, h, material.clearCoatRoughness) * G(n, l, material.clearCoatRoughness) * G(n, v, material.clearCoatRoughness) / (4 * max(abs(dot(n, l)), 0.00001f) * max(abs(dot(n, v)), 0.00001f)) * clearCoatFresnel;
            
            //refract ray through coat
            float cosThetaV = dot(v, n);
            float inverseRefractiveIndexSquared = 1.0f / (material.clearCoatRefractiveIndex * material.clearCoatRefractiveIndex);
            float cosThetaRefractedV = sqrt(max(1 - inverseRefractiveIndexSquared * (1 - cosThetaV * cosThetaV), 0));
            
            float cosThetaL = dot(l, n);
            float cosThetaRefractedL = sqrt(max(1 - inverseRefractiveIndexSquared * (1 - cosThetaL * cosThetaL), 0));
            
            //clear coat reflection contribution
            totalBSDF = clearCoatReflectiveCookTorranceBRDF * material.clearCoatWeight;
            
            float3 clearCoatAbsorption = exp(max(log(max(material.clearCoatTint, 0.001f)) * (1 / cosThetaRefractedV + 1 / cosThetaRefractedL), -10));
            
            float3 clearCoatTransmission = (1 - clearCoatFresnel) * clearCoatAbsorption;
            transmission *= lerp(1, clearCoatTransmission, material.clearCoatWeight);
        }
        if (material.sheenWeight != 0)
        {
            float3 charlieSheenBRDF = D_Charlie(n, h, material.sheenRoughness) * V(n, v, l) * material.sheenTint * material.baseDiffuseColor;
            
            //clear coat reflection contribution
            totalBSDF += charlieSheenBRDF * transmission * material.sheenWeight;
            
            float alpha = material.sheenRoughness * material.sheenRoughness;
            float grazing = pow(abs(1 - max(dot(n, v), 0.001f)), 1 / (2 * alpha + 0.5));
            float3 sheenTransmission = 1 - material.sheenTint * material.baseDiffuseColor * grazing * material.sheenWeight;
            transmission *= sheenTransmission;
        }
       
        float3 baseFresnel = Fresnel(v, h, material.baseSpecularColor);
        float3 reflectiveCookTorranceBRDF = D_CookTorrance(n, h, material.baseRoughness) * G(n, l, material.baseRoughness) * G(n, v, material.baseRoughness) / (4 * max(abs(dot(n, l)), 0.00001f) * max(abs(dot(n, v)), 0.00001f)) * baseFresnel;
  
        //base reflection contribution
        totalBSDF += reflectiveCookTorranceBRDF * transmission;
        
        transmission *= (1 - baseFresnel);
        
        if (material.thinVolume)
        {
            transmission *= (1 - material.transmissionWeight);
        }
        float3 reflectiveBurleyBRDF = BurleyDiffuseBRDF(n, v, l, h, material);
        //base diffuse contributionw
        totalBSDF += reflectiveBurleyBRDF * transmission;
        
        return totalBSDF;
    }
    else
    {
        if (!material.thinVolume)
        {
            return 0;
        }
        
        //lower hemisphere
        float3 h = normalize(v - l);
        
        float3 transmissiveCookTorranceBRDF = D_CookTorrance(n, h, material.baseRoughness) * G(n, l, material.baseRoughness) * G(n, v, material.baseRoughness) / (4 * max(abs(dot(n, l)), 0.00001f) * max(abs(dot(n, v)), 0.00001f));
        //float3 transmissiveLambertBRDF = lerp(material.baseDiffuseColor, debugVector1, material.chlorophyllWeight) / 3.14159265359f;
        float3 transmissiveLambertBRDF = clamp(exp(chlorophyllTint * log(material.baseDiffuseColor)), 0, 1) / 3.14159265359f;
        
        float3 fresnel = Fresnel(v, n, material.baseSpecularColor);
        float3 transmission = (1 - fresnel);
        
        if (material.clearCoatWeight != 0)
        {
            float clearCoatSpecular = pow((material.clearCoatRefractiveIndex - 1) / (material.clearCoatRefractiveIndex + 1), 2);
            float3 clearCoatFresnel = Fresnel(v, n, clearCoatSpecular);
     
            //refract ray through coat
            float cosThetaV = abs(dot(v, n));
            float cosThetaRefractedV = sqrt(max(1 - 1 / (material.clearCoatRefractiveIndex * material.clearCoatRefractiveIndex) * (1 - cosThetaV * cosThetaV), 0));
                    
            float3 clearCoatAbsorption = exp(max(log(max(material.clearCoatTint, 0.001f)) / cosThetaRefractedV, -50));
            
            float3 coatTransmission = (1 - clearCoatFresnel) * clearCoatAbsorption;
            transmission *= lerp(1, coatTransmission, material.clearCoatWeight);
        }
        
        return transmission * material.transmissionWeight * (transmissiveCookTorranceBRDF * (1 - material.diffuseTransmissionWeight) + transmissiveLambertBRDF * material.diffuseTransmissionWeight);
    }

    return 0;
}

#endif