using UnityEngine;

namespace DemoSystem.Scenes
{

    public class Effect31 : MonoBehaviour, IDemoScene
    {
        public string SceneId => "effect31";
        public string DisplayName => "Effect 31";

        [Header("Description")]
        public string description = "Kaleidoscope post-process filter on SharedEffect source";

        [Header("Input (tDiffuse)")]
        [Tooltip("If not set, will auto-find the first SharedEffect in the scene (inactive included).")]
        public SharedEffect sourceSpinning;

        [Tooltip("When Kaleidoscope is active, also advance the source spinning scene (so tDiffuse animates like the node graph).")]
        public bool driveSourceSpinning = true;

        [Header("Scene Preview")]
        [Tooltip("How many seconds ScenePreviewer shows this scene before auto-advancing. 0 = use global default.")]
        public float playDuration = 10f;

        [Header("Render")]
        public Color backgroundColor = new Color32(0x0c, 0x07, 0x16, 0xff);

        [Range(0.01f, 4f)]
        [Tooltip("Time scale for this node's frame/bean progression (does NOT affect source unless driveSourceSpinning is enabled).")]
        public float speed = 1.0f;

        [Header("Timing (match original section immediately)")]
        [Tooltip("Add this to the internal frame counter so you land inside the KaleidoscopeNode window (starts at 3991).")]
        public float globalFrameOffset = 3991f;

        [Tooltip("Add this to internal BEAN so you can jump into the correct part of the demo if needed.")]
        public float globalBeanOffset = 1584f;

        [Header("Freeze like original")]
        [Tooltip("Original: if (BEAN < 12*4*41-12) uniforms.frame = frame; otherwise it stops updating frame.")]
        public bool freezeFrameAfterEndBean = true;

        [Tooltip("Original end threshold: 12*4*41 - 12 = 1956")]
        public float endBeanFreeze = (12f * 4f * 41f - 12f);

        [Header("Sync (only used if you don't drive BEAN externally)")]
        public bool useInternalSync = true;

        [Tooltip("Used only when internal sync is enabled. BEAN increases at (BPM/5) per second (12 beans per beat).")]
        public float bpm = 120f;

        private Material _kaleidoMat;

        private float _frameLocal;
        private float _beanLocal;
        private float _frameAcc;
        private const float FixedStep = 1f / 60f;
        private int _lastSimFrame = -1;

        public void Init() { }

        public void Resize(int w, int h)
        {
            EnsureBuilt();
        }

        public void UpdateScene(float dt)
        {
            EnsureBuilt();

            if (Time.frameCount == _lastSimFrame) return;
            _lastSimFrame = Time.frameCount;

            _frameAcc += Time.deltaTime * speed;
            _frameAcc = Mathf.Min(_frameAcc, 0.25f);

            while (_frameAcc >= FixedStep)
            {
                _frameAcc -= FixedStep;
                _frameLocal += 1f;

                if (useInternalSync)
                {
                    float beansPerSecond = Mathf.Max(1f, bpm / 5f);
                    _beanLocal += FixedStep * beansPerSecond;
                }
            }

            if (driveSourceSpinning && sourceSpinning != null)
            {
                bool activated = ActivateSourceIfNeeded();
                sourceSpinning.UpdateScene(dt);
                RestoreSource(activated);
            }
        }

        public void RenderToTexture(RenderTexture target)
        {
            EnsureBuilt();

            var srcFormat = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
                ? RenderTextureFormat.ARGBHalf
                : RenderTextureFormat.ARGB32;

            var src = RenderTexture.GetTemporary(
                target.width,
                target.height,
                0,
                srcFormat,
                RenderTextureReadWrite.Linear
            );

            if (sourceSpinning == null)
            {
                Graphics.SetRenderTarget(src);
                GL.Clear(true, true, backgroundColor);
                Graphics.SetRenderTarget(null);
            }
            else
            {

                bool activated = ActivateSourceIfNeeded();
                sourceSpinning.RenderToTexture(src);
                RestoreSource(activated);
            }

            if (_kaleidoMat == null)
            {
                Graphics.Blit(src, target);
                RenderTexture.ReleaseTemporary(src);
                return;
            }

            float bean = (useInternalSync ? _beanLocal : _beanLocal) + globalBeanOffset;

            float frameValue = _frameLocal + globalFrameOffset;

            if (freezeFrameAfterEndBean && bean >= endBeanFreeze)
            {

                frameValue = Mathf.Min(frameValue, 4540f);
            }

            _kaleidoMat.SetFloat("_Frame", frameValue);

            Graphics.Blit(src, target, _kaleidoMat, 0);

            RenderTexture.ReleaseTemporary(src);
        }

        public void Reset()
        {
            _frameLocal = 0f;
            _beanLocal = 0f;
            _frameAcc = 0f;
            _lastSimFrame = -1;

            EnsureBuilt();

            if (sourceSpinning != null)
            {
                bool activated = ActivateSourceIfNeeded();
                sourceSpinning.Reset();
                RestoreSource(activated);
            }
        }

        public void Release()
        {
            if (_kaleidoMat != null)
            {
                DestroyImmediate(_kaleidoMat);
                _kaleidoMat = null;
            }
        }

        private GameObject _spinGO;
        private bool ActivateSourceIfNeeded()
        {
            if (sourceSpinning == null) return false;
            if (_spinGO == null) _spinGO = (sourceSpinning as MonoBehaviour)?.gameObject;
            if (_spinGO != null && !_spinGO.activeSelf)
            {
                _spinGO.SetActive(true);
                return true;
            }
            return false;
        }

        private void RestoreSource(bool wasActivated)
        {
            if (wasActivated && _spinGO != null)
                _spinGO.SetActive(false);
        }

        private void EnsureBuilt()
        {
            if (_kaleidoMat == null)
            {
                var sh = Shader.Find("Hidden/Effect31");
                if (sh == null)
                {
                    Debug.LogError("[Effect31] Missing shader Hidden/Effect31. Add Effect31.shader to your project.");
                    return;
                }
                _kaleidoMat = new Material(sh);
            }

            if (sourceSpinning == null)
            {

                sourceSpinning = FindObjectOfType<SharedEffect>(true);
            }
        }
    }
}
