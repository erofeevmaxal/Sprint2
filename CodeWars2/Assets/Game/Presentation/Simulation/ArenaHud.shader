Shader "Sprint2/ArenaHud"
{
    Properties { _MainTex ("Portrait", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;

        fixed4 Armor(v2f_img i) : SV_Target
        {
            float4 c = tex2D(_MainTex, i.uv);
            #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = LinearToGammaSpace(c.rgb);
            #endif
            float blue = max(0, c.b - max(c.r, c.g)) * smoothstep(.16, .40, c.b);
            c.rgb = saturate(c.rgb + blue * float3(1.8, -.60, -1.35));
            #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = GammaToLinearSpace(c.rgb);
            #endif
            return c;
        }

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

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Armor
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment StaticNoise
            ENDCG
        }
    }
}
