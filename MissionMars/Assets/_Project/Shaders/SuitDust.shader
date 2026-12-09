Shader "MissionMars/SuitDust"
{
    // Red Mars dust on the white spacesuit after the dust storm. Drawn over the suit and MULTIPLIED with it, so it works in any light
    // (outside in the sun, inside the shelter). Most dust on the boots and legs, patches and smudges higher up.
    // TEXCOORD2 = where the point is on the suit at rest (0..1 tall, set by AstroRig), so the dust stays in place when the astronaut moves.
    Properties
    {
        _Amount ("Dust amount", Range(0, 1)) = 0
        _Tint ("Dust colour", Color) = (0.84, 0.6, 0.44, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-30" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend DstColor Zero ZWrite Off ZTest LEqual Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Amount; float4 _Tint;
            struct appdata { float4 vertex : POSITION; float3 rest : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float3 rest : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.rest = v.rest; return o; }
            float h3 (float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float vn (float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(h3(i), h3(i + float3(1, 0, 0)), f.x), lerp(h3(i + float3(0, 1, 0)), h3(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(h3(i + float3(0, 0, 1)), h3(i + float3(1, 0, 1)), f.x), lerp(h3(i + float3(0, 1, 1)), h3(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }
            float4 frag (v2f i) : SV_Target
            {
                if (_Amount <= 0.001) return float4(1, 1, 1, 1);
                float3 p = i.rest;
                float n = vn(p * 9.0) * 0.55 + vn(p * 23.0) * 0.3 + vn(p * 61.0) * 0.15; // big patches, smaller smudges, fine grain
                float legs = smoothstep(0.6, 0.08, p.y);                                   // the boots and legs get the most
                float d = saturate((n - 0.5 + 0.42 * legs) * 2.6) * lerp(0.35, 0.85, legs) * _Amount;
                return float4(lerp(float3(1, 1, 1), _Tint.rgb, d), 1);
            }
            ENDCG
        }
    }
}
