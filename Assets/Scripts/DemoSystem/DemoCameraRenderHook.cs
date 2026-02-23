using UnityEngine;

namespace DemoSystem
{

    public sealed class DemoCameraRenderHook : MonoBehaviour
    {
        private DemoManager _demoManager;

        private void Awake()
        {
            _demoManager = FindObjectOfType<DemoManager>();
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (_demoManager == null)
            {
                _demoManager = FindObjectOfType<DemoManager>();
            }

            if (_demoManager == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            _demoManager.RenderToScreen(source, destination);
        }
    }
}
