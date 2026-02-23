using UnityEngine;
using TMPro;

namespace DemoSystem
{

    [ExecuteAlways]
    public class JugglerTextOverlay : MonoBehaviour
    {
        [Header("Top Title")]
        [TextArea(1, 3)]
        public string topMessage = "THE JUGGLER 2026";
        public float topFontSize = 140f;

        [Header("Bottom Scroller")]
        [TextArea(1, 5)]
        public string bottomMessage = "BY MIKE ... JUST FOR FUN ...   GREETINGS TO ALL DEMOSCENERS PAST AND PRESENT ...   RESPECT ...   ";
        public float bottomFontSize = 100f;
        public float scrollSpeed = 120f;

        [Header("Sine Wave (Bottom)")]
        public float waveAmplitude = 18f;
        public float waveFrequency = 4f;
        public float waveSpeed = 3f;

        [Header("Top Animation")]
        public float entranceDuration = 1.5f;
        public float pulseSpeed = 1.2f;
        public float pulseAmount = 0.06f;

        [Header("Color Sync")]
        public bool syncToFloor = true;
        public float colorSpeed = 0.25f;

        [Header("Positioning")]
        [Range(0f, 1f)] public float topVerticalPos = 0.88f;
        [Range(0f, 1f)] public float bottomVerticalPos = 0.08f;

        private RenderTexture _topRT;
        private RenderTexture _botRT;
        private Camera _topCam, _botCam;
        private GameObject _topCanvas, _botCanvas;
        private GameObject _topTextObj, _botTextObj;
        private TextMeshProUGUI _topTMP, _botTMP;
        private RectTransform _topRect, _botRect;
        private float _scrollOffset;
        private float _time;

        [System.NonSerialized] public Color currentFloorColor = Color.white;
        [System.NonSerialized] public bool floorColorCycleActive = false;
        [System.NonSerialized] public float floorColorCycleSpeed = 0.5f;
        [System.NonSerialized] public float externalTime = 0f;

        private static readonly Color[] CyclePairA = {
            new Color(0f, 0.8f, 0f),
            new Color(0f, 0f, 0f),
            new Color(0.9f, 0.1f, 0.1f),
            new Color(0.15f, 0.25f, 0.9f)
        };
        private static readonly Color[] CyclePairB = {
            new Color(1f, 0.9f, 0f),
            new Color(1f, 1f, 1f),
            new Color(1f, 1f, 1f),
            new Color(1f, 1f, 1f)
        };

        void OnEnable() { Setup(); }
        void OnDisable() { Cleanup(); }

        void Setup()
        {
            _topRT = CreateRT("JugglerTopRT");
            _botRT = CreateRT("JugglerBotRT");

            CreateBand(ref _topCam, ref _topCanvas, ref _topTextObj, ref _topTMP, ref _topRect,
                        "Top", _topRT, topFontSize);
            CreateBand(ref _botCam, ref _botCanvas, ref _botTextObj, ref _botTMP, ref _botRect,
                        "Bot", _botRT, bottomFontSize);

            _scrollOffset = 0f;
            _time = 0f;
        }

        void Cleanup()
        {
            DestroyBand(ref _topTextObj, ref _topCanvas, ref _topCam, ref _topRT);
            DestroyBand(ref _botTextObj, ref _botCanvas, ref _botCam, ref _botRT);
        }

        RenderTexture CreateRT(string rtName)
        {
            var rt = new RenderTexture(2048, 256, 0, RenderTextureFormat.ARGB32);
            rt.name = rtName;
            rt.filterMode = FilterMode.Bilinear;
            rt.wrapMode = TextureWrapMode.Clamp;
            rt.Create();
            return rt;
        }

        void CreateBand(ref Camera cam, ref GameObject canvasObj, ref GameObject textObj,
                         ref TextMeshProUGUI tmp, ref RectTransform rect,
                         string tag, RenderTexture rt, float fontSize)
        {

            var camObj = new GameObject($"JugglerText_{tag}_Cam");
            camObj.hideFlags = HideFlags.HideAndDontSave;
            camObj.transform.SetParent(transform);
            camObj.transform.localPosition = Vector3.zero;
            cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0);
            cam.cullingMask = 1 << 31;
            cam.orthographic = true;
            cam.orthographicSize = 128f;
            cam.nearClipPlane = -10f;
            cam.farClipPlane = 10f;
            cam.depth = -100;
            cam.targetTexture = rt;
            cam.enabled = true;

            canvasObj = new GameObject($"JugglerText_{tag}_Canvas");
            canvasObj.hideFlags = HideFlags.HideAndDontSave;
            canvasObj.layer = 31;
            canvasObj.transform.SetParent(cam.transform);
            canvasObj.transform.localPosition = Vector3.zero;
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            var scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2048, 256);

            textObj = new GameObject($"JugglerText_{tag}_Text");
            textObj.hideFlags = HideFlags.HideAndDontSave;
            textObj.layer = 31;
            textObj.transform.SetParent(canvasObj.transform);
            tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.enableWordWrapping = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.color = Color.white;
            tmp.richText = true;
            rect = textObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 0.5f);
            rect.anchorMax = new Vector2(0, 0.5f);
            rect.pivot = new Vector2(0, 0.5f);
            rect.sizeDelta = new Vector2(8000, 256);
        }

        void DestroyBand(ref GameObject textObj, ref GameObject canvasObj, ref Camera cam, ref RenderTexture rt)
        {
            if (textObj) DestroyImmediate(textObj); textObj = null;
            if (canvasObj) DestroyImmediate(canvasObj); canvasObj = null;
            if (cam && cam.gameObject) DestroyImmediate(cam.gameObject); cam = null;
            if (rt) { rt.Release(); DestroyImmediate(rt); rt = null; }
        }

        void EnsureFont(TextMeshProUGUI tmp)
        {
            if (tmp != null && tmp.font == null)
            {
                var f = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
                if (f == null) f = TMP_Settings.defaultFontAsset;
                if (f != null) tmp.font = f;
            }
        }

        void Update()
        {
            if (_topTMP == null || _botTMP == null) return;
            EnsureFont(_topTMP);
            EnsureFont(_botTMP);
            if (_topTMP.font == null || _botTMP.font == null) return;

            float dt = Application.isPlaying ? Time.deltaTime : 0.016f;
            _time += dt;

            Color textColor = ComputeFloorCycleColor();

            UpdateTopTitle(textColor);

            UpdateBottomScroller(dt, textColor);
        }

        Color ComputeFloorCycleColor()
        {
            if (!syncToFloor)
            {

                return Color.white;
            }
            if (!floorColorCycleActive)
            {

                float hue = Mathf.Repeat(_time * colorSpeed, 1f);
                return Color.HSVToRGB(hue, 0.8f, 1f);
            }

            float cycleDur = 2f;
            float totalDur = 4f * cycleDur;
            float t = Mathf.Repeat(externalTime * floorColorCycleSpeed, totalDur);
            int idx = Mathf.FloorToInt(t / cycleDur);
            int next = (idx + 1) % 4;
            float blend = (t / cycleDur) - idx;
            float fade = Mathf.Clamp01(blend * cycleDur / 0.4f - (cycleDur - 0.4f) / 0.4f);
            fade = fade * fade * (3f - 2f * fade);

            Color colA = Color.Lerp(CyclePairA[idx], CyclePairA[next], fade);
            Color colB = Color.Lerp(CyclePairB[idx], CyclePairB[next], fade);

            float chromaA = Mathf.Max(colA.r, Mathf.Max(colA.g, colA.b)) - Mathf.Min(colA.r, Mathf.Min(colA.g, colA.b));
            float chromaB = Mathf.Max(colB.r, Mathf.Max(colB.g, colB.b)) - Mathf.Min(colB.r, Mathf.Min(colB.g, colB.b));
            Color dominant = chromaA >= chromaB ? colA : colB;

            float brightness = Mathf.Max(dominant.r, Mathf.Max(dominant.g, dominant.b));
            if (brightness < 0.3f) dominant = Color.Lerp(dominant, Color.white, 0.5f);
            return dominant;
        }

        void UpdateTopTitle(Color textColor)
        {
            _topTMP.text = topMessage;
            _topTMP.fontSize = topFontSize;

            float entranceT = Mathf.Clamp01(_time / entranceDuration);
            float easeT = 1f - Mathf.Pow(1f - entranceT, 3f);

            float pulse = 1f + Mathf.Sin(_time * pulseSpeed * Mathf.PI * 2f) * pulseAmount * entranceT;
            float scale = easeT * pulse;

            _topTMP.alignment = TextAlignmentOptions.Midline;
            _topRect.anchorMin = new Vector2(0.5f, 0.5f);
            _topRect.anchorMax = new Vector2(0.5f, 0.5f);
            _topRect.pivot = new Vector2(0.5f, 0.5f);
            _topRect.anchoredPosition = Vector2.zero;
            _topRect.localScale = Vector3.one * scale;

            float glowPulse = 1f + 0.3f * Mathf.Sin(_time * 2.1f);
            _topTMP.color = textColor * glowPulse;

            _topTMP.ForceMeshUpdate();
            var info = _topTMP.textInfo;
            if (info == null) return;

            for (int mi = 0; mi < info.meshInfo.Length; mi++)
            {
                var meshInfo = info.meshInfo[mi];
                var verts = meshInfo.vertices;
                if (verts == null || verts.Length == 0) continue;

                for (int ci = 0; ci < info.characterCount; ci++)
                {
                    var ch = info.characterInfo[ci];
                    if (!ch.isVisible || ch.materialReferenceIndex != mi) continue;
                    int vi = ch.vertexIndex;
                    if (vi + 3 >= verts.Length) continue;

                    float charWave = Mathf.Sin(ci * 0.5f + _time * 3f) * 3f * entranceT;

                    float charDelay = ci * 0.06f;
                    float charEntrance = Mathf.Clamp01((_time - charDelay) / (entranceDuration * 0.6f));
                    float charScale = 1f - Mathf.Pow(1f - charEntrance, 2f);

                    float cx = (verts[vi + 0].x + verts[vi + 2].x) * 0.5f;
                    float cy = (verts[vi + 0].y + verts[vi + 1].y) * 0.5f;
                    for (int v = 0; v < 4; v++)
                    {
                        verts[vi + v].x = cx + (verts[vi + v].x - cx) * charScale;
                        verts[vi + v].y = cy + (verts[vi + v].y - cy) * charScale + charWave;
                    }
                }
            }
            _topTMP.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }

        void UpdateBottomScroller(float dt, Color textColor)
        {
            _botTMP.text = bottomMessage;
            _botTMP.fontSize = bottomFontSize;

            _scrollOffset += scrollSpeed * dt;
            _botTMP.ForceMeshUpdate();
            float textW = _botTMP.preferredWidth;
            if (textW > 0 && _scrollOffset > textW + 2048f)
                _scrollOffset -= textW + 2048f;

            _botRect.anchorMin = new Vector2(0, 0.5f);
            _botRect.anchorMax = new Vector2(0, 0.5f);
            _botRect.pivot = new Vector2(0, 0.5f);
            _botRect.anchoredPosition = new Vector2(2048f - _scrollOffset, 0);
            _botRect.localScale = Vector3.one;

            _botTMP.color = textColor * 1.3f;

            _botTMP.ForceMeshUpdate();
            var info = _botTMP.textInfo;
            if (info == null) return;

            for (int mi = 0; mi < info.meshInfo.Length; mi++)
            {
                var meshInfo = info.meshInfo[mi];
                var verts = meshInfo.vertices;
                if (verts == null || verts.Length == 0) continue;

                for (int ci = 0; ci < info.characterCount; ci++)
                {
                    var ch = info.characterInfo[ci];
                    if (!ch.isVisible || ch.materialReferenceIndex != mi) continue;
                    int vi = ch.vertexIndex;
                    if (vi + 3 >= verts.Length) continue;

                    float waveY = Mathf.Sin(ch.origin * 0.008f + _time * waveSpeed) * waveAmplitude;

                    float wobble = Mathf.Sin(ci * 1.3f + _time * 5.5f) * 4f;

                    float scalePulse = 1f + 0.08f * Mathf.Sin(ci * 0.7f + _time * 2.5f);

                    float cx = (verts[vi + 0].x + verts[vi + 2].x) * 0.5f;
                    float cy = (verts[vi + 0].y + verts[vi + 1].y) * 0.5f;
                    for (int v = 0; v < 4; v++)
                    {
                        verts[vi + v].x = cx + (verts[vi + v].x - cx) * scalePulse;
                        verts[vi + v].y = cy + (verts[vi + v].y - cy) * scalePulse + waveY + wobble;
                    }
                }
            }
            _botTMP.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }

        public void ApplyToMaterial(Material mat)
        {
            if (mat == null) return;

            ForceRender();

            if (_topRT != null)
            {
                mat.SetTexture("_TopText", _topRT);
                mat.SetFloat("_TopTextVertPos", topVerticalPos);
                mat.SetFloat("_TopTextEnabled", 1f);
            }
            if (_botRT != null)
            {
                mat.SetTexture("_BotText", _botRT);
                mat.SetFloat("_BotTextVertPos", bottomVerticalPos);
                mat.SetFloat("_BotTextEnabled", 1f);
            }
        }

        private void ForceRender()
        {
            if (_topCam != null) _topCam.Render();
            if (_botCam != null) _botCam.Render();
        }

        public void ResetAnimation()
        {
            _time = 0f;
            _scrollOffset = 0f;
        }
    }
}
