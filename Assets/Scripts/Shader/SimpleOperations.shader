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
            #pragma fragment Lerp01;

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
           
            fixed4 Lerp01 (v2f i) : SV_Target
            {
                float2 uv = i.uv;

                //get center values
                float3 color = tex2D(_MainTex, uv).rgb;

                float3 resultColor = color * 0.5 + 0.5;

                return float4(resultColor, 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment ExponentialDecay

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

            float exponentFactor;
           
            fixed4 ExponentialDecay (v2f i) : SV_Target
            {
                float2 uv = i.uv;

                //get center values
                float3 color = tex2D(_MainTex, uv).r * float3(1, 1, 1);

                float3 resultColor = exp(-exponentFactor * color);

                return float4(resultColor, 1);
            }
            ENDCG
        }
    }
}
