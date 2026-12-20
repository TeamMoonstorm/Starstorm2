using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
namespace SS2.Components
{
    public class LerpRainIntensity : MonoBehaviour
    {
        public PostProcessVolume postProcessVolume;
        public float endIntensity;
        public float duration;

        private FloatParameter rainIntensity;
        private float stopwatch;
        private float startIntensity;
        private void Awake()
        {
            // Without a volume with rain there's nothing to lerp; Start and FixedUpdate would throw too.
            if (!postProcessVolume || !postProcessVolume.profile || !postProcessVolume.profile.HasSettings<SobelRain>())
            {
                enabled = false;
                return;
            }
            rainIntensity = postProcessVolume.profile.GetSetting<SobelRain>().rainIntensity;
        }

        private void Start()
        {
            startIntensity = rainIntensity;
        }

        void FixedUpdate()
        {
            rainIntensity.Interp(startIntensity, endIntensity, Mathf.Clamp01(stopwatch / duration));
            stopwatch += Time.fixedDeltaTime;

            if (stopwatch > duration)
                enabled = false;
        }
    }
}