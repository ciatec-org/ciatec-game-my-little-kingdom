Shader "Meu Pequeno Reino/Experimental Stimulus"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.62, 0.56, 0.47, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.34, 0.28, 0.23, 1)
        _HighlightTint ("Highlight Tint", Color) = (0.98, 0.94, 0.86, 1)
        _EdgeColor ("Crease Edge Color", Color) = (0.20, 0.16, 0.13, 1)
        _EdgeStrength ("Crease Edge Strength", Range(0, 1)) = 0.28
        _EdgeWidth ("Crease Edge Width", Range(0.1, 2.0)) = 0.65
        _Warmth ("Isotropic Soft Sheen", Range(0, 0.35)) = 0.08
        _RimStrength ("Subtle Depth Rim", Range(0, 0.35)) = 0.14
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
                float3 viewDirWS  : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _ShadowTint;
            half4 _HighlightTint;
            half4 _EdgeColor;
            half _EdgeStrength;
            half _EdgeWidth;
            half _Warmth;
            half _RimStrength;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(posWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                // Deterministic camera view vector for identical orthographic rim shading across rigs
                o.viewDirWS = normalize(float3(0.0, 0.0, -1.0));
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);

                // Deterministic two-light studio hemisphere (identical for reference & candidate,
                // zero directional grain, zero spatial markings, strong 3D depth separation).
                float3 keyDir = normalize(float3(-0.46, 0.78, -0.82));
                float3 fillDir = normalize(float3(0.65, -0.25, -0.55));

                float keyNdotL = saturate(dot(n, keyDir));
                float fillNdotL = saturate(dot(n, fillDir));
                float hemi = n.y * 0.5 + 0.5;

                // Soft matte gradient from shadow tint to base color + warm highlight lift
                float shade = saturate(0.24 + 0.62 * keyNdotL + 0.18 * fillNdotL + 0.12 * hemi);
                half3 col = lerp(_ShadowTint.rgb * _BaseColor.rgb * 1.45, _BaseColor.rgb, shade);

                // Subtle isotropic satin-matte lift for smooth carved/wooden toy finish (non-directional)
                float3 halfVec = normalize(keyDir + float3(0.0, 0.0, -1.0));
                float spec = pow(saturate(dot(n, halfVec)), 18.0) * _Warmth;
                col += _HighlightTint.rgb * spec;

                // Subtle depth-cue rim light separating overlapping 3D arms clearly
                float rim = pow(1.0 - saturate(abs(dot(n, normalize(input.viewDirWS)))), 2.4) * _RimStrength;
                col = lerp(col, _HighlightTint.rgb, rim * 0.55);

                // Optional subtle crease readability on unit polycube faces (uv in [0,1]; curved solids pass uv=(0.5,0.5))
                if (_EdgeStrength > 0.001)
                {
                    float2 fw = max(fwidth(input.uv), float2(0.00001, 0.00001));
                    float2 edgeDist = min(input.uv, 1.0 - input.uv) / fw;
                    float edgeFactor = 1.0 - smoothstep(_EdgeWidth * 0.5, _EdgeWidth, min(edgeDist.x, edgeDist.y));
                    // Guard against constant UV=(0.5,0.5) on smooth curved meshes
                    float hasUvGradient = step(0.0001, length(fw));
                    col = lerp(col, _EdgeColor.rgb, edgeFactor * _EdgeStrength * hasUvGradient);
                }

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
