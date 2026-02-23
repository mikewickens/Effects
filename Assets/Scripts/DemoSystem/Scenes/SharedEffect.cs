using System.Collections.Generic;
using UnityEngine;

namespace DemoSystem.Scenes
{
    public class SharedEffect : MonoBehaviour, IDemoScene
    {
        public string SceneId => "sharedeffect";
        public string DisplayName => "Shared Effect";

        [Header("Description")]
        public string description = "3D supersphere with fire-wave layers, camera orbit, and bloom";

        [Header("Scene Preview")]
        [Tooltip("How many seconds ScenePreviewer shows this scene before auto-advancing. 0 = use global default.")]
        public float playDuration = 10f;

        [Header("Render")]
        public Color backgroundColor = new Color32(0x0c, 0x07, 0x16, 0xff);
        [Range(0.1f, 10f)] public float speed = 1.0f;

        [Header("Timing Offsets (MATCH ORIGINAL SECTION)")]
        public float globalFrameOffset = 3654f;
        public float globalBeanOffset = 1584f;

        [Header("Geometry (source defaults)")]
        [Range(10, 1000)] public float supersphereRadius = 100f;
        [Range(4, 64)] public int sphereLayers = 40;
        [Range(3, 32)] public int spheresPerRing = 8;
        [Range(0.1f, 50f)] public float sphereRadius = 4f;

        [Header("Shading / Glow")]
        [Range(0f, 20f)] public float emissionBoost = 4.5f;
        [Range(0f, 4f)] public float albedoBoost = 1.0f;
        [Range(0f, 1f)] public float smoothness = 0.25f;

        [Header("Bloom (Hidden/SharedEffectBloom)")]
        [Range(0f, 20f)] public float bloomIntensity = 8.0f;
        [Range(0f, 3f)]  public float bloomThreshold = 1.0f;
        [Range(1, 6)]    public int bloomIterations = 3;

        [Header("Camera path scale")]
        public float cameraPointScale = 1.0f;

        [Header("Sync")]
        public bool useInternalSync = true;
        public float bpm = 120f;

        [Header("Behaviour")]
        [Tooltip("ON for free-running quarter-note pulses (internal sync preview).")]
        public bool fireEveryBeat = true;

        [Tooltip("Uses the authored FireBeans list. Requires correct globalBeanOffset + real sync.")]
        public bool useExactFireBeans = false;

        public bool enableBlackTrails = false;

        [Header("Fire Control")]
        [Tooltip("Minimum seconds between fire triggers (prevents strobe).")]
        [Range(0f, 1f)] public float minSecondsBetweenFires = 0.12f;

        [Header("dt sanity")]
        public bool autoNormalizeDt = true;

        [Header("Build Fallback")]
        [Tooltip("In player builds, use CPU fallback renderer to avoid GPU/RT compatibility black screens.")]
        public bool useCpuFallbackInPlayer = false;

        private Camera _cam;
        private Light _lightA;
        private Light _lightB;

        private Material _bloomMat;

        private Transform _root;
        private Transform[] _layers;
        private Renderer[] _sphereRenderers;
        private Material _sharedMat;
        private MaterialPropertyBlock _mpb;
        private Effect30 _cpuFallback;
        private int _lastResizeW;
        private int _lastResizeH;

        private float _t;
        private float _frame;
        private float _frameAcc;
        private const float FixedStep = 1f / 60f;

        private float[] _layerIntensity;
        private bool[] _layerFiring, _layerPrevFiring;
        private float[] _layerRotX;

        private float _beanFloat;
        private int _beanInt;
        private int _prevBeanInt;
        private bool _beatBeanTick;
        private bool _beatQuarter;
        private float _fireCooldown;

        private const float StartBean = 162.75f * 12f;

        private static readonly HashSet<int> FireBeans = new HashSet<int>
        {
            48 * 33,
            (int)(48 * 33.5f + 6),
            (int)(48 * 33.75f + 6),
            (int)(48 * 34.5f),
            (int)(48 * 34.5f + 6),
            (int)(48 * 34.5f + 9),
            (int)(48 * 34.75f + 6),
            (int)(48 * 35f + 6),
            (int)(48 * 35.25f + 6),
            (int)(48 * 35.5f + 6),
            (int)(48 * 35.75f),
            (int)(48 * 36.5f + 6),
            (int)(48 * 36.5f + 9),
            (int)(48 * 36.75f + 0),
            (int)(48 * 36.75f + 2),
            (int)(48 * 36.75f + 4),
            (int)(48 * 36.75f + 6),
            (int)(48 * 36.75f + 9),
            (int)(48 * 37f),
            (int)(48 * 37f + 11),
            (int)(48 * 37f + 12),
            (int)(48 * 37.25f + 6),
            (int)(48 * 37.5f + 6),
            (int)(48 * 37.75f + 6),

            (int)(48 * 38f),
            (int)(48 * 38.5f - 2),
            (int)(48 * 38.5f),
            (int)(48 * 38.5f + 6),
            (int)(48 * 38.5f + 9),
            (int)(48 * 38.75f),
            (int)(48 * 38.75f + 6),

            (int)(48 * 39f),
            (int)(48 * 39f + 9 * 1),
            (int)(48 * 39f + 9 * 2),
            (int)(48 * 39f + 9 * 3),
            (int)(48 * 39f + 9 * 4),
        };

        public void SetSync(float bean, bool beat)
        {
            useInternalSync = false;
            _beanFloat = bean;
            _beanInt = Mathf.FloorToInt(bean);
            _beatBeanTick = beat;
            _beatQuarter = beat;
        }

        public void Init()
        {
            if (!Application.isEditor && useCpuFallbackInPlayer)
            {
                EnsureCpuFallback();
            }
        }

        public void Resize(int w, int h)
        {
            _lastResizeW = w;
            _lastResizeH = h;

            if (_cpuFallback != null)
            {
                _cpuFallback.Resize(w, h);
                return;
            }

            EnsureBuilt();
        }

        private int _lastSimFrame = -1;

        private int _realCalls;
        private float _realStart;

        public void UpdateScene(float dt)
        {
            if (_cpuFallback != null)
            {
                _cpuFallback.UpdateScene(dt);
                return;
            }

            EnsureBuilt();

            if (_realStart <= 0f) _realStart = Time.realtimeSinceStartup;
            _realCalls++;
            float elapsed = Time.realtimeSinceStartup - _realStart;
            if (elapsed >= 1f)
            {
                Debug.Log($"[SharedEffect] REAL calls/sec={_realCalls}, frame={_frame:F1}, bean={_beanFloat + globalBeanOffset:F1}");
                _realCalls = 0;
                _realStart = Time.realtimeSinceStartup;
            }

            if (Time.frameCount == _lastSimFrame) return;
            _lastSimFrame = Time.frameCount;

            _frameAcc += Time.deltaTime * speed;
            _frameAcc = Mathf.Min(_frameAcc, 0.25f);

            _beatBeanTick = false;
            _beatQuarter = false;

            while (_frameAcc >= FixedStep)
            {
                _frame += 1f;
                _t += FixedStep;
                _frameAcc -= FixedStep;
                _fireCooldown -= FixedStep;

                if (useInternalSync)
                {
                    float beansPerSecond = Mathf.Max(1f, bpm / 5f);
                    _beanFloat += FixedStep * beansPerSecond;
                    int bi = Mathf.FloorToInt(_beanFloat);
                    if (bi != _beanInt)
                    {
                        _beatBeanTick = true;
                        if ((bi % 12) == 0)
                            _beatQuarter = true;
                        _prevBeanInt = _beanInt;
                        _beanInt = bi;
                    }
                }

                float globalFrame = _frame + globalFrameOffset;
                float globalBean = _beanFloat + globalBeanOffset;
                int globalBeanInt = Mathf.FloorToInt(globalBean);

                bool forceFireWindow = (globalFrame >= 4435f && globalFrame <= 4610f);

                bool fire = false;
                if (_fireCooldown <= 0f)
                {
                    if (forceFireWindow)
                    {
                        fire = true;
                    }
                    else if (fireEveryBeat)
                    {
                        fire = _beatQuarter;
                    }
                    else if (useExactFireBeans)
                    {
                        fire = (_beatBeanTick && FireBeans.Contains(globalBeanInt));
                    }

                    if (fire) _fireCooldown = minSecondsBetweenFires;
                }

                int length = sphereLayers;
                bool neighbor = false;

                for (int i = 0; i < sphereLayers; i++)
                {
                    if (globalBean >= (48f * 41f - 12f))
                    {
                        fire = false;
                        _layerIntensity[i] = 1f - (float)i / length;
                    }
                    else
                    {
                        _layerIntensity[i] *= 0.9f;

                        _layerPrevFiring[i] = _layerFiring[i];
                        _layerFiring[i] = neighbor;
                        neighbor = _layerPrevFiring[i];

                        if (i == 0) _layerFiring[i] = fire;
                        if (_layerFiring[i]) _layerIntensity[i] = 1f;
                    }

                    _layerRotX[i] = Mathf.Sin(i / 9f + globalFrame / 300f);
                    _layers[i].localRotation = Quaternion.Euler(_layerRotX[i] * Mathf.Rad2Deg, 0f, 0f);
                }
            }

            float gBean = _beanFloat + globalBeanOffset;
            ApplySphereColorsAndOptionalBlackTrails(gBean);
            UpdateCameraFromOriginalPath(_frame + globalFrameOffset);
        }

        public void RenderToTexture(RenderTexture target)
        {
            if (_cpuFallback != null)
            {
                if (_lastResizeW != target.width || _lastResizeH != target.height)
                {
                    _lastResizeW = target.width;
                    _lastResizeH = target.height;
                    _cpuFallback.Resize(_lastResizeW, _lastResizeH);
                }
                _cpuFallback.RenderToTexture(target);
                return;
            }

            EnsureBuilt();

            if (_cam == null)
            {
                Graphics.Blit(Texture2D.blackTexture, target);
                return;
            }

            var hdrFormat = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR)
                ? RenderTextureFormat.DefaultHDR
                : RenderTextureFormat.ARGB32;
            var sceneRT = RenderTexture.GetTemporary(target.width, target.height, 24, hdrFormat);

            _cam.targetTexture = sceneRT;
            _cam.backgroundColor = backgroundColor;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.Render();
            _cam.targetTexture = null;

            if (_bloomMat == null || bloomIntensity <= 0f)
            {
                Graphics.Blit(sceneRT, target);
                RenderTexture.ReleaseTemporary(sceneRT);
                return;
            }

            int w = Mathf.Max(1, target.width / 2);
            int h = Mathf.Max(1, target.height / 2);

            _bloomMat.SetFloat("_Threshold", bloomThreshold);

            var bloomFormat = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.DefaultHDR)
                ? RenderTextureFormat.DefaultHDR
                : RenderTextureFormat.ARGB32;
            var prev = RenderTexture.GetTemporary(w, h, 0, bloomFormat);
            Graphics.Blit(sceneRT, prev, _bloomMat, 0);

            for (int i = 0; i < bloomIterations; i++)
            {
                var tmp = RenderTexture.GetTemporary(w, h, 0, bloomFormat);
                Graphics.Blit(prev, tmp, _bloomMat, 1);
                RenderTexture.ReleaseTemporary(prev);

                prev = RenderTexture.GetTemporary(w, h, 0, bloomFormat);
                Graphics.Blit(tmp, prev, _bloomMat, 2);
                RenderTexture.ReleaseTemporary(tmp);
            }

            _bloomMat.SetTexture("_BloomTex", prev);
            _bloomMat.SetFloat("_Intensity", bloomIntensity);
            Graphics.Blit(sceneRT, target, _bloomMat, 3);

            RenderTexture.ReleaseTemporary(prev);
            RenderTexture.ReleaseTemporary(sceneRT);
        }

        public void Reset()
        {
            if (_cpuFallback != null)
            {
                _cpuFallback.Reset();
                return;
            }

            _t = 0f;
            _frame = 0f;
            _frameAcc = 0f;

            _beanFloat = 0f;
            _beanInt = 0;
            _prevBeanInt = 0;
            _beatBeanTick = false;
            _beatQuarter = false;
            _fireCooldown = 0f;

            if (_layerIntensity != null)
                for (int i = 0; i < _layerIntensity.Length; i++)
                    _layerIntensity[i] = Mathf.Lerp(0.35f, 0.08f, (float)i / Mathf.Max(1, _layerIntensity.Length - 1));

            if (_layers != null)
                for (int i = 0; i < _layers.Length; i++)
                    if (_layers[i] != null) _layers[i].localRotation = Quaternion.identity;

            ApplySphereColorsAndOptionalBlackTrails(_beanFloat + globalBeanOffset);
            UpdateCameraFromOriginalPath(_frame + globalFrameOffset);
        }

        public void Release()
        {
            if (_cpuFallback != null)
            {
                _cpuFallback.Release();
                if (_cpuFallback is MonoBehaviour mb) DestroyImmediate(mb.gameObject);
                _cpuFallback = null;
            }

            if (_root != null) DestroyImmediate(_root.gameObject);
            _root = null;

            if (_cam != null) DestroyImmediate(_cam.gameObject);
            _cam = null;

            if (_sharedMat != null) DestroyImmediate(_sharedMat);
            _sharedMat = null;

            if (_bloomMat != null) DestroyImmediate(_bloomMat);
            _bloomMat = null;
        }

        private void EnsureBuilt()
        {
            if (!Application.isEditor && useCpuFallbackInPlayer)
            {
                EnsureCpuFallback();
                return;
            }

            if (_root != null && _cam != null && _layers != null && _sphereRenderers != null) return;

            _root = new GameObject("SharedEffect_Root").transform;
            _root.SetParent(transform, false);

            var camGO = new GameObject("SharedEffect_Camera");
            camGO.transform.SetParent(_root, false);
            _cam = camGO.AddComponent<Camera>();
            _cam.enabled = false;
            _cam.renderingPath = RenderingPath.Forward;
            _cam.nearClipPlane = 1f;
            _cam.farClipPlane = 5000f;
            _cam.fieldOfView = 45f;
            _cam.allowHDR = true;
            _cam.allowMSAA = false;

            _lightA = new GameObject("LightA").AddComponent<Light>();
            _lightA.transform.SetParent(_root, false);
            _lightA.type = LightType.Point;
            _lightA.color = Color.white;
            _lightA.intensity = 1.0f;
            _lightA.range = 1500f;
            _lightA.transform.localPosition = new Vector3(-50f, -50f, -50f);

            _lightB = new GameObject("LightB").AddComponent<Light>();
            _lightB.transform.SetParent(_root, false);
            _lightB.type = LightType.Point;
            _lightB.color = Color.white;
            _lightB.intensity = 1.2f;
            _lightB.range = 2000f;
            _lightB.transform.localPosition = new Vector3(10f, 50f, 130f);

            var sphereShader = Shader.Find("DemoSystem/SharedEffect");
            if (sphereShader == null)
            {
                Debug.LogError("[SharedEffect] Custom sphere shader 'DemoSystem/SharedEffect' not found! Falling back to Standard.");
                sphereShader = Shader.Find("Standard");
            }
            _sharedMat = new Material(sphereShader);
            if (sphereShader.name == "Standard")
            {
                _sharedMat.EnableKeyword("_EMISSION");
                _sharedMat.SetFloat("_Metallic", 0.0f);
            }
            _sharedMat.SetFloat("_Glossiness", smoothness);

            var bloomShader = Shader.Find("Hidden/SharedEffectBloom");
            if (bloomShader != null) _bloomMat = new Material(bloomShader);
            else Debug.LogWarning("[SharedEffect] Bloom shader not found: Hidden/SharedEffectBloom");

            _mpb = new MaterialPropertyBlock();

            _layers = new Transform[sphereLayers];
            _layerIntensity = new float[sphereLayers];
            _layerFiring = new bool[sphereLayers];
            _layerPrevFiring = new bool[sphereLayers];
            _layerRotX = new float[sphereLayers];

            _sphereRenderers = new Renderer[sphereLayers * spheresPerRing];

            int idx = 0;
            for (int i = 0; i < sphereLayers; i++)
            {
                float angle = Mathf.PI * i / (sphereLayers - 1f);
                float radiusOfPlane = Mathf.Sin(angle) * supersphereRadius;
                float x = Mathf.Cos(angle) * supersphereRadius;

                var layerGO = new GameObject($"Layer_{i:00}");
                layerGO.transform.SetParent(_root, false);
                _layers[i] = layerGO.transform;

                for (int j = 0; j < spheresPerRing; j++)
                {
                    float radiansIntoPlane = 2f * Mathf.PI * j / spheresPerRing;
                    float y = Mathf.Cos(radiansIntoPlane) * radiusOfPlane;
                    float z = Mathf.Sin(radiansIntoPlane) * radiusOfPlane;

                    var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    s.name = $"S_{i:00}_{j:00}";
                    s.transform.SetParent(_layers[i], false);
                    s.transform.localPosition = new Vector3(x, y, z);
                    s.transform.localScale = Vector3.one * (sphereRadius * 2f);

                    var r = s.GetComponent<Renderer>();
                    r.sharedMaterial = _sharedMat;

                    var col = s.GetComponent<Collider>();
                    if (col) DestroyImmediate(col);

                    _sphereRenderers[idx++] = r;
                }
            }
        }

        private void EnsureCpuFallback()
        {
            if (_cpuFallback != null) return;

            var go = new GameObject("SharedEffect_CPUFallback");
            go.transform.SetParent(transform, false);
            _cpuFallback = go.AddComponent<Effect30>();
            _cpuFallback.speed = speed;
            _cpuFallback.playDuration = playDuration;
            _cpuFallback.maxWidth = 640;
            _cpuFallback.maxHeight = 640;

            _cpuFallback.Init();
            if (_lastResizeW > 0 && _lastResizeH > 0)
                _cpuFallback.Resize(_lastResizeW, _lastResizeH);
            _cpuFallback.Reset();

            Debug.Log("[SharedEffect] Using CPU fallback renderer in player build.");
        }

        private void ApplySphereColorsAndOptionalBlackTrails(float globalBean)
        {
            if (_sphereRenderers == null) return;

            int idx = 0;
            for (int layer = 0; layer < sphereLayers; layer++)
            {
                float intensity = Mathf.Max(_layerIntensity[layer], 0.08f);
                GetLayerColor(intensity, out float r, out float g, out float b);

                Color baseCol = new Color(r, g, b, 1f) * albedoBoost;
                Color emisCol = new Color(r, g, b, 1f) * emissionBoost;

                for (int s = 0; s < spheresPerRing; s++)
                {
                    var rend = _sphereRenderers[idx++];
                    if (rend == null) continue;

                    rend.GetPropertyBlock(_mpb);
                    _mpb.SetColor("_Color", baseCol);
                    _mpb.SetColor("_EmissionColor", emisCol);
                    rend.SetPropertyBlock(_mpb);
                }
            }

            if (!enableBlackTrails) return;
            if (globalBean < StartBean) return;

            float threshold = (globalBean - StartBean) / 3f;

            idx = 0;
            for (int i = 0; i < sphereLayers; i++)
            {
                int left = (int)((39 - i) / 8f);
                if (left < threshold)
                {
                    for (int s = 0; s < spheresPerRing; s++)
                    {
                        var rend = _sphereRenderers[idx + s];
                        if (rend == null) continue;

                        rend.GetPropertyBlock(_mpb);
                        _mpb.SetColor("_Color", Color.black);
                        _mpb.SetColor("_EmissionColor", Color.black);
                        rend.SetPropertyBlock(_mpb);
                    }
                }
                idx += spheresPerRing;
            }
        }

        private static void GetLayerColor(float intensity, out float r, out float g, out float b)
        {
            if (intensity >= 0.5f)
            {
                float t = (intensity - 0.5f) * 2f;
                r = Mathf.Lerp(0.125f, 0.588f, t);
                g = Mathf.Lerp(0.858f, 0.101f, t);
                b = Mathf.Lerp(0.478f, 0.588f, t);
            }
            else
            {
                float t = intensity * 2f;
                r = Mathf.Pow(Mathf.Lerp(0f, 0.125f, t), 2f);
                g = Mathf.Pow(Mathf.Lerp(0f, 0.858f, t), 5f);
                b = Mathf.Pow(Mathf.Lerp(0f, 0.478f, t), 2f);
            }
        }

        private void UpdateCameraFromOriginalPath(float globalFrame)
        {
            if (_cam == null) return;

            Vector3 pos;

            if (globalFrame >= 4300f)
            {
                pos = new Vector3(300f, 300f, 300f);
            }
            else if (globalFrame >= 4100f && globalFrame <= 4320f)
            {
                float t = Mathf.InverseLerp(4100f, 4320f, globalFrame);
                Vector3 p0 = new Vector3(220f, 0f, 0f);
                Vector3 p1 = new Vector3(150f, 0f, 0f);
                pos = Vector3.Lerp(p0, p1, t);
            }
            else if (globalFrame >= 3654f && globalFrame <= 4100f)
            {
                float t = Mathf.InverseLerp(3654f, 4100f, globalFrame);
                Vector3 p0 = new Vector3(350f, 250f, 0f);
                Vector3 p1 = new Vector3(300f, -20f, 0f);
                Vector3 p2 = new Vector3(350f, 0f, 0f);
                pos = Bezier2(p0, p1, p2, t);
            }
            else
            {
                pos = new Vector3(350f, 250f, 0f);
            }

            pos *= cameraPointScale;

            _cam.transform.localPosition = pos;
            _cam.transform.LookAt(Vector3.zero, Vector3.up);
        }

        private static Vector3 Bezier2(Vector3 p0, Vector3 p1, Vector3 p2, float t)
        {
            float u = 1f - t;
            return (u * u) * p0 + (2f * u * t) * p1 + (t * t) * p2;
        }
    }
}
