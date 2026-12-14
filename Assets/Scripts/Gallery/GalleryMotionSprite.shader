Shader "MeuPequenoReino/Gallery Motion Sprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        // Modes: foliage, flags, water, torch, light, hanging fabric, furnace.
        _Motion ("Mode, amplitude, rate, fixed part", Vector) = (1,1,1,0.45)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="False" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex MotionVertex
            #pragma fragment MotionFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };
            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                float phase : TEXCOORD7;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Motion;
            CBUFFER_END
            float4 _MainTex_TexelSize;
            float _GalleryMotionTime;

            Varyings MotionVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.color = input.color * _Color * unity_SpriteColor;
                float2 anchor = TransformObjectToWorld(float3(0, 0, 0)).xy;
                output.phase = frac(dot(anchor, float2(0.173, 0.297))) * 6.283185;
                return output;
            }

            half4 MotionFragment(Varyings input) : SV_Target
            {
                float t = _GalleryMotionTime * _Motion.z + input.phase;
                float2 uv = input.uv;
                half4 tint = input.color;

                // Hold the same offset at every screen fragment within a source texel.
                float2 texelSize = _MainTex_TexelSize.xy;
                float2 texelCenter = (floor(uv / texelSize) + 0.5) * texelSize;

                if (_Motion.x > 6.5)
                {
                    uv = texelCenter;
                    float body = smoothstep(_Motion.w, 0.60, uv.y);
                    float bend = sin(t - uv.y * 5.0) * 0.7 + sin(t * 1.41 - uv.y * 7.0) * 0.3;
                    float lift = sin(t * 0.81 - uv.x * 5.0 + uv.y * 2.0);
                    uv -= round(float2(bend * _Motion.y, lift * 0.85) * body) * texelSize;
                    tint.rgb *= 1.0 + 0.09 * sin(t - uv.y * 5.0) * body;
                }
                else if (_Motion.x > 5.5)
                {
                    uv = texelCenter;
                    float weight = smoothstep(_Motion.w, 1.0, 1.0 - uv.y);
                    uv.x -= round(sin(t - uv.y * 5.0) * weight * _Motion.y) * texelSize.x;
                }
                else if (_Motion.x < 1.5)
                {
                    uv = texelCenter;
                    float weight = smoothstep(_Motion.w, 1.0, uv.y);
                    float gust = 0.45 + 0.55 * smoothstep(-0.1, 0.75, sin(t * 0.32));
                    uv.x -= round((sin(t + uv.y * 2.0) + 0.29 * sin(t * 1.73)) * weight * gust * _Motion.y) * texelSize.x;
                }
                else if (_Motion.x < 2.5)
                {
                    uv = texelCenter;
                    float weight = smoothstep(_Motion.w, 1.0, uv.x);
                    // Limit the wave gradient so adjoining texture columns cannot jump apart.
                    float maxGradient = 9.4 + 2.01 / max(1.0 - _Motion.w, 0.001);
                    float amplitude = min(_Motion.y, _MainTex_TexelSize.z / maxGradient);
                    uv.y -= round((sin(t - uv.x * 6.0) + 0.34 * sin(t * 1.49 - uv.x * 10.0)) * weight * amplitude) * texelSize.y;
                }
                else if (_Motion.x < 3.5)
                {
                    float stream = sin(uv.y * 16.0 + t + uv.x * 1.9);
                    tint.rgb *= 1.0 + stream * _Motion.y;
                }
                else
                {
                    float pulse = sin(t) * 0.58 + sin(t * 1.43 + 1.1) * 0.28 + sin(t * 2.21) * 0.14;
                    if (_Motion.x < 4.5)
                    {
                        float tip = smoothstep(_Motion.w, 1.0, uv.y);
                        uv.x -= round(pulse * tip * _Motion.y) * _MainTex_TexelSize.x;
                        tint.rgb *= 1.0 + pulse * 0.075;
                    }
                    else
                        tint.a *= 1.0 + pulse * _Motion.y;
                }

                if (any(uv < 0.0) || any(uv > 1.0))
                    return 0;
                input.uv = uv;
                return CommonUnlitFragment(input, tint);
            }
            ENDHLSL
        }
    }
}
