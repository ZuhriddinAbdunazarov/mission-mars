Shader "MissionMars/DustLayer"
{
    // Red Mars dust lying on a solar panel. _Mask (red channel) says how much dust is left at each spot: brushing makes it 0.
    // Lit by the sun with simple light (sun direction/colour + ambient are set globally by PanelDust).
    Properties
    {
        _MainTex ("Dust", 2D) = "white" {}
        _Mask ("Dust amount", 2D) = "white" {}
        _Color ("Tint", Color) = (1.0, 0.74, 0.54, 1)
        _Tile ("Dust tiling", Float) = 3
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Mask; float4 _Color; float _Tile;
            float4 _MMSunDir, _MMSunCol, _MMAmb;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.n = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float m = tex2D(_Mask, i.uv).r;
                float3 tx = tex2D(_MainTex, i.uv * float2(_Tile, _Tile * 1.5)).rgb;
                float3 dust = tx * _Color.rgb * 1.35;                                   // fine, light orange-tan dust (lighter than the ground)
                float grain = dot(tx, float3(0.3, 0.5, 0.2));
                float lambert = saturate(dot(normalize(i.n), normalize(_MMSunDir.xyz)));
                float3 col = dust * (_MMAmb.rgb + _MMSunCol.rgb * lambert);
                // thin dust is see-through, thick dust hides the blue cells
                float a = smoothstep(0.02, 0.95, m) * lerp(0.72, 0.92, grain) * _Color.a; // even thick dust lets a hint of the dark cells show
                float4 c = float4(col, a);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
