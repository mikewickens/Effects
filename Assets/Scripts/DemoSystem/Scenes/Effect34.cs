using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect34 : MonoBehaviour, IDemoScene
    {

        [StructLayout(LayoutKind.Sequential)]
        private struct PerfectSphere
        {
            public Vector3 position;
            public float radius;
            public int material;
        }

        public string SceneId => "effect34";
        public string DisplayName => "Effect 34";

        [Header("Description")]
        public string description = "Ray-traced Amiga juggler with PBR area lights and bloom";

        [Header("Duration")]
        [Range(1f, 120f)] public float playDuration = 30f;

        [Header("Speed")]
        [Range(0.1f, 10f)] public float speed = 1f;
        public bool frameMotion = true;

        [Header("Globe Mode")]
        [Tooltip("0=Chrome, 1=Glass")]
        public int glassSpheres = 0;

        [Header("Blue Area Light")]
        public Color blueLight = new Color(0.16f, 0.26f, 1.0f, 1f);
        public float blueLightIntensity = 3.5f;
        public float blueLightYaw = 135f;
        public float blueLightDistance = 2.2f;
        public float blueLightHeight = 0.2f;

        [Header("Red Area Light")]
        public Color redLight = new Color(1.0f, 0.16f, 0.16f, 1f);
        public float redLightIntensity = 3.5f;
        public float redLightYaw = -135f;
        public float redLightDistance = 1.8f;
        public float redLightHeight = 0.2f;

        [Header("Key Light (warm white from above)")]
        public Color keyLight = new Color(1.0f, 0.95f, 0.85f, 1f);
        public float keyLightIntensity = 2.5f;
        public float keyLightHeight = 2.5f;
        public float keyLightForward = -0.8f;

        [Header("Area Light Panel Size")]
        public float panelHalfWidth = 0.15f;
        public float panelHalfHeight = 0.6f;

        [Header("Floor")]
        public Color floorColor1 = new Color(0.08f, 0.08f, 0.10f, 1f);
        public Color floorColor2 = new Color(0.04f, 0.04f, 0.06f, 1f);
        public float floorMetallic = 0.30f;
        public float floorRoughness = 0.25f;

        [Header("Bloom")]
        [Range(0, 12)] public float bloomIntensity = 2.5f;
        [Range(0, 3)]  public float bloomThreshold = 0.40f;
        [Range(1, 6)]  public int   bloomIterations = 4;

        [Header("Camera")]
        public float camDistance = 1.015f;
        public float camHeight = 0.0f;
        public float camYaw = -45f;
        public float camFOV = 73.7398f;
        public float orbitSpeed = 0f;
        public float camTargetYOffset = -0.0177f;
        public bool useFixedAspect = true;
        public float fixedAspect = 1.7777778f;

        private Material _jugglerMat;
        private Material _bloomMat;
        private static ComputeBuffer _sphereBuffer;
        private static PerfectSphere[] _sphereList = new PerfectSphere[83];

        private float _smoothTime;
        private float _time;
        private float _prevTime;
        private int _sphereIndex;

        private Matrix4x4[] _globeMatrices = new Matrix4x4[3];
        private Vector3[] _globeRotations = new Vector3[3];

        private RenderTexture[] _bloomTemps;

        public void Init()
        {

        }

        public void Resize(int w, int h)
        {
            EnsureBuilt();
        }

        public void UpdateScene(float dt)
        {
            EnsureBuilt();
            _smoothTime += dt * speed;

            if (frameMotion)
                _time = Mathf.Floor(_smoothTime * 24f) / 24f;
            else
                _time = _smoothTime;

            UpdateJuggler(_time);
            _prevTime = _time;

            if (_sphereBuffer != null)
                _sphereBuffer.SetData(_sphereList);
        }

        public void RenderToTexture(RenderTexture target)
        {
            EnsureBuilt();
            if (_jugglerMat == null) { Graphics.Blit(Texture2D.blackTexture, target); return; }

            float aspect = useFixedAspect
                ? fixedAspect
                : (float)target.width / Mathf.Max(1, target.height);

            float yawRad = (camYaw + _smoothTime * orbitSpeed * 360f) * Mathf.Deg2Rad;
            Vector3 camPos = new Vector3(
                Mathf.Sin(yawRad) * camDistance,
                camHeight,
                Mathf.Cos(yawRad) * camDistance
            );
            Vector3 lookTarget = new Vector3(0f, camTargetYOffset, 0f);
            Quaternion camRot = Quaternion.LookRotation((lookTarget - camPos).normalized, Vector3.up);
            Matrix4x4 camMatrix = Matrix4x4.TRS(camPos, camRot, Vector3.one);

            _jugglerMat.SetFloat("_AspectRatio", aspect);
            _jugglerMat.SetFloat("_CameraFov", camFOV);
            _jugglerMat.SetMatrix("_CameraTransform", camMatrix);
            _jugglerMat.SetFloat("_ExternalTime", _time);
            _jugglerMat.SetFloat("_Fade", 0f);
            _jugglerMat.SetInt("_GlassSpheres", glassSpheres);
            _jugglerMat.SetMatrixArray("_GlobeRotations", _globeMatrices);

            float blueRad = blueLightYaw * Mathf.Deg2Rad;
            Vector3 bluePos = new Vector3(
                Mathf.Sin(blueRad) * blueLightDistance,
                blueLightHeight,
                Mathf.Cos(blueRad) * blueLightDistance
            );
            Vector3 blueForward = -bluePos.normalized;
            blueForward.y = 0; blueForward.Normalize();
            Vector3 blueRight = Vector3.Cross(Vector3.up, blueForward).normalized;
            Vector3 blueUp = Vector3.up;

            _jugglerMat.SetVector("_Light0Pos", bluePos);
            _jugglerMat.SetVector("_Light0Color", (Vector4)(blueLight * blueLightIntensity));
            _jugglerMat.SetVector("_Light0Right", blueRight);
            _jugglerMat.SetVector("_Light0Up", blueUp);

            float redRad = redLightYaw * Mathf.Deg2Rad;
            Vector3 redPos = new Vector3(
                Mathf.Sin(redRad) * redLightDistance,
                redLightHeight,
                Mathf.Cos(redRad) * redLightDistance
            );
            Vector3 redForward = -redPos.normalized;
            redForward.y = 0; redForward.Normalize();
            Vector3 redRight = Vector3.Cross(Vector3.up, redForward).normalized;
            Vector3 redUp = Vector3.up;

            _jugglerMat.SetVector("_Light1Pos", redPos);
            _jugglerMat.SetVector("_Light1Color", (Vector4)(redLight * redLightIntensity));
            _jugglerMat.SetVector("_Light1Right", redRight);
            _jugglerMat.SetVector("_Light1Up", redUp);

            Vector3 keyPos = new Vector3(0f, keyLightHeight, keyLightForward);
            _jugglerMat.SetVector("_Light2Pos", keyPos);
            _jugglerMat.SetVector("_Light2Color", (Vector4)(keyLight * keyLightIntensity));

            _jugglerMat.SetVector("_PanelSize", new Vector2(panelHalfWidth, panelHalfHeight));

            _jugglerMat.SetColor("_FloorColor1", floorColor1);
            _jugglerMat.SetColor("_FloorColor2", floorColor2);
            _jugglerMat.SetFloat("_FloorMetallic", floorMetallic);
            _jugglerMat.SetFloat("_FloorRoughness", floorRoughness);

            if (_bloomMat != null && bloomIntensity > 0f)
            {

                var tempRT = RenderTexture.GetTemporary(target.width, target.height, 0,
                    RenderTextureFormat.DefaultHDR);
                Graphics.Blit(null, tempRT, _jugglerMat);
                ApplyBloom(tempRT, target);
                RenderTexture.ReleaseTemporary(tempRT);
            }
            else
            {
                Graphics.Blit(null, target, _jugglerMat);
            }
        }

        public void Release()
        {
            if (_sphereBuffer != null) { _sphereBuffer.Release(); _sphereBuffer = null; }
            if (_jugglerMat) { DestroyImmediate(_jugglerMat); _jugglerMat = null; }
            if (_bloomMat) { DestroyImmediate(_bloomMat); _bloomMat = null; }
            _bloomTemps = null;
            _built = false;
        }

        public void Reset()
        {
            _smoothTime = 0f;
            _time = 0f;
            _prevTime = 0f;
            _globeRotations = new Vector3[3];
            _globeMatrices = new Matrix4x4[3];
        }

        private bool _built;
        private void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            if (_sphereBuffer == null)
                _sphereBuffer = new ComputeBuffer(83, Marshal.SizeOf<PerfectSphere>());

            var shader = Shader.Find("DemoSystem/Effect34");
            if (shader == null)
                shader = Resources.Load<Shader>("Effect34");
            if (shader != null)
            {
                _jugglerMat = new Material(shader);
                _jugglerMat.SetBuffer("_SphereArray", _sphereBuffer);
            }
            else
            {
                Debug.LogError("[Effect34] Effect34 shader not found!");
            }

            var bloomShader = Shader.Find("Hidden/SharedEffectBloom");
            if (bloomShader) _bloomMat = new Material(bloomShader);
        }

        private void ForceDefaults()
        {

            blueLight = new Color(0.16f, 0.26f, 1.0f, 1f);
            blueLightIntensity = 3.5f;
            blueLightYaw = 135f;
            blueLightDistance = 2.2f;
            blueLightHeight = 0.2f;

            redLight = new Color(1.0f, 0.16f, 0.16f, 1f);
            redLightIntensity = 3.5f;
            redLightYaw = -135f;
            redLightDistance = 1.8f;
            redLightHeight = 0.2f;

            keyLight = new Color(1.0f, 0.95f, 0.85f, 1f);
            keyLightIntensity = 2.5f;
            keyLightHeight = 2.5f;
            keyLightForward = -0.8f;

            panelHalfWidth = 0.15f;
            panelHalfHeight = 0.6f;

            floorColor1 = new Color(0.08f, 0.08f, 0.10f, 1f);
            floorColor2 = new Color(0.04f, 0.04f, 0.06f, 1f);
            floorMetallic = 0.30f;
            floorRoughness = 0.25f;

            camDistance = 1.015f;
            camHeight = 0.0f;
            camYaw = -45f;
            camFOV = 73.7398f;
            useFixedAspect = true;
            fixedAspect = 1.7777778f;
            orbitSpeed = 0f;
            camTargetYOffset = -0.0177f;

            bloomIntensity = 2.5f;
            bloomThreshold = 0.40f;
            bloomIterations = 4;

            speed = 1f;
            frameMotion = true;
            glassSpheres = 0;
        }

        private void AddSphere(Vector3 pos, float radius, int material)
        {
            if (_sphereIndex >= 83) return;
            _sphereList[_sphereIndex] = new PerfectSphere
            {
                position = pos,
                radius = radius,
                material = material
            };
            _sphereIndex++;
        }

        private void AddSphereArray(Vector3 pos, Vector3 posDelta, int count,
                                     float startRadius, float endRadius, int material,
                                     int truncate = 0)
        {
            for (int i = 0; i < count - truncate; i++)
            {
                float t = (float)i / (float)(count - 1);
                Vector3 p = pos + posDelta * t;
                AddSphere(p, Mathf.Lerp(startRadius, endRadius, t), material);
            }
        }

        private void UpdateJuggler(float time)
        {
            _sphereIndex = 0;

            float bodySwingY = Mathf.Cos(time * Mathf.PI * 2f) * 0.0112f + 0.0028f;
            Vector3 bodyPos = new Vector3(
                Mathf.Lerp(-0.0113f, 0f, Mathf.Sin(time * Mathf.PI * 2f) * 0.5f + 0.5f),
                bodySwingY - 0.0888f,
                0.0038f
            );

            float bodyAngle = Mathf.Sin(time * Mathf.PI * 2f) * 0.0333f + 0.0379f;
            Vector3 bodyDir = new Vector3(
                Mathf.Sin(bodyAngle),
                Mathf.Cos(bodyAngle),
                -0.0435f
            ).normalized;
            Vector3 bodyTangent = new Vector3(bodyDir.y, -bodyDir.x, 0f);

            Vector3 bodyVector = bodyDir * 0.155f;
            AddSphereArray(bodyPos, bodyVector, 7, 0.07f, 0.097f, 0);

            Vector3 neckPos = bodyPos + bodyDir * 0.265f;
            AddSphere(neckPos, 0.0225f, 1);

            Vector3 headPos = neckPos + bodyDir * 0.073f;
            AddSphere(headPos, 0.06f, 2);

            Vector3 hairPos = headPos + bodyDir * 0.005f + new Vector3(0f, 0f, -0.005f);
            AddSphere(hairPos, 0.06f, 5);

            Vector3 eyeBase = headPos + bodyDir * -0.001f + new Vector3(0f, 0f, 0.048f);
            AddSphere(eyeBase + bodyTangent * -0.023f, 0.018f, 3);
            AddSphere(eyeBase + bodyTangent * 0.023f,  0.018f, 3);

            UpdateArmNew(bodyPos, bodyDir, bodyTangent, -1f, time,
                new Vector3(-0.205701f, -0.1631963f, 0.1747626f),
                new Vector3(-0.1723142f, -0.1046455f, 0.162622f),
                new Vector3(-0.1330711f, -0.06090057f, -0.03502348f),
                new Vector3(-0.1638542f, -0.06170889f, -0.04937344f));

            UpdateArmNew(bodyPos, bodyDir, bodyTangent, 1f, time,
                new Vector3(0.267135f, -0.1515718f, 0.1650455f),
                new Vector3(0.1993796f, -0.09376357f, 0.1693054f),
                new Vector3(0.2059535f, -0.06695729f, -0.06494752f),
                new Vector3(0.2139776f, -0.06065086f, -0.04810308f));

            UpdateLegNew(bodyPos, bodyDir, bodyTangent, -1f, time,
                new Vector3(-0.085f, -0.4639091f, -0.035f),
                new Vector3(-0.0718934f, -0.2919172f, -4.939138E-07f),
                new Vector3(-0.06947324f, -0.2921065f, -0.02101809f));

            UpdateLegNew(bodyPos, bodyDir, bodyTangent, 1f, time,
                new Vector3(0.06f, -0.463551f, 0.056f),
                new Vector3(0.06099774f, -0.2860187f, 0.09104142f),
                new Vector3(0.07063742f, -0.2921929f, 0.05820643f));

            UpdateGlobes(time);

            while (_sphereIndex < 83)
            {
                _sphereList[_sphereIndex] = new PerfectSphere { position = Vector3.zero, radius = 0f, material = 0 };
                _sphereIndex++;
            }
        }

        private void UpdateArmNew(Vector3 bodyPos, Vector3 bodyDir, Vector3 bodyTangent,
                                   float leftRight, float time,
                                   Vector3 handPos1, Vector3 handPos2,
                                   Vector3 elbowPos1, Vector3 elbowPos2)
        {
            float f = time * Mathf.PI * 2f;
            Vector3 shoulder = bodyPos + 0.216f * bodyDir + 0.084f * leftRight * bodyTangent;
            Vector3 elbow = Vector3.Lerp(elbowPos1, elbowPos2, Mathf.Sin(f) * 0.5f + 0.5f);
            AddSphereArray(shoulder, elbow - shoulder, 8, 0.023f, 0.023f, 1, 1);
            Vector3 hand = Vector3.Lerp(handPos1, handPos2, Mathf.Sin(f) * 0.5f + 0.5f);
            AddSphereArray(elbow, hand - elbow, 11, 0.022f, 0.012f, 1);
        }

        private void UpdateLegNew(Vector3 bodyPos, Vector3 bodyDir, Vector3 bodyTangent,
                                   float leftRight, float time,
                                   Vector3 footPos, Vector3 kneePos1, Vector3 kneePos2)
        {
            Vector3 hip = bodyPos + -0.04284833f * Vector3.up + 0.072f * leftRight * Vector3.right;
            float f = time * Mathf.PI * 2f;
            Vector3 knee = Vector3.Lerp(kneePos1, kneePos2, Mathf.Cos(f) * 0.5f + 0.5f);
            AddSphereArray(hip, knee - hip, 8, 0.024f, 0.024f, 1, 1);
            AddSphereArray(knee, footPos - knee, 9, 0.024f, 0.011f, 1);
        }

        private Vector3 GlobePos(float time, float height)
        {
            float throwDist = 0.18f;
            float gravity = -7.85f;
            float verticalDelta = -gravity * 0.5f * time + 0.5f * gravity * (time * time);
            return new Vector3(
                0.01144838f - throwDist + time * throwDist * 2f,
                -0.061f + verticalDelta * height,
                0.1596958f
            );
        }

        private void UpdateGlobes(float time)
        {
            float throwHeight = 0.49f;
            for (int i = 0; i < 3; i++)
            {
                float t = Mathf.Repeat(time + (float)i, 3f);
                float h = throwHeight;
                float rotDir = 1f;

                if (t >= 2f)
                {
                    h *= 0.25f;
                    t = 3f - t;
                    rotDir = -1f;
                }
                else
                {
                    t *= 0.5f;
                }

                _globeRotations[i] += rotDir * (time - _prevTime) * new Vector3(97f, 61f, 0f);
                _globeMatrices[i] = Matrix4x4.TRS(Vector3.zero,
                    Quaternion.Euler(_globeRotations[i]), Vector3.one);

                Vector3 pos = GlobePos(t, h);
                AddSphere(pos, 0.072f, 4);
            }
        }

        private void ApplyBloom(RenderTexture src, RenderTexture dst)
        {
            if (!_bloomMat || bloomIntensity <= 0f)
            {
                Graphics.Blit(src, dst);
                return;
            }

            _bloomMat.SetFloat("_Threshold", bloomThreshold);
            _bloomMat.SetFloat("_Intensity", bloomIntensity);

            int w = Mathf.Max(1, src.width / 2);
            int h = Mathf.Max(1, src.height / 2);

            var prev = src;
            if (_bloomTemps == null || _bloomTemps.Length != bloomIterations)
                _bloomTemps = new RenderTexture[bloomIterations];

            for (int i = 0; i < bloomIterations; i++)
            {
                _bloomTemps[i] = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.DefaultHDR);
                Graphics.Blit(prev, _bloomTemps[i], _bloomMat, i == 0 ? 0 : 1);
                prev = _bloomTemps[i];
                w = Mathf.Max(1, w / 2);
                h = Mathf.Max(1, h / 2);
            }

            _bloomMat.SetTexture("_BloomTex", prev);
            Graphics.Blit(src, dst, _bloomMat, 2);

            for (int i = 0; i < bloomIterations; i++)
                RenderTexture.ReleaseTemporary(_bloomTemps[i]);
        }
    }
}
