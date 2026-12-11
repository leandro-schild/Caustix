Shader "Hidden/Bloom"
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
            #pragma fragment BrightPass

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

            sampler2D _MainTex;

            float bloomThreshold;
            float bloomThresholdSoftness;

            float4 BrightPass (v2f i) : SV_Target
            {
                float3 color = tex2D(_MainTex, i.uv).rgb;

                //luminance
                float luminance = dot(color, float3(0.2126, 0.7152, 0.0722));

                //soft transisiton
                float knee = bloomThreshold * bloomThresholdSoftness;
                float softWeight = luminance - bloomThreshold + knee;
                softWeight = clamp(softWeight, 0, 2 * knee);
                softWeight = softWeight * softWeight / (4 * knee + 0.0001);


                float weight = max(softWeight, luminance - bloomThreshold) / max(luminance, 0.0001);

                return float4(color * weight, 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment BloomY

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

            sampler2D _MainTex;

            float4 _MainTex_TexelSize;

            float bloomSize;

            float4 BloomY (v2f i) : SV_Target
            {
                float3 bloomColor = float3(0, 0, 0);

                float2 texelSize = _MainTex_TexelSize.xy * bloomSize * 0.5;

                float weights[9] = { 0.05, 0.09, 0.12, 0.15, 0.16, 0.15, 0.12, 0.09, 0.05 };
                float offsets[9] = { -4.0, -3.0, -2.0, -1.0,  0.0,  1.0,  2.0,  3.0,  4.0 };

                float totalWeight = 0;
                for(int y = 0; y < 9; y++)
                {
                    float2 uvOffset = float2(0, offsets[y]) * texelSize;

                    float weight = pow(weights[y], 3);
                    bloomColor += tex2D(_MainTex, i.uv + uvOffset).rgb * weight;
                    totalWeight += weight;
                }

                return float4(bloomColor / (totalWeight + 0.001), 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment BloomX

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

            sampler2D _MainTex;

            float4 _MainTex_TexelSize;

            float bloomSize;

            float4 BloomX (v2f i) : SV_Target
            {
                float3 bloomColor = float3(0, 0, 0);

                float2 texelSize = _MainTex_TexelSize.xy * bloomSize * 0.5;

                float weights[9] = { 0.05, 0.09, 0.12, 0.15, 0.16, 0.15, 0.12, 0.09, 0.05 };
                float offsets[9] = { -4.0, -3.0, -2.0, -1.0,  0.0,  1.0,  2.0,  3.0,  4.0 };

                float totalWeight = 0;
                for(int x = 0; x < 9; x++)
                {
                    float2 uvOffset = float2(offsets[x], 0) * texelSize;

                    float weight = pow(weights[x], 3);
                    bloomColor += tex2D(_MainTex, i.uv + uvOffset).rgb * weight;
                    totalWeight += weight;
                }
                
                float3 finalColor = bloomColor / (totalWeight + 0.001);
                return float4(finalColor, 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment BloomCombiner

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

            sampler2D _MainTex;
            sampler2D _BloomXTex;

            float bloomIntensity;
            int grayScaleFilter;

            float4 BloomCombiner (v2f i) : SV_Target
            {
                float3 originalColor = tex2D(_MainTex, i.uv).rgb;
                float3 bloomXColor = tex2D(_BloomXTex, i.uv).rgb;

                float3 finalColor = originalColor + bloomXColor * bloomIntensity;

                //gray grayscale filter
                if (grayScaleFilter == 1)
                {
                    finalColor = float3(1.0f, 1.0f, 1.0f) * dot(finalColor, float3(0.2126f, 0.7152f, 0.0722f));
                }

                return float4(finalColor, 1);
            }
            ENDCG
        }
    }
}
