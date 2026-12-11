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
            #pragma fragment Vignette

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

            float vignetteIntensity;
            float vignetteRadius;
            float vignetteSoftness;
           
            fixed4 Vignette (v2f i) : SV_Target
            {
                float2 uv = i.uv;

                //get center values
                float3 color = tex2D(_MainTex, uv).rgb;
                if (any(isnan(color)) || any(isinf(color)))
                {
                    color = float3(0.3, 0.3, 0.3);
                }
                //vignette
                float aspect = _MainTex_TexelSize.z / _MainTex_TexelSize.w;
                float2 transformedUV = (i.uv - 0.5) * float2(aspect, 1);

                float distance = length(transformedUV);

                float vignetteValue = smoothstep(vignetteRadius, vignetteRadius - vignetteSoftness, distance);

                float3 finalColor = color * lerp(1, vignetteValue, vignetteIntensity);

                return float4(finalColor, 1);
            }
            ENDCG
        }
    }
}
