// The old-monitor look of the glass area of the HUD, plus short bursts for mission events. Driven by PostProcess.cs.
// All strengths are 0-1 and 0 switches that part off. Everything outside Glass (the casing, the pills, the HIM dial) is untouched.
#if OPENGL
	#define SV_POSITION POSITION
	#define PS_SHADERMODEL ps_3_0
#else
	#define PS_SHADERMODEL ps_4_0_level_9_3
#endif

// The finished 1920x1080 frame, set by SpriteBatch
sampler2D SceneSampler : register(s0);

// Size of the frame in pixels
float2 Resolution;
// Glass area as a fraction of the frame: x, y, width, height
float4 Glass;
// Seconds, wrapped by the caller so the noise keeps its precision
float Time;

float Scanlines;
float Curvature;
float Glow;
float Vignette;
float Noise;

// Event bursts, fading out from 1
float RedPulse;
float StaticBurst;
float Glitch;

// Keep in step with PostProcess.MAXBEND, which bends the mouse the same way
static const float MaxBend = 0.06;

struct PixelInput
{
	float4 Position : SV_POSITION;
	float4 Color : COLOR0;
	float2 TextureCoordinates : TEXCOORD0;
};

float Hash(float2 p)
{
	return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
}

// 1 in the four corners of the glass rectangle that the casing's stepped corners reach into (24 px each way), 0 elsewhere
float CasingCorner(float2 g)
{
	float2 fromEdge = min(g, 1.0 - g) * Resolution * Glass.zw;
	return step(fromEdge.x, 24.0) * step(fromEdge.y, 24.0);
}

// Glass position (0-1) to a colour of the frame, kept half a pixel inside the glass so the casing never bleeds in
float3 Scene(float2 g)
{
	float2 edge = 0.5 / (Resolution * Glass.zw);
	return tex2D(SceneSampler, Glass.xy + clamp(g, edge, 1.0 - edge) * Glass.zw).rgb;
}

float4 MainPS(PixelInput input) : COLOR
{
	float2 uv = input.TextureCoordinates;
	float4 casing = tex2D(SceneSampler, uv);

	float2 g = (uv - Glass.xy) / Glass.zw;
	float2 inside = step(0.0, g) * step(g, 1.0);
	float onGlass = inside.x * inside.y * (1.0 - CasingCorner(g));

	// Barrel curvature: lines bow outwards, the middles of the edges stay where they are
	float2 c = g * 2.0 - 1.0;
	float2 bent = c * (1.0 + Curvature * MaxBend * c.yx * c.yx);
	float2 p = bent * 0.5 + 0.5;
	float2 visible = step(0.0, p) * step(p, 1.0);

	// Glitch: some bands of rows jump sideways, with the colours pulled apart
	float tick = floor(Time * 14.0);
	float band = floor(p.y * 28.0);
	float jump = (Hash(float2(band, tick)) - 0.5) * step(0.55, Hash(float2(tick, band + 3.0)));
	float2 q = p + float2(jump * 0.12 * Glitch, 0.0);
	float split = 0.006 * Glitch;
	float3 color = float3(Scene(q + float2(split, 0.0)).r, Scene(q).g, Scene(q - float2(split, 0.0)).b);

	// Phosphor glow: light spilling over from the neighbourhood
	float2 px = 1.0 / (Resolution * Glass.zw);
	float3 spill = Scene(q + px * float2(2.0, 0.0)) + Scene(q - px * float2(2.0, 0.0))
	             + Scene(q + px * float2(0.0, 2.0)) + Scene(q - px * float2(0.0, 2.0))
	             + Scene(q + px * float2(4.0, 4.0)) + Scene(q + px * float2(-4.0, 4.0))
	             + Scene(q + px * float2(4.0, -4.0)) + Scene(q + px * float2(-4.0, -4.0));
	color += spill * 0.125 * Glow * 0.9;

	// Scanlines: one per HUD art pixel (4 px)
	float wave = 0.5 + 0.5 * cos(p.y * Resolution.y * Glass.w * 6.2831853 / 4.0);
	color *= 1.0 - Scanlines * 0.55 * wave;

	// Darker towards the corners
	float2 v = c * c;
	color *= 1.0 - Vignette * 0.75 * saturate(v.x * v.y + 0.25 * (v.x * v.x + v.y * v.y) - 0.12);

	// Noise, and a slow brightness wobble of at most 2% (never a hard flicker)
	float grain = Hash(p + frac(Time * float2(0.71, 0.37)));
	color += (grain - 0.5) * 0.14 * Noise;
	color *= 1.0 + 0.02 * Noise * sin(Time * 9.0);

	// Event bursts
	float snow = Hash(floor(p * Resolution * Glass.zw / 3.0) + tick);
	color = lerp(color, snow.xxx * 0.8, StaticBurst * 0.75);
	float redEdge = 0.35 + 0.65 * saturate(max(v.x, v.y));
	color = lerp(color, color * 0.6 + float3(0.45, 0.0, 0.02), RedPulse * redEdge);

	color *= visible.x * visible.y * (1.0 - CasingCorner(p));
	return float4(lerp(casing.rgb, color, onGlass), 1.0);
}

technique CRT
{
	pass P0
	{
		PixelShader = compile PS_SHADERMODEL MainPS();
	}
};
