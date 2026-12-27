Shader "SkyRoads/GradientSkybox"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.04, 0.06, 0.16, 1)
        _HorizonColor ("Horizon Color", Color) = (0.20, 0.34, 0.52, 1)
        _BottomColor ("Bottom Color", Color) = (0.05, 0.08, 0.14, 1)
        _HorizonExponent ("Horizon Sharpness", Range(0.5, 8)) = 2.6
        _SunColor ("Glow Color", Color) = (0.65, 0.85, 1.0, 1)
        _SunDir ("Glow Direction", Vector) = (0, 0.18, 1, 0)
        _SunSize ("Glow Tightness", Range(4, 128)) = 24
        _SunIntensity ("Glow Intensity", Range(0, 2)) = 0.55
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            half4 _TopColor;
            half4 _HorizonColor;
            half4 _BottomColor;
            half _HorizonExponent;
            half4 _SunColor;
            half4 _SunDir;
            half _SunSize;
            half _SunIntensity;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                half3 col;
                if (h >= 0.0)
                {
                    float t = pow(saturate(h), 1.0 / max(0.25, _HorizonExponent));
                    col = lerp(_HorizonColor.rgb, _TopColor.rgb, t);
                }
                else
                {
                    float t = pow(saturate(-h), 0.75);
                    col = lerp(_HorizonColor.rgb, _BottomColor.rgb, t);
                }

                float3 sunD = normalize(_SunDir.xyz);
                float sunAmt = pow(saturate(dot(d, sunD)), _SunSize);
                col += _SunColor.rgb * sunAmt * _SunIntensity;

                return half4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
