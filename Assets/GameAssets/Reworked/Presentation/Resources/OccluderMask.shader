Shader "Little Lich/Occluder Mask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        _StencilValue ("Stencil value", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        ZTest Always
        ColorMask 0
        Stencil { Ref [_StencilValue] ReadMask 1 WriteMask 1 Comp Always Pass Replace }
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnitySprites.cginc"
            fixed4 frag(v2f i) : SV_Target { clip(SampleSpriteTexture(i.texcoord).a*i.color.a-.1); return 0; }
            ENDCG
        }
    }
}
