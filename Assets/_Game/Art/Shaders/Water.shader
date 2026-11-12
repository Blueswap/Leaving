// Leaving/Water: painted, moving water.
//
// Seen from above (the river and pond surfaces): the near colour gives way to the sky's colour toward the far shore,
// as water reflects more at a glancing angle; long thin ripple strokes drift across it, lighter and darker; little
// glints of light flicker; and the far bank's trees lie reflected in a dark, wavering band along the far edge.
//
// Seen from the side (the cut-open river of the stone-skipping set): light near the surface deepening to the colour
// of the depths, slow slanting shafts of light, a bright line where the surface is, and a little transparency so
// what lies under the water shows through.
//
// Unlit by design: the colours are chosen per place and per light, like the painted sky.
Shader "Leaving/Water"
{
    Properties
    {
        _Near ("Near colour", Color) = (0.36, 0.52, 0.56, 1)
        _Far ("Far colour (sky reflected)", Color) = (0.95, 0.78, 0.62, 1)
        _Ripple ("Ripple light", Color) = (1, 0.92, 0.80, 1)
        _Dark ("Ripple dark", Color) = (0.20, 0.30, 0.34, 1)
        _Reflect ("Far bank reflected", Color) = (0.36, 0.26, 0.20, 1)
        _Deep ("Depths (side)", Color) = (0.12, 0.22, 0.26, 1)
        _Alpha ("Opacity", Range(0, 1)) = 1
        _Scale ("Ripple scale", Float) = 1
        _Speed ("Drift speed", Float) = 1
        _FarStart ("Far colour starts (units)", Float) = 4
        _FarEnd ("Far colour full (units)", Float) = 60
        _ReflectBand ("Far-bank band (0-1 of depth)", Range(0, 0.5)) = 0.12
        [Enum(Off, 0, On, 1)] _ZWrite ("Z write", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Near, _Far, _Ripple, _Dark, _Reflect, _Deep;
                half _Alpha;
                float _Scale, _Speed, _FarStart, _FarEnd, _ReflectBand, _ZWrite;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionOS = input.positionOS.xyz;
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            half3 Surface(Varyings input)
            {
                float t = _Time.y * _Speed;
                float2 p = input.positionWS.xz * _Scale;
                float distance = length(input.positionWS.xz - _WorldSpaceCameraPos.xz);
                half3 colour = lerp(_Near.rgb, _Far.rgb, pow(saturate((distance - _FarStart) / (_FarEnd - _FarStart)), 0.6));

                // Long horizontal ripple strokes: noise stretched along x, drifting slowly.
                float stroke = Noise(float2(p.x * 0.18 + t * 0.12, p.y * 2.6 + sin(p.x * 0.05 + t * 0.3) * 0.6));
                float fine = Noise(float2(p.x * 0.5 - t * 0.2, p.y * 7.0));
                colour = lerp(colour, _Ripple.rgb, smoothstep(0.70, 0.80, stroke) * 0.45);
                colour = lerp(colour, _Dark.rgb, smoothstep(0.30, 0.18, stroke) * 0.30);
                colour = lerp(colour, _Ripple.rgb, smoothstep(0.82, 0.88, fine) * 0.25);

                // Glints that come and go.
                float glint = Noise(float2(p.x * 1.4 + t * 0.4, p.y * 12.0 - t * 0.7));
                colour = lerp(colour, _Ripple.rgb, smoothstep(0.90, 0.95, glint) * 0.8);

                // The far bank reflected: a dark band along the far edge with a wavering lower edge.
                float depth = input.positionOS.z + 0.5;
                float edge = 1.0 - _ReflectBand * (0.7 + 0.6 * Noise(float2(p.x * 0.15, 3.0)));
                float waver = (Noise(float2(p.x * 0.6, p.y * 6.0 + t)) - 0.5) * 0.02;
                colour = lerp(colour, _Reflect.rgb, smoothstep(edge - 0.01, edge + 0.01, depth + waver) * 0.6);
                return colour;
            }

            half3 Side(Varyings input)
            {
                float t = _Time.y * _Speed;
                float height = saturate(input.uv.y);
                half3 colour = lerp(_Deep.rgb, _Near.rgb, pow(height, 1.6));

                // Slanting shafts of light from the surface, drifting.
                float x = input.positionWS.x;
                float shafts = Noise(float2((x + input.positionWS.y * 0.6) * 0.45 + t * 0.15, 0.5));
                colour += _Ripple.rgb * smoothstep(0.55, 0.85, shafts) * 0.12 * height;

                // Dappled light just under the surface.
                float dapple = Noise(float2(x * 2.2 + t * 0.5, input.positionWS.y * 5.0 + t * 0.3));
                colour = lerp(colour, _Ripple.rgb, smoothstep(0.75, 0.9, dapple) * 0.25 * smoothstep(0.75, 1.0, height));

                // Motes drifting in the water.
                float mote = Hash(floor(float2(x * 6.0, input.positionWS.y * 6.0 + t * 0.4)));
                colour = lerp(colour, _Ripple.rgb, step(0.996, mote) * 0.4);

                // The surface seen edge-on: a bright, slightly wavy line.
                float rim = 1.0 - smoothstep(0.0, 0.012, abs(height - 0.985 - sin(x * 1.3 + t) * 0.004));
                colour = lerp(colour, _Ripple.rgb, rim * 0.9);
                return colour;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                half3 colour = normalWS.y > 0.5 ? Surface(input) : Side(input);
                return half4(MixFog(colour, input.fogFactor), _Alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
