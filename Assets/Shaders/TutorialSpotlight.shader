Shader "MeuPequenoReino/TutorialSpotlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Overlay Tint", Color) = (0.04, 0.06, 0.11, 0.72)
        _HoleCenter ("Hole Center UV", Vector) = (0.5, 0.5, 0, 0)
        _HoleRadii ("Hole Radii UV", Vector) = (0.18, 0.22, 0, 0)
        _Feather ("Edge Feather", Range(0.002, 0.08)) = 0.022
        _ShapeMode ("Shape Mode (0=Ellipse, 1=RoundedBox)", Range(0, 1)) = 0
        _CornerRadius ("Rounded Box Corner UV", Range(0.005, 0.15)) = 0.032
        _Aspect ("Rect Aspect (W/H)", Float) = 1.77778
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _HoleCenter;
            float4 _HoleRadii;
            float _Feather;
            float _ShapeMode;
            float _CornerRadius;
            float _Aspect;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.texcoord;
                float2 delta = uv - _HoleCenter.xy;
                float2 radii = max(_HoleRadii.xy, float2(0.0005, 0.0005));

                // Smooth elliptical SDF (normalized in aspect-corrected space for clean uniform feathering)
                float2 normEllipse = delta / radii;
                float ellipseDist = (length(normEllipse) - 1.0) * min(radii.x * _Aspect, radii.y);

                // Smooth rounded-rectangle SDF for wide dual-stimulus or button framing
                float2 p = float2(abs(delta.x) * _Aspect, abs(delta.y));
                float2 b = float2(radii.x * _Aspect, radii.y);
                float r = min(_CornerRadius, min(b.x, b.y) * 0.9);
                float2 q = p - (b - float2(r, r));
                float boxDist = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;

                float dist = lerp(ellipseDist, boxDist, saturate(_ShapeMode));
                float mask = smoothstep(-_Feather, _Feather, dist);

                fixed4 col = i.color;
                col.a *= mask;
                return col;
            }
            ENDCG
        }
    }
}
