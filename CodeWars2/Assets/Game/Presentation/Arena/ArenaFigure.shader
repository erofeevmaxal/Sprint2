Shader "Sprint2/Arena/Figure" {
Properties { _BaseColor ("Owner tint", Color) = (0.68,0.71,0.82,1) }
SubShader {
    Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
    Pass {
        Cull Off
        HLSLPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_instancing
        #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/Shaders/UnlitInput.hlsl"
        struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS : SV_POSITION; float2 local : TEXCOORD0; float4 tint : COLOR; };
        Varyings vert(Attributes v) {
            UNITY_SETUP_INSTANCE_ID(v);
            Varyings o;
            o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
            o.local = v.positionOS.xy;
            o.tint = _BaseColor;
            return o;
        }
        float4 frag(Varyings i) : SV_Target {
            float brush = sin(dot(i.local, float2(7, 12))) * 0.024;
            float bands = sin(dot(i.local, float2(0.95, 1.7))) * 0.047;
            return float4(i.tint.rgb * (0.93 + bands + brush), 1);
        }
        ENDHLSL
    }
}
}
