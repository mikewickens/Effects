using UnityEngine;
using TMPro;

[ExecuteAlways]
public class DemoScroller : MonoBehaviour
{
    [Header("Text")]
    [TextArea(2, 5)]
    public string message = "GREETINGS FROM THE JUGGLER ENCORE DEMO ... RESPECT TO ALL SCENERS PAST AND PRESENT ...";

    [Header("Scroll")]
    public float scrollSpeed = 80f;

    [Header("Wave")]
    public float waveAmplitude = 0.06f;
    public float waveFrequency = 3f;

    [Header("Color")]
    public bool colorCycle = true;
    public float colorSpeed = 0.15f;
    [ColorUsage(false, true)]
    public Color baseColor = new Color(1f, 1f, 1f, 1f);

    [Header("Glow")]
    [Range(0f, 2f)]
    public float glowIntensity = 1.2f;

    [Header("Position in Sky")]
    [Range(0f, 1f)]
    public float skyVerticalPosition = 0.7f;

    [Header("References (auto-created if empty)")]
    public Camera textCamera;
    public RenderTexture textRT;

    private GameObject canvasObj;
    private GameObject textObj;
    private TextMeshProUGUI tmpText;
    private RectTransform textRect;
    private Canvas canvas;
    private float scrollOffset;
    private float textWorldWidth;

    void OnEnable()
    {
        SetupTextRendering();
    }

    void OnDisable()
    {
        CleanupTextRendering();
    }

    void SetupTextRendering()
    {

        if (textRT == null)
        {
            textRT = new RenderTexture(2048, 256, 0, RenderTextureFormat.ARGB32);
            textRT.name = "DemoScrollerRT";
            textRT.filterMode = FilterMode.Bilinear;
            textRT.wrapMode = TextureWrapMode.Clamp;
            textRT.Create();
        }

        if (textCamera == null)
        {
            var camObj = new GameObject("DemoScroller_Camera");
            camObj.hideFlags = HideFlags.HideAndDontSave;
            camObj.transform.SetParent(transform);
            camObj.transform.localPosition = Vector3.zero;
            textCamera = camObj.AddComponent<Camera>();
            textCamera.clearFlags = CameraClearFlags.SolidColor;
            textCamera.backgroundColor = new Color(0, 0, 0, 0);
            textCamera.cullingMask = 1 << 31;
            textCamera.orthographic = true;
            textCamera.orthographicSize = 128f;
            textCamera.nearClipPlane = -10f;
            textCamera.farClipPlane = 10f;
            textCamera.depth = -100;
            textCamera.targetTexture = textRT;
            textCamera.enabled = true;
        }

        if (canvasObj == null)
        {
            canvasObj = new GameObject("DemoScroller_Canvas");
            canvasObj.hideFlags = HideFlags.HideAndDontSave;
            canvasObj.layer = 31;
            canvasObj.transform.SetParent(textCamera.transform);
            canvasObj.transform.localPosition = Vector3.zero;

            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = textCamera;
            canvas.planeDistance = 1f;

            var scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2048, 256);
        }

        if (textObj == null)
        {
            textObj = new GameObject("DemoScroller_Text");
            textObj.hideFlags = HideFlags.HideAndDontSave;
            textObj.layer = 31;
            textObj.transform.SetParent(canvasObj.transform);

            tmpText = textObj.AddComponent<TextMeshProUGUI>();
            tmpText.fontSize = 120;
            tmpText.fontStyle = FontStyles.Bold;
            tmpText.alignment = TextAlignmentOptions.MidlineLeft;
            tmpText.enableWordWrapping = false;
            tmpText.overflowMode = TextOverflowModes.Overflow;
            tmpText.color = Color.white;
            tmpText.richText = true;

            textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0, 0.5f);
            textRect.anchorMax = new Vector2(0, 0.5f);
            textRect.pivot = new Vector2(0, 0.5f);
            textRect.sizeDelta = new Vector2(8000, 256);
        }

        scrollOffset = 0f;
    }

    void CleanupTextRendering()
    {
        if (textObj != null) DestroyImmediate(textObj);
        if (canvasObj != null) DestroyImmediate(canvasObj);
        if (textCamera != null && textCamera.gameObject != gameObject)
            DestroyImmediate(textCamera.gameObject);
        textCamera = null;
        if (textRT != null)
        {
            textRT.Release();
            DestroyImmediate(textRT);
            textRT = null;
        }
    }

    void Update()
    {
        if (tmpText == null || textRect == null) return;

        if (tmpText.font == null)
        {
            var defaultFont = Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (defaultFont == null)
                defaultFont = TMPro.TMP_Settings.defaultFontAsset;
            if (defaultFont == null) return;
            tmpText.font = defaultFont;
        }

        tmpText.text = message;

        float dt = Application.isPlaying ? Time.deltaTime : 0.016f;
        scrollOffset += scrollSpeed * dt;

        tmpText.ForceMeshUpdate();
        textWorldWidth = tmpText.preferredWidth;
        if (textWorldWidth > 0 && scrollOffset > textWorldWidth + 2048f)
            scrollOffset -= textWorldWidth + 2048f;

        textRect.anchoredPosition = new Vector2(2048f - scrollOffset, 0);

        if (colorCycle)
        {
            float hue = Mathf.Repeat(Time.time * colorSpeed, 1f);
            Color c = Color.HSVToRGB(hue, 0.7f, 1f);
            tmpText.color = c * glowIntensity;
        }
        else
        {
            tmpText.color = baseColor * glowIntensity;
        }

        tmpText.ForceMeshUpdate();
        var textInfo = tmpText.textInfo;
        if (textInfo == null || textInfo.meshInfo == null) return;
        for (int i = 0; i < textInfo.meshInfo.Length; i++)
        {
            var meshInfo = textInfo.meshInfo[i];
            var verts = meshInfo.vertices;
            if (verts == null || verts.Length == 0) continue;

            for (int j = 0; j < textInfo.characterCount; j++)
            {
                var charInfo = textInfo.characterInfo[j];
                if (!charInfo.isVisible) continue;
                if (charInfo.materialReferenceIndex != i) continue;

                int vi = charInfo.vertexIndex;
                if (vi + 3 >= verts.Length) continue;
                float waveY = Mathf.Sin((charInfo.origin * 0.01f + Time.time * waveFrequency)) * waveAmplitude * 100f;

                verts[vi + 0].y += waveY;
                verts[vi + 1].y += waveY;
                verts[vi + 2].y += waveY;
                verts[vi + 3].y += waveY;
            }
        }
        tmpText.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }

    public void ApplyToMaterial(Material mat)
    {
        if (mat == null || textRT == null) return;
        mat.SetTexture("_SkyText", textRT);
        mat.SetFloat("_SkyTextVertPos", skyVerticalPosition);
    }
}
