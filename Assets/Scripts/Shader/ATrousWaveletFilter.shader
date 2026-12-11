Shader "Hidden/NewImageEffectShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        // No culling or depth
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment DiffuseATrousWaveletFilter

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }
            //declarations
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            sampler2D depthTexture;
            sampler2D normalTexture;
            sampler2D roughnessTexture;

            int fireFlyFilter;
            float minFireFlyLuminance;
            float maxLuminanceDivergence;

            int stepSize;
            int diffusePixelRange;
            float diffuseNormalSigma;
            float diffuseDepthSigma;
            float diffuseLuminanceSigma;
            float diffuseFireFlyLuminanceSigma;
            float diffuseRoughnessSigma;

            static const float kernel1D[5] = {0.0625, 0.25, 0.375, 0.25, 0.0625};
 
            //methods
            float GetLuminance(float3 color)
            {
                return dot(color, float3(0.2126, 0.7152, 0.0722));
            }

            fixed4 DiffuseATrousWaveletFilter (v2f i) : SV_Target
            {
                float2 uv = i.uv;

                //get center values
                float4 centerColor = tex2D(_MainTex, uv);
                if (any(isinf(centerColor)))
                {
                    centerColor = float4(0.3, 0.3, 0.3, 1);
                }
                float3 centerNormal = tex2D(normalTexture, uv).rgb;

                float centerDepth = tex2D(depthTexture, uv).r;
                float centerLuminance = GetLuminance(centerColor.rgb);
                float centerRoughness = tex2D(roughnessTexture, uv).r;

                //check if firefly
                bool isFireFly = false;
                if (fireFlyFilter == 1 && centerLuminance >= minFireFlyLuminance)
                {
                    float3 rightColor = tex2D(_MainTex, i.uv + _MainTex_TexelSize.x).rgb;
                    float3 leftColor = tex2D(_MainTex, i.uv - _MainTex_TexelSize.x).rgb;
                    float3 topColor = tex2D(_MainTex, i.uv + _MainTex_TexelSize.y).rgb;
                    float3 bottomColor = tex2D(_MainTex, i.uv - _MainTex_TexelSize.y).rgb;

                    float rightLuminance = GetLuminance(rightColor);
                    float leftLuminance = GetLuminance(leftColor);
                    float topLuminance = GetLuminance(topColor);
                    float bottomLuminance = GetLuminance(bottomColor);

                    float xLuminanceDifference = abs(rightLuminance - leftLuminance);;
                    float yLuminanceDifference = abs(topLuminance - bottomLuminance);

                    float luminanceDivergence = xLuminanceDifference + yLuminanceDifference;

                    if (luminanceDivergence < maxLuminanceDivergence)
                    {
                        isFireFly = true;
                    }
                }

                //iterate over samples
                float4 sumColor = float4(0, 0, 0, 0);
                float sumWeight = 0;

                float2 texelSize = _MainTex_TexelSize.xy * stepSize;

                for (int x = -diffusePixelRange; x <= diffusePixelRange; x++)
                {
                    for (int y = -diffusePixelRange; y <= diffusePixelRange; y++)
                    {
                        //calculate sample uv
                        float2 offset = float2(x, y) * texelSize;
                        float2 sampleUV = uv + offset;

                        //get sample values
                        float4 sampleColor = tex2D(_MainTex, sampleUV);
                        float3 sampleNormal = tex2D(normalTexture, sampleUV).rgb;
                        float sampleDepth = tex2D(depthTexture, sampleUV).r;
                        float sampleLuminance = GetLuminance(sampleColor.rgb);
                        float sampleRoughness = tex2D(roughnessTexture, sampleUV);

                        //kernel weight
                        float kernelWeight = kernel1D[x + 2] * kernel1D[y + 2];

                        //normal weight
                        float normalCos = max(0, dot(centerNormal, sampleNormal));
                        float normalWeight = pow(normalCos, diffuseNormalSigma);

                        //depth weight
                        float depthDifference = abs(centerDepth - sampleDepth);
                        float depthWeight = exp(-depthDifference / (diffuseDepthSigma + 0.0001));

                        //luminance weight
                        float luminanceWeight = 0;
                        if (isFireFly)
                        {
                            float luminanceDifference = abs(centerLuminance - sampleLuminance);
                            luminanceWeight = exp(-luminanceDifference / (diffuseFireFlyLuminanceSigma + 0.0001));
                        }
                        else
                        {
                            float luminanceDifference = abs(centerLuminance - sampleLuminance);
                            luminanceWeight = exp(-luminanceDifference / (diffuseLuminanceSigma + 0.0001));
                        }

                        //roughness weight
                        float roughnessDifference = abs(centerRoughness - sampleRoughness);
                        float roughnessWeight = exp(-roughnessDifference / (diffuseRoughnessSigma + 0.0001));

                        //total weight
                        float weight = kernelWeight * normalWeight * depthWeight * luminanceWeight * roughnessWeight;

                        sumColor += sampleColor * weight;
                        sumWeight += weight;
                    }
                }
                float4 filteredDiffuseRadianceColor = sumColor / max(sumWeight, 0.00001);

                return filteredDiffuseRadianceColor;
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment   SpecularATrousWaveletFilter

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }
            //declarations
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            sampler2D depthTexture;
            sampler2D normalTexture;
            sampler2D roughnessTexture;

            int fireFlyFilter;
            float minFireFlyLuminance;
            float maxLuminanceDivergence;

            int stepSize;
            int specularPixelRange;
            float specularNormalSigma;
            float specularDepthSigma;
            float specularLuminanceSigma;
            float specularFireFlyLuminanceSigma;
            float specularRoughnessSigma;
            float specularBlurSigma;

            static const float kernel1D[5] = {0.0625, 0.25, 0.375, 0.25, 0.0625};
 
            //methods
            float GetLuminance(float3 color)
            {
                return dot(color, float3(0.2126, 0.7152, 0.0722));
            }

            fixed4 SpecularATrousWaveletFilter (v2f i) : SV_Target
            {
                float2 uv = i.uv;

                //get center values
                float4 centerColor = tex2D(_MainTex, uv);
                float3 centerNormal = tex2D(normalTexture, uv).rgb;

                float centerDepth = tex2D(depthTexture, uv).r;
                float centerLuminance = GetLuminance(centerColor.rgb);
                float centerRoughness = tex2D(roughnessTexture, uv).r;

                //check if firefly
                bool isFireFly = false;
                if (fireFlyFilter == 1 && centerLuminance >= minFireFlyLuminance)
                {
                    float3 rightColor = tex2D(_MainTex, i.uv + float2(_MainTex_TexelSize.x, 0)).rgb;
                    float3 leftColor = tex2D(_MainTex, i.uv - float2(_MainTex_TexelSize.x, 0)).rgb;
                    float3 topColor = tex2D(_MainTex, i.uv + float2(0, _MainTex_TexelSize.y)).rgb;
                    float3 bottomColor = tex2D(_MainTex, i.uv - float2(0, _MainTex_TexelSize.y)).rgb;

                    float rightLuminance = GetLuminance(rightColor);
                    float leftLuminance = GetLuminance(leftColor);
                    float topLuminance = GetLuminance(topColor);
                    float bottomLuminance = GetLuminance(bottomColor);

                    float xLuminanceDifference = abs(rightLuminance - leftLuminance);;
                    float yLuminanceDifference = abs(topLuminance - bottomLuminance);

                    float luminanceDivergence = xLuminanceDifference + yLuminanceDifference;

                    if (luminanceDivergence < maxLuminanceDivergence)
                    {
                        isFireFly = true;
                    }
                }

                //blur weight
                float blurWeight = saturate(centerRoughness * specularBlurSigma);

                //iterate over samples
                float4 sumColor = float4(0, 0, 0, 0);
                float sumWeight = 0;

                float2 texelSize = _MainTex_TexelSize.xy * stepSize;

                for (int x = -specularPixelRange; x <= specularPixelRange; x++)
                {
                    for (int y = -specularPixelRange; y <= specularPixelRange; y++)
                    {
                        //calculate sample uv
                        float2 offset = float2(x, y) * texelSize;
                        float2 sampleUV = uv + offset;

                        //get sample values
                        float4 sampleColor = tex2D(_MainTex, sampleUV);
                        float3 sampleNormal = tex2D(normalTexture, sampleUV).rgb;
                        float sampleDepth = tex2D(depthTexture, sampleUV).r;
                        float sampleLuminance = GetLuminance(sampleColor.rgb);
                        float sampleRoughness = tex2D(roughnessTexture, sampleUV).r;

                        //kernel weight
                        float kernelWeight = kernel1D[x + 2] * kernel1D[y + 2];

                        //normal weight
                        float normalCos = max(0, dot(centerNormal, sampleNormal));
                        float normalWeight = pow(normalCos, specularNormalSigma);

                        //depth weight
                        float depthDifference = abs(centerDepth - sampleDepth);
                        float depthWeight = exp(-depthDifference / (specularDepthSigma + 0.0001));

                        //luminance weight
                        float luminanceWeight = 0;
                        if (isFireFly)
                        {
                            float luminanceDifference = abs(centerLuminance - sampleLuminance);
                            luminanceWeight = exp(-luminanceDifference / (specularFireFlyLuminanceSigma + 0.0001));
                        }
                        else
                        {
                            float luminanceDifference = abs(centerLuminance - sampleLuminance);
                            luminanceWeight = exp(-luminanceDifference / (specularLuminanceSigma + 0.0001));
                        }

                        //roughness weight
                        float roughnessDifference = abs(centerRoughness - sampleRoughness);
                        float roughnessWeight = exp(-roughnessDifference / (specularRoughnessSigma + 0.0001));

   
                        if (x == 0 && y == 0)
                        {
                            kernelWeight = lerp(1, kernelWeight, blurWeight);
                        }
                        else
                        {
                            kernelWeight = lerp(0, kernelWeight, blurWeight);
                        }
                        //total weight
                        float weight = kernelWeight * normalWeight * depthWeight * luminanceWeight * roughnessWeight;

                        sumColor += sampleColor * weight;
                        sumWeight += weight;
                    }
                }  
                return sumColor / max(sumWeight, 0.00001);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment ReconstructionFilter

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }
            //declarations
            sampler2D _MainTex; // base color texture
            sampler2D filteredDiffuseRadianceTexture;
            sampler2D filteredSpecularRadianceTexture;
            sampler2D directRadianceTexture;

            float brightness;

            fixed4 ReconstructionFilter (v2f i) : SV_Target
            {
                float2 uv = i.uv;

                float3 baseColor = tex2D(_MainTex, uv).rgb;
                float3 filteredDiffuseRadianceColor = tex2D(filteredDiffuseRadianceTexture, uv).rgb;
                float3 filteredSpecularRadianceColor = tex2D(filteredSpecularRadianceTexture, uv).rgb;
                float3 directRadianceColor = tex2D(directRadianceTexture, uv).rgb;
    
                float3 totalColor = directRadianceColor + filteredSpecularRadianceColor + filteredDiffuseRadianceColor * baseColor;
                //float3 totalColor = directRadianceColor + filteredDiffuseRadianceColor * baseColor;
                //float3 totalColor = directRadianceColor + filteredSpecularRadianceColor;

                return float4(totalColor * brightness, 1);
            }
            ENDCG
        }
    }
}
