// Who has light in Fathom: everything nearer to the Lamp Tower than the edge of the dark. Set by CityLights.
#ifndef CITY_POWER
#define CITY_POWER
float4 _CityTower;      // the tower in the world, w: metres from it up to which the lamps burn
float _CityLamp;        // the great lamp itself, 0..1

// seed 0..1: neighbours do not go out in the same moment, and splutter first
half CityOn(float3 ws, float seed)
{
    float edge = _CityTower.w - distance(ws.xz, _CityTower.xz) + (seed - 0.5) * 9.0; half on = saturate(edge * 0.8);
    if (on > 0.0 && edge < 7.0) on *= 0.35 + 0.65 * step(0.35, frac(sin(floor(_Time.y * 17.0) * 7.13 + seed * 91.7) * 437.5));
    return on;
}
half CityUpper(float3 ws) { return smoothstep(62.0, 50.0, distance(ws.xz, _CityTower.xz)); }
#endif
