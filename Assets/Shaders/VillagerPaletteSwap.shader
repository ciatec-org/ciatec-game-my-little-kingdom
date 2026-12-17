Shader "UI/VillagerPaletteSwap"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _PriOutline ("Primary Outline", Color) = (0.14, 0.09, 0.07, 1)
        _PriShadow ("Primary Shadow", Color) = (0.45, 0.30, 0.22, 1)
        _PriMid ("Primary Mid", Color) = (0.72, 0.52, 0.38, 1)
        _PriHighlight ("Primary Highlight", Color) = (0.90, 0.72, 0.56, 1)

        _AccOutline ("Accent Outline", Color) = (0.13, 0.09, 0.07, 1)
        _AccShadow ("Accent Shadow", Color) = (0.30, 0.21, 0.15, 1)
        _AccMid ("Accent Mid", Color) = (0.42, 0.31, 0.22, 1)
        _AccHighlight ("Accent Highlight", Color) = (0.53, 0.42, 0.31, 1)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255

        _ColorMask ("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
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

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            fixed4 _PriOutline;
            fixed4 _PriShadow;
            fixed4 _PriMid;
            fixed4 _PriHighlight;

            fixed4 _AccOutline;
            fixed4 _AccShadow;
            fixed4 _AccMid;
            fixed4 _AccHighlight;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 tex = tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd;
                half alpha = tex.a * IN.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha - 0.001);
                #endif

                half lum = tex.r;
                bool isAccent = tex.g >= 0.5;

                fixed3 c0 = isAccent ? _AccOutline.rgb   : _PriOutline.rgb;
                fixed3 c1 = isAccent ? _AccShadow.rgb    : _PriShadow.rgb;
                fixed3 c2 = isAccent ? _AccMid.rgb       : _PriMid.rgb;
                fixed3 c3 = isAccent ? _AccHighlight.rgb : _PriHighlight.rgb;

                fixed3 mapped = c3;
                if (lum < 0.20)
                    mapped = c0;
                else if (lum < 0.52)
                    mapped = c1;
                else if (lum < 0.82)
                    mapped = c2;

                fixed4 color;
                color.rgb = mapped * IN.color.rgb;
                color.a = alpha;
                return color;
            }
            ENDCG
        }
    }
}
