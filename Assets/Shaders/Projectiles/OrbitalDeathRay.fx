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

float4 OrbitalLaser(float4 sampleColor : COLOR0, float2 coords : TEXCOORD0) : COLOR0
{
    float2 repeatedUV = float2(coords.x * uShaderSpecificData.x * 0.002, coords.y * 2.0 - 1.0);

    float floorFlare = 1.0 - smoothstep(0.88, 1.0, coords.x) * 0.12 * uShaderSpecificData.w;
    float skyTaper = 1.0 + (1.0 - coords.x) * (1.0 - coords.x) * uShaderSpecificData.z;
    repeatedUV.y *= skyTaper * floorFlare;

    float distFromCenter = abs(repeatedUV.y);
    float endFade = smoothstep(0.0, 0.03, coords.x) * smoothstep(1.0, 0.994, coords.x);

    float beamBody = smoothstep(1.0, 0.18, distFromCenter);
    float coreBlend = smoothstep(0.62, 0.08, distFromCenter);
    float3 baseColor = lerp(uColor, uSecondaryColor, coreBlend * 0.78);

    float2 uv1 = repeatedUV * float2(0.4, 0.7) - float2(uTime * uShaderSpecificData.y * 0.3, 0.0);
    float2 uv2 = repeatedUV * float2(0.72, 1.1) - float2(uTime * uShaderSpecificData.y * 0.55, 0.25);

    float ribbon1 = tex2D(uImage1, uv1).r;
    float ribbon2 = tex2D(uImage1, uv2).r;
    float innerMask = smoothstep(0.95, 0.25, distFromCenter);
    float subtleFlow = (ribbon1 * 0.6 + ribbon2 * 0.4) * innerMask * 0.28;

    float3 finalRgb = baseColor * (beamBody * 0.92 + subtleFlow * beamBody) + uSecondaryColor * (coreBlend * coreBlend * 0.32);
    finalRgb *= endFade * uOpacity * sampleColor.rgb;

    return float4(finalRgb, sampleColor.a);
}

technique Technique1
{
    pass OrbitalDeathRayPass
    {
        PixelShader = compile ps_3_0 OrbitalLaser();
    }
}