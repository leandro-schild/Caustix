Shader "Hidden/ChromaticAberration"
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
            #pragma fragment ChromaticAberration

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

            float chromaticAberrationStrength;
            float numChromaticAberrationSamples;
            
            //methods
            float3 SpectrumColor(float t)
            {
                float3 color;
                color.r = max(0, 1 - 2 * t);
                color.g = max(0, 1 - 2 * abs(t - 0.5));
                color.b = max(0, 1 - 2 * (1 - t));
                return color;
            }

            fixed4 ChromaticAberration (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv);
               
                float aspect = _MainTex_TexelSize.z / _MainTex_TexelSize.w;
                float2 centerVector = (i.uv - 0.5) * float2(aspect, 1);

                float distance = length(centerVector + 0.0001);
                float2 maxOffset = distance * centerVector * chromaticAberrationStrength;

                float3 accumulatedColor = float3(0, 0, 0);
                float3 accumulatedWeight = float3(0, 0, 0);

                for (int s = 0; s < numChromaticAberrationSamples; s++)
                {
                    float t = (float)s / float(numChromaticAberrationSamples - 1);

                    float2 sampleUV = i.uv + maxOffset * (t - 0.5);

                    float3 spectrumColor = SpectrumColor(t);
                    float3 sampleColor = tex2D(_MainTex, sampleUV).rgb;

                    accumulatedColor += sampleColor * spectrumColor;
                    accumulatedWeight += spectrumColor;
                }

                accumulatedColor /= accumulatedWeight;

                return float4(accumulatedColor, 1);
            }
            ENDCG
        }
    }
}
