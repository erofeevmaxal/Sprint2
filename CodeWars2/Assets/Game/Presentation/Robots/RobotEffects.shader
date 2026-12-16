Shader "Sprint2/Robots/Effects"
{
    Properties
    {
        _Tint ("Team", Color) = (0,0.5,1,1)
        _Shield ("Shield", Float) = 0
        _Heal ("Heal", Float) = 0
        _Stun ("Stun", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Shield, _Heal, _Stun;
            CBUFFER_END

            struct Pixel { float4 position : SV_POSITION; float2 p : TEXCOORD0; };

            Pixel Vert(float4 vertex : POSITION)
            {
                Pixel o;
                o.position = TransformObjectToHClip(vertex.xyz);
                o.p = vertex.xy * 2;
                return o;
            }

            float Ring(float r, float radius, float width)
            {
                return 1 - smoothstep(width, width + max(0.01, fwidth(r)), abs(r - radius));
            }

            half4 Frag(Pixel i) : SV_Target
            {
                float2 p = i.p;
                float r = length(p);
                float t = _Time.y;
                float angle = atan2(p.y, p.x);
                half4 result = 0;

                if (_Shield > 0)
                {
                    float d = r / _Shield;
                    float edge = Ring(d, 1, 0.016);
                    float glint = pow(saturate(cos(3 * angle - t * 2.4)), 12);
                    float wave = sin(27 * d - 5 * t + sin(4 * angle));
                    float2 uv = GetNormalizedScreenSpaceUV(i.position);
                    float2 shift = p * (0.003 + 0.004 * wave) * saturate(1 - d);
                    half3 refracted = SampleSceneColor(uv + shift);
                    float rim = pow(saturate(d), 5);
                    float inside = 1 - smoothstep(0.98, 1.02, d);
                    half3 color = lerp(refracted, _Tint.rgb, 0.30 + 0.65 * rim);
                    color += (0.30 + 0.68 * glint) * edge + 0.12 * glint * rim;
                    result = half4(color, saturate(inside * (0.21 + 0.31 * rim) + edge));
                }

                if (_Heal > 0)
                {
                    float glow = Ring(r, 0.49 + 0.36 * (1 - _Heal), 0.024);
                    float crosses = 0;
                    for (int k = 0; k < 5; k++)
                    {
                        float phase = frac(t * 1.25 + k * 0.41);
                        float2 q = abs(p - float2((k - 2) * 0.29, phase * 1.1 - 0.36));
                        float cross = max(max(q.x, q.y) - 0.105, min(q.x, q.y) - 0.034);
                        crosses += (1 - smoothstep(0, 0.018, cross)) * sin(phase * PI);
                    }
                    float strength = saturate(_Heal * 2) * saturate(glow * 0.62 + crosses + 0.18 * saturate(1 - r));
                    result = lerp(result, half4(0.23 + crosses * 0.54, 1, 0.64, 1), strength);
                }

                if (_Stun > 0)
                {
                    float2 orbit = (p - float2(0, 0.4)) * float2(1, 2.7);
                    float halo = Ring(length(orbit), 0.53, 0.013);
                    float stars = 0;
                    for (int j = 0; j < 3; j++)
                    {
                        float a = t * 4.5 + j * 2.0944;
                        float2 q = p - float2(cos(a) * 0.53, 0.4 + sin(a) * 0.196);
                        float size = 0.092 + 0.043 * cos(5 * atan2(q.y, q.x) + 3 * t);
                        stars += 1 - smoothstep(size, size + 0.022, length(q));
                    }
                    result = lerp(result, half4(1, 0.72 + 0.2 * stars, 0.065, 1),
                        _Stun * saturate(stars + halo * 0.54));
                }
                return result;
            }
            ENDHLSL
        }
    }
}
