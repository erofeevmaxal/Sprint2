half3 RedArmor(half3 color)
{
    #if !defined(UNITY_COLORSPACE_GAMMA)
        color = LinearToSRGB(color);
    #endif

    // Preserve neutral metal, the eyes and the dark outline.
    half blue = max(0, color.b - max(color.r, color.g));
    blue *= smoothstep(0.16h, 0.40h, color.b);
    color = saturate(color + blue * half3(1.8h, -0.60h, -1.35h));

    #if !defined(UNITY_COLORSPACE_GAMMA)
        color = SRGBToLinear(color);
    #endif
    return color;
}
