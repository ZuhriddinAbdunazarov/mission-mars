Shader "MissionMars/Decal"
{
    // Boot prints and tracks: MULTIPLIES the ground below (darker where pressed), so they look right by day and by night.
    // Texture alpha = the shape; vertex colour rgb = how dark, vertex alpha = how strong (fades as wind covers them).
    Properties { _MainTex ("Shape", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend DstColor Zero ZWrite Off Cull Off Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.uv = v.uv; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a * i.color.a;
                return float4(lerp(float3(1, 1, 1), i.color.rgb, a), 1);
            }
            ENDCG
        }
    }
}
