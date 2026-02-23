using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect32 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect32";
        public string DisplayName => "Effect 32";

        [Header("Description")]
        public string description = "Animated hexagonal grid with beat-synced bloom";

        [Header("Scene Preview")]
        [Tooltip("How many seconds ScenePreviewer shows this scene before auto-advancing. 0 = use global default.")]
        public float playDuration = 30f;

        [Header("Render")]
        public Color backgroundColor = new Color32(0x0c, 0x07, 0x16, 0xff);
        [Range(0.05f, 5f)] public float speed = 1.0f;

        [Header("Timing / Sync")]
        public bool useInternalSync = true;
        [Tooltip("Only used when useInternalSync=true. Original is 130 BPM.")]
        public float bpm = 130f;

        [Header("Grid")]
        [Range(6, 40)] public int gridSize = 16;
        [Range(0.2f, 3.0f)] public float zoom = 1.0f;
        [Range(0.2f, 2.0f)] public float exposure = 0.95f;

        [Header("Palette (original)")]
        public Color colorA = new Color(1f, 0f, 0.635f, 1f);
        public Color colorB = new Color(0f, 0.573f, 0.867f, 1f);

        [Header("Bloom (reuses Hidden/SharedEffectBloom)")]
        [Range(0f, 20f)] public float bloomIntensity = 6.0f;
        [Range(0f, 3f)]  public float bloomThreshold = 1.0f;
        [Range(1, 6)]    public int bloomIterations = 3;

        [Header("Beat envelope shaping")]
        [Range(0.00f, 0.25f)] public float beatHoldSeconds = 0.08f;
        [Range(0.5f, 8f)] public float beatDecay = 2.0f;

        private Material _hexMat;
        private Material _bloomMat;

        private float _time;
        private float _frame;

        private float _beanFloat;
        private int _beanInt;
        private int _prevBeanInt;
        private bool _beat;

        private float _beatEnv;
        private float _beatHoldT;

        private float _hexRotation;
        private float _gridSpacing;
        private float _gridOffsetX;
        private float _gridOffsetY;
        private float _scaleA;
        private float _scaleB;
        private float _scalePulse;
        private bool _scaleFlipped;

        private const float Phase0End = 96f;
        private const float Phase1End = 192f;
        private const float Phase2End = 384f;

        public void Init() { }

        public void Resize(int w, int h)
        {
            EnsureBuilt();
        }

        public void Reset()
        {
            _time = 0f;
            _frame = 0f;
            _beanFloat = 0f;
            _beanInt = 0;
            _prevBeanInt = 0;
            _beat = false;
            _beatEnv = 0f;
            _beatHoldT = 0f;
            _hexRotation = 0f;
            _gridSpacing = 0.5f;
            _gridOffsetX = 0f;
            _gridOffsetY = 0f;
            _scaleA = 1.5f;
            _scaleB = 0.5f;
            _scalePulse = 1f;
            _scaleFlipped = false;
        }

        public void Release()
        {
            if (_hexMat != null) DestroyImmediate(_hexMat);
            _hexMat = null;
            if (_bloomMat != null) DestroyImmediate(_bloomMat);
            _bloomMat = null;
        }

        public void UpdateScene(float dt)
        {
            EnsureBuilt();

            dt *= speed;
            _time += dt;
            _frame += dt * 60f;

            UpdateSync(dt);
            UpdateBeatEnvelope(dt);
            UpdatePhaseAnimation();
        }

        public void RenderToTexture(RenderTexture target)
        {
            EnsureBuilt();
            if (_hexMat == null)
            {
                Graphics.Blit(Texture2D.blackTexture, target);
                return;
            }

            var sceneRT = RenderTexture.GetTemporary(target.width, target.height, 0, RenderTextureFormat.ARGBHalf);
            sceneRT.filterMode = FilterMode.Bilinear;

            _hexMat.SetVector("_Resolution", new Vector4(target.width, target.height, 1f / target.width, 1f / target.height));
            _hexMat.SetFloat("_TimeParam", _time);
            _hexMat.SetFloat("_Frame", _frame);
            _hexMat.SetFloat("_Bean", _beanFloat);
            _hexMat.SetFloat("_BeatEnv", _beatEnv);
            _hexMat.SetColor("_Bg", backgroundColor);

            _hexMat.SetFloat("_GridSize", gridSize);
            _hexMat.SetFloat("_Zoom", zoom);
            _hexMat.SetFloat("_Exposure", exposure);

            _hexMat.SetColor("_ColorA", colorA);
            _hexMat.SetColor("_ColorB", colorB);

            _hexMat.SetFloat("_GridSpacing", _gridSpacing);
            _hexMat.SetVector("_GridOffset", new Vector4(_gridOffsetX, _gridOffsetY, 0, 0));
            _hexMat.SetFloat("_HexRotation", _hexRotation);
            _hexMat.SetFloat("_ScaleA", _scaleA);
            _hexMat.SetFloat("_ScaleB", _scaleB);
            _hexMat.SetFloat("_ScalePulse", _scalePulse);

            Graphics.Blit(null, sceneRT, _hexMat, 0);

            if (_bloomMat == null || bloomIntensity <= 0f)
            {
                Graphics.Blit(sceneRT, target);
                RenderTexture.ReleaseTemporary(sceneRT);
                return;
            }

            _bloomMat.SetFloat("_Threshold", bloomThreshold);

            int w = Mathf.Max(1, target.width / 2);
            int h = Mathf.Max(1, target.height / 2);

            var prev = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf);
            prev.filterMode = FilterMode.Bilinear;
            Graphics.Blit(sceneRT, prev, _bloomMat, 0);

            for (int i = 0; i < bloomIterations; i++)
            {
                var tmp = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf);
                tmp.filterMode = FilterMode.Bilinear;
                Graphics.Blit(prev, tmp, _bloomMat, 1);
                RenderTexture.ReleaseTemporary(prev);

                prev = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBHalf);
                prev.filterMode = FilterMode.Bilinear;
                Graphics.Blit(tmp, prev, _bloomMat, 2);
                RenderTexture.ReleaseTemporary(tmp);
            }

            _bloomMat.SetTexture("_BloomTex", prev);
            _bloomMat.SetFloat("_Intensity", bloomIntensity);
            Graphics.Blit(sceneRT, target, _bloomMat, 3);

            RenderTexture.ReleaseTemporary(prev);
            RenderTexture.ReleaseTemporary(sceneRT);
        }

        private void EnsureBuilt()
        {
            if (_hexMat == null)
            {
                var sh = Shader.Find("Hidden/Effect32");
                if (sh != null) _hexMat = new Material(sh);
            }
            if (_bloomMat == null)
            {
                var bloomSh = Shader.Find("Hidden/SharedEffectBloom");
                if (bloomSh != null) _bloomMat = new Material(bloomSh);
            }
        }

        private void UpdateSync(float dt)
        {
            if (!useInternalSync) return;

            float beansPerSecond = Mathf.Max(1f, bpm / 5f);
            _beanFloat += dt * beansPerSecond;
            _beanInt = Mathf.FloorToInt(_beanFloat);

            _beat = false;
            if (_beanInt != _prevBeanInt)
            {

                if ((_beanInt % 12) == 0) _beat = true;
                _prevBeanInt = _beanInt;
            }
        }

        private void UpdateBeatEnvelope(float dt)
        {
            if (_beat)
            {
                _beatEnv = 1f;
                _beatHoldT = beatHoldSeconds;
                return;
            }
            if (_beatHoldT > 0f)
            {
                _beatHoldT -= dt;
                if (_beatHoldT < 0f) _beatHoldT = 0f;
                return;
            }
            _beatEnv = Mathf.Max(0f, _beatEnv - dt * beatDecay);
        }

        private void UpdatePhaseAnimation()
        {

            if (_beat)
            {
                _hexRotation += Mathf.PI / 12f;
            }

            float loopedBean = _beanFloat % Phase2End;
            float t;

            if (loopedBean < Phase0End)
            {

                t = loopedBean / Phase0End;
                _gridSpacing = Mathf.Lerp(0.5f, 1.5f, t);
                _gridOffsetX = 0f;
                _gridOffsetY = 0f;
                _scaleA = 1.5f;
                _scaleB = 0.5f;
                _scalePulse = 1f;
            }
            else if (loopedBean < Phase1End)
            {

                t = (loopedBean - Phase0End) / (Phase1End - Phase0End);
                _gridSpacing = 1.5f;
                _gridOffsetX = Mathf.Lerp(0f, -5f, t);
                _gridOffsetY = 0f;
                _scalePulse = 1f;

                if (_beat)
                {
                    _scaleFlipped = !_scaleFlipped;
                }
                _scaleA = _scaleFlipped ? 0.5f : 1.5f;
                _scaleB = _scaleFlipped ? 1.5f : 0.5f;
            }
            else
            {

                t = (loopedBean - Phase1End) / (Phase2End - Phase1End);
                _gridSpacing = Mathf.Lerp(1.5f, 0.5f, t);
                _gridOffsetX = Mathf.Lerp(-5f, 0f, t);
                _gridOffsetY = 0f;

                float pulsePhase = (loopedBean - Phase1End) * Mathf.PI * 2f / 60f / 60f * bpm / 6f;
                _scalePulse = 1f + Mathf.Sin(pulsePhase) * 0.25f;

                _scaleA = 1.5f;
                _scaleB = 0.5f;
            }
        }
    }
}
