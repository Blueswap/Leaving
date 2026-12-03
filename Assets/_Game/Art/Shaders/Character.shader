// Leaving/Character: the painted characters' parts.
//
// Sprites are unlit, and each chapter tints its characters to its light (CharacterKit.TintCharacters), which left
// them lit the same from ears to feet and untouched by any lamp they walked under. This shader keeps the sprite's
// flat colour and adds two things, both set by the scene's mood (Leaving.World.CharacterMood):
//  - a light falling from above: the colour runs from the mood's head colour down to a darker, cooler foot colour,
//    measured over the whole character (Leaving.World.CharacterLight gives each part its rig's feet and height),
//    so the gradient runs unbroken across parts and the character stands in the light of the scene;
//  - every nearby lamp, bulb and window light (URP additional lights, Forward+ and Forward) warms it as it passes.
// With no mood in the scene (_CharMood 0, _CharLamp 0) it draws exactly like the default sprite shader.
Shader "Leaving/Character"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "CanUseSpriteAtlas" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Character"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_ST;

            // Per renderer (CharacterLight): the world height of the rig's feet, and its height.
            float _RigBase;
            float _RigHeight;

            // Per scene (CharacterMood).
            half4 _CharFoot;
            half4 _CharHead;
            half _CharMood;
            half _CharLamp;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 colour = texel * input.color;

                float t = _RigHeight > 0.0 ? saturate((input.positionWS.y - _RigBase) / _RigHeight) : 1.0;
                half3 fall = lerp(_CharFoot.rgb, _CharHead.rgb, smoothstep(0.0, 1.0, t));
                colour.rgb *= lerp(half3(1, 1, 1), fall, _CharMood);

                #if defined(_ADDITIONAL_LIGHTS)
                if (_CharLamp > 0.0)
                {
                    half3 lamps = 0;
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light light = GetAdditionalLight(lightIndex, input.positionWS, half4(1, 1, 1, 1));
                        lamps += light.color * light.distanceAttenuation;
                    LIGHT_LOOP_END
                    colour.rgb += texel.rgb * lamps * _CharLamp;
                }
                #endif

                return colour;
            }
            ENDHLSL
        }
    }

    FallBack "Sprites/Default"
}
