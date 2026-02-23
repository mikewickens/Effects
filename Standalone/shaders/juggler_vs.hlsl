// Juggler Full-Screen Triangle Vertex Shader — Standalone D3D11 port

cbuffer PerFrame : register(b0) {
    float4x4 _CameraTransform;
    float4x4 _GlobeRotations[3];   // 3 × 64 bytes = 192
    float3   _LightPosition;       // offset 256
    float    _AspectRatio;          // offset 268
    // ... rest not needed by VS
};

struct VSOutput {
    float4 position : SV_POSITION;
    float2 uv       : TEXCOORD0;
    float3 rayDir   : TEXCOORD1;
};

// Generate a full-screen triangle from vertex ID (0,1,2) — no vertex buffer needed
VSOutput main(uint vertexID : SV_VertexID) {
    VSOutput o;

    // Full-screen triangle trick: 3 verts cover the entire [-1,+1] clip space
    float2 uv = float2((vertexID << 1) & 2, vertexID & 2);
    o.position = float4(uv * 2.0 - 1.0, 0.0, 1.0);
    o.uv = uv;   // D3D clip-space Y is already bottom-up, no flip needed

    // Compute ray direction in world space (same FOV as Unity's JugglerHD)
    // NOTE: Do NOT normalize here — the fullscreen triangle has vertices at
    // UV (2,0) and (0,2) which are far outside [0,1]. Normalizing at the
    // vertex level breaks linear interpolation. The PS normalizes per-pixel.
    float2 ndc = o.uv * 2.0 - 1.0;
    float fov = 0.75;
    float3 localRay = float3(ndc.x * fov * _AspectRatio, ndc.y * fov, 1.0);
    o.rayDir = mul((float3x3)_CameraTransform, localRay);

    return o;
}
