sampler uImage0 : register(s0);
float3 uColor;
float uTime;
float uIntensity;
float uProgress;

float4 LobotomyInsane(float2 coords : TEXCOORD0) : COLOR0
{
    // 1. Centered coords & smooth radial edge factor (0 center, 0.25 edges, 0.50 corners)
    float2 centered = coords - 0.5;
    float edgeAmt = dot(centered, centered) * uIntensity;
    float front = saturate(edgeAmt * 30.0 - 0.40);

    // 2. Random 360-degree rotation + scale (uColor.xy) + 2D shift (uColor.z, uProgress)
    float2 q;
    q.x = centered.x * uColor.x + uColor.z - centered.y * uColor.y;
    q.y = centered.x * uColor.y + uProgress + centered.y * uColor.x;
    float2 w = q + q.yx * q.yx * float2(0.32, -0.24);

    // 3. Four sweeping primary cracks (positive in their outer border pane)
    float4 c = w.x * float4(-1.35, 1.25, 0.26, 0.30) + float4(-0.34, -0.36, -0.33, -0.30);
    c = w.y * float4(-0.35, -0.38, -1.10, 1.10) + c;

    // 4. Compact BSP masks (pure T-junctions, zero X-crossings)
    float4 sc = saturate(c * 1000.0);
    float mid = saturate(1.0 - sc.x - sc.y);
    float4 cMask = float4(1.0, 1.0, mid, mid);
    float4 bMask = cMask * sc;

    // 5. Four secondary branches (b) + four tertiary corner forks (d) = 12 cracks
    float4 b = w.x * float4(0.45, 0.50, 1.30, -1.25) + float4(0.08, -0.14, 0.16, -0.06);
    b = w.y * float4(-1.20, 1.15, 0.38, 0.42) + b;

    float4 dMask = bMask * saturate(b * 1000.0);
    float4 d = c - b * 0.85;

    // 6. Single unified crack + shadow/RGB bleed field across all 12 cracks
    float bleed = dot(saturate(abs(c) * -85.0 + front), cMask);
    bleed += dot(saturate(abs(b) * -100.0 + front), bMask);
    bleed += dot(saturate(abs(d) * -120.0 + front), dMask);
    float crack = saturate(bleed * 4.5 - 3.4);

    // 7. Per-pane broken screen shift (8 shifted outer panes, intact center)
    float4 paneSign = bMask - dMask * 2.0;
    float2 uvOffset = float2(
        dot(paneSign, float4(-0.026, 0.028, -0.022, 0.024)),
        dot(paneSign, float4(0.022, -0.026, -0.020, 0.020))
    ) * front;

    // 8. Sample shifted broken screen
    float2 shiftedUV = saturate(coords + uvOffset);
    float4 col = tex2D(uImage0, shiftedUV);

    // 9. Subtle vertical broken-LCD RGB lines tightly hugging the cracks
    float3 lcdRgb = saturate(frac(shiftedUV.x * float3(137.0, 211.0, 293.0)) * 2.6 - 2.15);

    // 10. Darkened border + deep crack shadow + tilted glass glare + crisp crack + RGB
    float shade = saturate(1.12 - edgeAmt * 4.8 - bleed * 0.72);
    col.rgb = col.rgb * shade + saturate(crack + uvOffset.x * 4.2);
    col.rgb += lcdRgb * bleed;

    return col;
}

technique Technique1
{
    pass LobotomyInsane
    {
        PixelShader = compile ps_2_0 LobotomyInsane();
    }
}