// Planet surface seen from space: textured sphere lit by a single sun direction,
// with soft terminator, night side and atmospheric rim.
// Earth extras (all off by default, so the other planets look the same):
//   _Clouds  moving white clouds made from 3D noise (no texture, no seam), with soft shadows on the ground
//   _City    warm city lights on the land of the night side
//   _Spec    the Sun's glint on the oceans
//   _Dusk    an orange band along the day/night line (sunrise and sunset)
Shader "MissionMars/Planet"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _SunDirW ("Sun Direction (world)", Vector) = (1, 0.3, 0.2, 0)
        _AtmoColor ("Atmosphere Color", Color) = (1.0, 0.55, 0.35, 1)
        _AtmoStrength ("Atmosphere Strength", Float) = 1.0
        _NightLevel ("Night Level", Float) = 0.015
        _Emission ("Self Emission", Float) = 0
        _Clouds ("Clouds", Float) = 0
        _CloudSpin ("Cloud Spin", Float) = 0.004
        _City ("City Lights", Float) = 0
        _Spec ("Ocean Glint", Float) = 0
        _Dusk ("Dusk Band", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex; float4 _MainTex_ST;
            float4 _Tint, _SunDirW, _AtmoColor;
            float _AtmoStrength, _NightLevel, _Emission, _Clouds, _CloudSpin, _City, _Spec, _Dusk;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 wp : TEXCOORD2; float3 op : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.op = normalize(v.vertex.xyz);
                return o;
            }

            float hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float vnoise(float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            float fbm(float3 p)
            {
                float s = 0, a = 0.5;
                for (int k = 0; k < 6; k++) { s += a * vnoise(p); p = p * 2.03 + 7.1; a *= 0.5; }
                return s;
            }
            float cloudAt(float3 p)
            {
                float a = _Time.y * _CloudSpin; float c = cos(a), s = sin(a);
                p = float3(c * p.x - s * p.z, p.y, s * p.x + c * p.z);
                float3 w = float3(fbm(p * 3.0 + 1.7), fbm(p * 3.0 + 9.2), fbm(p * 3.0 + 4.4)); // a little swirl, like real weather
                float d = fbm(p * 4.5 + w * 1.6);
                float lat = abs(p.y);                                                      // fewer clouds over the deserts belt, more at the storm belts
                d += 0.06 * sin(lat * 18.0) - 0.04;
                return smoothstep(0.50, 0.72, d);
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 L = normalize(_SunDirW.xyz);
                float3 V = normalize(_WorldSpaceCameraPos - i.wp);
                float ndl = dot(n, L);
                float lit = smoothstep(-0.12, 0.35, ndl);
                float3 alb = tex2D(_MainTex, i.uv).rgb * _Tint.rgb;
                float land = saturate((alb.r + alb.g * 0.6 - alb.b * 1.25) * 5.0);
                float cl = 0, sh = 0;
                if (_Clouds > 0)
                {
                    cl = cloudAt(i.op) * _Clouds;
                    float3 sp = normalize(i.op + mul((float3x3)unity_WorldToObject, L) * 0.012); // the cloud shadow lies a bit away from the Sun
                    sh = cloudAt(sp) * _Clouds;
                }
                float3 col = alb * (lit * 1.25 + _NightLevel) * (1.0 - sh * 0.35);
                if (_Spec > 0)
                {   // the Sun shining on the sea
                    float3 H = normalize(L + V);
                    float g = pow(saturate(dot(n, H)), 70.0) * 0.9 + pow(saturate(dot(n, H)), 12.0) * 0.08;
                    col += float3(1.0, 0.93, 0.8) * g * (1.0 - land) * (1.0 - cl) * saturate(ndl * 4.0) * _Spec;
                }
                if (_City > 0)
                {   // city lights: only on land, only in the dark, not at the poles
                    float dark = 1.0 - smoothstep(-0.2, 0.05, ndl);
                    float town = smoothstep(0.46, 0.62, fbm(i.op * 90.0)) * (0.35 + smoothstep(0.38, 0.6, fbm(i.op * 6.0 + 3.0)));
                    float notPole = 1.0 - smoothstep(0.8, 0.92, abs(i.op.y)); // no cities near the poles (op has length 1)
                    col += float3(1.0, 0.72, 0.35) * town * land * dark * notPole * (1.0 - cl * 0.8) * _City;
                }
                // clouds: white in the Sun, grey-blue in the dusk, gone in the night
                col = lerp(col, float3(1, 1, 1) * (lit * 1.15 + _NightLevel * 0.6) * lerp(float3(1.0, 0.75, 0.55), float3(1, 1, 1), smoothstep(0.0, 0.3, ndl)), cl * 0.92);
                if (_Dusk > 0) col += float3(1.0, 0.45, 0.15) * exp(-ndl * ndl * 60.0) * 0.12 * _Dusk;
                float fres = pow(1.0 - saturate(dot(n, V)), 3.0);
                col += _AtmoColor.rgb * fres * _AtmoStrength * saturate(ndl + 0.35);
                col += alb * _Emission;
                return float4(col, 1);
            }
            ENDCG
        }
    }
}
