using System;
using System.Reflection;
using UnityEngine;

namespace Type12ShuttleMod
{
    /// <summary>
    /// Real-time controller for the Type-12 Federation Phaser Cannon.
    /// Synchronizes laser properties with BepInEx F1 menu settings, delivers active transverse target sweeping,
    /// applies structural shearing damage to sever airframe joints, and spawns contact micro-explosions.
    /// Manages smooth target tracking and continuous unbroken beam emission during target switching.
    /// </summary>
    public class Type12PhaserController : MonoBehaviour
    {
        private static readonly FieldInfo fColor = typeof(Laser).GetField("color", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fPower = typeof(Laser).GetField("power", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fMaxAngle = typeof(Laser).GetField("maxAngle", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fDamageAtRange = typeof(Laser).GetField("damageAtRange", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fBeamRenderer = typeof(Laser).GetField("beamRenderer", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fHitTransform = typeof(Laser).GetField("hitTransform", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fHitOffset = typeof(Laser).GetField("hitOffset", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fBlastDamage = typeof(Laser).GetField("blastDamage", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fFireDamage = typeof(Laser).GetField("fireDamage", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fDirectionTransform = typeof(Laser).GetField("directionTransform", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fSources = typeof(Laser).GetField("sources", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fVolume = typeof(Laser).GetField("volume", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fPitch = typeof(Laser).GetField("pitch", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fBeamScale = typeof(Laser).GetField("beamScale", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fBeamTransform = typeof(Laser).GetField("beamTransform", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fFireCommanded = typeof(Laser).GetField("fireCommanded", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fHitEffectSpawn = typeof(Laser).GetField("hitEffectSpawn", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fHitParticles = typeof(Laser).GetField("hitParticles", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fWeaponStation = typeof(Weapon).GetField("weaponStation", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo fCurrentTargetTransform = typeof(Laser).GetField("currentTargetTransform", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo fLastFired = typeof(Weapon).GetField("lastFired", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo fFireTime = typeof(Laser).GetField("fireTime", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo fLaserLastFired = typeof(Laser).GetField("laserLastFired", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo mLaserSound = typeof(Laser).GetMethod("LaserSound", BindingFlags.Instance | BindingFlags.NonPublic);

        private Laser laser;
        private Renderer cachedBeamRenderer;
        private Transform cachedDirectionTransform;
        private Transform cachedBeamTransform;
        private GameObject solidCoreObj;
        private MeshRenderer solidCoreRenderer;
        private Material solidCoreMat;
        private Light muzzleLight;
        private Light hitLight;

        private const int MAX_BOOSTER_SOURCES = 9;
        private AudioSource[] boosterSources;
        private bool audioConfigured = false;

        private Color currentHdrColor = new Color(34.0f, 13.0f, 1.5f, 1f);
        private Color currentStandardLightColor = new Color(1.0f, 0.65f, 0.15f);

        private Vector3 currentAimDirection;
        private bool initializedAimDirection = false;

        private float currentHeat = 0f;
        private bool isOverheated = false;
        private float overheatCooldownTimer = 0f;
        private float contactBurstTimer = 0f;

        private void Awake()
        {
            laser = GetComponent<Laser>();
            if (laser != null)
            {
                cachedBeamRenderer = fBeamRenderer?.GetValue(laser) as Renderer;
                cachedDirectionTransform = fDirectionTransform?.GetValue(laser) as Transform;
                cachedBeamTransform = fBeamTransform?.GetValue(laser) as Transform;
            }
            SetupDynamicLights();
            SetupSolidCoreBeam();
        }

        private void Start()
        {
            if (Type12ShuttlePlugin.Instance != null)
            {
                var p = Type12ShuttlePlugin.Instance;
                p.PhaserPresetConfig.SettingChanged += OnSettingChanged;
                p.PhaserColorConfig.SettingChanged += OnSettingChanged;
                p.PhaserTargetingTestModeConfig.SettingChanged += OnSettingChanged;
                p.PhaserDamageEnabledConfig.SettingChanged += OnSettingChanged;
                p.PhaserPowerConfig.SettingChanged += OnSettingChanged;
                p.PhaserFireDamageConfig.SettingChanged += OnSettingChanged;
                p.PhaserBlastDamageConfig.SettingChanged += OnSettingChanged;
                p.PhaserRangeConfig.SettingChanged += OnSettingChanged;
                p.PhaserGimbalAngleConfig.SettingChanged += OnSettingChanged;
                p.PhaserTrackingRateConfig.SettingChanged += OnSettingChanged;
                p.PhaserBeamWidthConfig.SettingChanged += OnSettingChanged;
                p.PhaserVolumeConfig.SettingChanged += OnSettingChanged;
                p.PhaserPitchConfig.SettingChanged += OnSettingChanged;
                p.PhaserCustomRedConfig.SettingChanged += OnSettingChanged;
                p.PhaserCustomGreenConfig.SettingChanged += OnSettingChanged;
                p.PhaserCustomBlueConfig.SettingChanged += OnSettingChanged;
                p.PhaserPiercingEnabledConfig.SettingChanged += OnSettingChanged;
                p.PhaserPiercingDamageConfig.SettingChanged += OnSettingChanged;
                p.PhaserBuildingDPSConfig.SettingChanged += OnSettingChanged;
                p.PhaserShearingDamageConfig.SettingChanged += OnSettingChanged;
                p.PhaserShearImpactForceConfig.SettingChanged += OnSettingChanged;
                p.PhaserTinyExplosionRadiusConfig.SettingChanged += OnSettingChanged;
                p.PhaserTinyExplosionDPSConfig.SettingChanged += OnSettingChanged;
                p.PhaserSweepEnabledConfig.SettingChanged += OnSettingChanged;
                p.PhaserShearingEnabledConfig.SettingChanged += OnSettingChanged;
                p.PhaserContactExplosionsEnabledConfig.SettingChanged += OnSettingChanged;
            }

            ApplyConfig();
        }

        private void OnDisable()
        {
            StopAllPhaserAudio();
        }

        private void OnDestroy()
        {
            StopAllPhaserAudio();

            if (Type12ShuttlePlugin.Instance != null)
            {
                var p = Type12ShuttlePlugin.Instance;
                p.PhaserPresetConfig.SettingChanged -= OnSettingChanged;
                p.PhaserColorConfig.SettingChanged -= OnSettingChanged;
                p.PhaserTargetingTestModeConfig.SettingChanged -= OnSettingChanged;
                p.PhaserDamageEnabledConfig.SettingChanged -= OnSettingChanged;
                p.PhaserPowerConfig.SettingChanged -= OnSettingChanged;
                p.PhaserFireDamageConfig.SettingChanged -= OnSettingChanged;
                p.PhaserBlastDamageConfig.SettingChanged -= OnSettingChanged;
                p.PhaserRangeConfig.SettingChanged -= OnSettingChanged;
                p.PhaserGimbalAngleConfig.SettingChanged -= OnSettingChanged;
                p.PhaserTrackingRateConfig.SettingChanged -= OnSettingChanged;
                p.PhaserBeamWidthConfig.SettingChanged -= OnSettingChanged;
                p.PhaserVolumeConfig.SettingChanged -= OnSettingChanged;
                p.PhaserPitchConfig.SettingChanged -= OnSettingChanged;
                p.PhaserCustomRedConfig.SettingChanged -= OnSettingChanged;
                p.PhaserCustomGreenConfig.SettingChanged -= OnSettingChanged;
                p.PhaserCustomBlueConfig.SettingChanged -= OnSettingChanged;
                p.PhaserPiercingEnabledConfig.SettingChanged -= OnSettingChanged;
                p.PhaserPiercingDamageConfig.SettingChanged -= OnSettingChanged;
                p.PhaserBuildingDPSConfig.SettingChanged -= OnSettingChanged;
                p.PhaserShearingDamageConfig.SettingChanged -= OnSettingChanged;
                p.PhaserShearImpactForceConfig.SettingChanged -= OnSettingChanged;
                p.PhaserTinyExplosionRadiusConfig.SettingChanged -= OnSettingChanged;
                p.PhaserTinyExplosionDPSConfig.SettingChanged -= OnSettingChanged;
                p.PhaserSweepEnabledConfig.SettingChanged -= OnSettingChanged;
                p.PhaserShearingEnabledConfig.SettingChanged -= OnSettingChanged;
                p.PhaserContactExplosionsEnabledConfig.SettingChanged -= OnSettingChanged;
            }

            if (muzzleLight != null) Destroy(muzzleLight.gameObject);
            if (hitLight != null) Destroy(hitLight.gameObject);
            if (solidCoreObj != null) Destroy(solidCoreObj);
            if (solidCoreMat != null) Destroy(solidCoreMat);

            if (boosterSources != null)
            {
                for (int i = 0; i < boosterSources.Length; i++)
                {
                    if (boosterSources[i] != null) Destroy(boosterSources[i]);
                }
                boosterSources = null;
            }
        }

        private void OnSettingChanged(object sender, EventArgs e)
        {
            ApplyConfig();
            ApplyAudioConfig();
        }

        private void SetupDynamicLights()
        {
            var muzzleObj = new GameObject("Phaser_MuzzleLight");
            muzzleObj.transform.SetParent(transform, false);
            muzzleLight = muzzleObj.AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.range = 22f;
            muzzleLight.intensity = 3.5f;
            muzzleLight.enabled = false;

            var hitObj = new GameObject("Phaser_HitLight");
            hitObj.transform.SetParent(transform, false);
            hitLight = hitObj.AddComponent<Light>();
            hitLight.type = LightType.Point;
            hitLight.range = 35f;
            hitLight.intensity = 5.0f;
            hitLight.enabled = false;
        }

        private void SetupSolidCoreBeam()
        {
            if (cachedBeamTransform == null && laser != null)
            {
                cachedBeamTransform = fBeamTransform?.GetValue(laser) as Transform;
            }
            if (cachedBeamTransform == null) return;

            Transform existing = cachedBeamTransform.Find("Phaser_SolidCore");
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

            solidCoreObj = new GameObject("Phaser_SolidCore");
            solidCoreObj.transform.SetParent(cachedBeamTransform, false);
            solidCoreObj.transform.localPosition = Vector3.zero;
            solidCoreObj.transform.localRotation = Quaternion.identity;
            solidCoreObj.transform.localScale = Vector3.one;

            var meshFilter = solidCoreObj.AddComponent<MeshFilter>();
            solidCoreRenderer = solidCoreObj.AddComponent<MeshRenderer>();
            meshFilter.sharedMesh = GenerateCoreBeamMesh(0.08f);

            if (cachedBeamRenderer != null && cachedBeamRenderer.sharedMaterial != null)
            {
                solidCoreMat = new Material(cachedBeamRenderer.sharedMaterial);
                solidCoreMat.name = "Phaser_SolidCore_Mat";
                if (solidCoreMat.HasProperty("_Cull")) solidCoreMat.SetFloat("_Cull", 0f);
                if (solidCoreMat.HasProperty("_Emissive")) solidCoreMat.SetFloat("_Emissive", 1.0f);
                solidCoreRenderer.material = solidCoreMat;
            }

            solidCoreRenderer.enabled = false;
            UpdateBeamMaterialColors();
        }

        private static Mesh GenerateCoreBeamMesh(float radius)
        {
            Mesh mesh = new Mesh();
            mesh.name = "Phaser_CoreBeamMesh";

            Vector3[] verts = new Vector3[8];
            verts[0] = new Vector3(0f, -radius, 0f);
            verts[1] = new Vector3(0f,  radius, 0f);
            verts[2] = new Vector3(0f,  radius, 1f);
            verts[3] = new Vector3(0f, -radius, 1f);

            verts[4] = new Vector3(-radius, 0f, 0f);
            verts[5] = new Vector3( radius, 0f, 0f);
            verts[6] = new Vector3( radius, 0f, 1f);
            verts[7] = new Vector3(-radius, 0f, 1f);

            int[] tris = new int[]
            {
                0, 1, 2,  0, 2, 3,
                2, 1, 0,  3, 2, 0,
                4, 5, 6,  4, 6, 7,
                6, 5, 4,  7, 6, 4
            };

            Vector2[] uvs = new Vector2[8];
            uvs[0] = new Vector2(0f, 0f); uvs[1] = new Vector2(1f, 0f);
            uvs[2] = new Vector2(1f, 1f); uvs[3] = new Vector2(0f, 1f);
            uvs[4] = new Vector2(0f, 0f); uvs[5] = new Vector2(1f, 0f);
            uvs[6] = new Vector2(1f, 1f); uvs[7] = new Vector2(0f, 1f);

            Color white = Color.white;
            Color[] cols = new Color[] { white, white, white, white, white, white, white, white };

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.uv = uvs;
            mesh.colors = cols;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public void ApplyConfig()
        {
            if (laser == null || Type12ShuttlePlugin.Instance == null) return;

            var plugin = Type12ShuttlePlugin.Instance;



            switch (plugin.PhaserColorConfig.Value)
            {
                case Type12ShuttlePlugin.PhaserColorMode.Starfleet_Amber:
                    currentHdrColor = new Color(34.0f, 13.0f, 1.5f, 1f);
                    currentStandardLightColor = new Color(1.0f, 0.65f, 0.15f);
                    break;
                case Type12ShuttlePlugin.PhaserColorMode.Defiant_Crimson:
                    currentHdrColor = new Color(45.0f, 2.5f, 1.8f, 1f);
                    currentStandardLightColor = new Color(1.0f, 0.12f, 0.08f);
                    break;
                case Type12ShuttlePlugin.PhaserColorMode.Sovereign_Gold:
                    currentHdrColor = new Color(38.0f, 25.0f, 2.0f, 1f);
                    currentStandardLightColor = new Color(1.0f, 0.85f, 0.25f);
                    break;
                case Type12ShuttlePlugin.PhaserColorMode.Disruptor_Green:
                    currentHdrColor = new Color(2.5f, 38.0f, 4.0f, 1f);
                    currentStandardLightColor = new Color(0.15f, 1.0f, 0.25f);
                    break;
                case Type12ShuttlePlugin.PhaserColorMode.Cobalt_Blue:
                    currentHdrColor = new Color(2.0f, 14.0f, 44.0f, 1f);
                    currentStandardLightColor = new Color(0.2f, 0.5f, 1.0f);
                    break;
                case Type12ShuttlePlugin.PhaserColorMode.Antimatter_Violet:
                    currentHdrColor = new Color(28.0f, 3.0f, 36.0f, 1f);
                    currentStandardLightColor = new Color(0.8f, 0.15f, 1.0f);
                    break;
                case Type12ShuttlePlugin.PhaserColorMode.Custom_RGB:
                    float r = plugin.PhaserCustomRedConfig.Value;
                    float g = plugin.PhaserCustomGreenConfig.Value;
                    float b = plugin.PhaserCustomBlueConfig.Value;
                    currentHdrColor = new Color(r * 28.0f, g * 28.0f, b * 28.0f, 1f);
                    currentStandardLightColor = new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b));
                    break;
                default:
                    currentHdrColor = new Color(34.0f, 13.0f, 1.5f, 1f);
                    currentStandardLightColor = new Color(1.0f, 0.65f, 0.15f);
                    break;
            }

            fColor?.SetValue(laser, currentHdrColor);
            UpdateBeamMaterialColors();
            fPower?.SetValue(laser, plugin.PhaserPowerConfig.Value);
            fMaxAngle?.SetValue(laser, plugin.PhaserGimbalAngleConfig.Value);
            fVolume?.SetValue(laser, plugin.PhaserVolumeConfig.Value);
            fPitch?.SetValue(laser, plugin.PhaserPitchConfig.Value);

            bool dmgOn = (plugin.PhaserDamageEnabledConfig == null || plugin.PhaserDamageEnabledConfig.Value)
                         && (plugin.PhaserTargetingTestModeConfig == null || !plugin.PhaserTargetingTestModeConfig.Value);

            if (dmgOn)
            {
                fFireDamage?.SetValue(laser, plugin.PhaserFireDamageConfig.Value);
                fBlastDamage?.SetValue(laser, plugin.PhaserBlastDamageConfig.Value);
            }
            else
            {
                fFireDamage?.SetValue(laser, 0f);
                fBlastDamage?.SetValue(laser, 0f);
            }

            float maxRange = plugin.PhaserRangeConfig.Value;
            var curve = new AnimationCurve(
                new Keyframe(0f, 1.0f, 0f, 0f),
                new Keyframe(maxRange, 0.05f, -0.0002f, -0.0002f)
            );
            fDamageAtRange?.SetValue(laser, curve);

            // Synchronize TargetRequirements so target switching/locking works beyond 10km!
            if (laser.info != null)
            {
                var tr = laser.info.targetRequirements;
                tr.maxRange = maxRange;
                tr.minRange = 0f;
                laser.info.targetRequirements = tr;
            }
            var ws = fWeaponStation?.GetValue(laser) as WeaponStation ?? laser.GetComponentInParent<WeaponStation>();
            if (ws != null && ws.WeaponInfo != null)
            {
                var tr = ws.WeaponInfo.targetRequirements;
                tr.maxRange = maxRange;
                tr.minRange = 0f;
                ws.WeaponInfo.targetRequirements = tr;
            }

            float widthMult = plugin.PhaserBeamWidthConfig.Value;
            float baseBeamScale = 0.22f; // 22 cm base beam diameter in meters
            float targetBeamWidth = baseBeamScale * widthMult;
            fBeamScale?.SetValue(laser, targetBeamWidth);

            UpdateBeamMaterialColors();

            ApplyAudioConfig();
        }

        private void UpdateBeamMaterialColors()
        {
            if (cachedBeamRenderer == null && laser != null)
            {
                cachedBeamRenderer = fBeamRenderer?.GetValue(laser) as Renderer;
            }

            if (cachedBeamRenderer != null && cachedBeamRenderer.material != null)
            {
                Material mat = cachedBeamRenderer.material;
                mat.SetVector("_WorldOffset", (Vector4)Datum.originPosition);
                mat.SetColor("_Color", currentHdrColor);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", currentHdrColor);
                if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", currentHdrColor);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", currentHdrColor * 2.0f);
            }

            if (solidCoreRenderer != null && solidCoreMat != null)
            {
                solidCoreMat.SetVector("_WorldOffset", (Vector4)Datum.originPosition);
                // Incandescent hot inner core: blend beam color with white
                Color innerHot = Color.Lerp(currentHdrColor, Color.white * 12.0f, 0.40f);
                solidCoreMat.SetColor("_Color", innerHot);
                if (solidCoreMat.HasProperty("_BaseColor")) solidCoreMat.SetColor("_BaseColor", innerHot);
                if (solidCoreMat.HasProperty("_TintColor")) solidCoreMat.SetColor("_TintColor", innerHot);
                if (solidCoreMat.HasProperty("_EmissionColor")) solidCoreMat.SetColor("_EmissionColor", innerHot * 2.0f);
            }

            if (muzzleLight != null)
            {
                muzzleLight.color = currentStandardLightColor;
            }
            if (hitLight != null)
            {
                hitLight.color = currentStandardLightColor;
            }
        }

        private void ApplyAudioConfig()
        {
            if (laser == null || Type12ShuttlePlugin.Instance == null) return;

            var sources = fSources?.GetValue(laser) as AudioSource[];
            if (sources == null || sources.Length == 0) return;

            var plugin = Type12ShuttlePlugin.Instance;
            float vol = plugin.PhaserVolumeConfig.Value;
            float pit = plugin.PhaserPitchConfig.Value;

            bool isPlayer = false;
            if (laser.attachedUnit is Aircraft aircraft)
            {
                isPlayer = aircraft.Player != null;
            }

            for (int i = 0; i < sources.Length; i++)
            {
                if (sources[i] != null)
                {
                    sources[i].volume = Mathf.Clamp01(vol);
                    sources[i].pitch = pit;
                    // Player gets 0.20f spatialBlend (80% 2D stereo in cockpit/chase cam for cockpit immersion)
                    // AI units get 1.0f spatialBlend (100% 3D positional audio so AI combat doesn't blast into player ears)
                    sources[i].spatialBlend = isPlayer ? 0.20f : 1.0f;
                    sources[i].minDistance = isPlayer ? 50f : 15f;
                    sources[i].maxDistance = isPlayer ? 1500f : 600f;
                    sources[i].spread = 60f;
                    sources[i].dopplerLevel = 0f;
                }
            }

            // Layer secondary booster AudioSources when volume > 1.0 ONLY for player aircraft to prevent AI audio saturation
            if (isPlayer && sources.Length >= 2 && sources[1] != null)
            {
                AudioSource primaryLoop = sources[1];
                if (boosterSources == null || boosterSources.Length != MAX_BOOSTER_SOURCES)
                {
                    boosterSources = new AudioSource[MAX_BOOSTER_SOURCES];
                    for (int b = 0; b < MAX_BOOSTER_SOURCES; b++)
                    {
                        var booster = laser.gameObject.AddComponent<AudioSource>();
                        booster.playOnAwake = false;
                        booster.loop = true;
                        boosterSources[b] = booster;
                    }
                }

                float remainingVol = Mathf.Max(0f, vol - 1.0f);
                for (int b = 0; b < boosterSources.Length; b++)
                {
                    var booster = boosterSources[b];
                    if (booster != null)
                    {
                        booster.outputAudioMixerGroup = primaryLoop.outputAudioMixerGroup;
                        booster.clip = primaryLoop.clip;
                        booster.spatialBlend = primaryLoop.spatialBlend;
                        booster.minDistance = primaryLoop.minDistance;
                        booster.maxDistance = primaryLoop.maxDistance;
                        booster.spread = primaryLoop.spread;
                        booster.dopplerLevel = primaryLoop.dopplerLevel;

                        float thisVol = Mathf.Clamp01(remainingVol);
                        booster.volume = thisVol;
                        booster.pitch = pit;
                        remainingVol -= thisVol;
                    }
                }
            }

            audioConfigured = true;
        }

        private bool IsWeaponStationActive()
        {
            if (laser == null) return false;
            if (laser.attachedUnit is Aircraft aircraft && aircraft.weaponManager != null)
            {
                var activeStation = aircraft.weaponManager.currentWeaponStation;
                if (activeStation != null)
                {
                    var myStation = fWeaponStation?.GetValue(laser) as WeaponStation;
                    if (myStation != null)
                        return activeStation == myStation;
                    return activeStation.Weapons != null && activeStation.Weapons.Contains(laser);
                }
            }
            return true;
        }

        private void UpdateAudioPlayback()
        {
            if (laser == null) return;

            var sources = fSources?.GetValue(laser) as AudioSource[];
            AudioSource primaryLoop = (sources != null && sources.Length > 1) ? sources[1] : null;

            bool isWeaponActive = IsWeaponStationActive();
            bool fireCommanded = (bool)(fFireCommanded?.GetValue(laser) ?? false);
            float lastFired = fLastFired != null ? (float)fLastFired.GetValue(laser) : 0f;
            bool recentlyFired = (Time.timeSinceLevelLoad - lastFired) <= 0.12f;

            bool isActuallyFiring = laser.enabled && isWeaponActive && fireCommanded && recentlyFired && !isOverheated;

            if (isActuallyFiring)
            {
                fFireTime?.SetValue(laser, 0.25f);
                fLaserLastFired?.SetValue(laser, Time.timeSinceLevelLoad);

                if (primaryLoop != null)
                {
                    if (!primaryLoop.isPlaying)
                    {
                        primaryLoop.loop = true;
                        primaryLoop.Play();
                    }

                    if (boosterSources != null)
                    {
                        for (int b = 0; b < boosterSources.Length; b++)
                        {
                            var booster = boosterSources[b];
                            if (booster == null) continue;

                            if (booster.volume > 0.001f)
                            {
                                booster.pitch = primaryLoop.pitch;
                                if (!booster.isPlaying)
                                {
                                    booster.timeSamples = primaryLoop.timeSamples;
                                    booster.Play();
                                }
                            }
                            else if (booster.isPlaying)
                            {
                                booster.Stop();
                            }
                        }
                    }
                }
            }
            else
            {
                StopAllPhaserAudio();
            }
        }

        private void StopAllPhaserAudio()
        {
            fFireTime?.SetValue(laser, 0f);
            fFireCommanded?.SetValue(laser, false);

            var sources = fSources?.GetValue(laser) as AudioSource[];
            if (sources != null)
            {
                for (int i = 0; i < sources.Length; i++)
                {
                    if (sources[i] != null && sources[i].isPlaying)
                    {
                        sources[i].Stop();
                    }
                }
            }

            if (boosterSources != null)
            {
                for (int b = 0; b < boosterSources.Length; b++)
                {
                    if (boosterSources[b] != null && boosterSources[b].isPlaying)
                    {
                        boosterSources[b].Stop();
                    }
                }
            }
        }

        /// <summary>
        /// Called by LaserFixedUpdatePatch prefix. Completely replaces vanilla Laser.FixedUpdate
        /// for phasers to guarantee smooth tracking transitions, continuous firing during target swap,
        /// and dynamic piercing/shearing mechanics without 10km cutoffs or jittery flicking.
        /// </summary>
        public void ExecutePhaserFixedUpdate()
        {
            if (laser == null || Type12ShuttlePlugin.Instance == null) return;

            var plugin = Type12ShuttlePlugin.Instance;
            if (cachedDirectionTransform == null)
                cachedDirectionTransform = fDirectionTransform?.GetValue(laser) as Transform;
            if (cachedBeamRenderer == null)
                cachedBeamRenderer = fBeamRenderer?.GetValue(laser) as Renderer;
            if (cachedBeamTransform == null)
                cachedBeamTransform = fBeamTransform?.GetValue(laser) as Transform;

            if (cachedDirectionTransform == null) return;

            if (!initializedAimDirection)
            {
                currentAimDirection = cachedDirectionTransform.forward;
                initializedAimDirection = true;
            }

            if (!audioConfigured)
            {
                ApplyAudioConfig();
            }

            bool isWeaponActive = IsWeaponStationActive();
            bool isFiring = isWeaponActive && (bool)(fFireCommanded?.GetValue(laser) ?? false);
            float lastFired = fLastFired != null ? (float)fLastFired.GetValue(laser) : 0f;
            bool recentlyFired = (Time.timeSinceLevelLoad - lastFired) <= 0.12f;
            if (!recentlyFired)
            {
                isFiring = false;
            }

            if (isFiring && laser.attachedUnit is Aircraft aiCraft && aiCraft.Player == null)
            {
                if (plugin.AIPermittedToUsePhaserConfig != null && !plugin.AIPermittedToUsePhaserConfig.Value)
                {
                    isFiring = false;
                }
            }

            // Handle optional thermal overheat mechanic
            if (plugin.PhaserHeatEnabledConfig != null && plugin.PhaserHeatEnabledConfig.Value)
            {
                if (isOverheated)
                {
                    overheatCooldownTimer -= Time.fixedDeltaTime;
                    currentHeat = Mathf.Max(0f, currentHeat - plugin.PhaserCoolingRateConfig.Value * Time.fixedDeltaTime);

                    if (overheatCooldownTimer <= 0f && currentHeat <= 25f)
                    {
                        isOverheated = false;
                    }
                    isFiring = false;
                }
                else if (isFiring)
                {
                    currentHeat += plugin.PhaserHeatBuildupRateConfig.Value * Time.fixedDeltaTime;
                    if (currentHeat >= 100f)
                    {
                        isOverheated = true;
                        overheatCooldownTimer = plugin.PhaserOverheatCooldownConfig.Value;
                        isFiring = false;
                    }
                }
                else
                {
                    currentHeat = Mathf.Max(0f, currentHeat - plugin.PhaserCoolingRateConfig.Value * Time.fixedDeltaTime);
                }
            }

            float maxRange = plugin.PhaserRangeConfig.Value;
            float maxGimbalAngle = plugin.PhaserGimbalAngleConfig.Value;
            float trackingRate = plugin.PhaserTrackingRateConfig != null ? plugin.PhaserTrackingRateConfig.Value : 90.0f;

            // 1. Target Tracking: Locate target world position
            Transform curTargetTransform = fCurrentTargetTransform?.GetValue(laser) as Transform;
            Vector3 desiredAimPoint;

            if (curTargetTransform != null)
            {
                // TARGET LOCKED:
                Vector3 targetCenter = curTargetTransform.position;

                // Hull-slicing sweep ONLY when sweeping is enabled in F1 menu and actively firing
                if (plugin.PhaserSweepEnabledConfig != null && plugin.PhaserSweepEnabledConfig.Value && isFiring)
                {
                    // Calculate target physical half-dimensions to bound the sweep firmly onto the airframe
                    float halfSpan = 3.5f;  // lateral wingspan bound in meters
                    float halfChord = 3.0f; // longitudinal chord bound in meters

                    var colliders = curTargetTransform.root.GetComponentsInChildren<Collider>();
                    if (colliders != null && colliders.Length > 0)
                    {
                        Bounds b = colliders[0].bounds;
                        for (int i = 1; i < colliders.Length; i++)
                        {
                            b.Encapsulate(colliders[i].bounds);
                        }
                        // Use 55% of extents so the sweep slices securely across the fuselage/wings without ever leaving the craft
                        halfSpan = Mathf.Clamp(b.extents.x * 0.55f, 0.8f, 5.0f);
                        halfChord = Mathf.Clamp(b.extents.z * 0.55f, 0.8f, 5.0f);
                    }

                    float freq = plugin.PhaserSweepSpeedConfig != null ? plugin.PhaserSweepSpeedConfig.Value : 1.5f;
                    float offsetX = Mathf.Sin(Time.time * freq * Mathf.PI * 2f) * halfSpan;
                    float offsetZ = Mathf.Cos(Time.time * freq * 0.65f * Mathf.PI * 2f) * halfChord;

                    Vector3 localSweepOffset = (curTargetTransform.right * offsetX) + (curTargetTransform.forward * offsetZ);
                    desiredAimPoint = targetCenter + localSweepOffset;
                }
                else
                {
                    // Locked dead-center on target
                    desiredAimPoint = targetCenter;
                }
            }
            else
            {
                // NO TARGET LOCKED:
                // Strictly boresighted straight ahead! Zero sweep, zero wandering!
                desiredAimPoint = laser.transform.position + laser.transform.forward * maxRange;
            }

            // 2. Smooth Gimbal Transition: Clamped by maxAngle and interpolated by trackingRate
            Vector3 toAim = desiredAimPoint - laser.transform.position;
            if (toAim.sqrMagnitude < 0.01f) toAim = laser.transform.forward;
            Vector3 desiredDir = toAim.normalized;

            Vector3 clampedTargetDir = Vector3.RotateTowards(
                laser.transform.forward,
                desiredDir,
                maxGimbalAngle * Mathf.Deg2Rad,
                0f
            );

            // Smoothly rotate current aim direction towards the clamped target direction
            currentAimDirection = Vector3.RotateTowards(
                currentAimDirection,
                clampedTargetDir,
                trackingRate * Mathf.Deg2Rad * Time.fixedDeltaTime,
                0f
            );

            cachedDirectionTransform.rotation = Quaternion.LookRotation(currentAimDirection);
            Vector3 finalFiringDir = currentAimDirection;

            // 3. Beam State: Active firing vs Idle
            if (!isFiring)
            {
                if (cachedBeamRenderer != null) cachedBeamRenderer.enabled = false;
                if (solidCoreRenderer != null) solidCoreRenderer.enabled = false;
                if (muzzleLight != null) muzzleLight.enabled = false;
                if (hitLight != null) hitLight.enabled = false;
                fHitTransform?.SetValue(laser, null);

                StopAllPhaserAudio();
                return;
            }

            // Firing active! Keep beam continuously enabled and update material colors & world offset
            fFireTime?.SetValue(laser, 0.25f);
            fLaserLastFired?.SetValue(laser, Time.timeSinceLevelLoad);

            if (cachedBeamRenderer != null) cachedBeamRenderer.enabled = true;
            if (solidCoreRenderer != null) solidCoreRenderer.enabled = true;
            UpdateBeamMaterialColors();

            float targetBeamWidth = 0.22f * plugin.PhaserBeamWidthConfig.Value;
            fBeamScale?.SetValue(laser, targetBeamWidth);

            Vector3 rayOrigin = cachedDirectionTransform.position;
            bool dmgOn = (plugin.PhaserDamageEnabledConfig == null || plugin.PhaserDamageEnabledConfig.Value)
                         && (plugin.PhaserTargetingTestModeConfig == null || !plugin.PhaserTargetingTestModeConfig.Value);

            // Physics Raycast
            if (Physics.Raycast(rayOrigin, finalFiringDir, out RaycastHit hit, maxRange, ~0, QueryTriggerInteraction.Ignore))
            {
                fHitTransform?.SetValue(laser, hit.collider.transform);
                fHitOffset?.SetValue(laser, hit.collider.transform.InverseTransformPoint(hit.point));

                if (cachedBeamTransform != null)
                {
                    cachedBeamTransform.position = rayOrigin;
                    cachedBeamTransform.rotation = Quaternion.LookRotation(hit.point - rayOrigin);
                    cachedBeamTransform.localScale = new Vector3(targetBeamWidth, targetBeamWidth, hit.distance);
                }

                if (solidCoreObj != null)
                {
                    solidCoreObj.transform.localScale = Vector3.one;
                }

                // Contact explosion light
                if (hitLight != null)
                {
                    contactBurstTimer += Time.fixedDeltaTime;
                    if (contactBurstTimer >= 0.05f)
                    {
                        contactBurstTimer = 0f;
                        hitLight.enabled = true;
                        hitLight.transform.position = hit.point;
                        hitLight.range = 8f * plugin.PhaserTinyExplosionRadiusConfig.Value;
                        hitLight.intensity = UnityEngine.Random.Range(5.0f, 9.0f);
                    }
                }

                // Reposition hit effect / sparks directly on the hit point
                var hitEffectSpawn = fHitEffectSpawn?.GetValue(laser) as GameObject;
                if (hitEffectSpawn != null)
                {
                    hitEffectSpawn.transform.SetParent(hit.collider.transform);
                    hitEffectSpawn.transform.position = hit.point;
                    hitEffectSpawn.transform.rotation = Quaternion.LookRotation(-finalFiringDir);

                    var hitParticles = fHitParticles?.GetValue(laser) as ParticleSystem[];
                    if (hitParticles != null)
                    {
                        for (int i = 0; i < hitParticles.Length; i++)
                        {
                            if (hitParticles[i] != null && !hitParticles[i].isPlaying)
                                hitParticles[i].Play();
                        }
                    }
                }

                // Apply continuous damage, shearing & piercing
                if (dmgOn)
                {
                    var damageable = hit.collider.GetComponentInParent<IDamageable>();
                    if (damageable != null)
                    {
                        float dt = Time.fixedDeltaTime;
                        bool isStructure = damageable is MapBuilding || (damageable is UnitPart up && (up.parentUnit is Scenery || up.parentUnit == null));
                        PersistentID sourceID = laser.attachedUnit != null ? laser.attachedUnit.persistentID : default(PersistentID);

                        if (isStructure)
                        {
                            float bldDPS = plugin.PhaserBuildingDPSConfig != null ? plugin.PhaserBuildingDPSConfig.Value : 35.0f;
                            float bldTick = bldDPS * dt;
                            damageable.TakeDamage(0f, 0f, 1.0f, 0f, bldTick, sourceID);
                        }
                        else
                        {
                            bool shearingOn = plugin.PhaserShearingEnabledConfig == null || plugin.PhaserShearingEnabledConfig.Value;
                            bool piercingOn = plugin.PhaserPiercingEnabledConfig == null || plugin.PhaserPiercingEnabledConfig.Value;
                            bool explosionsOn = plugin.PhaserContactExplosionsEnabledConfig == null || plugin.PhaserContactExplosionsEnabledConfig.Value;

                            float pierceDmg = piercingOn ? plugin.PhaserPiercingDamageConfig.Value * dt : 0f;
                            float shearCut = shearingOn ? plugin.PhaserShearingDamageConfig.Value * dt : 0f;
                            float shearForce = shearingOn ? plugin.PhaserShearImpactForceConfig.Value * dt : 0f;
                            float tinyBlast = explosionsOn ? plugin.PhaserTinyExplosionDPSConfig.Value * dt : 0f;
                            float fireDmg = plugin.PhaserFireDamageConfig.Value * dt;

                            damageable.TakeDamage(
                                pierceDmg + shearCut,
                                tinyBlast,
                                1.0f,
                                fireDmg,
                                shearForce,
                                sourceID
                            );
                        }
                    }
                }
            }
            else
            {
                // Firing into open sky: project beam to full range
                fHitTransform?.SetValue(laser, null);
                if (hitLight != null) hitLight.enabled = false;

                if (cachedBeamTransform != null)
                {
                    cachedBeamTransform.position = rayOrigin;
                    cachedBeamTransform.rotation = Quaternion.LookRotation(finalFiringDir);
                    cachedBeamTransform.localScale = new Vector3(targetBeamWidth, targetBeamWidth, maxRange);
                }

                if (solidCoreObj != null)
                {
                    solidCoreObj.transform.localScale = Vector3.one;
                }
            }

            // Dynamic muzzle glow
            if (muzzleLight != null)
            {
                muzzleLight.enabled = true;
                muzzleLight.transform.position = rayOrigin;
            }

            // Play continuous laser audio immediately with zero delay
            UpdateAudioPlayback();
        }

        private void LateUpdate()
        {
            if (cachedBeamTransform == null && laser != null)
            {
                cachedBeamTransform = fBeamTransform?.GetValue(laser) as Transform;
                if (cachedBeamTransform != null && solidCoreObj == null)
                {
                    SetupSolidCoreBeam();
                    ApplyConfig();
                }
            }

            if (cachedBeamRenderer != null && cachedBeamRenderer.material != null)
            {
                cachedBeamRenderer.material.SetVector("_WorldOffset", (Vector4)Datum.originPosition);
                if (cachedBeamRenderer.material.HasProperty("_Cull"))
                    cachedBeamRenderer.material.SetFloat("_Cull", 0f);
            }

            if (solidCoreRenderer != null && cachedBeamRenderer != null)
            {
                solidCoreRenderer.enabled = cachedBeamRenderer.enabled;
            }

            bool isWeaponActive = IsWeaponStationActive();

            // If laser component is disabled or missing, or weapon station is not active (e.g. switched weapons),
            // ensure all beams, lights, and audio are completely turned off immediately
            if (laser == null || !laser.enabled || !isWeaponActive)
            {
                if (cachedBeamRenderer != null) cachedBeamRenderer.enabled = false;
                if (solidCoreRenderer != null) solidCoreRenderer.enabled = false;
                if (muzzleLight != null) muzzleLight.enabled = false;
                if (hitLight != null) hitLight.enabled = false;
                StopAllPhaserAudio();
                return;
            }

            // Guaranteed per-frame audio state sync: stops phaser loop immediately when trigger is released
            UpdateAudioPlayback();
        }
    }
}
