using System;
using UnityEngine;

namespace Type12ShuttleMod
{
    /// <summary>
    /// Attached dynamically to instantiated explosions to scale particle systems, shockwaves, and light radii.
    /// Pure Unity MonoBehaviour with no BepInEx dependencies.
    /// </summary>
    public class ExplosionScaleController : MonoBehaviour
    {
        public static float ConfigFireballScale = 1.8f;
        public static float ConfigShockwaveScale = 0.4f;
        public static float ConfigVibrancy = 1.8f;

        private void Start()
        {
            ApplyScale();
        }

        public void ApplyScale()
        {
            float fireballScale = ConfigFireballScale;
            float shockwaveScale = ConfigShockwaveScale;
            float vibrancy = ConfigVibrancy;

            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t == transform) continue;
                string name = t.name.ToLowerInvariant();
                if (name.Contains("wilson") || name.Contains("shockwave") || name.Contains("grounddust") || name.Contains("fastdust"))
                {
                    t.localScale = Vector3.one * shockwaveScale;
                }
                else if (name.Contains("fireball") || name.Contains("flash") || name.Contains("shrapnel") || name.Contains("smoke"))
                {
                    t.localScale = Vector3.one * fireballScale;
                }
            }

            foreach (var ps in GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

                string psName = ps.gameObject.name.ToLowerInvariant();
                if (psName.Contains("wilson") || psName.Contains("shockwave") || psName.Contains("dust"))
                {
                    main.startSizeMultiplier *= shockwaveScale;
                }
                else if (psName.Contains("fireball") || psName.Contains("flash"))
                {
                    main.startSizeMultiplier *= fireballScale;
                }
            }

            foreach (var l in GetComponentsInChildren<Light>(true))
            {
                l.range *= fireballScale;
                l.intensity *= vibrancy;
                l.color = Color.Lerp(l.color, new Color(1.0f, 0.68f, 0.22f), 0.45f);
            }
        }
    }
}
