Shader "Little Lich/Occluder Mask"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        ZTest Always
        ColorMask 0
        Stencil { Ref 1 Comp Always Pass Replace }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct V { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct F { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            F vert(V v) { F o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
            fixed4 frag(F i) : SV_Target { clip(tex2D(_MainTex,i.uv).a-.1); return 0; }
            ENDCG
        }
    }
}
