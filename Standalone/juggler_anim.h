/* juggler_anim.h — CPU animation for the Juggler (port of JugglerHD.cs) */
#ifndef JUGGLER_ANIM_H
#define JUGGLER_ANIM_H

#include <math.h>
#include <string.h>

#ifndef M_PI
#define M_PI 3.14159265358979323846
#endif

/* ─── Vector / Matrix Math ─────────────────────────────────────────── */
typedef struct { float x, y, z; }    float3;
typedef struct { float m[4][4]; }    mat4;

static inline float3 v3(float x, float y, float z) { return (float3){x, y, z}; }
static inline float3 v3add(float3 a, float3 b)     { return v3(a.x+b.x, a.y+b.y, a.z+b.z); }
static inline float3 v3sub(float3 a, float3 b)     { return v3(a.x-b.x, a.y-b.y, a.z-b.z); }
static inline float3 v3scale(float3 a, float s)    { return v3(a.x*s, a.y*s, a.z*s); }
static inline float  v3dot(float3 a, float3 b)     { return a.x*b.x + a.y*b.y + a.z*b.z; }
static inline float  v3len(float3 a)               { return sqrtf(v3dot(a, a)); }
static inline float3 v3norm(float3 a) {
    float l = v3len(a);
    return l > 1e-12f ? v3scale(a, 1.0f/l) : v3(0,0,0);
}
static inline float3 v3cross(float3 a, float3 b) {
    return v3(a.y*b.z - a.z*b.y, a.z*b.x - a.x*b.z, a.x*b.y - a.y*b.x);
}
static inline float3 v3lerp(float3 a, float3 b, float t) {
    return v3(a.x + (b.x-a.x)*t, a.y + (b.y-a.y)*t, a.z + (b.z-a.z)*t);
}
static inline float  lerpf(float a, float b, float t) { return a + (b-a)*t; }
static inline float  clampf(float x, float lo, float hi) { return x < lo ? lo : (x > hi ? hi : x); }
static inline float  repeatf(float t, float len) {
    float r = fmodf(t, len);
    return r < 0.0f ? r + len : r;
}

static inline mat4 mat4_identity(void) {
    mat4 m; memset(&m, 0, sizeof(m));
    m.m[0][0] = m.m[1][1] = m.m[2][2] = m.m[3][3] = 1.0f;
    return m;
}

/* Euler angles (degrees) → rotation matrix (same order as Unity Quaternion.Euler) */
static inline mat4 mat4_euler(float3 eulerDeg) {
    float rx = eulerDeg.x * (float)(M_PI/180.0);
    float ry = eulerDeg.y * (float)(M_PI/180.0);
    float rz = eulerDeg.z * (float)(M_PI/180.0);
    float cx = cosf(rx), sx = sinf(rx);
    float cy = cosf(ry), sy = sinf(ry);
    float cz = cosf(rz), sz = sinf(rz);
    mat4 m; memset(&m, 0, sizeof(m));
    /* Unity order: Z then X then Y (intrinsic) */
    m.m[0][0] =  cy*cz + sy*sx*sz;
    m.m[0][1] = -cy*sz + sy*sx*cz;
    m.m[0][2] =  sy*cx;
    m.m[1][0] =  cx*sz;
    m.m[1][1] =  cx*cz;
    m.m[1][2] = -sx;
    m.m[2][0] = -sy*cz + cy*sx*sz;
    m.m[2][1] =  sy*sz + cy*sx*cz;
    m.m[2][2] =  cy*cx;
    m.m[3][3] = 1.0f;
    return m;
}

/* ─── Sphere Struct (must match GPU layout) ────────────────────────── */
/* 32 bytes total — matches the StructuredBuffer<PerfectSphere> in the PS */
typedef struct {
    float3  position;        /* 12 */
    float   radius;          /*  4 */
    int     material;        /*  4 */
    float   _pad[3];         /* 12  → total 32 */
} PerfectSphere;

#define NUM_SPHERES 83
#define FLOOR_Y (-0.4755597f)

/* ─── Juggler State ────────────────────────────────────────────────── */
typedef struct {
    /* Outputs — upload to GPU each frame */
    PerfectSphere spheres[NUM_SPHERES];
    mat4          globeMatrices[3];

    /* Internal state */
    int     sphereIndex;
    float   smoothTime;
    float   time;
    float   prevTime;
    float3  globeRotations[3];

    /* Configurable parameters */
    float   speed;
    int     glassSpheres;       /* 0 = chrome, 1 = glass, 2 = checkered */
    int     cubeGlobes;         /* 0 = sphere, 1 = cube, 2 = club, 3 = cycle */
    int     colorCycle;
    int     plasmaFloor;
    float   colorCycleSpeed;
    float   plasmaSpeed;
    float   plasmaScale;
} JugglerState;

/* ─── Internal helpers ─────────────────────────────────────────────── */
static void jug_addSphere(JugglerState *js, float3 pos, float radius, int material) {
    if (js->sphereIndex >= NUM_SPHERES) return;
    PerfectSphere *s = &js->spheres[js->sphereIndex++];
    s->position = pos;
    s->radius   = radius;
    s->material = material;
    s->_pad[0] = s->_pad[1] = s->_pad[2] = 0.0f;
}

static void jug_addSphereArray(JugglerState *js, float3 pos, float3 posDelta,
                               int count, float startR, float endR, int mat, int truncate) {
    for (int i = 0; i < count - truncate; i++) {
        float t = (float)i / (float)(count - 1);
        float3 p = v3add(pos, v3scale(posDelta, t));
        jug_addSphere(js, p, lerpf(startR, endR, t), mat);
    }
}

static void jug_updateBody(JugglerState *js, float3 bodyPos, float3 bodyVector) {
    jug_addSphereArray(js, bodyPos, bodyVector, 7, 0.07f, 0.097f, 0, 0);
}

static void jug_updateArmNew(JugglerState *js,
    float3 bodyPos, float3 bodyDir, float3 bodyTangent, float leftRight, float time,
    float3 handPos1, float3 handPos2, float3 elbowPos1, float3 elbowPos2)
{
    float f = time * (float)M_PI * 2.0f;
    float3 shoulder = v3add(v3add(bodyPos, v3scale(bodyDir, 0.216f)),
                            v3scale(bodyTangent, 0.084f * leftRight));
    float  blend = sinf(f) * 0.5f + 0.5f;
    float3 elbow = v3lerp(elbowPos1, elbowPos2, blend);
    jug_addSphereArray(js, shoulder, v3sub(elbow, shoulder), 8, 0.023f, 0.023f, 1, 1);
    float3 hand = v3lerp(handPos1, handPos2, blend);
    jug_addSphereArray(js, elbow, v3sub(hand, elbow), 11, 0.022f, 0.012f, 1, 0);
}

static void jug_updateLegNew(JugglerState *js,
    float3 bodyPos, float3 bodyDir, float3 tangentDir, float leftRight, float time,
    float3 footPos, float3 kneePos1, float3 kneePos2)
{
    float3 hip = v3add(v3scale(v3(0,1,0), -0.04284833f),
                       v3scale(v3(1,0,0), 0.072f * leftRight));
    hip = v3add(bodyPos, hip);
    float f = (time + 0.0f) * (float)M_PI * 2.0f;
    float blend = cosf(f) * 0.5f + 0.5f;
    float3 knee = v3lerp(kneePos1, kneePos2, blend);
    jug_addSphereArray(js, hip, v3sub(knee, hip), 8, 0.024f, 0.024f, 1, 1);
    jug_addSphereArray(js, knee, v3sub(footPos, knee), 9, 0.024f, 0.011f, 1, 0);
}

static float3 jug_globePos(float t, float height) {
    float num  = 0.18f;
    float num2 = -7.85f;
    float num3 = (-num2) * 0.5f * t + 0.5f * num2 * (t * t);
    return v3(0.01144838f - num + t * num * 2.0f,
              -0.061f + num3 * height,
              0.1596958f);
}

static void jug_updateGlobes(JugglerState *js, float time) {
    float num = 0.49f;
    for (int i = 0; i < 3; i++) {
        float num2 = repeatf(time + (float)i, 3.0f);
        float num3 = num;
        float num4 = 1.0f;
        if (num2 >= 2.0f) {
            num3 *= 0.25f;
            num2 = 3.0f - num2;
            num4 = -1.0f;
        } else {
            num2 *= 0.5f;
        }
        float dt = time - js->prevTime;
        js->globeRotations[i].x += num4 * dt * 97.0f;
        js->globeRotations[i].y += num4 * dt * 61.0f;
        /* .z stays 0 */
        js->globeMatrices[i] = mat4_euler(js->globeRotations[i]);
        float3 pos = jug_globePos(num2, num3);
        jug_addSphere(js, pos, 0.072f, 4);
    }
    js->prevTime = time;
}

/* ─── Public API ───────────────────────────────────────────────────── */

static void juggler_init(JugglerState *js) {
    memset(js, 0, sizeof(*js));
    js->speed           = 1.0f;
    js->glassSpheres    = 0;
    js->cubeGlobes      = 3;      /* default: cycle through shapes */
    js->colorCycle      = 1;
    js->plasmaFloor     = 0;
    js->colorCycleSpeed = 0.5f;
    js->plasmaSpeed     = 1.0f;
    js->plasmaScale     = 2.0f;
}

/* Call once per frame with delta-time in seconds.  Fills js->spheres[] and js->globeMatrices[]. */
static void juggler_update(JugglerState *js, float dt) {
    js->sphereIndex = 0;

    js->smoothTime += dt * 1.25f * js->speed;

    /* Quantise to 24 fps (same as Unity's frameMotion=true) */
    js->time = floorf(js->smoothTime * 24.0f) / 24.0f;

    float time = js->time;

    /* Body position & direction (same math as JugglerHD.UpdateJuggler) */
    float num3 = cosf(time * (float)M_PI * 2.0f) * 0.0112f + 0.0028f;
    float3 bodyPos = v3(
        lerpf(-0.0113f, 0.0f, sinf(time * (float)M_PI * 2.0f) * 0.5f + 0.5f),
        num3 - 0.0888f,
        0.0038f
    );

    float f = sinf(time * (float)M_PI * 2.0f) * 0.0333f + 0.0379f;
    float3 rawDir  = v3(sinf(f), cosf(f), -0.0435f);
    float3 bodyDir = v3norm(rawDir);
    float3 bodyTangent = v3(bodyDir.y, -bodyDir.x, 0.0f);
    float3 bodyVector  = v3scale(bodyDir, 0.155f);

    /* Body */
    jug_updateBody(js, bodyPos, bodyVector);

    /* Neck + Head */
    float3 neckPos = v3add(bodyPos, v3scale(bodyDir, 0.265f));
    jug_addSphere(js, neckPos, 0.0225f, 1);

    float3 headPos = v3add(neckPos, v3scale(bodyDir, 0.073f));
    jug_addSphere(js, headPos, 0.06f, 2);

    /* Hair */
    float3 hairPos = v3add(v3add(headPos, v3scale(bodyDir, 0.005f)), v3(0, 0, -0.005f));
    jug_addSphere(js, hairPos, 0.06f, 5);

    /* Eyes */
    float3 eyeBase = v3add(v3add(headPos, v3scale(bodyDir, -0.001f)), v3(0, 0, 0.048f));
    jug_addSphere(js, v3add(eyeBase, v3scale(bodyTangent, -0.023f)), 0.018f, 3);
    jug_addSphere(js, v3add(eyeBase, v3scale(bodyTangent,  0.023f)), 0.018f, 3);

    /* Left arm */
    jug_updateArmNew(js, bodyPos, bodyDir, bodyTangent, -1.0f, time,
        v3(-0.205701f, -0.1631963f, 0.1747626f),   /* handPos1 */
        v3(-0.1723142f, -0.1046455f, 0.162622f),    /* handPos2 */
        v3(-0.1330711f, -0.06090057f, -0.03502348f),/* elbowPos1 */
        v3(-0.1638542f, -0.06170889f, -0.04937344f) /* elbowPos2 */
    );

    /* Right arm */
    jug_updateArmNew(js, bodyPos, bodyDir, bodyTangent, 1.0f, time,
        v3(0.267135f, -0.1515718f, 0.1650455f),
        v3(0.1993796f, -0.09376357f, 0.1693054f),
        v3(0.2059535f, -0.06695729f, -0.06494752f),
        v3(0.2139776f, -0.06065086f, -0.04810308f)
    );

    /* Left leg */
    jug_updateLegNew(js, bodyPos, bodyDir, bodyTangent, -1.0f, time,
        v3(-0.085f, -0.4639091f, -0.035f),
        v3(-0.0718934f, -0.2919172f, -4.939138e-07f),
        v3(-0.06947324f, -0.2921065f, -0.02101809f)
    );

    /* Right leg */
    jug_updateLegNew(js, bodyPos, bodyDir, bodyTangent, 1.0f, time,
        v3(0.06f, -0.463551f, 0.056f),
        v3(0.06099774f, -0.2860187f, 0.09104142f),
        v3(0.07063742f, -0.2921929f, 0.05820643f)
    );

    /* Globes */
    jug_updateGlobes(js, time);

    /* Zero-out any unused sphere slots */
    for (int i = js->sphereIndex; i < NUM_SPHERES; i++) {
        memset(&js->spheres[i], 0, sizeof(PerfectSphere));
    }
}

#endif /* JUGGLER_ANIM_H */
