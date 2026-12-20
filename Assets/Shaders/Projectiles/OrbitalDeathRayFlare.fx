float3 uColor;
float3 uSecondaryColor;
float uSaturation;
float uOpacity;
sampler2D uImage0 : register(s0);
sampler2D uImage1 : register(s1);
sampler2D uImage2 : register(s2);
float4 uShaderSpecificData;
float uTime;
float4 uSourceRect;
float2 uWorldPosition;
float2 uImageSize0;
float2 uImageSize1;
float2 uImageSize2;

float4 OrbitalFlare(float4 sampleColor : COLOR0, float2 coords : TEXCOORD0) : COLOR0
{
    float2 c = coords * 2.0 - 1.0;
    float floorClip = uShaderSpecificData.y;
    float2 domeC = float2(c.x, c.y + 0.12 * floorClip);
    float r = length(domeC);

    float orb = smoothstep(1.0, 0.0, r);
    float glow = orb * orb;
    float core = smoothstep(0.55, 0.0, r);

    float floorLine = saturate(1.0 - abs(c.y - 0.02) * 10.0) * saturate(1.0 - abs(c.x));
    floorLine = floorLine * floorLine * uShaderSpecificData.x;

    float wavePhase = frac(uTime * 1.85);
    float ringR = length(float2(c.x, (c.y + 0.04) * 2.15));
    float shockRing = smoothstep(0.11, 0.0, abs(ringR - wavePhase)) * (1.0 - wavePhase) * smoothstep(1.0, 0.18, r) * uShaderSpecificData.z;

    float floorMask = lerp(1.0, smoothstep(0.12, -0.06, c.y), floorClip);
    float3 col = lerp(uColor, uSecondaryColor, saturate(core + floorLine * 0.5));
    float strength = (glow * 0.78 + core * 0.5 + floorLine * 0.85 + shockRing * 1.0) * floorMask;

    float3 finalRgb = col * strength * uOpacity * sampleColor.rgb;
    return float4(finalRgb, sampleColor.a);
}

technique Technique1
{
    pass OrbitalDeathRayFlarePass
    {
        PixelShader = compile ps_3_0 OrbitalFlare();
    }
}