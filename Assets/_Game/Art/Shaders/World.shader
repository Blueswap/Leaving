// Leaving/World: the shader for the game's built environment.
//
// Unity's primitive shapes map one whole texture onto each face, so a ten-metre wall and a thirty-centimetre shelf
// showed the same texture at very different sizes. This shader projects the texture from world space instead
// (triplanar), so every surface has the same texture density whatever its size or shape, and a texture runs on
// unbroken across neighbouring blocks. It keeps the Lit shader's property names (_BaseMap, _BaseColor), lights with
// the main light (with shadows), every additional light (Forward+ and Forward), ambient light and fog.
Shader "Leaving/World"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _WorldScale ("Repeats per unit", Float) = 0.5
        _Wrap ("Light wrap", Range(0, 1)) = 0.25
        // Ground sections only (meshes that carry depth below the surface in uv2; see SceneKit.AddGround).
        _FadeDepth ("Section fade depth (0 = off)", Float) = 0
        _FadeColor ("Section fade colour", Color) = (0.08, 0.05, 0.04, 1)
        _LipColor ("Lip colour", Color) = (0.36, 0.40, 0.20, 1)
        _LipWidth ("Lip width", Float) = 0
        // Outside walls: darker toward the ground in uneven streaks, where rain splashes up and dirt collects.
        _Grime ("Grime at the foot (0 = off)", Range(0, 1)) = 0
        _GrimeHeight ("Grime height", Float) = 1.1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _WorldScale;
                half _Wrap;
                float _FadeDepth;
                half4 _FadeColor;
                half4 _LipColor;
                float _LipWidth;
                half _Grime;
                float _GrimeHeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv2 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                // Depth below the ground's surface plus one; zero on meshes without it.
                float below : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                output.below = input.uv2.x;
                return output;
            }

            float Hash1(float n) { return frac(sin(n * 127.1) * 43758.5453); }

            float Noise1(float x)
            {
                float i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(Hash1(i), Hash1(i + 1.0), f);
            }

            half3 Triplanar(float3 positionWS, float3 normalWS)
            {
                float3 blend = pow(abs(normalWS), 4.0);
                blend /= max(blend.x + blend.y + blend.z, 1e-4);
                float2 scale = _WorldScale * _BaseMap_ST.xy;
                half3 x = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, positionWS.zy * scale + _BaseMap_ST.zw).rgb;
                half3 y = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, positionWS.xz * scale + _BaseMap_ST.zw).rgb;
                half3 z = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, positionWS.xy * scale + _BaseMap_ST.zw).rgb;
                return x * blend.x + y * blend.y + z * blend.z;
            }

            // Soft, wrapped diffuse: the shadow side of a shape keeps a little light, which suits the painted look.
            half Diffuse(float3 normalWS, float3 lightDirection)
            {
                return saturate((dot(normalWS, lightDirection) + _Wrap) / (1.0 + _Wrap));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                half3 albedo = Triplanar(input.positionWS, normalWS) * _BaseColor.rgb;

                // A ground section: the turf hangs a ragged lip over the edge with roots below it, and a darker
                // band of topsoil, before the soil sinks into shadow with depth.
                float below = input.below - 1.0;
                bool section = input.below > 0.0 && _FadeDepth > 0.0;
                if (section && _LipWidth > 0.0)
                {
                    float x = input.positionWS.x;
                    float lip = _LipWidth * (0.45 + 0.7 * Noise1(x * 2.3) + 0.5 * Noise1(x * 9.1 + 4.0));
                    // Roots: thin strands hanging a little further at random places.
                    float strand = step(0.93, Noise1(x * 31.0)) * _LipWidth * 2.2 * Noise1(x * 5.0 + 1.7);
                    if (below < lip)
                        albedo = _LipColor.rgb * (0.8 + 0.35 * Noise1(x * 17.0 + below * 40.0));
                    else if (below < lip + strand)
                        albedo *= 0.45;
                    else if (below < lip + _LipWidth * 3.0)
                        albedo *= lerp(0.55, 1.0, saturate((below - lip) / (_LipWidth * 3.0)));
                }

                if (_Grime > 0.0)
                {
                    // Streaks of uneven height along the wall, fading up from the ground.
                    float x = input.positionWS.x;
                    float reach = _GrimeHeight * (0.55 + 0.6 * Noise1(x * 4.3) + 0.35 * Noise1(x * 15.7 + 2.0));
                    float g = 1.0 - saturate(input.positionWS.y / max(reach, 0.01));
                    albedo *= 1.0 - _Grime * g * g;
                }

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 lit = SampleSH(normalWS) + mainLight.color * Diffuse(normalWS, mainLight.direction)
                            * mainLight.shadowAttenuation * mainLight.distanceAttenuation;

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS, half4(1, 1, 1, 1));
                    lit += light.color * Diffuse(normalWS, light.direction) * light.distanceAttenuation * light.shadowAttenuation;
                LIGHT_LOOP_END
                #endif

                half3 shaded = albedo * lit;
                if (section)
                    shaded = lerp(shaded, _FadeColor.rgb, saturate(1.0 - exp(-max(below, 0.0) / _FadeDepth)));
                half3 colour = MixFog(shaded, input.fogFactor);
                return half4(colour, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }

    FallBack "Universal Render Pipeline/Lit"
}
