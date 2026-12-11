Shader "Hidden/FireFlyFilter"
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
            #pragma fragment fireFlyFilter;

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

            float minFireFlyLuminance;
            float maxLuminanceDivergence;

            //methods
            float GetLuminance(float3 color)
            {
                return dot(color, float3(0.2126, 0.7152, 0.0722));
            }

            fixed4 fireFlyFilter (v2f i) : SV_Target
            {
                float3 centerColor = tex2D(_MainTex, i.uv).rgb;

                float centerLuminance = GetLuminance(centerColor);
                if (centerLuminance >= minFireFlyLuminance)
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
                        return float4((rightColor + leftColor + topColor + bottomColor) * 0.25, 1);
                    }
                }
                return float4(centerColor, 1);
            }
            ENDCG
        }
    }
}
