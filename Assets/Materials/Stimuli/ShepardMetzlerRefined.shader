Shader "Meu Pequeno Reino/E3 Shepard-Metzler Refined"
{
    Properties
    {
        _BaseColor ("Slate Blue Base", Color) = (0.31, 0.45, 0.58, 1)
        _TopTint ("Top Face Lift", Color) = (0.48, 0.63, 0.76, 1)
        _ShadowTint ("Shadow Face Deep", Color) = (0.16, 0.25, 0.35, 1)
        _BoundaryColor ("Cube Boundary Line", Color) = (0.07, 0.12, 0.19, 1)
        _BoundaryStrength ("Boundary Line Opacity", Range(0, 1)) = 0.86
        _BoundaryWidthPx ("Boundary Width (RT px)", Range(0.5, 4.0)) = 2.05
        _PerimeterInset ("Micro-Bevel Perimeter Band", Range(0.0, 0.15)) = 0.065
        _PerimeterShade ("Micro-Bevel Perimeter Shade", Range(0.0, 0.35)) = 0.14
        _SilhouetteRim ("Subtle Silhouette Separation", Range(0.0, 0.25)) = 0.08
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }

        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float2 uv         : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _TopTint;
            half4 _ShadowTint;
            half4 _BoundaryColor;
            half _BoundaryStrength;
            half _BoundaryWidthPx;
            half _PerimeterInset;
            half _PerimeterShade;
            half _SilhouetteRim;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);

                // Strictly matte, non-metallic, deterministic 3-axis directional luminance separation.
                // Strong directional key from upper-left-front ensures Top (+Y), Left (-X), Front (-Z),
                // Right (+X), and Bottom (-Y) occupy clearly distinct luminance tiers even in grayscale and CVD.
                float3 keyDir = normalize(float3(-0.78, 0.56, -0.28));
                float keyL = saturate(dot(n, keyDir));
                float upL  = saturate(n.y * 0.5 + 0.5);
                float leftL = saturate(-n.x * 0.5 + 0.5);

                // Three-tier matte luminance ramp (no specular glare, no directional texture or markings)
                float lumMix = saturate(0.06 + 0.54 * keyL + 0.28 * upL + 0.14 * leftL);
                half3 col = lumMix < 0.5
                    ? lerp(_ShadowTint.rgb, _BaseColor.rgb, lumMix * 2.0)
                    : lerp(_BaseColor.rgb, _TopTint.rgb, (lumMix - 0.5) * 2.0);

                // Subtle outer silhouette depth separation (darkens grazing edge slightly against light parchment)
                float ndotv = saturate(abs(n.z));
                col *= (1.0 - pow(1.0 - ndotv, 2.2) * _SilhouetteRim);

                // 1. Subtle micro-bevel shading near each unit cube face border (0.0.._PerimeterInset in UV)
                //    so adjacent coplanar cubes never read as one flat undifferentiated rectangle.
                float2 edgeUv = min(input.uv, 1.0 - input.uv);
                float minEdgeUv = min(edgeUv.x, edgeUv.y);
                if (_PerimeterInset > 0.001)
                {
                    float insetFactor = 1.0 - smoothstep(0.0, _PerimeterInset, minEdgeUv);
                    col = lerp(col, _ShadowTint.rgb, insetFactor * _PerimeterShade);
                }

                // 2. Crisp, screen-space-consistent anti-aliased cube boundary line (no gaps, no X-ray hidden edges)
                float2 fw = max(fwidth(input.uv), float2(0.00001, 0.00001));
                float2 edgePx = edgeUv / fw;
                float minEdgePx = min(edgePx.x, edgePx.y);
                float lineMask = 1.0 - smoothstep(_BoundaryWidthPx * 0.55, _BoundaryWidthPx, minEdgePx);
                col = lerp(col, _BoundaryColor.rgb, lineMask * _BoundaryStrength);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
