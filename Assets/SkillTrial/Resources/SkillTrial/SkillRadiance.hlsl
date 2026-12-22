#ifndef PNVD_SKILL_RADIANCE_INCLUDED
#define PNVD_SKILL_RADIANCE_INCLUDED
// View coordinates retain the depth from the Blender pass. This transform
// is an orthogonal rotation, so distances are still in world metres.
int _SectLightCount;
float4 _SectLightPoint[8]; // xyz = position, w = inverse squared radius
float4 _SectLightRGB[8];

half3 SectRadiance(float3 positionWS)
{
    float3 sum = 0;
    [loop] for (int i = 0; i < _SectLightCount; ++i)
    {
        float3 delta = positionWS - _SectLightPoint[i].xyz;
        float edge = saturate(1 - dot(delta,delta) * _SectLightPoint[i].w);
        sum += _SectLightRGB[i].rgb * (edge * edge * edge);
    }
    // Shoulder for overlapping strikes. Preserve the hue of the brightest source.
    return sum / (1 + .44 * max(max(sum.r,sum.g),sum.b));
}
#endif
