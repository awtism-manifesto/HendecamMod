float3 uColor;
float3 uSecondaryColor;
float uSaturation;
float uOpacity;
sampler2D uImage0;
sampler2D uImage1;
sampler2D uImage2;
float4 uShaderSpecificData;
float uTime;
float4 uSourceRect;
float2 uWorldPosition;
float2 uImageSize0;
float2 uImageSize1;
float2 uImageSize2;

float4 FedTelegraph(float4 sampleColor : COLOR0, float2 coords : TEXCOORD0) : COLOR0
{
    float y = abs(coords.y * 2.0 - 1.0);
    float p = frac(coords.x * 18.0 + y * 0.44 - uTime * 2.4);

    float arrowShape = saturate(p * 24.0) * saturate((0.20 - p) * 24.0) * saturate((0.72 - y) * 14.0);
    float arrowCore = saturate((p - 0.03) * 32.0) * saturate((0.17 - p) * 32.0) * saturate((0.68 - y) * 18.0);
    float railGlow = saturate((y - 0.72) * 3.5) * saturate((1.0 - y) * 12.0);

    float noise = tex2D(uImage0, float2(coords.x * 6.0 - uTime * 1.5, coords.y)).r;
    float laneBg = (0.10 + noise * 0.14) * saturate((1.0 - y) * 10.0);

    float intensity = (laneBg + railGlow * 0.50 + arrowShape * 0.90) * uOpacity;
    float hot = arrowCore * 0.45 * uOpacity;

    float3 col = uColor * intensity + uSecondaryColor * hot;
    return float4(col, saturate(intensity + hot)) * sampleColor;
}

technique Technique1
{
    pass FedTelegraphPass
    {
        PixelShader = compile ps_2_0 FedTelegraph();
    }
}