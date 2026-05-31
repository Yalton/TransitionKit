shader_type canvas_item;

// 2D kaleidoscopic tunnel — radial fold + scale-periodic infinite zoom.
// Uniform names preserved for scene compat.
uniform float speed : hint_range(0.01, 0.5) = 0.08;
uniform float alpha : hint_range(0.0, 1.0) = 1.0;
uniform vec3 color_a : source_color = vec3(0.55, 0.15, 0.75);
uniform vec3 color_b : source_color = vec3(0.15, 0.45, 0.85);
uniform vec3 color_c : source_color = vec3(0.1, 0.75, 0.55);
uniform vec3 color_d : source_color = vec3(0.85, 0.25, 0.45);
uniform vec3 void_color : source_color = vec3(0.04, 0.01, 0.08);
uniform float brightness : hint_range(0.1, 2.5) = 1.0;
uniform float distortion : hint_range(0.0, 0.3) = 0.08;
uniform float dither_amount : hint_range(0.0, 0.15) = 0.0; // unused, kept for scene compat

float hash2(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float vnoise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash2(i);
    float b = hash2(i + vec2(1.0, 0.0));
    float c = hash2(i + vec2(0.0, 1.0));
    float d = hash2(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

float fbm(vec2 p) {
    float v = 0.0;
    float amp = 0.5;
    mat2 rot = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8));
    for (int i = 0; i < 6; i++) {
        v += amp * vnoise(p);
        p = rot * p * 2.1 + vec2(37.0, 17.0);
        amp *= 0.5;
    }
    return v;
}

vec2 rot2(vec2 v, float a) {
    float c = cos(a); float s = sin(a);
    return vec2(v.x * c - v.y * s, v.x * s + v.y * c);
}

// Sample the kaleidoscopic noise field at a given zoom phase in [0,1)
vec3 sample_layer(vec2 uv_base, float rtime, float zphase, float zperiod, float dist) {
    float zoom = exp2(zphase * zperiod);
    vec2 uv = uv_base / zoom;

    float r0 = length(uv);
    float a0 = atan(uv.y, uv.x);
    a0 += 0.6 * sin(r0 * 12.0 - rtime * 0.8);
    uv = vec2(cos(a0), sin(a0)) * r0;

    float w1 = sin(uv.y * 22.0 + rtime * 0.7);
    float w2 = cos(uv.x * 18.0 - rtime * 0.5);
    uv += vec2(w1, w2) * dist * r0;

    uv.x = abs(uv.x);
    float r = length(uv);
    float a = atan(uv.y, uv.x);
    float SEG = TAU / 6.0;
    a = mod(a + rtime * 0.05, SEG);
    a = abs(a - SEG * 0.5);
    uv = vec2(cos(a), sin(a)) * r;

    uv = rot2(uv, rtime * 0.04);

    vec2 np = uv * 8.0;
    float n1 = fbm(np);
    float n2 = fbm(np * 2.3 + vec2(rtime * 0.1, -rtime * 0.08));
    float ridge = 1.0 - abs(n2 - 0.5) * 2.0;
    ridge = pow(ridge, 3.0);

    return vec3(n1, n2, ridge);
}

void fragment() {
    vec2 uv = UV - 0.5;
    float raw_time = TIME;

    // Two zoom layers offset by half a cycle, crossfaded by triangle weights —
    // while one layer snaps from max zoom back to 1, the other is at midpoint
    // with full weight. Result: truly seamless continuous zoom.
    float ZPERIOD = 2.0;
    float zcycle = raw_time * speed * 1.5;
    float fA = fract(zcycle);
    float fB = fract(zcycle + 0.5);

    // triangle weight: 1 at phase 0.5, 0 at phase 0 and 1 (where that layer snaps)
    float wA = 1.0 - abs(2.0 * fA - 1.0);
    float wB = 1.0 - abs(2.0 * fB - 1.0);
    float wSum = wA + wB;
    wA /= wSum;
    wB /= wSum;

    vec3 lA = sample_layer(uv, raw_time, fA, ZPERIOD, distortion);
    vec3 lB = sample_layer(uv, raw_time, fB, ZPERIOD, distortion);
    vec3 layer = lA * wA + lB * wB;

    float n1 = layer.x;
    float n2 = layer.y;
    float ridge = layer.z;
    float detail = clamp(n1 * 0.7 + n2 * 0.3, 0.0, 1.0);

    vec3 col = mix(color_a, color_b, smoothstep(0.2, 0.7, n1));
    col = mix(col, color_c, smoothstep(0.4, 0.9, n2));
    col = mix(col, color_d, ridge * 0.6);

    float vig = smoothstep(0.9, 0.15, length(UV - 0.5) * 1.6);
    col = mix(void_color, col, vig);

    col *= (0.35 + 0.8 * detail) * brightness;
    col = col / (col + vec3(0.85));

    float lum = dot(col, vec3(0.299, 0.587, 0.114));
    col = mix(vec3(lum), col, 0.75);

    COLOR = vec4(col, alpha);
}
