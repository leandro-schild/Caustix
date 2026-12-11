Shader "Hidden/TemporalFilter"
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
            #pragma fragment frag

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

            sampler2D depthTexture;
            sampler2D _MainTex;
            float4x4 inverseProjectionMatrix;
            float4x4 cameraToWorldMatrix;

            sampler2D previousDepthTexture;
            sampler2D previousRadianceTexture;
            float4x4 previousProjectionMatrix;
            float4x4 previousWorldToCameraMatrix;

            float4 _MainTex_TexelSize;

            float alpha;
            float minDepthDifference;

            fixed4 frag (v2f i) : SV_Target
            {
                float depth = tex2D(depthTexture, i.uv);

                float2 ndcPosition = i.uv * 2 - 1;
                float4 clipSpacePosition = float4(ndcPosition, 1, 1);
                float4 viewDirection = mul(inverseProjectionMatrix, clipSpacePosition);
                viewDirection.xyz /= viewDirection.w;
                float3 cameraPosition = viewDirection.xyz * depth;
                float3 worldPosition = mul(cameraToWorldMatrix, float4(cameraPosition, 1)).xyz;

                //transform current world position to previous uv
                float3 previousCameraPosition = mul(previousWorldToCameraMatrix, float4(worldPosition, 1)).xyz;
                float4 previousClipSpacePosition = mul(previousProjectionMatrix, float4(previousCameraPosition.xyz, 1));
                float2 previousNdcPosition = previousClipSpacePosition.xy / previousClipSpacePosition.w;
                float2 previousUV = previousNdcPosition * 0.5 + 0.5;

                float3 currentRadiance = tex2D(_MainTex, i.uv).xyz;

                //offscreen
                bool isOffscreen = previousUV.x < 0.0 || previousUV.x > 1.0 || previousUV.y < 0.0 || previousUV.y > 1.0;
                if (isOffscreen)
                {
                    return float4(currentRadiance, 1);
                }
                //occlusion
                float previousDepth = tex2D(previousDepthTexture, previousUV);
                float depthDifference = abs(previousDepth - depth);
                if (depthDifference > minDepthDifference)
                {
                    return float4(currentRadiance, 1);
                }

                float3 previousRadiance = tex2D(previousRadianceTexture, previousUV).xyz;
                // 3x3 Nachbarschaft im aktuellen Bild abtasten, um Min/Max-Farbwerte zu finden
                float3 minColor = currentRadiance;
                float3 maxColor = currentRadiance;
                
                // Einfache 3x3 Schleife um den aktuellen UV-Offset herum
                float2 texelSize = 1.0 / _ScreenParams.xy; // Musst du als Parameter übergeben oder berechnen
                
                [unroll]
                for (int x = -3; x <= 3; x++)
                {
                    [unroll]
                    for (int y = -3; y <= 3; y++)
                    {
                        if (x == 0 && y == 0) continue;
                        float3 neighborColor = tex2D(_MainTex, i.uv + float2(x, y) * texelSize).rgb;
                        minColor = min(minColor, neighborColor);
                        maxColor = max(maxColor, neighborColor);
                    }
                }
                
                // Alten Radiance-Wert auf den Min/Max-Bereich der aktuellen Nachbarschaft beschränken (Clamping)
                previousRadiance = clamp(previousRadiance, minColor, maxColor);
                // 1. Mittelwert und Varianz über die 3x3 Nachbarschaft sammeln
                /*float3 m1 = 0.0;
                float3 m2 = 0.0;
                float2 texelSize = 1.0 / _ScreenParams.xy;
                
                [unroll]
                for (int x = -1; x <= 1; x++)
                {
                    [unroll]
                    for (int y = -1; y <= 1; y++)
                    {
                        float3 c = tex2D(_MainTex, i.uv + float2(x, y) * texelSize).rgb;
                        m1 += c;
                        m2 += c * c;
                    }
                }
                
                // Durchschnitt (Mean)
                float3 mean = m1 / 9.0;
                // Standardabweichung (Variance / StdDev)
                float3 sigma = sqrt(abs((m2 / 9.0) - (mean * mean)));
                
                // 2. Erlaube eine Toleranz basierend auf der Standardabweichung (Gamma-Faktor, z. B. 1.0 bis 1.5)
                float gamma = 1;
                float3 boxMin = mean - gamma * sigma;
                float3 boxMax = mean + gamma * sigma;
                
                // 3. Historie gegen diese erweiterte Box clampen (statt hartem Min/Max)
                previousRadiance = clamp(previousRadiance, boxMin, boxMax);*/

                //blend radiance
                float3 blendedRadiance = lerp(previousRadiance, currentRadiance, alpha);

                //return float4(abs(i.uv - previousUV) * 10.0, 0.0, 1.0);
                return float4(blendedRadiance, 1);
            }
            ENDCG
        }
    }
}
