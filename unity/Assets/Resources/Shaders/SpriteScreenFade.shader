// Foreground decoration that steps aside for the HUD: the sprite fades out over the portrait and bars (top left),
// the pause and potion buttons (top right) and the stick and action buttons (bottom corners). Screen-space, so the
// painting itself does not need to be redrawn (審查部 12/2).
Shader "BoLike/SpriteScreenFade"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 texcoord : TEXCOORD0; float2 ndc : TEXCOORD1; };

            sampler2D _MainTex;
            fixed4 _Color;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                // 0..1 across the view, y up; computed from clip space so it is the same on every graphics API.
                OUT.ndc = OUT.vertex.xy / OUT.vertex.w * 0.5 + 0.5;
                #if UNITY_UV_STARTS_AT_TOP
                if (_ProjectionParams.x < 0) OUT.ndc.y = 1 - OUT.ndc.y;
                #endif
                return OUT;
            }

            // 1 inside the box (x0..x1, y0..y1), falling to 0 over `soft` outside it.
            float box(float2 p, float x0, float x1, float y0, float y1, float soft)
            {
                float dx = max(max(x0 - p.x, p.x - x1), 0);
                float dy = max(max(y0 - p.y, p.y - y1), 0);
                return 1 - saturate(length(float2(dx, dy * 0.5625)) / soft);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, IN.texcoord) * IN.color;
                float2 p = IN.ndc;
                float hud = box(p, 0.0, 0.36, 0.80, 1.0, 0.10);             // portrait, HP/SP bars, gold
                hud = max(hud, box(p, 0.30, 0.70, 0.72, 0.82, 0.06));        // hint line
                hud = max(hud, box(p, 0.80, 1.0, 0.80, 1.0, 0.08));          // potions, pause
                hud = max(hud, box(p, 0.0, 0.22, 0.0, 0.34, 0.08));          // stick
                hud = max(hud, box(p, 0.46, 1.0, 0.0, 0.40, 0.08));          // skills, jump, guard, attack
                c.a *= 1 - hud;
                return c;
            }
            ENDCG
        }
    }
}
