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
            #pragma fragment ToneMapping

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
           
            static const float a = 2.51;
            static const float b = 0.03;
            static const float c = 2.43;
            static const float d = 0.59;
            static const float e = 0.14;

            fixed4 ToneMapping (v2f i) : SV_Target
            {
                float2 uv = i.uv;

                //get center values
                float3 color = tex2D(_MainTex, uv).rgb;
                if (any(isnan(color)) || any(isinf(color)))
                {
                    color = float3(0.3, 0.3, 0.3);
                }
                //ACES tone mapping
                float3 toneMappedColor = (color * (a * color + b)) / (color * (c * color + d) + e);

                return float4(toneMappedColor, 1);
            }
            ENDCG
        }
    }
}
