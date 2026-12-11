Shader "Hidden/ChannelPacking"
{
    Properties
    {
        mask ("Texture", 2D) = "white" {}
        baseColorMap ("Texture", 2D) = "white" {}
        baseDiffuseMap ("Texture", 2D) = "white" {}
        metallicMap ("Texture", 2D) = "white" {}
        baseSpecularColorMap ("Texture", 2D) = "white" {}
        roughnessMap ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        // No culling or depth
        Cull Off ZWrite Off ZTest Always
        Blend Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBaseDiffuseColorMap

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

            sampler2D colorMap;
            sampler2D metallicMap;
            sampler2D diffuseColorMap;
            sampler2D mask;

            int channelMode;
            int hasDiffuseColorMap;
            int hasMetallicMap;
            float metallic;
            int hasMask;
            int useAlphaAsMask;

            fixed4 fragBaseDiffuseColorMap (v2f i) : SV_Target
            {
                float4 diffuseColorMapValue = float4(0, 0, 0, 1);

                 //get diffuse color
                if (hasDiffuseColorMap)
                {
                    if (channelMode == 0)
                    {
                        //metallic setup
                        float3 colorMapValue =  tex2D(colorMap, i.uv).rgb;
                        float metalAttenuationFactor = 1;
                        if (hasMetallicMap == 1)
                        {
                            diffuseColorMapValue.rgb = 1 - tex2D(metallicMap, i.uv).rgb;
                        }
                        else
                        {
                            metalAttenuationFactor = 1 - metallic;
                        }
                        diffuseColorMapValue.rgb = colorMapValue * metalAttenuationFactor;
                    }
                    else
                    {
                        //specular setup
                        diffuseColorMapValue.rgb = tex2D(diffuseColorMap, i.uv).rgb;
                    }
                }
                //get mask
                if (hasMask)
                {
                    if (useAlphaAsMask)
                    {
                        if (channelMode == 0)
                        {
                            diffuseColorMapValue.a = tex2D(colorMap, i.uv).a;
                        }
                        else
                        {
                            diffuseColorMapValue.a = tex2D(diffuseColorMap, i.uv).a;
                        }
                    }
                    else
                    {
                        diffuseColorMapValue.a = tex2D(mask, i.uv).r;
                    }
                }

                return diffuseColorMapValue;
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragSpecularColorMap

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
            sampler2D metallicMap;
            sampler2D colorMap;
            sampler2D specularColorMap;
            sampler2D roughnessMap;
            
            int channelMode;
            int hasSpecularColorMap;
            int hasRoughnessMap;
            int useAlphaAsRoughness;
            float dielectricSpecularColor;

            fixed4 fragSpecularColorMap (v2f i) : SV_Target
            {
                float4 specularColorMapValue = float4(0, 0, 0, 1);

                //specular color
                if (hasSpecularColorMap)
                {
                    if (channelMode == 0)
                    {
                        //metallic setup
                        specularColorMapValue.xyz = lerp(dielectricSpecularColor, tex2D(colorMap, i.uv).xyz, tex2D(metallicMap, i.uv).x);
                    } 
                    else
                    {
                        //specular setup
                        specularColorMapValue.xyz = tex2D(specularColorMap, i.uv).xyz;
                    }

                }
                //roughness
                if (hasRoughnessMap)
                {
                    if (useAlphaAsRoughness)
                    {
                        specularColorMapValue.a = tex2D(specularColorMap, i.uv).a;
                    } 
                    else
                    {
                        specularColorMapValue.a = tex2D(roughnessMap, i.uv).x;
                    }
                }
                return specularColorMapValue;
            }
            ENDCG
        }
    }
}
