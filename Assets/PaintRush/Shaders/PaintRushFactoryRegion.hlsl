// World-space districts also cover meshes that span several rooms, such as the floor and roof.
float4 _PR_ObjectiveWaves[15];
float4 _PR_ObjectiveRoom[15];
float _PR_FactoryReviewLayout;
float _PR_SplitCompound;
float4 _PR_FinalPowerWave;

int PaintRushDistrict(float3 positionWS)
{
    float x = positionWS.x;
    float z = positionWS.z;
    if (z < -12.0)
    {
        if (_PR_FactoryReviewLayout > 0.5)
        {
            if (z < -32.0) return 0;
            if (x < -1.0 && z < -22.0) return 1;
            if (z < -22.0 || z < -15.0 && x < 5.0) return 2;
            return 3;
        }
        if (x < -12.0 || x >= -4.0 && x < 5.0 && z < -16.0) return 0;
        if (x < -4.0) return 1;
        if (z > -18.5) return 2;
        return 3;
    }
    if (_PR_SplitCompound > 0.5 && x < -8.0 && z >= -10.3 && z < -4.8) return 14;
    if (z < -6.5) return 4;
    if (z < 0.0) return 5;
    if (z < 4.0) return 6;
    if (z < 12.0) return 7;
    if (z < 17.0)
    {
        if (_PR_SplitCompound > 0.5)
        {
            if (x >= 0.0) return 11;
            if (x < -9.0) return 12;
            if (z >= 15.1) return 13;
        }
        return 8;
    }
    if (z < 20.2) return 9;
    return 10;
}

half3 PaintRushIndustrialFinish(int room, half role)
{
    // Linear-light finishes. Warm safety colors are balanced by cool structural steel.
    half3 main = half3(0.08h, 0.40h, 0.31h); // Receiving teal
    half3 floor = half3(0.22h, 0.33h, 0.27h);
    if (room == 1 || room == 11 || room == 13) { main = half3(0.69h, 0.22h, 0.105h); floor = half3(0.37h, 0.235h, 0.16h); }
    if (room == 2 || room == 5 || room == 8) { main = half3(0.06h, 0.27h, 0.56h); floor = half3(0.16h, 0.265h, 0.39h); }
    if (room == 3 || room == 10 || room == 12 || room == 14) { main = half3(0.72h, 0.43h, 0.085h); floor = half3(0.40h, 0.31h, 0.16h); }
    if (room == 4 || room == 6) { main = half3(0.09h, 0.39h, 0.45h); floor = half3(0.19h, 0.33h, 0.37h); }
    if (room == 7 || room == 9) { main = half3(0.255h, 0.18h, 0.46h); floor = half3(0.28h, 0.225h, 0.37h); }
    if (role < 1.5h) return main;
    if (role < 2.5h) return floor;
    if (role < 3.5h) return lerp(main, half3(0.63h, 0.54h, 0.41h), 0.6h);
    if (role < 4.5h) return main * 0.64h;
    if (role < 5.5h) return half3(0.68h, 0.29h, 0.14h);
    return lerp(main, half3(0.68h, 0.46h, 0.16h), 0.46h);
}

void ApplyPaintRushFactoryRegion(float3 positionWS, inout SurfaceData surfaceData)
{
    int room = _PR_FactoryOwner > 0.5 ? (int)_PR_FactoryOwner - 1 : PaintRushDistrict(positionWS);
    float4 wave = _PR_ObjectiveWaves[room];
    float dist = distance(positionWS, wave.xyz);
    float feather = 1.65;
    half front = wave.w > 0.0 ? 1.0h - smoothstep(max(0.0, wave.w - feather), wave.w, dist) : 0.0h;
    half restored = max(front, (half)_PR_ObjectiveRoom[room].x);
    half3 albedo = surfaceData.albedo;
    half luma = dot(albedo, half3(0.2126h, 0.7152h, 0.0722h));
    half3 gray = (0.09h + luma * 0.48h).xxx;
    half3 finalColor;
    if (_PR_FactoryOwner > 0.5h || _PR_FactoryRole < 0.5h)
    {
        finalColor = saturate(luma.xxx + (albedo - luma.xxx) * 1.13h) * 1.05h;
    }
    else
    {
        half3 finish = PaintRushIndustrialFinish(room, _PR_FactoryRole);
        finalColor = finish * lerp(0.65h, 1.35h, saturate(luma * 1.45h));
    }

    half edge = wave.w > 0.0 && _PR_ObjectiveRoom[room].x < 0.5
        ? smoothstep(wave.w - 1.3, wave.w - 0.65, dist)
            * (1.0h - smoothstep(wave.w - 0.6, wave.w, dist))
        : 0.0h;
    // A separate power surge celebrates restored areas without changing the regional reveal.
    half powered = _PR_FinalPowerWave.y * smoothstep(-3.0, 2.0, positionWS.z - _PR_FinalPowerWave.x);
    half surge = _PR_FinalPowerWave.y * saturate(1.0 - abs(positionWS.z - _PR_FinalPowerWave.x) / 3.0);
    half industrial = _PR_FactoryRole > 3.5h && _PR_FactoryRole < 5.5h ? 1.0h : .25h;
    surfaceData.albedo = lerp(gray, finalColor * (1.0h + .15h * powered), restored);
    surfaceData.emission = surfaceData.emission * restored
        + finalColor * (0.24h * edge + restored * (0.07h + .055h * powered + surge * industrial * .48h));
}