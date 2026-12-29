// I have no fucking idea what is happening in this shader but it works so don't touch unless you know what you're doing (that includes you, DaXcess!)

Shader "RepoXR/Dashed Outline Cube"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.1, 0.7, 1.0, 0.055)

        _EdgeWidth ("Edge Width (World)", Range(0.005, 0.1)) = 0.025
        _DotLength ("Dot Length (World)", Range(0.01, 0.3)) = 0.075
        _DotSpacing ("Dot Spacing (World)", Range(0.05, 0.5)) = 0.16
        _Speed ("Animation Speed", Range(-3, 3)) = 0.5

        _EdgeIntensity ("Edge Intensity", Range(0, 3)) = 1.2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _BaseColor;

            float _EdgeWidth;
            float _DotLength;
            float _DotSpacing;
            float _Speed;
            float _EdgeIntensity;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 localPos : TEXCOORD0;
                float3 scale : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;

                o.pos = UnityObjectToClipPos(v.vertex);
                o.localPos = v.vertex.xyz;

                o.scale = float3(
                    length(unity_ObjectToWorld._m00_m10_m20),
                    length(unity_ObjectToWorld._m01_m11_m21),
                    length(unity_ObjectToWorld._m02_m12_m22)
                );

                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 p = abs(i.localPos);
                float3 s = i.scale;

                int normalAxis;

                if (p.x >= p.y && p.x >= p.z)
                    normalAxis = 0;
                else if (p.y >= p.z)
                    normalAxis = 1;
                else
                    normalAxis = 2;

                float edgeDistance;
                float alongEdge;

                if (normalAxis == 0)
                {
                    float dy = (0.5 - p.y) * s.y;
                    float dz = (0.5 - p.z) * s.z;

                    if (dy < dz)
                    {
                        edgeDistance = dy;
                        alongEdge = i.localPos.z * s.z;
                    }
                    else
                    {
                        edgeDistance = dz;
                        alongEdge = i.localPos.y * s.y;
                    }
                }
                else if (normalAxis == 1)
                {
                    float dx = (0.5 - p.x) * s.x;
                    float dz = (0.5 - p.z) * s.z;

                    if (dx < dz)
                    {
                        edgeDistance = dx;
                        alongEdge = i.localPos.z * s.z;
                    }
                    else
                    {
                        edgeDistance = dz;
                        alongEdge = i.localPos.x * s.x;
                    }
                }
                else
                {
                    float dx = (0.5 - p.x) * s.x;
                    float dy = (0.5 - p.y) * s.y;

                    if (dx < dy)
                    {
                        edgeDistance = dx;
                        alongEdge = i.localPos.y * s.y;
                    }
                    else
                    {
                        edgeDistance = dy;
                        alongEdge = i.localPos.x * s.x;
                    }
                }

                float edgeMask = step(_EdgeWidth, edgeDistance);
                edgeMask = 1.0 - edgeMask;

                float phase = frac(
                    (alongEdge + _Time.y * _Speed) / _DotSpacing
                );

                float dotDistance = min(phase, 1.0 - phase)
                                    * _DotSpacing;

                float dotMask = step(
                    dotDistance,
                    _DotLength * 0.5
                );

                float edgeMaskFinal = edgeMask * dotMask;

                fixed4 col;

                float3 edgeColor = _BaseColor.rgb * _EdgeIntensity;

                col.rgb = lerp(
                    _BaseColor.rgb,
                    edgeColor,
                    edgeMaskFinal
                );

                col.a = lerp(
                    _BaseColor.a,
                    1.0,
                    edgeMaskFinal
                );

                return col;
            }

            ENDCG
        }
    }

    FallBack Off
}
