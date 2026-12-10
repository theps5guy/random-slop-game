using UnityEngine;

namespace HorrorTag.Maps
{
    /// Applies per-map lighting atmosphere. Add to a scene root and assign its MapProfile.
    /// Use baked lighting and hand-authored geometry for final art; this is not a map generator.
    public class MapSceneSetup : MonoBehaviour
    {
        public MapProfile profile;
        public Light[] keyLights;
        public float ambientIntensity = 0.8f;

        void Awake()
        {
            if (profile == null) return;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = profile.ambientColor;
            RenderSettings.ambientIntensity = ambientIntensity;
            RenderSettings.fog = profile.useFog;
            RenderSettings.fogColor = profile.fogColor;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = profile.fogDensity;

            if (keyLights != null)
                foreach (var light in keyLights)
                    if (light != null) light.color = Color.Lerp(light.color, profile.ambientColor, 0.25f);
        }
    }
}