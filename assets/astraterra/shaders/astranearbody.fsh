#version 330 core
in vec3 sight;
flat in vec3 east;
flat in vec3 meridian;
layout(location = 0) out vec4 outColor;
layout(location = 1) out vec4 outGlow;
#if SSAOLEVEL > 0
layout(location = 2) out vec4 outGNormal;
layout(location = 3) out vec4 outGPosition;
#endif

uniform sampler2D surfaceTex;
uniform sampler2D ringTex;
uniform vec4 body;
uniform vec3 rightAxis;
uniform vec3 upAxis;
uniform vec3 pole;
uniform vec3 sunDir;
uniform vec4 material; // brightness, horizon fade, daylight, spin in turns
uniform float discFraction;
uniform int mapped;
uniform int ringPass;
uniform vec4 ring; // inner, outer, division, opacity
uniform vec4 ringBody;
uniform vec3 ringPole;
uniform int count;
uniform vec4 casters[16];

const float pi = 3.14159265;
const float solarSlope = 0.00462516;

// Exact overlap of the projected solar disc and the intervening body.
// Only partial contacts pay for the two circular segments.
float transmission(vec3 p, vec4 caster, float pixel) {
    vec3 delta = caster.xyz - p;
    float along = dot(delta,sunDir);
    if (along <= 0.0) return 1.0;
    vec3 lateral = delta - along * sunDir;
    float d2 = dot(lateral,lateral);
    float r = caster.w;
    float s = length(vec2(along * solarSlope, .55 * pixel));
    if (d2 >= (r+s)*(r+s)) return 1.0;
    if (d2 <= (r-s)*(r-s)) return r >= s ? 0.0 : 1.0 - r*r/(s*s);
    float d = sqrt(d2);
    vec2 k = clamp((d2 + vec2(s*s-r*r,r*r-s*s))/(2.0*d*vec2(s,r)), -1.0, 1.0);
    vec2 area = acos(k) - k*sqrt(max(vec2(0),1.0-k*k));
    return clamp(1.0 - dot(area,vec2(1.0,r*r/(s*s)))/pi,0.0,1.0);
}

vec4 band(float r) {
    if (r < ring.x || r > ring.y) return vec4(0);
    float width = ring.y-ring.x;
    if (ring.z > ring.x && ring.z < ring.y && abs(r-ring.z)<width*.025) return vec4(0);
    float size = float(textureSize(ringTex,0).x);
    float u = ((r-ring.x)/width*(size-1.0)+.5)/size;
    vec4 value = textureLod(ringTex,vec2(u,.5),0.0);
    value.a *= ring.w;
    return value;
}

// Account for the sun's angular width, including the long footprint at grazing incidence.
float ringLight(vec3 p) {
    if (ring.w <= 0.0) return 1.0;
    float incidence = dot(sunDir,ringPole);
    if (abs(incidence) < 1e-6) return 1.0;
    float d = dot(ringBody.xyz-p,ringPole)/incidence;
    if (d <= 0.0) return 1.0;
    float r = length(p+d*sunDir-ringBody.xyz)/ringBody.w;
    float h = solarSlope*d/(ringBody.w*abs(incidence));
    if (r < ring.x-h || r > ring.y+h) return 1.0;
    return 1.0 - .25*band(r).a - .225*(band(r-.4*h).a+band(r+.4*h).a)
               - .15*(band(r-.8*h).a+band(r+.8*h).a);
}

// Return signed distance to the same apparent disc as the sky catalog, in world units.
float limb(vec3 ray, vec4 globe, out float along) {
    along = dot(globe.xyz,ray);
    return length(globe.xyz-along*ray)-globe.w*along/length(globe.xyz);
}

vec4 drawRing(vec3 ray, float pixel) {
    float view = dot(ray,ringPole);
    if (abs(view)<1e-7) discard;
    float depth = dot(ringBody.xyz,ringPole)/view;
    if (depth <= 0.0) discard;
    vec3 p = depth*ray;
    float r = length(p-ringBody.xyz)/ringBody.w;
    float dr = min(.25*(ring.y-ring.x), fwidth(r));
    vec4 tex = .5*band(r) + .25*(band(r-.35*dr)+band(r+.35*dr));
    if (tex.a <= 0.0) discard;
    float lit = 1.0;
    for(int i=0; i<count; ++i) {
        float along;
        float edge = limb(ray,casters[i],along);
        if (along>0.0 && along<depth) {
            float aa = max(1e-8,pixel*along*.6);
            tex.a *= smoothstep(-aa,aa,edge);
        }
        lit *= transmission(p,casters[i],depth*pixel);
    }
    float incidence = dot(sunDir,ringPole);
    float scatter = .3+.7*sqrt(abs(incidence));
    if (incidence<0.0) scatter *= 1.0-.7*ring.w;
    return vec4(tex.rgb*(.055+material.x*scatter*lit),tex.a*material.y);
}

vec4 drawGlobe(vec3 ray, float pixel) {
    float distanceToBody = length(body.xyz);
    vec3 toward = -body.xyz/distanceToBody;
    float forward = dot(ray,-toward);
    vec3 offset = (ray/forward+toward)*(distanceToBody/body.w);
    float dist = length(offset);
    float aa = max(1e-7, pixel*distanceToBody/body.w*.6);
    float coverage = 1.0-smoothstep(1.0-aa,1.0+aa,dist);
    // Keep the catalog's tangent radius for exact contact with the legacy
    // silhouette. The visible surface normal follows the curved, near hemisphere.
    float along = dot(body.xyz,ray);
    vec3 delta = along*ray-body.xyz;
    float actual = body.w*inversesqrt(1.0+body.w*body.w/(distanceToBody*distanceToBody));
    vec3 normal = normalize(delta-ray*sqrt(max(0.0,actual*actual-dot(delta,delta))));
    vec3 point = body.xyz+body.w*normal;
    vec3 albedo;
    if (mapped != 0) {
        float u = atan(dot(normal,east),dot(normal,meridian))/(2.0*pi)+.5-material.w;
        float v = .5-asin(clamp(dot(normal,pole),-1.0,1.0))/pi;
        float halfRow = .5/float(textureSize(surfaceTex,0).y);
        vec2 uv = vec2(u,clamp(v,halfRow,1.0-halfRow));
        vec2 dx = dFdx(uv), dy = dFdy(uv);
        dx.x -= round(dx.x);
        dy.x -= round(dy.x);
        albedo = textureGrad(surfaceTex,vec2(fract(u),uv.y),dx,dy).rgb;
    } else {
        vec2 uv = vec2(dot(offset,rightAxis),-dot(offset,upAxis));
        // The silhouette comes from geometry, not the rectangular bitmap's transparent edge.
        albedo = texture(surfaceTex,.5+.5*discFraction*uv/max(1.0,dist/.97)).rgb;
    }
    if (coverage <= 0.0) discard;
    float lit = ringLight(point);
    for(int i=0; i<count; ++i) {
        // Opaque nighttime moons already cover the globe. A second cut at
        // their antialiased edge would show sky through the contact.
        if (material.z>0.0) {
            float z;
            float edge = limb(ray,casters[i],z);
            if (z>0.0 && z<along && edge < -pixel*z*.6) discard;
        }
        lit *= transmission(point,casters[i],pixel*distanceToBody);
    }
    float cosine = dot(normal,sunDir);
    float diffuse = sqrt(max(0.0,cosine)) * smoothstep(-.08,.1,cosine);
    float light = material.x*(.055+.945*lit*diffuse);
    float sky = .45*material.z;
    float opacity = clamp((1.45*light-sky)/(1.0-sky)+1.0-material.z,0.,1.);
    if(dot(ray,sunDir)>.999988) opacity=1.0;
    return vec4(albedo*light,coverage*material.y*opacity);
}

void main() {
    vec3 ray = normalize(sight);
    float pixel = max(length(dFdx(ray)),length(dFdy(ray)));
    if (ringPass == 0) outColor = drawGlobe(ray,pixel);
    else outColor = drawRing(ray,pixel);
    if (outColor.a < .001) discard;
    outGlow = vec4(0,0,0,outColor.a);
#if SSAOLEVEL > 0
    outGNormal = vec4(0);
    outGPosition = vec4(0,0,0,1);
#endif
}
