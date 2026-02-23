using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitionFX : MonoBehaviour
{
    public enum TransitionStyle
    {
        CinematicFade = 0,
        TunnelSuck = 1,
        GlitchWipe = 2,
        Iris = 3
    }

    [Header("Timing")]
    public float outDuration = 0.45f;
    public float inDuration  = 0.55f;
    public AnimationCurve ease = AnimationCurve.EaseInOut(0,0,1,1);

    [Header("Look")]
    public TransitionStyle style = TransitionStyle.CinematicFade;
    [Range(0f, 2f)] public float intensity = 1.0f;

    [Header("Shader")]
    public Shader transitionShader;

    Material _mat;
    float _progress;
    float _seed;
    bool _active;

    static readonly int PropProgress  = Shader.PropertyToID("_Progress");
    static readonly int PropStyle     = Shader.PropertyToID("_Style");
    static readonly int PropSeed      = Shader.PropertyToID("_Seed");
    static readonly int PropIntensity = Shader.PropertyToID("_Intensity");

    void Awake()
    {
        DontDestroyOnLoad(gameObject);

        if (!transitionShader)
            transitionShader = Shader.Find("Hidden/DemosceneTransition");

        if (!transitionShader)
        {
            Debug.LogError("DemosceneTransition shader not found. Make sure the shader file exists.");
            enabled = false;
            return;
        }

        _mat = new Material(transitionShader) { hideFlags = HideFlags.HideAndDontSave };
        _seed = Random.Range(1f, 9999f);
    }

    void OnDestroy()
    {
        if (_mat) Destroy(_mat);
    }

    public void LoadSceneWithTransition(string sceneName, TransitionStyle? overrideStyle = null)
    {
        if (_active) return;
        if (overrideStyle.HasValue) style = overrideStyle.Value;
        StartCoroutine(DoTransition(sceneName));
    }

    IEnumerator DoTransition(string sceneName)
    {
        _active = true;
        _seed = Random.Range(1f, 9999f);

        yield return Animate(0f, 1f, outDuration);

        var op = SceneManager.LoadSceneAsync(sceneName);
        while (!op.isDone) yield return null;

        yield return null;

        yield return Animate(1f, 0f, inDuration);

        _active = false;
    }

    IEnumerator Animate(float a, float b, float duration)
    {
        if (duration <= 0.001f)
        {
            _progress = b;
            yield break;
        }

        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duration;
            float e = ease.Evaluate(Mathf.Clamp01(t));
            _progress = Mathf.Lerp(a, b, e);
            yield return null;
        }
        _progress = b;
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (_mat == null)
        {
            Graphics.Blit(src, dst);
            return;
        }

        if (!_active && _progress <= 0.0001f)
        {
            Graphics.Blit(src, dst);
            return;
        }

        _mat.SetFloat(PropProgress, _progress);
        _mat.SetFloat(PropStyle, (float)style);
        _mat.SetFloat(PropSeed, _seed);
        _mat.SetFloat(PropIntensity, intensity);

        Graphics.Blit(src, dst, _mat);
    }
}
