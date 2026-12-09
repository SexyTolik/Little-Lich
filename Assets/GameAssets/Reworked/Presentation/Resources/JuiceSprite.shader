Shader "Little Lich/Juice Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [PerRendererData] _Reaction ("Axis, Stretch, Flash", Vector) = (1,0,0,0)
        [PerRendererData] _HitFlash ("Damage flash", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex JuiceVert
            #pragma fragment JuiceFrag
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            float4 _Reaction;
            fixed4 _HitFlash;

            v2f JuiceVert(appdata_t v)
            {
                float2 axis = _Reaction.xy;
                float2 perpendicular = float2(-axis.y, axis.x);
                v.vertex.xy += _Reaction.z *
                    (dot(v.vertex.xy, axis) * axis - dot(v.vertex.xy, perpendicular) * perpendicular);
                return SpriteVert(v);
            }

            fixed4 JuiceFrag(v2f input) : SV_Target
            {
                fixed4 color = SampleSpriteTexture(input.texcoord) * input.color;
                fixed3 impactColor = saturate(color.rgb * 1.35 + fixed3(.34, .10, .06));
                color.rgb = lerp(color.rgb, impactColor, _Reaction.w);
                color.rgb = lerp(color.rgb,_HitFlash.rgb,_HitFlash.a)*color.a;
                return color;
            }
            ENDCG
        }
    }
}
