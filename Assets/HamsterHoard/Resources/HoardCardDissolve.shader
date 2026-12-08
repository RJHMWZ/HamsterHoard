Shader "HamsterHoard/UI/Card Dissolve"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite or Font Atlas", 2D) = "white" {}
        _Cut ("Dissolve", Range(0, 1)) = 0
        _Ember ("Crumb Edge", Color) = (1, 0.62, 0.24, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "CanUseSpriteAtlas" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct CardVertex
            {
                float4 position : POSITION;
                fixed4 tint : COLOR;
                float2 tex : TEXCOORD0;
                float2 card : TEXCOORD1;
            };

            struct CardPixel
            {
                float4 position : SV_POSITION;
                fixed4 tint : COLOR;
                float2 tex : TEXCOORD0;
                float2 card : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _TextureSampleAdd, _Ember;
            float _Cut;

            CardPixel Vert(CardVertex v)
            {
                CardPixel o;
                o.position = UnityObjectToClipPos(v.position);
                o.tint = v.tint;
                o.tex = v.tex;
                o.card = v.card;
                return o;
            }

            float Grain(float2 cell)
            {
                float3 p = frac(float3(cell.x, cell.y, cell.x) * .1031);
                p += dot(p, p.yzx + 19.19);
                return frac((p.x + p.y) * p.z);
            }

            float Crumble(float2 coordinate)
            {
                float2 cell = floor(coordinate);
                float2 corner = frac(coordinate);
                corner = corner * corner * (3 - 2 * corner);
                float low = lerp(Grain(cell), Grain(cell + float2(1, 0)), corner.x);
                float high = lerp(Grain(cell + float2(0, 1)), Grain(cell + 1), corner.x);
                return lerp(low, high, corner.y);
            }

            fixed4 Frag(CardPixel i) : SV_Target
            {
                fixed4 paper = (tex2D(_MainTex, i.tex) + _TextureSampleAdd) * i.tint;
                float wear = i.card.y * .58 + i.card.x * .10 +
                    Crumble(i.card * float2(9, 16)) * .23 +
                    Crumble(i.card * float2(42, 72)) * .09;
                float edge = wear - lerp(-.07, 1.07, _Cut);
                clip(edge);
                float toast = 1 - smoothstep(.018, .060, edge);
                paper.rgb = lerp(paper.rgb, _Ember.rgb, toast * .82);
                return paper;
            }
            ENDCG
        }
    }
}
