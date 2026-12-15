#ifndef ZLIN_ATMOSPHERE_HOOKS_INCLUDED
#define ZLIN_ATMOSPHERE_HOOKS_INCLUDED

// Atmosphere module · hooks shared with the District shaders.
//
// District/Dusk, Pools and Cutaway pull this file in with #include_with_pragmas, which adds the global
// keyword below. AtmosphereDirector enables ZLIN_ATMOSPHERE and writes the globals every frame. Without a
// director the keyword is off and every hook below is the original blue-hour constant, so those shaders
// compile to the same code as before the module existed. RainStreaks only draws while a director
// runs, so it defines ZLIN_ATMOSPHERE_ALWAYS and ZLIN_ATMOSPHERE itself.

#ifndef ZLIN_ATMOSPHERE_ALWAYS
#pragma multi_compile _ ZLIN_ATMOSPHERE
#endif

float4 _AtmoAmbient;            // rgb ambient sky light, linear; a sunny city material response
float4 _AtmoKey;                // rgb key light: sun, twilight glow or moon, linear
float4 _AtmoHaze;               // rgb distance haze, a amount
float4 _AtmoSky;                // rgb sky tint in wet reflections, a glass reflection scale
float4 _AtmoLights;             // x street lamps, y windows, z vehicle lights, w entrances; 0 off, 1 on
float4 _AtmoWeather;            // x rain intensity, y wetness, z rain animation time (s), w haze start (m)
float4 _AtmoShelterMin[32];     // xyz lower local corner before yaw, w = sin(yaw)
float4 _AtmoShelterMax[32];     // xyz upper local corner before yaw, w = cos(yaw)
float  _AtmoShelterCount;

#if defined(ZLIN_ATMOSPHERE)

half3 AtmoAmbient()    { return (half3)_AtmoAmbient.rgb; }
float AtmoCityColour() { return _AtmoAmbient.a; }
half3 AtmoKey()        { return (half3)_AtmoKey.rgb; }
half3 AtmoHazeColor()  { return (half3)_AtmoHaze.rgb; }
float AtmoHazeAmount() { return _AtmoHaze.a; }
float AtmoHazeStart()  { return _AtmoWeather.w; }
half3 AtmoSkyTint()    { return (half3)_AtmoSky.rgb; }
float AtmoSkyScale()   { return _AtmoSky.a; }
float AtmoLamps()      { return _AtmoLights.x; }
float AtmoEntrances()  { return _AtmoLights.w; }
float AtmoRain()       { return _AtmoWeather.x; }
float AtmoWetness()    { return _AtmoWeather.y; }

float AtmoHash(float2 p)
{
    float3 v = frac(p.xyx * float3(.1031, .103, .0973));
    v += dot(v, v.yzx + 33.33);
    return frac((v.x + v.y) * v.z);
}

// 1 inside a covered room such as the café, 0 outdoors, with a 5 cm soft edge.
float AtmoShelter(float3 w)
{
    float inside = 0;
    [loop] for (int s = 0; s < min((int)_AtmoShelterCount, 32); s++)
    {
        float4 lo = _AtmoShelterMin[s], hi = _AtmoShelterMax[s];
        float3 q = w - (lo.xyz + hi.xyz) * .5;
        q.xz = float2(hi.w*q.x - lo.w*q.z, lo.w*q.x + hi.w*q.z);
        float3 d = (hi.xyz - lo.xyz) * .5 - abs(q);
        float e = min(d.x, min(d.y, d.z));
        inside = max(inside, saturate(e * 20 + .5));
    }
    return inside;
}

// Sheltered surfaces keep their original wet look but see no falling rain.
void AtmoGroundWater(float3 w, out float wet, out float rain)
{
    float s = AtmoShelter(w);
    wet = AtmoWetness() * (1 - s) + s;
    rain = AtmoRain() * (1 - s);
}
float AtmoSurfaceWet(float3 w) { float wet, rain; AtmoGroundWater(w, wet, rain); return wet; }
// Damp film: appears early while rain starts and stays until the surface is nearly dry.
float AtmoFilm(float wet)       { return smoothstep(0, .45, wet); }
// Puddle threshold: the original puddles at full wetness, only the deepest basins while drying.
float AtmoPuddleShift(float wet){ return (1 - wet) * .34; }
// Dry asphalt and paving read lighter than the original rain-darkened look.
float AtmoDryLift(float film)   { return 1 + .12 * (1 - film); }
// Headlight reflection of the player's car on the road.
float AtmoCarBeam(float film)   { return _AtmoLights.z * (1 - .6 * (1 - film)); }

// Scale for the glow channel of District geometry. Lights in covered rooms and traffic signals keep their glow.
float AtmoGlowScale(int kind, float glow, float3 w)
{
    if (glow <= 0) return 1;
    float s;
    if (kind == 5)
    {
        // Every pane gets its own switching threshold, so windows come on and go out one by one.
        float seed = AtmoHash(float2(glow * 61.7, glow * 13.3 + 4.1));
        float level = max(_AtmoLights.y, step(1, glow) * .3);   // shop fronts stay faintly lit by day
        s = saturate((level - seed * .8) * 5);
    }
    else if (abs(glow - 2.45) < .01) s = 1;                     // traffic signals
    else if (glow > 2.9 && glow < 3.3) s = 1 - .78 * (1 - _AtmoLights.z);  // head and tail lamps, daytime running level
    else s = 1 - .82 * (1 - _AtmoLights.x);                     // lamp heads and façade lamps
    float covered = AtmoShelter(w);
    return s * (1 - covered) + covered;
}

// Lit panes carry a warm vertex colour; switched off they show the cool glass of the unlit panes.
half3 AtmoWindowBase(half3 base, float glow, float scale)
{
    float lit = saturate(glow * 2.6 - .1);
    return lerp(base, half3(.16, .26, .36), lit * (1 - scale));
}

// Pixel-integrated coverage of a thin radial crest or trough. Widening a
// Gaussian without reducing its peak was making distant drops look like hail.
float AtmoRippleBand(float x, float halfWidth, float sampleRadius)
{
    return saturate((min(halfWidth, x + sampleRadius)
        - max(-halfWidth, x - sampleRadius)) / (2 * sampleRadius));
}

// One brief, jittered impact per cell. Signed contrast rather than light
// emitted by the ring: the shallow crest is followed by a darker trough.
float AtmoRainRipple(float2 xz, float up, float standing, float rain, float pixel)
{
    float mask = rain * standing * smoothstep(.60, .82, up) * (1 - smoothstep(.045, .135, pixel));
    if (mask <= .0001) return 0;
    float2 q = xz * 1.77 + float2(17.3, 9.1);
    float2 cell = floor(q);
    float a = AtmoHash(cell), b = AtmoHash(cell.yx + 7.31), c = AtmoHash(cell + 21.4);
    float age = frac(_AtmoWeather.z * (1.24 + .86 * c) + b);
    float fade = smoothstep(0, .13, age) * (1 - smoothstep(.42, .90, age));
    float chance = .23 + .66 * rain;
    float2 centre = (float2(a, b) - .5) * .43;
    float offset = length(frac(q) - .5 - centre) / 1.77 - (.019 + .117 * age);
    float footprint = max(.004, pixel * .5);
    float crest = AtmoRippleBand(offset, .008, footprint);
    float trough = AtmoRippleBand(offset + .024, .012, footprint);
    return mask * step(c, chance) * fade * (crest - .8 * trough);
}

// Ground light pools fade with the street lamps; dark contact shadows and lights in covered rooms stay.
float AtmoSpotScale(half3 vertexColour, float3 w)
{
    float bright = smoothstep(.3, .6, max(vertexColour.r, max(vertexColour.g, vertexColour.b)));
    float s = 1 - bright * (1 - _AtmoLights.x);
    float covered = AtmoShelter(w);
    return s * (1 - covered) + covered;
}

// Brightness of unlit geometry (the café's removable roof) relative to the original blue hour.
half3 AtmoUnlitTint()
{
    half3 legacy = half3(.26, .357, .58) + half3(.53, .357, .26) * .6;
    half3 now = (half3)_AtmoAmbient.rgb + (half3)_AtmoKey.rgb * .6;
    return clamp(now / legacy, .15, 3);
}

#else   // No director: the original constants, folded by the compiler exactly as before.

half3 AtmoAmbient()    { return half3(.26, .357, .58); }
float AtmoCityColour() { return 0; }
half3 AtmoKey()        { return half3(.53, .357, .26); }
half3 AtmoHazeColor()  { return half3(.19, .2, .29); }
float AtmoHazeAmount() { return .57; }
float AtmoHazeStart()  { return 41; }
half3 AtmoSkyTint()    { return half3(1, 1, 1); }
float AtmoSkyScale()   { return 1; }
float AtmoLamps()      { return 1; }
float AtmoEntrances()  { return 1; }
float AtmoRain()       { return 0; }
float AtmoWetness()    { return 1; }
float AtmoShelter(float3 w) { return 0; }
void AtmoGroundWater(float3 w, out float wet, out float rain) { wet = 1; rain = 0; }
float AtmoSurfaceWet(float3 w) { return 1; }
float AtmoFilm(float wet) { return 1; }
float AtmoPuddleShift(float wet) { return 0; }
float AtmoDryLift(float film) { return 1; }
float AtmoCarBeam(float film) { return 1; }
float AtmoGlowScale(int kind, float glow, float3 w) { return 1; }
half3 AtmoWindowBase(half3 base, float glow, float scale) { return base; }
float AtmoRainRipple(float2 xz, float up, float standing, float rain, float pixel) { return 0; }
float AtmoSpotScale(half3 vertexColour, float3 w) { return 1; }
half3 AtmoUnlitTint() { return half3(1, 1, 1); }

#endif
#endif
