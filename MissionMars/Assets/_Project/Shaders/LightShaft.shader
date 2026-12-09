// Additive soft LIGHT SHAFT (sunlight falling through a hole in a cave roof): bright in the middle of the beam,
// soft at its edges, strongest at the top, fading out just above the floor, with slow drifting dust in it.
Shader "MissionMars/LightShaft"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.92, 0.8, 1)
        _Intensity ("Intensity", Float) = 0.6
        _Edge ("Edge softness", Float) = 2.2
        _Dust ("Dust amount", Float) = 0.35
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color; float _Intensity, _Edge, _Dust;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 wp : TEXCOORD1; float2 uv : TEXCOORD2; };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.uv = v.uv; return o;
            }
            float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y); }
            float4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 V = normalize(_WorldSpaceCameraPos - i.wp);
                float core = pow(saturate(abs(dot(n, V))), _Edge);           // face-on = the thick middle of the beam
                float h = i.uv.y;                                             // 0 at the floor, 1 at the roof hole
                float fade = saturate(h * 3.5) * (0.35 + 0.65 * h);           // fades out above the floor, strongest at the top
                float2 q = float2(i.uv.x * 6.0, i.wp.y * 0.7 - _Time.y * 0.08);
                float dust = 1.0 + _Dust * (noise(q * 3.0) + 0.5 * noise(q * 9.0 + 3.1) - 0.75);
                float near = saturate((distance(_WorldSpaceCameraPos, i.wp) - 0.6) / 3.0); // no white-out when you stand in the beam
                return float4(_Color.rgb * core * fade * dust * near * _Intensity, 1);
            }
            ENDCG
        }
    }
}
