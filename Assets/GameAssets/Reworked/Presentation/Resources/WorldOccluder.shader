Shader "Little Lich/World Occluder"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        _StencilValue ("Occlusion stencil", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Stencil { Ref [_StencilValue] ReadMask 1 WriteMask 1 Comp Always Pass Replace }
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment WorldFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            fixed4 WorldFrag(v2f input):SV_Target
            {
                fixed4 color=SampleSpriteTexture(input.texcoord)*input.color;
                clip(color.a-.001);color.rgb*=color.a;return color;
            }
            ENDCG
        }
    }
}
