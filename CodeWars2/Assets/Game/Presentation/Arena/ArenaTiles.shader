Shader "Sprint2/Arena/Tiles" {
SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct Varyings { float4 positionCS : SV_POSITION; float2 local : TEXCOORD0; float4 color : COLOR; };
Varyings vert(Attributes v) {
    UNITY_SETUP_INSTANCE_ID(v);
    Varyings o;
    o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
    o.local = v.positionOS.xy;
    o.color = v.color;
    return o;
}

        float4 frag(Varyings i) : SV_Target {
            float2 cell = floor(i.local), uv = frac(i.local);
            float seed = frac(52.9829189 * frac(dot(cell, float2(0.06711056, 0.00583715))));
            float red = step(i.color.b, i.color.r);
            float grain = sin((uv.x + lerp(uv.y, -uv.y, red)) * 30.0 + seed * 6.28);
            float2 edge = min(uv, 1.0 - uv);
            float seam = smoothstep(0.012, 0.047, min(edge.x, edge.y));
            float bevel = smoothstep(0.90, 0.97, uv.y) * 0.08;
            float shade = (0.80 + 0.28 * seed + 0.032 * grain + bevel) * lerp(0.56, 1.0, seam);
            // The centre marking stays translucent over the current owner's paint.
            float stripe = smoothstep(-0.16, 0.16, sin((i.local.x - i.local.y) * 5.0));
            float lane = 1.0 - smoothstep(0.91, 1.0, abs(i.local.x));
            float3 tint = lerp(i.color.rgb, float3(0.47, 0.48, 0.65), lane * (0.22 + 0.25 * stripe));
            return float4(SRGBToLinear(saturate(tint * shade)), i.color.a);
        }
        ENDHLSL
    }
}
}
