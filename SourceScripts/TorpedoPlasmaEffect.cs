using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedural Star Trek-style Photon Torpedo 3D Volumetric Plasma Orb.
/// Physically encapsulates the torpedo body with:
/// 1. Molten Containment Hull Superheating (Incandescent thermal casing, suppressed cold reflections)
/// 2. Concentrated Inner Core Optical Wash (Blinding incandescent glare directly on the hull)
/// 3. Volumetric Intersecting Outer Core Cross-Planes (Smooth Gaussian Radial Glow)
/// 4. True 3D Radiant Corona Spikes (Fibonacci Spherical Distribution, Tapering Needle Flares)
/// 5. Localized 3D Swirling Plasma Sparks (Spherical Orbiting Embers)
/// 6. Localized Dynamic Point Light Source
/// </summary>
[ExecuteAlways]
public class TorpedoPlasmaEffect : MonoBehaviour
{
    // Static configuration synchronized by BepInEx plugin at runtime
    public static float ConfigPlasmaScale = 1.0f;
    public static float ConfigSpikeScale = 1.0f;
    public static float ConfigSpikeBrightness = 1.0f;
    public static float ConfigRevealThreshold = 6.0f;
    public static float? ConfigBlastYield = null;
    public static float? ConfigPierceDamage = null;

    public enum TorpedoVisualType
    {
        Photon,      // Fiery reddish-orange matter/antimatter core with radiant spikes
        Quantum,     // Pure piercing white-blue high-energy burst
        Plasma,      // Vibrant emerald-green high-density plasma
        Transphasic  // Cyan / iridescent phase-shifting shimmer
    }

    [Header("Torpedo Visual Theme")]
    [SerializeField]
    public TorpedoVisualType torpedoType = TorpedoVisualType.Photon;

    [Header("Color Palette")]
    [SerializeField]
    public Color coreColor = new Color(1.0f, 0.65f, 0.18f, 1.0f);

    [SerializeField]
    public Color haloColor = new Color(1.0f, 0.28f, 0.04f, 0.85f);

    [SerializeField]
    public Color spikeColor = new Color(1.0f, 0.75f, 0.20f, 0.95f);

    [Header("3D Envelope Dimensions (Encapsulating Torpedo)")]
    [Tooltip("Radius of the volumetric plasma orb (meters). Engulfs torpedo width.")]
    [SerializeField]
    public float orbRadius = 1.6f;

    [Tooltip("Half-length of the volumetric plasma orb (meters). Engulfs torpedo length.")]
    [SerializeField]
    public float orbLength = 2.4f;

    [Tooltip("Length of the 3D radiant starburst spikes extending outward (meters).")]
    [SerializeField]
    public float spikeLength = 3.8f;

    [Header("Dynamics & Spin")]
    [SerializeField]
    public float pulseFrequency = 24.0f;

    [SerializeField]
    public float pulseIntensity = 0.18f;

    [SerializeField]
    public float spikeSpinRate = 480.0f; // Deg/sec continuous spin around flight axis

    [SerializeField]
    public float spikeTumbleRate = 45.0f; // Deg/sec gyroscopic precession

    [Header("Lighting")]
    [SerializeField]
    public bool enableLight = true;

    [SerializeField]
    public float lightIntensity = 3.0f;

    [SerializeField]
    public float lightRange = 24.0f;

    [Header("Audio")]
    [SerializeField]
    public AudioClip launchSound;

    // Generated runtime elements
    private GameObject visualsRoot;
    private GameObject corePlanesObj;
    private GameObject innerWashObj;
    private GameObject spikesObj;
    private ParticleSystem sparksParticleSystem;
    private Light plasmaLight;
    private Missile attachedMissile;

    private AudioSource launchAudioSource;
    private AudioSource engineAudioSource;

    private Texture2D proceduralGlowTex;
    private Texture2D proceduralSpikeTex;
    private Material sharedAdditiveMat;
    private Material cachedSpikeMat;
    private Mesh corePlanesMesh;
    private Mesh innerWashMesh;
    private Mesh spikesMesh;

    private List<Material> modifiedHullMaterials = new List<Material>();
    private List<MeshRenderer> missileHullRenderers = new List<MeshRenderer>();
    private bool hasTriggeredDetonation = false;
    private bool hasLaunched = false;
    private static readonly System.Reflection.FieldInfo missileIgnitionField =
        typeof(Missile).GetField("ignition", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    private static readonly System.Reflection.FieldInfo missileMotorField =
        typeof(Missile).GetField("motor", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    private static readonly System.Reflection.FieldInfo motorActivatedField =
        typeof(Missile).GetNestedType("Motor", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetField("activated", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    private bool IsMotorIgnited()
    {
        if (attachedMissile == null) return false;
        try
        {
            if (missileIgnitionField != null)
            {
                object val = missileIgnitionField.GetValue(attachedMissile);
                if (val is bool b && b) return true;
            }
            if (missileMotorField != null && motorActivatedField != null)
            {
                object mObj = missileMotorField.GetValue(attachedMissile);
                if (mObj != null)
                {
                    object actVal = motorActivatedField.GetValue(mObj);
                    if (actVal is bool ab && ab) return true;
                }
            }
        }
        catch { }
        return false;
    }

    private void Awake()
    {
        attachedMissile = GetComponentInParent<Missile>() ?? GetComponent<Missile>() ?? GetComponentInChildren<Missile>();
        ApplyThemePreset();
        SuppressConventionalSmoke();
        BuildProcedural3DVolumetricPlasma();
        SuperheatMissileHull();
        SyncWarheadConfig();

        if (visualsRoot != null)
        {
            visualsRoot.SetActive(false);
        }

        if (!Application.isPlaying)
        {
            StopAllAudioInEditMode();
            StopAllParticlesInEditMode();
        }
    }

    private void OnEnable()
    {
        if (visualsRoot == null)
        {
            attachedMissile = GetComponentInParent<Missile>() ?? GetComponent<Missile>() ?? GetComponentInChildren<Missile>();
            ApplyThemePreset();
            SuppressConventionalSmoke();
            BuildProcedural3DVolumetricPlasma();
            SuperheatMissileHull();
        }

        if (visualsRoot != null)
        {
            visualsRoot.SetActive(hasLaunched);
        }
        SyncWarheadConfig();

        if (!Application.isPlaying)
        {
            StopAllAudioInEditMode();
            StopAllParticlesInEditMode();
        }
    }

    private void OnDisable()
    {
        for (int i = 0; i < missileHullRenderers.Count; i++)
        {
            if (missileHullRenderers[i] != null) missileHullRenderers[i].enabled = true;
        }

        if (!Application.isPlaying)
        {
            StopAllAudioInEditMode();
            StopAllParticlesInEditMode();
            if (visualsRoot != null) SafeDestroy(visualsRoot);
        }
    }

    private void OnValidate()
    {
        ApplyThemePreset();
        if (visualsRoot != null)
        {
            BuildProcedural3DVolumetricPlasma();
        }
        if (!Application.isPlaying)
        {
            StopAllAudioInEditMode();
            StopAllParticlesInEditMode();
        }
    }

    private void Start()
    {
        if (!Application.isPlaying)
        {
            StopAllAudioInEditMode();
            StopAllParticlesInEditMode();
            return;
        }

        // Re-enforce superheated hull shading after any game startup routines
        SuperheatMissileHull();
    }

    private void StopAllAudioInEditMode()
    {
        if (Application.isPlaying) return;
        AudioSource[] sources = GetComponentsInChildren<AudioSource>(true);
        foreach (var s in sources)
        {
            if (s != null && s.isPlaying)
            {
                s.Stop();
            }
        }
    }

    private void StopAllParticlesInEditMode()
    {
        if (Application.isPlaying) return;
        ParticleSystem[] systems = GetComponentsInChildren<ParticleSystem>(true);
        foreach (var ps in systems)
        {
            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }

    private void InitAudioSources()
    {
        if (!Application.isPlaying) return;

        AudioSource[] sources = GetComponents<AudioSource>();
        foreach (var s in sources)
        {
            if (s.loop)
            {
                engineAudioSource = s;
            }
            else if (s.clip != null && (s.clip == launchSound || s.clip.name.ToLower().Contains("launch") || s.clip.name.ToLower().Contains("photon")))
            {
                launchAudioSource = s;
            }
        }

        // Trigger launch sound fallback if not already started by motor
        if (launchAudioSource != null && launchAudioSource.clip != null && !launchAudioSource.isPlaying)
        {
            launchAudioSource.Play();
        }

        // Start and ensure looping sustainer engine sound immediately on launch
        if (engineAudioSource != null)
        {
            engineAudioSource.loop = true;
            if (!engineAudioSource.isPlaying)
            {
                engineAudioSource.Play();
            }
        }
    }

    public void NotifyLaunched()
    {
        hasLaunched = true;
        if (visualsRoot != null)
        {
            visualsRoot.SetActive(true);
        }
        InitAudioSources();
    }

    public void ApplyThemePreset()
    {
        switch (torpedoType)
        {
            case TorpedoVisualType.Photon:
                coreColor = new Color(1.0f, 0.65f, 0.18f, 1.0f);
                haloColor = new Color(1.0f, 0.25f, 0.03f, 0.85f);
                spikeColor = new Color(1.0f, 0.75f, 0.22f, 0.95f);
                break;
            case TorpedoVisualType.Quantum:
                coreColor = new Color(0.95f, 0.98f, 1.0f, 1.0f);
                haloColor = new Color(0.20f, 0.60f, 1.0f, 0.85f);
                spikeColor = new Color(0.45f, 0.85f, 1.0f, 0.95f);
                break;
            case TorpedoVisualType.Plasma:
                coreColor = new Color(0.45f, 1.0f, 0.55f, 1.0f);
                haloColor = new Color(0.08f, 0.85f, 0.20f, 0.85f);
                spikeColor = new Color(0.70f, 1.0f, 0.35f, 0.95f);
                break;
            case TorpedoVisualType.Transphasic:
                coreColor = new Color(0.50f, 0.95f, 1.0f, 1.0f);
                haloColor = new Color(0.70f, 0.25f, 1.0f, 0.85f);
                spikeColor = new Color(0.85f, 0.55f, 1.0f, 0.95f);
                break;
        }
    }

    /// <summary>
    /// Superheats the physical missile hull materials with thermal incandescence (Option 1).
    /// Dims cold sunlight reflections and applies molten matter-antimatter emission so the
    /// casing naturally melts into the plasma sheath while staying 100% solid in spectator mode.
    /// </summary>
    private void SuperheatMissileHull()
    {
        missileHullRenderers.Clear();
        var renderers = GetComponentsInChildren<MeshRenderer>(true);
        foreach (var rend in renderers)
        {
            // Do not alter procedural visual objects
            if (visualsRoot != null && rend.transform.IsChildOf(visualsRoot.transform)) continue;
            if (!missileHullRenderers.Contains(rend)) missileHullRenderers.Add(rend);

            Material[] mats = rend.materials; // Instantiates per-torpedo material clones
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null || modifiedHullMaterials.Contains(m)) continue;
                modifiedHullMaterials.Add(m);

                // 1. Dim cold daylight reflections: replace bright gray military paint with dark charcoal
                Color graphiteBase = new Color(0.10f, 0.08f, 0.06f, 1.0f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", graphiteBase);
                if (m.HasProperty("_Color")) m.SetColor("_Color", graphiteBase);

                // Reduce specular shine from sunlight
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.15f);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.05f);

                // 2. Superheat the casing with HDR thermal containment emission
                Color moltenGlow = coreColor * 2.8f;
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", moltenGlow);
                if (m.HasProperty("_Emissive")) m.SetColor("_Emissive", moltenGlow);
            }
        }
    }

    private void SuppressConventionalSmoke()
    {
        // Suppress conventional dirty rocket smoke and fire particles
        var particleSystems = GetComponentsInChildren<ParticleSystem>(true);
        foreach (var ps in particleSystems)
        {
            if (ps == sparksParticleSystem) continue;
            var nameLower = ps.gameObject.name.ToLowerInvariant();
            if (nameLower.Contains("smoke") || nameLower.Contains("fwoosh") || nameLower.Contains("fire") ||
                nameLower.Contains("ramjet") || nameLower.Contains("cone") || nameLower.Contains("blue") || nameLower.Contains("orange"))
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.gameObject.SetActive(false);
            }
        }

        // Suppress conventional smoke trail emitters if present
        var trailEmitters = GetComponentsInChildren<TrailEmitter>(true);
        foreach (var te in trailEmitters)
        {
            te.StopTrail();
            te.enabled = false;
        }
    }

    private void SafeDestroy(UnityEngine.Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

    private void BuildProcedural3DVolumetricPlasma()
    {
        Transform existing = transform.Find("Procedural_3D_PhotonPlasmaSheath");
        if (existing != null)
        {
            SafeDestroy(existing.gameObject);
        }

        visualsRoot = new GameObject("Procedural_3D_PhotonPlasmaSheath");
        visualsRoot.hideFlags = HideFlags.DontSave;
        visualsRoot.transform.SetParent(transform, false);
        visualsRoot.transform.localPosition = Vector3.zero;
        visualsRoot.transform.localRotation = Quaternion.identity;
        visualsRoot.layer = 0; // Layer 0 = Default, guaranteed visible to all cameras

        // 1. Build procedural textures
        proceduralGlowTex = GenerateProceduralGlowTexture();
        proceduralSpikeTex = GenerateProceduralSpikeTexture();

        // 2. Build additive transparent material
        sharedAdditiveMat = CreateAdditiveMaterial(proceduralGlowTex);

        // 3a. Concentrated Inner Core Optical Wash (hugging the torpedo body to drown out gray hardware)
        innerWashObj = new GameObject("3D_InnerWashPlanes");
        innerWashObj.layer = 0;
        innerWashObj.transform.SetParent(visualsRoot.transform, false);
        var washFilter = innerWashObj.AddComponent<MeshFilter>();
        var washRenderer = innerWashObj.AddComponent<MeshRenderer>();
        washRenderer.material = sharedAdditiveMat;
        Color incandescentWhiteCore = Color.Lerp(coreColor, Color.white, 0.70f);
        innerWashMesh = GenerateVolumetricCoreMesh(orbRadius * 0.55f, orbLength * 0.85f, 6, incandescentWhiteCore, coreColor * 1.2f);
        washFilter.sharedMesh = innerWashMesh;

        // 3b. Volumetric Outer Core Intersecting Cross-Planes (Spherical + Longitudinal Sheath)
        corePlanesObj = new GameObject("3D_VolumetricCorePlanes");
        corePlanesObj.layer = 0;
        corePlanesObj.transform.SetParent(visualsRoot.transform, false);
        var coreFilter = corePlanesObj.AddComponent<MeshFilter>();
        var coreRenderer = corePlanesObj.AddComponent<MeshRenderer>();
        coreRenderer.material = sharedAdditiveMat;
        corePlanesMesh = GenerateVolumetricCoreMesh(orbRadius, orbLength, 6, coreColor, haloColor);
        coreFilter.sharedMesh = corePlanesMesh;

        // 4. True 3D Corona Spikes (Fibonacci Spherical Needle Flares)
        spikesObj = new GameObject("3D_RadiantCoronaSpikes");
        spikesObj.layer = 0;
        spikesObj.transform.SetParent(visualsRoot.transform, false);
        var spikesFilter = spikesObj.AddComponent<MeshFilter>();
        var spikesRenderer = spikesObj.AddComponent<MeshRenderer>();

        // Material with spike flare texture
        Material spikeMat = new Material(sharedAdditiveMat);
        spikeMat.name = "PhotonTorpedo_Spike_Mat";
        spikeMat.mainTexture = proceduralSpikeTex;
        if (spikeMat.HasProperty("_BaseMap")) spikeMat.SetTexture("_BaseMap", proceduralSpikeTex);
        if (spikeMat.HasProperty("_MainTex")) spikeMat.SetTexture("_MainTex", proceduralSpikeTex);
        Color spikeTint = spikeColor * (4.0f * ConfigSpikeBrightness);
        if (spikeMat.HasProperty("_BaseColor")) spikeMat.SetColor("_BaseColor", spikeTint);
        if (spikeMat.HasProperty("_Color")) spikeMat.SetColor("_Color", spikeTint);
        if (spikeMat.HasProperty("_TintColor")) spikeMat.SetColor("_TintColor", spikeTint);
        if (spikeMat.HasProperty("_EmissionColor")) spikeMat.SetColor("_EmissionColor", spikeTint * 4.5f);
        if (spikeMat.HasProperty("_Cull")) spikeMat.SetFloat("_Cull", 0f);
        spikesRenderer.material = spikeMat;
        cachedSpikeMat = spikeMat;

        float effectiveSpikeLen = Mathf.Max(spikeLength * 1.35f, 4.4f);
        spikesMesh = Generate3DCoronaSpikesMesh(28, orbRadius * 0.5f, effectiveSpikeLen, 0.68f, spikeColor);
        spikesFilter.sharedMesh = spikesMesh;

        // 5. 3D Swirling Plasma Spark Particles (Spherical Orbital Embers)
        GameObject sparksObj = new GameObject("3D_OrbitalPlasmaSparks");
        sparksObj.layer = 0;
        sparksObj.transform.SetParent(visualsRoot.transform, false);
        sparksParticleSystem = sparksObj.AddComponent<ParticleSystem>();
        var sparksRenderer = sparksObj.GetComponent<ParticleSystemRenderer>();
        sparksRenderer.material = sharedAdditiveMat;
        ConfigureSparksEmitter(sparksParticleSystem);

        // 6. Dynamic Point Light Source (Tuned to prevent overblown bloom in NVG / night)
        if (enableLight)
        {
            GameObject lightObj = new GameObject("3D_PlasmaGlowLight");
            lightObj.layer = 0;
            lightObj.transform.SetParent(visualsRoot.transform, false);
            plasmaLight = lightObj.AddComponent<Light>();
            plasmaLight.type = LightType.Point;
            plasmaLight.color = spikeColor;
            plasmaLight.range = Mathf.Min(lightRange, 14.0f);
            plasmaLight.intensity = Mathf.Min(lightIntensity, 1.4f);
            plasmaLight.shadows = LightShadows.None;
        }

        visualsRoot.SetActive(!Application.isPlaying || hasLaunched);
    }

    /// <summary>
    /// Generates a smooth, buttery Gaussian radial glow texture (128x128).
    /// Eliminates hard polygon edges completely.
    /// </summary>
    private Texture2D GenerateProceduralGlowTexture()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "Procedural_Glow_Tex";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2(0.5f, 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 uv = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                float dist = Vector2.Distance(uv, center) * 2f; // 0 at center, 1 at boundary

                if (dist >= 1.0f)
                {
                    pixels[y * size + x] = new Color(1f, 1f, 1f, 0f);
                }
                else
                {
                    // Super-Gaussian intense core + soft exponential halo
                    float core = Mathf.Exp(-dist * dist * 6.0f);
                    float halo = Mathf.Exp(-dist * 2.8f) * 0.65f;
                    float alpha = Mathf.Clamp01(core + halo);
                    float edgeFade = Mathf.SmoothStep(1.0f, 0.85f, dist);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha * edgeFade);
                }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    /// <summary>
    /// Generates a linear tapering flare texture for the radiant 3D spikes.
    /// </summary>
    private Texture2D GenerateProceduralSpikeTexture()
    {
        int w = 64;
        int h = 128;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.name = "Procedural_Spike_Tex";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / (h - 1); // 0 at base, 1 at tip
            // Taper: starts at 1.0 at base, narrows to razor point at tip
            float taper = Mathf.Lerp(1.0f, 0.08f, v);
            // Falloff: power 0.35 retains high core brightness all the way to the tip
            float lengthFalloff = Mathf.Pow(Mathf.Clamp01(1.0f - v), 0.35f);

            for (int x = 0; x < w; x++)
            {
                float u = ((float)x / (w - 1) - 0.5f) * 2f; // -1 to 1 across width
                float widthDist = Mathf.Abs(u) / taper;

                float alpha = 0f;
                if (widthDist < 1.0f)
                {
                    // Sharp incandescent needle spine + outer glow
                    float spine = Mathf.Exp(-widthDist * widthDist * 14.0f);
                    float glow = Mathf.Exp(-widthDist * widthDist * 2.5f) * 0.65f;
                    alpha = Mathf.Clamp01((spine + glow) * lengthFalloff);
                }

                pixels[y * w + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private Material CreateAdditiveMaterial(Texture2D glowTex)
    {
        Material mat = null;

        // 1. First priority: borrow native ParticleSystemRenderer material from missile itself
        // (Nuclear Option's proven in-engine particle shader for rocket flame & exhaust)
        var psRenderers = GetComponentsInChildren<ParticleSystemRenderer>(true);
        foreach (var pr in psRenderers)
        {
            if (pr != null && pr.sharedMaterial != null && pr.sharedMaterial.shader != null)
            {
                var sName = pr.sharedMaterial.shader.name;
                if (!sName.Contains("LaserCone") && !sName.Contains("Hidden"))
                {
                    mat = new Material(pr.sharedMaterial);
                    break;
                }
            }
        }

        // 2. Second priority: borrow from TrailRenderer on missile
        if (mat == null)
        {
            var trails = GetComponentsInChildren<TrailRenderer>(true);
            foreach (var tr in trails)
            {
                if (tr != null && tr.sharedMaterial != null && tr.sharedMaterial.shader != null)
                {
                    var sName = tr.sharedMaterial.shader.name;
                    if (!sName.Contains("LaserCone") && !sName.Contains("Hidden"))
                    {
                        mat = new Material(tr.sharedMaterial);
                        break;
                    }
                }
            }
        }

        // 3. Fallback to any active particle or trail renderer in scene
        if (mat == null)
        {
            try
            {
                var allPs = UnityEngine.Object.FindObjectsOfType<ParticleSystemRenderer>();
                foreach (var psr in allPs)
                {
                    if (psr != null && psr.sharedMaterial != null && psr.sharedMaterial.shader != null)
                    {
                        var sName = psr.sharedMaterial.shader.name;
                        if (!sName.Contains("LaserCone") && !sName.Contains("Hidden"))
                        {
                            mat = new Material(psr.sharedMaterial);
                            break;
                        }
                    }
                }
            }
            catch { }
        }

        // 4. Fallback: safe native unlit particle shaders
        if (mat == null)
        {
            string[] safeShaders = new string[]
            {
                "Universal Render Pipeline/Particles/Unlit",
                "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Particles/Simple Lit",
                "Particles/Standard Unlit",
                "Sprites/Default",
                "Mobile/Particles/Additive",
                "Legacy Shaders/Particles/Additive",
                "Unlit/Transparent",
                "Unlit/Color"
            };

            foreach (var sName in safeShaders)
            {
                try
                {
                    var s = Shader.Find(sName);
                    if (s != null)
                    {
                        mat = new Material(s);
                        break;
                    }
                }
                catch { }
            }
        }

        if (mat == null)
        {
            var anyRend = GetComponentInChildren<Renderer>();
            if (anyRend != null && anyRend.sharedMaterial != null && anyRend.sharedMaterial.shader != null)
            {
                mat = new Material(anyRend.sharedMaterial.shader);
            }
            else
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default"));
            }
        }

        mat.name = "PhotonTorpedo_Additive_Mat";

        if (glowTex != null)
        {
            mat.mainTexture = glowTex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", glowTex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", glowTex);
        }

        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = 3048; // Explicit particle transparent queue

        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1); // Transparent
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2); // Additive
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0); // Double-sided

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_SURFACE_TYPE_OPAQUE");
        mat.EnableKeyword("_BLENDMODE_ADD");
        mat.EnableKeyword("_EMISSION");

        Color hdrColor = coreColor * 4.0f;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdrColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", hdrColor);
        if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", hdrColor);
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", hdrColor * 4.0f);

        return mat;
    }

    /// <summary>
    /// Generates multi-planar intersecting cross-planes forming a true 3D volumetric plasma orb.
    /// Intersecting additive Gaussian gradients combine in 3D to produce intense core luminosity
    /// that falls off softly in all 3 dimensions.
    /// </summary>
    private Mesh GenerateVolumetricCoreMesh(float radXY, float radZ, int planeCount, Color innerCol, Color outerCol)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Procedural_VolumetricCorePlanes";

        List<Vector3> verts = new List<Vector3>();
        List<Color> cols = new List<Color>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        float halfLen = radZ;
        float halfW = radXY;

        // 1. Longitudinal intersecting planes rotated around flight axis (Z)
        for (int p = 0; p < planeCount; p++)
        {
            float angle = p * (180f / planeCount) * Mathf.Deg2Rad;
            Vector3 normal = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);

            int start = verts.Count;

            Vector3 p0 = -normal * halfW - Vector3.forward * halfLen;
            Vector3 p1 =  normal * halfW - Vector3.forward * halfLen;
            Vector3 p2 =  normal * halfW + Vector3.forward * halfLen;
            Vector3 p3 = -normal * halfW + Vector3.forward * halfLen;

            verts.Add(p0); cols.Add(outerCol); uvs.Add(new Vector2(0f, 0f));
            verts.Add(p1); cols.Add(outerCol); uvs.Add(new Vector2(1f, 0f));
            verts.Add(p2); cols.Add(outerCol); uvs.Add(new Vector2(1f, 1f));
            verts.Add(p3); cols.Add(outerCol); uvs.Add(new Vector2(0f, 1f));

            tris.Add(start + 0); tris.Add(start + 1); tris.Add(start + 2);
            tris.Add(start + 0); tris.Add(start + 2); tris.Add(start + 3);
        }

        // 2. Transverse equatorial disc planes (orthogonal to Z axis) for spherical end-on closure
        for (int disc = -1; disc <= 1; disc++)
        {
            float zPos = disc * halfLen * 0.45f;
            float discRadius = halfW * ((disc == 0) ? 1.0f : 0.82f);

            int start = verts.Count;

            Vector3 d0 = new Vector3(-discRadius, -discRadius, zPos);
            Vector3 d1 = new Vector3( discRadius, -discRadius, zPos);
            Vector3 d2 = new Vector3( discRadius,  discRadius, zPos);
            Vector3 d3 = new Vector3(-discRadius,  discRadius, zPos);

            verts.Add(d0); cols.Add(innerCol); uvs.Add(new Vector2(0f, 0f));
            verts.Add(d1); cols.Add(innerCol); uvs.Add(new Vector2(1f, 0f));
            verts.Add(d2); cols.Add(innerCol); uvs.Add(new Vector2(1f, 1f));
            verts.Add(d3); cols.Add(innerCol); uvs.Add(new Vector2(0f, 1f));

            tris.Add(start + 0); tris.Add(start + 1); tris.Add(start + 2);
            tris.Add(start + 0); tris.Add(start + 2); tris.Add(start + 3);
        }

        mesh.SetVertices(verts);
        mesh.SetColors(cols);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(radXY * 2.5f, radXY * 2.5f, radZ * 2.5f));
        return mesh;
    }

    /// <summary>
    /// Generates true 3D radiant geometric corona spikes arranged on a Fibonacci sphere.
    /// Each spike is a 3D cross-quad diamond flare projecting into 3D world space.
    /// </summary>
    private Mesh Generate3DCoronaSpikesMesh(int spikeCount, float baseRadius, float tipLength, float spikeBaseWidth, Color baseCol)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Procedural_3DCoronaSpikes";

        List<Vector3> verts = new List<Vector3>();
        List<Color> cols = new List<Color>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        for (int i = 0; i < spikeCount; i++)
        {
            // Fibonacci spherical distribution
            float y = 1f - (i / (float)(spikeCount - 1)) * 2f;
            float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            float phi = i * 2.39996323f; // Golden ratio angle

            Vector3 dir = new Vector3(Mathf.Cos(phi) * r, y, Mathf.Sin(phi) * r).normalized;

            Vector3 up = (Mathf.Abs(dir.y) < 0.9f) ? Vector3.up : Vector3.right;
            Vector3 tangent1 = Vector3.Cross(dir, up).normalized * (spikeBaseWidth * 0.5f);
            Vector3 tangent2 = Vector3.Cross(dir, tangent1).normalized * (spikeBaseWidth * 0.5f);

            float variation = 0.85f + (Mathf.Sin(i * 1.9f) * 0.5f + 0.5f) * 0.35f;
            float totalLen = tipLength * variation;

            Vector3 basePoint = dir * baseRadius;
            Vector3 tipPoint = dir * totalLen;

            // Two perpendicular intersecting quads along the spike direction
            Vector3[][] quadAxes = new Vector3[][] {
                new Vector3[] { tangent1 },
                new Vector3[] { tangent2 }
            };

            // Incandescent HDR spike flare with blazing white needle tip
            Color hdrBaseCol = Color.Lerp(baseCol * 3.5f, Color.white * 2.5f, 0.20f);
            Color hdrTipCol = Color.Lerp(baseCol * 5.0f, Color.white * 4.5f, 0.50f);

            foreach (var axis in quadAxes)
            {
                int start = verts.Count;
                Vector3 w = axis[0];

                Vector3 b0 = basePoint - w;
                Vector3 b1 = basePoint + w;
                Vector3 t1 = tipPoint + w * 0.08f;
                Vector3 t0 = tipPoint - w * 0.08f;

                verts.Add(b0); cols.Add(hdrBaseCol); uvs.Add(new Vector2(0f, 0f));
                verts.Add(b1); cols.Add(hdrBaseCol); uvs.Add(new Vector2(1f, 0f));
                verts.Add(t1); cols.Add(hdrTipCol);  uvs.Add(new Vector2(1f, 1f));
                verts.Add(t0); cols.Add(hdrTipCol);  uvs.Add(new Vector2(0f, 1f));

                tris.Add(start + 0); tris.Add(start + 1); tris.Add(start + 2);
                tris.Add(start + 0); tris.Add(start + 2); tris.Add(start + 3);
            }
        }

        mesh.SetVertices(verts);
        mesh.SetColors(cols);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(tipLength * 2.2f, tipLength * 2.2f, tipLength * 2.2f));
        return mesh;
    }

    /// <summary>
    /// Configures localized 3D swirling plasma spark particles inside the orb.
    /// Particles orbit the missile in 3D, providing unmistakable volumetric depth.
    /// </summary>
    private void ConfigureSparksEmitter(ParticleSystem ps)
    {
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = Application.isPlaying;
        main.startLifetime = 0.35f;
        main.startSpeed = 1.5f;
        main.startSize = 0.45f;
        main.startColor = coreColor;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 30;

        var emission = ps.emission;
        emission.rateOverTime = 35f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = orbRadius * 0.85f;

        // Velocity over lifetime: 3D orbital swirling velocity around flight axis (Z)
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.orbitalZ = new ParticleSystem.MinMaxCurve(10.0f);
        vel.orbitalX = new ParticleSystem.MinMaxCurve(2.0f);
        vel.orbitalY = new ParticleSystem.MinMaxCurve(2.0f);

        // Size over lifetime: fast energetic flicker
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 0.4f);
        curve.AddKey(0.5f, 1.2f);
        curve.AddKey(1f, 0.0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        if (!Application.isPlaying)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void Update()
    {
        if (visualsRoot == null)
        {
            BuildProcedural3DVolumetricPlasma();
            SuperheatMissileHull();
            if (visualsRoot == null) return;
        }

        // When not running in Play Mode, keep visuals statically visible as a preview; do not animate, rotate, or play audio
        if (!Application.isPlaying)
        {
            visualsRoot.transform.localScale = Vector3.one;
            StopAllAudioInEditMode();
            return;
        }

        if (attachedMissile == null)
        {
            attachedMissile = GetComponentInParent<Missile>() ?? GetComponent<Missile>() ?? GetComponentInChildren<Missile>();
        }

        // Check if missile motor has ignited to activate plasma
        if (!hasLaunched)
        {
            if (attachedMissile != null)
            {
                if (IsMotorIgnited())
                {
                    NotifyLaunched();
                }
            }
            else if (transform.parent == null)
            {
                NotifyLaunched();
            }
        }

        float time = Time.time;
        float dt = Time.deltaTime;

        // Dynamic plasma scale and zoom reveal configuration from F1 menu
        float plasmaScale = ConfigPlasmaScale;
        float revealThreshold = ConfigRevealThreshold;

        // Dynamic containment pulse (rapid oscillating matter/antimatter containment jitter) scaled by plasmaScale
        float pulse = 1f + Mathf.Sin(time * pulseFrequency) * pulseIntensity + (Mathf.Sin(time * 53f) * 0.04f);
        visualsRoot.transform.localScale = Vector3.one * (pulse * plasmaScale);

        if (plasmaLight != null)
        {
            plasmaLight.range = Mathf.Min(lightRange, 14.0f) * plasmaScale;
        }

        // Camera zoom & apparent distance calculation:
        // Lower FOV (camera zoom) magnifies the object, reducing apparent distance.
        Camera cam = Camera.main;
        if (cam == null) cam = Camera.current;

        float apparentDistance = 100f;
        if (cam != null)
        {
            float dist = Vector3.Distance(cam.transform.position, transform.position);
            float halfFovRad = (cam.fieldOfView * 0.5f) * Mathf.Deg2Rad;
            float fovFactor = Mathf.Tan(halfFovRad) / 0.57735027f; // normalized to standard 60 deg FOV (tan(30) = 0.57735)
            apparentDistance = dist * Mathf.Clamp(fovFactor, 0.02f, 2.0f);
        }

        // When zoomed in close enough (apparentDistance <= revealThreshold):
        // The physical torpedo casing becomes visible inside the plasma.
        // Farther away or without high zoom: the casing is completely hidden so only the blazing plasma orb is seen.
        float zoomRangeMax = revealThreshold * 1.3f;
        float zoomRangeMin = revealThreshold * 0.7f;
        float zoomFactor = Mathf.Clamp01((zoomRangeMax - apparentDistance) / (zoomRangeMax - zoomRangeMin));

        bool showCasing = !hasLaunched || (zoomFactor > 0.02f);
        for (int i = 0; i < missileHullRenderers.Count; i++)
        {
            var rend = missileHullRenderers[i];
            if (rend != null && rend.enabled != showCasing)
            {
                rend.enabled = showCasing;
            }
        }

        if (showCasing && modifiedHullMaterials.Count > 0)
        {
            Color incandescentWash = Color.Lerp(coreColor, Color.white, 0.85f);
            Color darkCharcoal = new Color(0.10f, 0.08f, 0.06f, 1.0f);
            Color currentBase = Color.Lerp(incandescentWash, darkCharcoal, zoomFactor);

            Color washEmission = coreColor * 4.5f;
            Color casingEmission = coreColor * 2.5f;
            Color currentEmission = Color.Lerp(washEmission, casingEmission, zoomFactor);

            for (int i = 0; i < modifiedHullMaterials.Count; i++)
            {
                var mat = modifiedHullMaterials[i];
                if (mat == null) continue;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", currentBase);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", currentBase);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", currentEmission);
                if (mat.HasProperty("_Emissive")) mat.SetColor("_Emissive", currentEmission);
            }
        }

        // Realtime Spike Brightness & Multi-Axis Rotation & Scale:
        if (cachedSpikeMat != null)
        {
            Color spikeTint = spikeColor * (4.0f * ConfigSpikeBrightness);
            if (cachedSpikeMat.HasProperty("_BaseColor")) cachedSpikeMat.SetColor("_BaseColor", spikeTint);
            if (cachedSpikeMat.HasProperty("_Color")) cachedSpikeMat.SetColor("_Color", spikeTint);
            if (cachedSpikeMat.HasProperty("_TintColor")) cachedSpikeMat.SetColor("_TintColor", spikeTint);
            if (cachedSpikeMat.HasProperty("_EmissionColor")) cachedSpikeMat.SetColor("_EmissionColor", spikeTint * 4.5f);
        }

        // Spikes rotate continuously around the flight axis + subtle gyroscopic precession
        if (spikesObj != null)
        {
            spikesObj.transform.localScale = Vector3.one * ConfigSpikeScale;
            spikesObj.transform.Rotate(0f, 0f, spikeSpinRate * dt, Space.Self);
            spikesObj.transform.Rotate(spikeTumbleRate * dt, spikeTumbleRate * 0.7f * dt, 0f, Space.Self);
        }

        // Inner wash and outer core planes counter-rotate slowly for dynamic multi-layered shimmering
        if (innerWashObj != null)
        {
            innerWashObj.transform.Rotate(0f, 0f, spikeSpinRate * 0.15f * dt, Space.Self);
        }

        if (corePlanesObj != null)
        {
            corePlanesObj.transform.Rotate(0f, 0f, -spikeSpinRate * 0.25f * dt, Space.Self);
        }

        // Guard engine audio: keep looping while active, stop on impact/disable
        if (engineAudioSource != null)
        {
            if (attachedMissile != null && !attachedMissile.disabled)
            {
                if (!engineAudioSource.isPlaying)
                {
                    engineAudioSource.loop = true;
                    engineAudioSource.Play();
                }
            }
            else if (attachedMissile != null && attachedMissile.disabled)
            {
                if (engineAudioSource.isPlaying)
                {
                    engineAudioSource.Stop();
                }
            }
        }

        // Deactivate visuals if torpedo impacts or disables, and scale explosion
        if (attachedMissile != null && attachedMissile.disabled)
        {
            if (hasLaunched)
            {
                if (visualsRoot != null && visualsRoot.activeSelf) visualsRoot.SetActive(false);
                for (int i = 0; i < missileHullRenderers.Count; i++)
                {
                    if (missileHullRenderers[i] != null) missileHullRenderers[i].enabled = false;
                }
                if (!hasTriggeredDetonation)
                {
                    hasTriggeredDetonation = true;
                    ScaleDetonationAtPosition(attachedMissile.transform.position);
                }
                return;
            }
        }
        else
        {
            if (!hasLaunched && attachedMissile != null && IsMotorIgnited())
            {
                NotifyLaunched();
            }

            if (visualsRoot != null && visualsRoot.activeSelf != hasLaunched)
            {
                visualsRoot.SetActive(hasLaunched);
            }
            SyncWarheadConfig();
        }
    }

    private static readonly System.Reflection.FieldInfo missileBlastYieldField =
        typeof(Missile).GetField("blastYield", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    private static readonly System.Reflection.FieldInfo missilePierceDamageField =
        typeof(Missile).GetField("pierceDamage", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    private static readonly System.Reflection.FieldInfo missileWarheadField =
        typeof(Missile).GetField("warhead", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    private static readonly System.Reflection.FieldInfo missileInfoField =
        typeof(Missile).GetField("info", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    private static readonly System.Reflection.FieldInfo[] warheadEffectFields = new System.Reflection.FieldInfo[]
    {
        typeof(Missile).GetNestedType("Warhead", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetField("airEffect", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance),
        typeof(Missile).GetNestedType("Warhead", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetField("armorEffect", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance),
        typeof(Missile).GetNestedType("Warhead", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetField("terrainEffect", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance),
        typeof(Missile).GetNestedType("Warhead", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetField("waterSurfaceEffect", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance),
        typeof(Missile).GetNestedType("Warhead", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetField("underwaterEffect", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance),
    };

    private void SyncWarheadConfig()
    {
        if (attachedMissile == null) return;

        if (ConfigBlastYield.HasValue)
        {
            missileBlastYieldField?.SetValue(attachedMissile, ConfigBlastYield.Value);
        }

        if (ConfigPierceDamage.HasValue)
        {
            missilePierceDamageField?.SetValue(attachedMissile, ConfigPierceDamage.Value);
        }

        var info = attachedMissile.GetWeaponInfo() ?? (missileInfoField?.GetValue(attachedMissile) as WeaponInfo);
        if (info != null)
        {
            if (ConfigPierceDamage.HasValue)
            {
                info.pierceDamage = ConfigPierceDamage.Value;
            }
            if (ConfigBlastYield.HasValue)
            {
                info.blastDamage = ConfigBlastYield.Value;
            }
        }

        try
        {
            var wh = missileWarheadField?.GetValue(attachedMissile);
            if (wh != null)
            {
                foreach (var field in warheadEffectFields)
                {
                    if (field != null)
                    {
                        var effectObj = field.GetValue(wh) as GameObject;
                        if (effectObj != null)
                        {
                            TagPrefabWithScaleController(effectObj);
                        }
                    }
                }
            }
        }
        catch { }
    }

    private void TagPrefabWithScaleController(GameObject prefab)
    {
        if (prefab == null) return;
        try
        {
            if (prefab.GetComponent<Type12ShuttleMod.ExplosionScaleController>() == null)
            {
                prefab.AddComponent<Type12ShuttleMod.ExplosionScaleController>();
            }
        }
        catch { }
    }

    private void ScaleDetonationAtPosition(Vector3 position)
    {
        // Search for spawned explosion clones nearby and scale them
        var allRenderers = FindObjectsOfType<ParticleSystemRenderer>();
        foreach (var r in allRenderers)
        {
            if (r == null) continue;
            Transform root = r.transform.root;
            if (root != null && (root.name.Contains("explosion") || root.name.Contains("Explosion") || root.name.Contains("100kg") || root.name.Contains("1000kg")))
            {
                if (Vector3.Distance(root.position, position) < 25f)
                {
                    var controller = root.GetComponent<Type12ShuttleMod.ExplosionScaleController>();
                    if (controller == null)
                    {
                        controller = root.gameObject.AddComponent<Type12ShuttleMod.ExplosionScaleController>();
                    }
                    controller.ApplyScale();
                }
            }
        }
    }

    private void LateUpdate()
    {
        SuppressConventionalSmoke();
    }

    private void OnDestroy()
    {
        for (int i = 0; i < missileHullRenderers.Count; i++)
        {
            if (missileHullRenderers[i] != null) missileHullRenderers[i].enabled = true;
        }

        if (visualsRoot != null) SafeDestroy(visualsRoot);
        SafeDestroy(proceduralGlowTex);
        SafeDestroy(proceduralSpikeTex);
        SafeDestroy(sharedAdditiveMat);
        SafeDestroy(cachedSpikeMat);
        SafeDestroy(innerWashMesh);
        SafeDestroy(corePlanesMesh);
        SafeDestroy(spikesMesh);

        foreach (var m in modifiedHullMaterials)
        {
            SafeDestroy(m);
        }
    }
}
