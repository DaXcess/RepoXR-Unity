
Shader "RepoXR/Focus Sphere"
{
    Properties
    {
        [Header(Vision Restriction)]
        [Range(0, 100)]
        _Restriction ("Vision Restriction (%)", Range(0, 1)) = 0
        _OpeningEdgeWidth ("Opening Edge Width", Range(0.1, 15)) = 3

        [Header(Monochrome Appearance)]
        _BaseColor ("Void Color", Color) = (0.002, 0.003, 0.004, 1)
        _SignalColor ("Signal Color", Color) = (0.28, 0.34, 0.30, 1)
        _HighlightColor ("Corruption Highlight", Color) = (0.75, 0.8, 0.72, 1)
        _EdgeIntensity ("Opening Edge Intensity", Range(0, 5)) = 1.2

        [Header(Surface Interference)]
        _StaticIntensity ("Static Intensity", Range(0, 1)) = 0.16
        _ScanlineIntensity ("Scanline Intensity", Range(0, 1)) = 0.2
        _ScanlineScale ("Scanline Scale", Range(50, 500)) = 220
        _NoiseScale ("Noise Scale", Range(10, 300)) = 100
        _PatternIntensity ("Pattern Intensity", Range(0, 1)) = 0.12

        [Header(Animation)]
        _AnimationSpeed ("Surface Animation Speed", Range(0, 5)) = 1

        [Header(Glitch System)]
        _GlitchRate ("Glitch Update Rate", Range(1, 40)) = 12
        _GlitchProbability ("Glitch Probability", Range(0, 1)) = 0.38
        _GlitchIntensity ("Glitch Intensity", Range(0, 2)) = 0.8
        _TearIntensity ("Signal Tear Intensity", Range(0, 1)) = 0.7
        _BlockIntensity ("Block Corruption Intensity", Range(0, 1)) = 0.65
        _FlickerIntensity ("Signal Flicker Intensity", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }

        Cull Front
        ZWrite Off
        ZTest LEqual

        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing

            #include "UnityCG.cginc"

            float _Restriction;
            float _OpeningEdgeWidth;

            float4 _BaseColor;
            float4 _SignalColor;
            float4 _HighlightColor;

            float _EdgeIntensity;

            float _StaticIntensity;
            float _ScanlineIntensity;
            float _ScanlineScale;
            float _NoiseScale;
            float _PatternIntensity;

            float _AnimationSpeed;

            float _GlitchRate;
            float _GlitchProbability;
            float _GlitchIntensity;
            float _TearIntensity;
            float _BlockIntensity;
            float _FlickerIntensity;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);

                return frac(p.x * p.y);
            }

            float hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;

                return frac(p);
            }

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;

                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 localDir : TEXCOORD1;

                UNITY_VERTEX_OUTPUT_STEREO
            };


            v2f vert(appdata v)
            {
                v2f o;

                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.localDir = normalize(v.vertex.xyz);

                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float restriction = saturate(_Restriction);

                if (restriction < 0.0001)
                    return fixed4(0, 0, 0, 0);

                float3 dir = normalize(i.localDir);
                float facing = dot(dir, float3(0, 0, 1));
                float openingAngle = lerp(
                    180.0,
                    0.0,
                    restriction
                );
                float outerAngle = min(
                    openingAngle + _OpeningEdgeWidth,
                    180.0
                );
                float innerAngle = max(
                    openingAngle - _OpeningEdgeWidth,
                    0.0
                );

                float outerThreshold = cos(radians(outerAngle));
                float innerThreshold = cos(radians(innerAngle));

                float opening = smoothstep(
                    outerThreshold,
                    innerThreshold,
                    facing
                );

                if (restriction >= 0.9999)
                    opening = 0.0;

                float surfaceTime = _Time.y * _AnimationSpeed;

                float glitchStep = floor(
                    _Time.y * max(_GlitchRate, 0.01)
                );

                float2 uv = i.uv;

                float globalRandom = hash11(
                    glitchStep + 19.73
                );

                float glitchEvent = step(
                    1.0 - _GlitchProbability,
                    globalRandom
                );

                float eventSeed = hash11(
                    glitchStep + 83.17
                ) * 1000.0;

                float row = floor(uv.y * 90.0);

                float rowRandom = hash21(
                    float2(row, glitchStep + 11.0)
                );

                float tearMask = step(
                    0.91,
                    rowRandom
                ) * glitchEvent;

                float tearOffset = (
                    hash21(float2(row, eventSeed)) - 0.5
                ) * _TearIntensity * 0.18;

                float2 glitchUV = uv;

                glitchUV.x += tearOffset * tearMask;

                float2 blockGrid = floor(
                    glitchUV * float2(32.0, 65.0)
                );

                float blockRandom = hash21(
                    blockGrid + eventSeed
                );

                float blockMask = step(
                    1.0 - _BlockIntensity * 0.18,
                    blockRandom
                );

                blockMask *= glitchEvent;

                float blockBrightness = hash21(
                    blockGrid + eventSeed + 47.2
                );

                float blocks = blockMask * blockBrightness;

                float2 noiseGrid = floor(
                    uv * _NoiseScale
                );

                float noiseStep = floor(_Time.y * 18.0);

                float staticNoise = hash21(
                    noiseGrid + noiseStep
                );

                float fineNoise = hash21(
                    noiseGrid * 2.17 + glitchStep
                );

                float staticValue = (
                    staticNoise * 0.7 +
                    fineNoise * 0.3
                );

                staticValue = (staticValue - 0.5) * 2.0;

                float scan = sin(
                    uv.y * _ScanlineScale +
                    surfaceTime * 12.0
                );

                scan = scan * 0.5 + 0.5;
                scan = (scan - 0.5) * 2.0;

                float exposureRandom = hash11(
                    glitchStep + 123.45
                );
                float exposure = 1.0;

                exposure -= step(
                    0.92,
                    exposureRandom
                ) * _FlickerIntensity * glitchEvent;

                float microFlicker = hash11(
                    floor(_Time.y * 7.0) + 71.2
                );

                exposure *= lerp(
                    1.0 - _FlickerIntensity * 0.12,
                    1.0,
                    microFlicker
                );

                float3 color = _BaseColor.rgb;

                color += _SignalColor.rgb *
                         staticValue *
                         _StaticIntensity;
                color += _SignalColor.rgb *
                         scan *
                         _ScanlineIntensity *
                         0.12;

                float patternRandom = hash21(
                    floor(uv * 18.0) +
                    floor(surfaceTime * 1.5)
                );

                float pattern = step(
                    0.84,
                    patternRandom
                );

                color += _SignalColor.rgb *
                         pattern *
                         _PatternIntensity;

                color += _HighlightColor.rgb *
                         tearMask *
                         _GlitchIntensity *
                         0.35;
                color += _HighlightColor.rgb *
                         blocks *
                         _GlitchIntensity;

                float burstRandom = hash21(
                    floor(uv * 120.0) +
                    eventSeed + 29.1
                );

                float burst = step(
                    0.985,
                    burstRandom
                ) * glitchEvent;

                color += _HighlightColor.rgb *
                         burst *
                         _GlitchIntensity;

                float edge = 4.0 *
                             opening *
                             (1.0 - opening);

                float edgeNoise = hash21(
                    floor(uv * 75.0) +
                    glitchStep
                );

                float edgeVariation = lerp(
                    0.8,
                    1.2,
                    edgeNoise
                );

                color += _SignalColor.rgb *
                         edge *
                         _EdgeIntensity *
                         edgeVariation;
                color += _HighlightColor.rgb *
                         edge *
                         tearMask *
                         _GlitchIntensity;

                color *= exposure;

                float alpha = 1.0 - opening;

                alpha = max(
                    alpha,
                    edge * 0.18
                );

                if (restriction >= 0.9999)
                    alpha = 1.0;

                return fixed4(
                    saturate(color),
                    saturate(alpha)
                );
            }

            ENDCG
        }
    }

    Fallback Off
}
