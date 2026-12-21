Shader "Sprint2/ArenaHud"
{
    Properties { _MainTex ("Portrait", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Blend Off
            HLSLPROGRAM
            #pragma vertex PortraitVertex
            #pragma fragment Armor
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "../Robots/RedArmor.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Portrait
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Portrait PortraitVertex(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Portrait output;
                output.position = TransformObjectToHClip(position.xyz);
                output.uv = uv;
                return output;
            }

            half4 Armor(Portrait input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                return half4(RedArmor(color.rgb), color.a);
            }
            ENDHLSL
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment StaticNoise
            #include "UnityCG.cginc"
            sampler2D _MainTex;

            fixed4 StaticNoise(v2f_img i) : SV_Target
            {
                float tick = floor(_Time.y * 22);
                float2 px = floor(i.pos.xy / float2(2, 1));
                float n = frac(52.982 * frac(dot(px, float2(.06711, .005837)) + tick * .0321));
                float row = frac(sin(floor(px.y / 5) * 32.17 + tick) * 7919);
                float scan = step(.75, frac(px.y * .25));
                float roll = smoothstep(.948, 1., frac(i.uv.y + _Time.y * .19));
                float alpha = .045 + .075 * scan + .095 * roll + .10 * step(.982, row);
                return fixed4(lerp(float3(.005,.012,.05), float3(.28,.76,.98), n*n*n), alpha);
            }
            ENDCG
        }
    }
}
