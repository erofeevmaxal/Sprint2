Shader "Sprint2/Arena/Trim" {
SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_instancing
        #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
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

        float4 frag(Varyings i) : SV_Target { return float4(SRGBToLinear(i.color.rgb), i.color.a); }
        ENDHLSL
    }
}
}
