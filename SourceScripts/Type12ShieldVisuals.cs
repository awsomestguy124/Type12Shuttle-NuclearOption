using System;
using System.Collections.Generic;
using UnityEngine;

[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

namespace Type12ShuttleMod
{
    /// <summary>
    /// Procedural Star Trek Forcefield Shield Visuals & Defense Controller.
    /// Supports:
    /// 1. Ellipsoidal / Oval Bubble (Defiant / Classic Star Trek style)
    /// 2. Hull-Hugging Contour Sheath (Protostar / 32nd Century style)
    /// 3. Procedural Hexagonal / Wave Energy Texture & Fresnel Edge Glow
    /// 4. Localized Dynamic Impact Ripples (flashes at point of impact)
    /// 5. Live Configuration for Visibility, Colors, Transparency, and Envelope Radii
    /// </summary>
    [ExecuteAlways]
    public class Type12ShieldVisuals : MonoBehaviour
    {
        public enum ShieldGeometryMode
        {
            EllipsoidBubble,   // Smooth oval / spherical forcefield bubble (Defiant style)
            HullHugging        // Offset shell wrapping the aircraft's physical hull meshes (Protostar style)
        }

        public enum ShieldVisibilityMode
        {
            HitOnly,           // Invisible until taking damage; flashes ripple at impact point (Star Trek canon)
            AlwaysVisible,     // Constant shimmering energy field
            CombatOnly,        // Visible when armed or shields are below 100%
            PulsingAlert       // Periodic subtle heartbeat glow
        }

        public enum ShieldColorPreset
        {
            StarfleetBlue,     // Classic cyan / sapphire blue
            GalaxyGold,        // Amber / gold forcefield (TNG / Sovereign)
            EmeraldGreen,      // Romulan / Klingon emerald
            CrimsonRed,        // Red alert / Defiant tactical crimson
            AmethystViolet,    // Exotic phase purple
            CustomRGB          // User-defined RGB sliders
        }

        public enum ShieldCollapseColorPreset
        {
            WarningCrimson,    // High-alert tactical red (Star Trek canon)
            PlasmaAmber,       // Plasma overload orange/gold
            ElectricWhite,     // Blinding electrical discharge white/cyan
            EmeraldDestabilize,// Destabilization emerald
            AmethystOverload,  // Phase resonance violet
            CustomRGB          // User-defined RGB sliders
        }

        public enum STOShieldType
        {
            Standard_Deflector, // Balanced Starfleet deflector array (14k HP, 250 HP/s, 3.0s delay, balanced resistances)
            Covariant_Heavy,    // High capacity tank array (45k HP, 140 HP/s, 5.0s delay, high blast & pierce resistance)
            Regenerative_Rapid, // Rapid regeneration (9k HP, 850 HP/s, 1.2s delay, fast recovery under sustained fire)
            Resilient_Tactical, // Tactical fleet array (24k HP, 380 HP/s, 2.2s delay, low bleedthrough & high energy resistance)
            Adaptive_MACO,      // Extreme hardened MACO fleet array (60k HP, 500 HP/s, 2.0s delay, elite multi-threat resistance)
            Custom              // Manual slider configuration up to 150,000 HP and custom damage multipliers
        }

        // Global static settings synchronized by Type12ShuttlePlugin
        public static STOShieldType ConfigShieldPreset = STOShieldType.Standard_Deflector;
        public static ShieldGeometryMode ConfigGeometryMode = ShieldGeometryMode.EllipsoidBubble;
        public static ShieldVisibilityMode ConfigVisibilityMode = ShieldVisibilityMode.HitOnly;
        public static ShieldColorPreset ConfigColorPreset = ShieldColorPreset.StarfleetBlue;
        public static Color ConfigCustomColor = new Color(0.25f, 0.65f, 1.0f, 1.0f);
        public static float ConfigBaseOpacity = 0.20f;
        public static float ConfigEmissiveIntensity = 1.0f;
        public static float ConfigHitFlashIntensity = 1.6f;
        public static float ConfigHitFlashDuration = 0.85f;
        public static float ConfigFadeOutRate = 0.45f; // Alpha decrease per second when not taking fire
        public static float ConfigFadeDelay = 0.40f;   // Seconds to hold visibility after hit before fading
        public static float ConfigFresnelPower = 3.2f;
        public static float ConfigHexScale = 14.0f;
        public static Vector3 ConfigEllipsoidRadius = new Vector3(8.5f, 4.2f, 14.0f);
        public static Vector3 ConfigEllipsoidCenter = new Vector3(0f, 0.4f, 0f);
        public static float ConfigHullHugScaleMultiplier = 1.08f;
        public static float ConfigHullHugExtrusion = 0.15f;

        // Damage category multipliers (how much damage shields absorb/take from each category)
        public static float ConfigShieldPierceMultiplier = 0.35f;
        public static float ConfigShieldBlastMultiplier = 0.30f;
        public static float ConfigShieldEnergyMultiplier = 0.40f;
        public static float ConfigShieldImpactMultiplier = 0.15f;
        public static float ConfigShieldShockwaveMultiplier = 0.04f;

        // Aircraft power supply integration
        public static bool ConfigShieldPowerDrawEnabled = true;
        public static float ConfigShieldRechargePowerRate = 25.0f; // kW drawn while actively recharging
        public static float ConfigShieldIdlePowerDraw = 3.0f;       // kW drawn while holding field online

        // Shield collapse / breakdown visual settings
        public static bool ConfigCollapseEnabled = true;
        public static ShieldCollapseColorPreset ConfigCollapseColorPreset = ShieldCollapseColorPreset.WarningCrimson;
        public static Color ConfigCollapseCustomColor = new Color(1.0f, 0.2f, 0.05f, 1.0f);
        public static float ConfigCollapseDuration = 1.35f;
        public static float ConfigCollapseIntensity = 2.4f;
        public static float ConfigCollapseFlickerSpeed = 24.0f;

        // Kinetic momentum & physical collider settings
        public static bool ConfigSolidColliderEnabled = true;
        public static bool ConfigShieldCollideWithGround = false;
        public static float ConfigKineticTransferMultiplier = 0.08f;
        public static bool ConfigRequireIntactCore = true;
        public static bool ConfigOfflineWithLandingGear = true;
        public static bool ConfigRechargeWhileGearDown = false;

        // Current shield system stats
        public float maxShieldHP = 14000f;
        public float currentShieldHP = 14000f;
        public float rechargeRate = 250f; // HP/sec
        public float rechargeDelay = 3.0f; // Seconds after hit before recharging
        private float lastHitTime = -99f;
        private PowerSupply cachedPowerSupply;

        // Generated visual elements
        private GameObject shieldRoot;
        private MeshFilter ellipsoidFilter;
        private MeshRenderer ellipsoidRenderer;
        private MeshCollider ellipsoidCollider;
        private Material sharedShieldMaterial;
        private Texture2D proceduralShieldTex;

        // Hull-hugging renderers & physical colliders
        private struct HullWrapPart
        {
            public GameObject obj;
            public Bounds meshBounds;
        }
        private readonly List<HullWrapPart> hullWrapParts = new List<HullWrapPart>();
        private List<GameObject> hullHuggingObjs = new List<GameObject>();
        private readonly List<MeshRenderer> hullHuggingRenderers = new List<MeshRenderer>();
        private List<Collider> activeShieldColliders = new List<Collider>();
        private MaterialPropertyBlock shieldPropertyBlock;
        private bool lastGearLogged = false;

        // Core tracking for permanent shield shutdown when destroyed or separated
        private readonly List<UnitPart> cachedCoreParts = new List<UnitPart>();

        // Shockwave deduplication
        private int lastShockwaveFrame = -1;
        private Vector3 lastShockwaveOrigin = Vector3.zero;

        // Impact ripple state
        private struct ImpactPoint
        {
            public Vector3 localPos;
            public float time;
            public float intensity;
        }
        private readonly List<ImpactPoint> activeImpacts = new List<ImpactPoint>();
        private float currentFlashAlpha = 0f;

        // Collapse state
        private bool isCollapsing = false;
        private float collapseStartTime = -99f;
        private bool hasShieldCollapsed = false;
        private AudioSource shieldAudioSource;
        private static AudioClip cachedCollapseAudioClip;

        public Aircraft attachedAircraft;

        private void Awake()
        {
            attachedAircraft = GetComponentInParent<Aircraft>() ?? GetComponent<Aircraft>();
            InitializeCoreParts();
            BuildVisuals();
        }

        public void InitializeCoreParts()
        {
            cachedCoreParts.Clear();
            if (attachedAircraft == null) return;

            var rootPart = attachedAircraft.GetComponent<UnitPart>();
            if (rootPart != null && !cachedCoreParts.Contains(rootPart))
            {
                cachedCoreParts.Add(rootPart);
            }

            if (attachedAircraft.cockpit != null && !cachedCoreParts.Contains(attachedAircraft.cockpit))
            {
                cachedCoreParts.Add(attachedAircraft.cockpit);
            }

            var allParts = attachedAircraft.GetComponentsInChildren<UnitPart>(true);
            if (allParts != null)
            {
                for (int i = 0; i < allParts.Length; i++)
                {
                    var p = allParts[i];
                    if (p == null || cachedCoreParts.Contains(p)) continue;

                    string pName = p.gameObject.name.ToLowerInvariant();
                    if (pName == "fuselage" || pName == "core" || pName.StartsWith("fuselage_") || pName.Contains("cockpit"))
                    {
                        cachedCoreParts.Add(p);
                    }
                }
            }
        }

        /// <summary>
        /// Returns true if the core of the ship (fuselage, cockpit, or vital structure)
        /// has been destroyed (HP <= 0) or separated (IsDetached).
        /// When true, shields permanently cease regenerating and collapse immediately.
        /// </summary>
        public bool IsShipCoreDestroyedOrSeparated()
        {
            if (!ConfigRequireIntactCore) return false;

            if (attachedAircraft == null || attachedAircraft.gameObject == null)
                return true;

            if (attachedAircraft.unitState == Unit.UnitState.Destroyed || attachedAircraft.disabled || attachedAircraft.rb == null)
                return true;

            if (cachedCoreParts.Count == 0 || (attachedAircraft.cockpit != null && !cachedCoreParts.Contains(attachedAircraft.cockpit)))
            {
                InitializeCoreParts();
            }

            for (int i = 0; i < cachedCoreParts.Count; i++)
            {
                var part = cachedCoreParts[i];
                if (part == null || part.gameObject == null)
                    return true;

                if (part.IsDetached() || part.hitPoints <= 0f || !part.gameObject.activeInHierarchy)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Returns true if landing gear is currently extended / deployed.
        /// </summary>
        public bool IsLandingGearDown()
        {
            if (attachedAircraft == null) return false;
            return attachedAircraft.gearDeployed;
        }

        /// <summary>
        /// Returns true if shields are completely powered down and offline.
        /// Shields are offline if:
        /// 1. The ship's core is destroyed or separated.
        /// 2. Landing gear is deployed/down (canon Starfleet flight protocol).
        /// </summary>
        public bool IsShieldOffline()
        {
            if (IsShipCoreDestroyedOrSeparated())
                return true;

            if (ConfigOfflineWithLandingGear && IsLandingGearDown())
                return true;

            return false;
        }

        private void OnEnable()
        {
            if (shieldRoot == null)
            {
                BuildVisuals();
            }
            if (shieldRoot != null)
            {
                shieldRoot.SetActive(true);
            }
        }

        private void OnDisable()
        {
            if (shieldRoot != null)
            {
                shieldRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            CleanupVisuals();
        }

        public void RebuildVisuals()
        {
            CleanupVisuals();
            BuildVisuals();
        }

        private void CleanupVisuals()
        {
            if (shieldRoot != null)
            {
                DestroyImmediate(shieldRoot);
                shieldRoot = null;
            }
            CleanupHullHuggingObjs();
            activeShieldColliders.Clear();
            hullHuggingRenderers.Clear();

            if (proceduralShieldTex != null)
            {
                DestroyImmediate(proceduralShieldTex);
                proceduralShieldTex = null;
            }
            if (sharedShieldMaterial != null)
            {
                DestroyImmediate(sharedShieldMaterial);
                sharedShieldMaterial = null;
            }
        }

        private void CleanupHullHuggingObjs()
        {
            for (int i = 0; i < hullHuggingObjs.Count; i++)
            {
                var obj = hullHuggingObjs[i];
                if (obj != null)
                {
                    DestroyImmediate(obj);
                }
            }
            hullHuggingObjs.Clear();
            hullHuggingRenderers.Clear();
            hullWrapParts.Clear();
        }

        private void BuildVisuals()
        {
            Transform existing = transform.Find("Type12_ProceduralShieldEnvelope");
            if (existing != null)
            {
                if (Application.isPlaying) Destroy(existing.gameObject);
                else DestroyImmediate(existing.gameObject);
            }

            shieldRoot = new GameObject("Type12_ProceduralShieldEnvelope");
            shieldRoot.hideFlags = HideFlags.DontSave;
            shieldRoot.transform.SetParent(transform, false);
            shieldRoot.transform.localPosition = Vector3.zero;
            shieldRoot.transform.localRotation = Quaternion.identity;
            shieldRoot.transform.localScale = Vector3.one;
            shieldRoot.layer = 0; // Layer 0 = Default (raycasts & physics linecasts hit)

            // 1. Build procedural hexagonal energy texture
            proceduralShieldTex = GenerateProceduralShieldTexture();

            // 2. Build additive/alpha transparent material
            sharedShieldMaterial = CreateShieldMaterial(proceduralShieldTex);

            // 3. Build geometry variants and solid physics colliders
            BuildEllipsoidBubble();
            BuildHullHuggingShell();

            UpdateGeometryModeVisibility();
        }

        private void BuildEllipsoidBubble()
        {
            GameObject bubbleObj = new GameObject("Ellipsoid_Bubble");
            bubbleObj.layer = 0;
            bubbleObj.transform.SetParent(shieldRoot.transform, false);
            bubbleObj.transform.localPosition = ConfigEllipsoidCenter;
            bubbleObj.transform.localRotation = Quaternion.identity;
            bubbleObj.transform.localScale = ConfigEllipsoidRadius;

            ellipsoidFilter = bubbleObj.AddComponent<MeshFilter>();
            ellipsoidRenderer = bubbleObj.AddComponent<MeshRenderer>();
            ellipsoidRenderer.sharedMaterial = sharedShieldMaterial;
            ellipsoidRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ellipsoidRenderer.receiveShadows = false;
            // Visual envelope: Smooth subdivision 2 icosphere (320 triangles)
            ellipsoidFilter.sharedMesh = GenerateIcosphereMesh(2);

            // Physical forcefield collider: Subdivision 1 icosphere (80 triangles, strictly under PhysX 256 limit)
            ellipsoidCollider = bubbleObj.AddComponent<MeshCollider>();
            ellipsoidCollider.sharedMesh = GenerateIcosphereMesh(1);
            ellipsoidCollider.convex = true;
            // ALWAYS keep as trigger! Triggers intercept weapon linecasts & raycasts without PhysX tearing the aircraft apart!
            ellipsoidCollider.isTrigger = true;

            var damageable = bubbleObj.AddComponent<Type12ShieldCollider>();
            damageable.parentShield = this;

            activeShieldColliders.Add(ellipsoidCollider);
            IgnoreSelfCollisions(ellipsoidCollider);
        }

        private void BuildHullHuggingShell()
        {
            CleanupHullHuggingObjs();

            // Find all physical MeshFilters on the aircraft to duplicate into an expanded hull-hugging forcefield
            var targetFilters = new List<MeshFilter>();

            void TryAddFilter(MeshFilter mf)
            {
                if (mf == null || mf.sharedMesh == null) return;
                if (shieldRoot != null && mf.transform.IsChildOf(shieldRoot.transform)) return;
                if (targetFilters.Contains(mf)) return;

                // Strictly ensure this part belongs to our attached aircraft (prevents sun, sky, clouds, world objects)
                if (attachedAircraft != null && !mf.transform.IsChildOf(attachedAircraft.transform))
                {
                    UnitPart up = mf.GetComponentInParent<UnitPart>();
                    if (up == null || up.parentUnit != attachedAircraft) return;
                }

                string nameLower = mf.gameObject.name.ToLowerInvariant();
                string meshLower = mf.sharedMesh.name.ToLowerInvariant();

                // 1. Plumes, exhaust, afterburners, flame particles, nozzle cones
                if (nameLower.Contains("flame") || nameLower.Contains("plume") || nameLower.Contains("nozzle") ||
                    nameLower.Contains("afterburner") || nameLower.Contains("exhaust") || nameLower.Contains("trail") ||
                    nameLower.Contains("thrust") || nameLower.Contains("particle") ||
                    meshLower.Contains("flame") || meshLower.Contains("plume") || meshLower.Contains("nozzle") ||
                    meshLower.Contains("afterburner") || meshLower.Contains("exhaust"))
                    return;

                // 2. Lasers, beams, tracers, phaser cores, barrels, emitters
                if (nameLower.Contains("beam") || nameLower.Contains("laser") || nameLower.Contains("phaser") ||
                    nameLower.Contains("solidcore") || nameLower.Contains("tracer") || nameLower.Contains("barrel") ||
                    nameLower.Contains("emitter") || nameLower.Contains("muzzle") ||
                    meshLower.Contains("beam") || meshLower.Contains("laser") || meshLower.Contains("phaser") ||
                    meshLower.Contains("solidcore") || meshLower.Contains("barrel"))
                    return;

                // 3. Munitions, ordnance, missiles, torpedoes, bombs, rockets
                if (nameLower.Contains("missile") || nameLower.Contains("aam") || nameLower.Contains("agm") ||
                    nameLower.Contains("bomb") || nameLower.Contains("torpedo") || nameLower.Contains("rocket") ||
                    nameLower.Contains("munition") || nameLower.Contains("warhead") || nameLower.Contains("bullet") ||
                    meshLower.Contains("missile") || meshLower.Contains("aam") || meshLower.Contains("agm") ||
                    meshLower.Contains("bomb") || meshLower.Contains("torpedo") || meshLower.Contains("rocket"))
                    return;

                // 4. Mounts, racks, pylons, rotary launchers, launch axles, gun mounts
                if (nameLower.Contains("rack") || nameLower.Contains("pylon") || nameLower.Contains("rotary") ||
                    nameLower.Contains("axle") || nameLower.Contains("mount") || nameLower.Contains("hardpoint") ||
                    nameLower.Contains("launcher") || nameLower.Contains("gunmount") ||
                    meshLower.Contains("rack") || meshLower.Contains("pylon") || meshLower.Contains("rotary") ||
                    meshLower.Contains("mount") || meshLower.Contains("launcher"))
                    return;

                // 5. Cockpit interior, HUD, screens, seats, pilots, canopy glass
                if (nameLower.Contains("screen") || nameLower.Contains("hud") || nameLower.Contains("glass") ||
                    nameLower.Contains("pilot") || nameLower.Contains("seat") || nameLower.Contains("ejection") ||
                    nameLower.Contains("cockpit_int") || nameLower.Contains("canopy_int") ||
                    meshLower.Contains("screen") || meshLower.Contains("pilot") || meshLower.Contains("seat"))
                    return;

                // 6. Existing shield wraps, landing gear, environment
                if (nameLower.StartsWith("shieldwrap_") || nameLower.Contains("shield") ||
                    nameLower.Contains("sun") || nameLower.Contains("sky") || nameLower.Contains("cloud") ||
                    nameLower.Contains("terrain") || nameLower.Contains("water") || nameLower.Contains("wheel") ||
                    nameLower.Contains("gear") || nameLower.Contains("door") || nameLower.Contains("bumpstop") ||
                    nameLower.Contains("sprung"))
                    return;

                targetFilters.Add(mf);
            }

            // 1. Search attached aircraft hierarchy (fuselage, wings, fins, engines, intakes, etc.)
            if (attachedAircraft != null)
            {
                var acFilters = attachedAircraft.GetComponentsInChildren<MeshFilter>(true);
                if (acFilters != null)
                {
                    for (int i = 0; i < acFilters.Length; i++) TryAddFilter(acFilters[i]);
                }

                // 2. Search all UnitParts registered on the aircraft (wings, fins, engines, intakes, rudders, etc.)
                if (attachedAircraft.partLookup != null)
                {
                    for (int i = 0; i < attachedAircraft.partLookup.Count; i++)
                    {
                        var part = attachedAircraft.partLookup[i];
                        if (part == null || part.parentUnit != attachedAircraft) continue;
                        var pFilters = part.GetComponentsInChildren<MeshFilter>(true);
                        if (pFilters != null)
                        {
                            for (int j = 0; j < pFilters.Length; j++) TryAddFilter(pFilters[j]);
                        }
                    }
                }

                // 3. Search cockpit UnitPart
                if (attachedAircraft.cockpit != null && attachedAircraft.cockpit.parentUnit == attachedAircraft)
                {
                    var cFilters = attachedAircraft.cockpit.GetComponentsInChildren<MeshFilter>(true);
                    if (cFilters != null)
                    {
                        for (int i = 0; i < cFilters.Length; i++) TryAddFilter(cFilters[i]);
                    }
                }

                // 4. Search damageables
                if (attachedAircraft.damageables != null)
                {
                    for (int i = 0; i < attachedAircraft.damageables.Count; i++)
                    {
                        var dmg = attachedAircraft.damageables[i];
                        if (dmg.Removed || dmg.Damageable == null) continue;
                        var comp = dmg.Damageable as Component;
                        if (comp != null && comp.transform.IsChildOf(attachedAircraft.transform))
                        {
                            var dFilters = comp.GetComponentsInChildren<MeshFilter>(true);
                            if (dFilters != null)
                            {
                                for (int j = 0; j < dFilters.Length; j++) TryAddFilter(dFilters[j]);
                            }
                        }
                    }
                }
            }

            // 5. Search local GameObject hierarchy fallback
            var localFilters = GetComponentsInChildren<MeshFilter>(true);
            if (localFilters != null)
            {
                for (int i = 0; i < localFilters.Length; i++) TryAddFilter(localFilters[i]);
            }

            int targetLayer = LayerMask.NameToLayer("CockpitAndExternal");
            if (targetLayer < 0) targetLayer = 14;

            foreach (var mf in targetFilters)
            {
                try
                {
                    // Clean up any stale wrapper on this transform
                    var existingWrap = mf.transform.Find("ShieldWrap_" + mf.gameObject.name);
                    if (existingWrap != null)
                    {
                        if (Application.isPlaying) Destroy(existingWrap.gameObject);
                        else DestroyImmediate(existingWrap.gameObject);
                    }

                    // Fix any airframe part that was incorrectly assigned to Layer 3 (Cockpit interior) in the prefab
                    if (mf.gameObject.layer == 3)
                    {
                        mf.gameObject.layer = targetLayer;
                    }

                    GameObject cloneObj = new GameObject("ShieldWrap_" + mf.gameObject.name);
                    cloneObj.layer = targetLayer; // Always CockpitAndExternal (Layer 14) so it renders uniformly in ALL cameras!
                    // Parent directly to the aircraft mesh part transform so it articulates, flexes, and animates 1:1!
                    cloneObj.transform.SetParent(mf.transform, false);
                    cloneObj.transform.localPosition = Vector3.zero;
                    cloneObj.transform.localRotation = Quaternion.identity;

                    Bounds b = mf.sharedMesh.bounds;
                    Vector3 size = b.size;
                    float maxDim = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                    float standoff = (ConfigHullHugScaleMultiplier - 1.0f) + (ConfigHullHugExtrusion * 2f / Mathf.Max(0.5f, maxDim));
                    float uniformScale = Mathf.Clamp(1.0f + standoff, 1.01f, 3.0f);
                    cloneObj.transform.localScale = Vector3.one * uniformScale;

                    var filter = cloneObj.AddComponent<MeshFilter>();
                    filter.sharedMesh = mf.sharedMesh;

                    var rend = cloneObj.AddComponent<MeshRenderer>();
                    int submeshCount = mf.sharedMesh.subMeshCount;
                    if (submeshCount > 1)
                    {
                        Material[] mats = new Material[submeshCount];
                        for (int m = 0; m < submeshCount; m++) mats[m] = sharedShieldMaterial;
                        rend.sharedMaterials = mats;
                    }
                    else
                    {
                        rend.sharedMaterial = sharedShieldMaterial;
                    }
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    rend.receiveShadows = false;

                    hullHuggingObjs.Add(cloneObj);
                    hullHuggingRenderers.Add(rend);
                    hullWrapParts.Add(new HullWrapPart { obj = cloneObj, meshBounds = b });
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Type12Shield] Skipped hull wrap on {mf.gameObject.name}: {ex.Message}");
                }
            }

            Debug.Log($"[Type12Shield] Hull-hugging shield generated for {hullHuggingObjs.Count} aircraft mesh parts: {string.Join(", ", targetFilters.ConvertAll(f => f.gameObject.name).ToArray())}");
        }

        public void IgnoreSelfCollisions(Collider shieldCollider)
        {
            if (shieldCollider == null || attachedAircraft == null) return;

            var shipColliders = attachedAircraft.GetComponentsInChildren<Collider>(true);
            foreach (var sc in shipColliders)
            {
                if (sc != null && sc != shieldCollider)
                {
                    Physics.IgnoreCollision(shieldCollider, sc, true);
                }
            }

            foreach (var other in activeShieldColliders)
            {
                if (other != null && other != shieldCollider)
                {
                    Physics.IgnoreCollision(shieldCollider, other, true);
                }
            }

            // Ignore terrain / runway collisions if ground collision toggle is disabled
            if (!ConfigShieldCollideWithGround)
            {
                var terrainCols = FindObjectsOfType<TerrainCollider>();
                if (terrainCols != null)
                {
                    for (int i = 0; i < terrainCols.Length; i++)
                    {
                        var tc = terrainCols[i];
                        if (tc != null) Physics.IgnoreCollision(shieldCollider, tc, true);
                    }
                }
            }
        }

        private void UpdateGeometryModeVisibility()
        {
            bool isEllipsoid = ConfigGeometryMode == ShieldGeometryMode.EllipsoidBubble;
            bool isOffline = IsShieldOffline();
            bool shieldsSolid = ConfigSolidColliderEnabled && (currentShieldHP > 0f) && !isCollapsing && !isOffline;

            if (ellipsoidRenderer != null)
            {
                ellipsoidRenderer.enabled = isEllipsoid && !isOffline;
            }
            if (ellipsoidCollider != null)
            {
                ellipsoidCollider.enabled = isEllipsoid && shieldsSolid;
                ellipsoidCollider.isTrigger = true; // Always trigger to prevent PhysX joint tearing
            }

            int targetLayer = LayerMask.NameToLayer("CockpitAndExternal");
            if (targetLayer < 0) targetLayer = 14;

            foreach (var obj in hullHuggingObjs)
            {
                if (obj != null)
                {
                    obj.layer = targetLayer;
                    if (obj.transform.parent != null && obj.transform.parent.gameObject.layer == 3)
                    {
                        obj.transform.parent.gameObject.layer = targetLayer;
                    }

                    var r = obj.GetComponent<MeshRenderer>();
                    if (r != null)
                    {
                        bool partDetached = false;
                        if (obj.transform.parent != null)
                        {
                            var up = obj.transform.parent.GetComponentInParent<UnitPart>();
                            if (up != null && up.IsDetached())
                            {
                                partDetached = true;
                            }
                        }

                        r.enabled = !isEllipsoid && !isOffline && !partDetached;
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        r.receiveShadows = false;
                    }

                    var col = obj.GetComponent<Collider>();
                    if (col != null) col.enabled = !isEllipsoid && shieldsSolid;
                }
            }
        }

        private void FixedUpdate()
        {
            // Ground cushion repulsor force when ConfigShieldCollideWithGround is enabled
            if (!ConfigShieldCollideWithGround || IsShieldOffline() || currentShieldHP <= 0f || attachedAircraft == null || attachedAircraft.rb == null)
                return;

            // Inhibit ground cushion while landing gear is deployed so taxiing and runway landings are unaffected
            if (attachedAircraft.gearDeployed)
                return;

            Vector3 center = transform.TransformPoint(ConfigEllipsoidCenter);
            float bottomY = center.y - ConfigEllipsoidRadius.y;

            // Probe terrain clearance beneath shield envelope
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(center.x, center.y, center.z), Vector3.down, out hit, ConfigEllipsoidRadius.y + 6.0f, 1 << 0 | 1 << 16 | 1 << 19, QueryTriggerInteraction.Ignore))
            {
                float penetration = hit.point.y - bottomY;
                if (penetration > 0f)
                {
                    // Smooth spring-damper deflector ground cushion (prevents high-speed terrain slamming)
                    float springForce = penetration * 40000.0f;
                    float dampForce = -attachedAircraft.rb.velocity.y * 6000.0f;
                    float upwardForce = Mathf.Clamp(springForce + dampForce, 0f, attachedAircraft.rb.mass * 35.0f);

                    attachedAircraft.rb.AddForceAtPosition(Vector3.up * upwardForce, hit.point, ForceMode.Force);
                }
            }
        }

        /// <summary>
        /// Registers a shield impact hit from damage or weapon interception.
        /// Causes a bright localized Star Trek ripple flash.
        /// </summary>
        public void RegisterImpact(Vector3 worldPoint, float damageAmount)
        {
            Vector3 localPos = transform.InverseTransformPoint(worldPoint);
            float damageWeight = Mathf.Clamp(damageAmount * 0.025f, 0.5f, 1.0f);
            activeImpacts.Add(new ImpactPoint
            {
                localPos = localPos,
                time = Time.time,
                intensity = damageWeight
            });

            lastHitTime = Time.time;
            float immediatePeak = Mathf.Clamp01(ConfigBaseOpacity * ConfigHitFlashIntensity * damageWeight);
            currentFlashAlpha = Mathf.Max(currentFlashAlpha, immediatePeak);
        }

        /// <summary>
        /// Absorbs incoming damage to shield pool. Returns remaining unabsorbed damage.
        /// </summary>
        public float AbsorbDamage(Vector3 worldPoint, float incomingDamage)
        {
            if (currentShieldHP <= 0f || IsShieldOffline()) return incomingDamage;

            RegisterImpact(worldPoint, incomingDamage);

            if (currentShieldHP >= incomingDamage)
            {
                currentShieldHP -= incomingDamage;
                if (currentShieldHP <= 0f)
                {
                    TriggerShieldCollapse();
                }
                return 0f; // 100% absorbed by shield
            }
            else
            {
                float excess = incomingDamage - currentShieldHP;
                currentShieldHP = 0f;
                TriggerShieldCollapse();
                return excess; // Bleed-through damage to hull
            }
        }

        /// <summary>
        /// Absorbs explosive shockwaves and transfers kinetic impulse smoothly to the entire aircraft.
        /// Disperses force uniformly across the Center of Mass (preventing localized wing/joint tearing).
        /// </summary>
        public void AbsorbShockwave(Vector3 origin, float overpressure, float blastPower)
        {
            if (currentShieldHP <= 0f || IsShieldOffline()) return;

            // Frame-deduplication check for multi-part shockwave propagation
            if (Time.frameCount == lastShockwaveFrame && (origin - lastShockwaveOrigin).sqrMagnitude < 9f)
            {
                return;
            }
            lastShockwaveFrame = Time.frameCount;
            lastShockwaveOrigin = origin;

            // 1. Absorb shockwave energy into shield pool
            float totalBlastDamage = overpressure * blastPower * 0.18f;
            AbsorbDamage(origin, totalBlastDamage);

            // 2. Transfer kinetic momentum smoothly to the entire airframe (inertial dampeners / whole-body impulse)
            if (attachedAircraft != null && attachedAircraft.rb != null && ConfigKineticTransferMultiplier > 0.001f)
            {
                Vector3 shipCOM = attachedAircraft.rb.worldCenterOfMass;
                Vector3 fromBlast = shipCOM - origin;
                float dist = fromBlast.magnitude;
                Vector3 blastDir = dist > 0.01f ? fromBlast / dist : Vector3.up;

                float rawImpulse = overpressure * blastPower;
                float transferredImpulse = rawImpulse * ConfigKineticTransferMultiplier;

                // Clamp impulse to realistic ship shudder threshold (max 25 m/s delta-V)
                float maxImpulse = attachedAircraft.rb.mass * 25.0f;
                transferredImpulse = Mathf.Clamp(transferredImpulse, 0f, maxImpulse);

                // Apply whole-body linear impulse directly at Center of Mass
                attachedAircraft.rb.AddForce(blastDir * transferredImpulse, ForceMode.Impulse);

                // Add gentle rotational shudder
                Vector3 torqueAxis = Vector3.Cross(blastDir, attachedAircraft.transform.forward).normalized;
                float transferredTorque = transferredImpulse * 0.08f;
                attachedAircraft.rb.AddTorque(torqueAxis * transferredTorque, ForceMode.Impulse);
            }
        }

        /// <summary>
        /// Triggers the cinematic shield failure / overload collapse animation.
        /// Flashes the entire shield envelope in the configured collapse color before dissolving away.
        /// </summary>
        public void TriggerShieldCollapse()
        {
            if (!ConfigCollapseEnabled) return;
            if (hasShieldCollapsed && !isCollapsing) return;

            hasShieldCollapsed = true;
            isCollapsing = true;
            collapseStartTime = Time.time;
            currentFlashAlpha = Mathf.Max(currentFlashAlpha, 1.0f);

            PlayCollapseAudio();
        }

        private void PlayCollapseAudio()
        {
            if (!Application.isPlaying) return;

            try
            {
                if (shieldAudioSource == null && shieldRoot != null)
                {
                    shieldAudioSource = shieldRoot.AddComponent<AudioSource>();
                    shieldAudioSource.spatialBlend = 1.0f; // 3D localized audio
                    shieldAudioSource.minDistance = 20f;
                    shieldAudioSource.maxDistance = 600f;
                    shieldAudioSource.rolloffMode = AudioRolloffMode.Linear;
                    shieldAudioSource.playOnAwake = false;
                }

                if (cachedCollapseAudioClip == null)
                {
                    cachedCollapseAudioClip = GenerateProceduralCollapseAudioClip();
                }

                if (shieldAudioSource != null && cachedCollapseAudioClip != null)
                {
                    shieldAudioSource.pitch = UnityEngine.Random.Range(0.96f, 1.04f);
                    shieldAudioSource.PlayOneShot(cachedCollapseAudioClip, 1.0f);
                }
            }
            catch { }
        }

        private static AudioClip GenerateProceduralCollapseAudioClip()
        {
            int sampleRate = 44100;
            float duration = 1.15f;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float progress = t / duration;

                // Descending frequency glide from 540 Hz down to 55 Hz (power failure warp whine)
                float freq = Mathf.Lerp(540f, 55f, Mathf.Pow(progress, 0.65f));
                float phase = 2f * Mathf.PI * freq * t;
                float sine = Mathf.Sin(phase);

                // Harmonics and sub-bass resonance
                float sub = Mathf.Sin(phase * 0.5f) * 0.50f;
                float harmonic = Mathf.Sin(phase * 2.0f) * 0.25f;
                float wave = sine + sub + harmonic;

                // Soft saturation clipping
                wave = Mathf.Clamp(wave * 1.5f, -1.0f, 1.0f);

                // High frequency electrical discharge crackle and sizzle
                float noise = (UnityEngine.Random.value * 2f - 1f) * Mathf.Exp(-progress * 3.2f) * 0.35f;

                // Amplitude envelope with rapid punchy attack and smooth power-down decay
                float envelope = Mathf.Pow(1.0f - progress, 1.3f);
                if (progress < 0.025f) envelope = progress / 0.025f;

                samples[i] = (wave * 0.72f + noise) * envelope * 0.90f;
            }

            AudioClip clip = AudioClip.Create("ShieldCollapseClip", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float time = Time.time;

            bool coreDestroyed = IsShipCoreDestroyedOrSeparated();
            bool offlineDueToGear = ConfigOfflineWithLandingGear && IsLandingGearDown();

            if (offlineDueToGear != lastGearLogged)
            {
                lastGearLogged = offlineDueToGear;
                if (offlineDueToGear)
                {
                    Debug.Log("[Type12Shield] Starfleet safety protocol: Deflector shields offline while landing gear is deployed. Retract gear to engage shields.");
                }
                else
                {
                    Debug.Log($"[Type12Shield] Deflector shields online. Mode: {ConfigGeometryMode}, Visibility: {ConfigVisibilityMode}, Capacity: {currentShieldHP:F0}/{maxShieldHP:F0} HP");
                }
            }

            if (cachedPowerSupply == null && attachedAircraft != null)
            {
                cachedPowerSupply = attachedAircraft.GetPowerSupply();
            }

            float powerEfficiency = 1.0f;
            if (ConfigShieldPowerDrawEnabled && cachedPowerSupply != null && Application.isPlaying)
            {
                float requestedPower = 0f;
                bool isRecharging = (currentShieldHP < maxShieldHP) && (time - lastHitTime >= rechargeDelay) && (!offlineDueToGear || ConfigRechargeWhileGearDown);
                if (isRecharging)
                {
                    requestedPower += ConfigShieldRechargePowerRate;
                }
                if (currentShieldHP > 0f && !offlineDueToGear)
                {
                    requestedPower += ConfigShieldIdlePowerDraw;
                }

                if (requestedPower > 0.001f)
                {
                    float energyRequested = requestedPower * dt;
                    float energySupplied = cachedPowerSupply.DrawPower(energyRequested);
                    powerEfficiency = energyRequested > 0.0001f ? Mathf.Clamp01(energySupplied / energyRequested) : 1.0f;
                }
            }

            if (coreDestroyed)
            {
                if (currentShieldHP > 0f)
                {
                    currentShieldHP = 0f;
                    TriggerShieldCollapse();
                }
            }
            else if (offlineDueToGear)
            {
                // Landing gear is down: deflector shields are completely offline
                if (ConfigRechargeWhileGearDown && Application.isPlaying && currentShieldHP < maxShieldHP)
                {
                    currentShieldHP = Mathf.Min(maxShieldHP, currentShieldHP + rechargeRate * dt * powerEfficiency);
                }
            }
            else
            {
                // Shield regeneration logic - active when gear is retracted, core is intact, and power is available
                if (Application.isPlaying && currentShieldHP < maxShieldHP)
                {
                    if (time - lastHitTime >= rechargeDelay)
                    {
                        currentShieldHP = Mathf.Min(maxShieldHP, currentShieldHP + rechargeRate * dt * powerEfficiency);
                    }
                }

                // Reset collapse trigger when shields recharge back above threshold
                if (currentShieldHP > 25f && hasShieldCollapsed)
                {
                    hasShieldCollapsed = false;
                }
            }

            // Clean expired impacts
            for (int i = activeImpacts.Count - 1; i >= 0; i--)
            {
                if (time - activeImpacts[i].time > ConfigHitFlashDuration)
                {
                    activeImpacts.RemoveAt(i);
                }
            }

            // Calculate current opacity based on VisibilityMode, Hits, and Collapse state
            float targetAlpha = 0f;
            Color effectiveColor = GetEffectiveShieldColor();

            if (isCollapsing)
            {
                float elapsed = time - collapseStartTime;
                float duration = Mathf.Max(0.1f, ConfigCollapseDuration);
                float progress = Mathf.Clamp01(elapsed / duration);

                if (progress >= 1.0f)
                {
                    isCollapsing = false;
                    targetAlpha = 0f;
                    currentFlashAlpha = 0f;
                }
                else
                {
                    // Destabilization energy flutter across the collapsing field
                    float flutter = 0.65f + 0.35f * Mathf.Sin(elapsed * ConfigCollapseFlickerSpeed)
                                          * Mathf.Cos(elapsed * ConfigCollapseFlickerSpeed * 1.57f);

                    // Flash illuminates across the entire envelope, then dissolves away to 0
                    float envelope = Mathf.Pow(1.0f - progress, 1.4f);
                    targetAlpha = Mathf.Clamp01(envelope * flutter * ConfigCollapseIntensity);

                    // Morph color into the configured collapse color
                    Color collapseColor = GetEffectiveCollapseColor();
                    effectiveColor = Color.Lerp(effectiveColor, collapseColor, Mathf.Clamp01(progress * 2.8f));

                    // Instantly drive alpha up so flash is immediate
                    currentFlashAlpha = Mathf.Max(currentFlashAlpha, targetAlpha);
                }
            }
            else if (currentShieldHP <= 0f || offlineDueToGear)
            {
                // Shield is depleted or offline due to landing gear: smoothly fade out to completely invisible!
                targetAlpha = 0f;
                float fadeSpeed = Mathf.Max(0.01f, ConfigFadeOutRate * 2.5f);
                currentFlashAlpha = Mathf.MoveTowards(currentFlashAlpha, 0f, dt * fadeSpeed);
            }
            else
            {
                // Normal operational shield visibility modes
                switch (ConfigVisibilityMode)
                {
                    case ShieldVisibilityMode.AlwaysVisible:
                        targetAlpha = ConfigBaseOpacity;
                        break;
                    case ShieldVisibilityMode.CombatOnly:
                        bool inCombat = (currentShieldHP < maxShieldHP) || (time - lastHitTime < 8f);
                        targetAlpha = inCombat ? ConfigBaseOpacity : 0f;
                        break;
                    case ShieldVisibilityMode.PulsingAlert:
                        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 3.0f);
                        targetAlpha = ConfigBaseOpacity * pulse;
                        break;
                    case ShieldVisibilityMode.HitOnly:
                    default:
                        targetAlpha = 0f;
                        break;
                }

                // Add localized impact flash boost & sustained fire illumination
                // Scaled relative to ConfigBaseOpacity and ConfigHitFlashIntensity (never slams blindly to 1.0)
                float hitBoost = 0f;
                float hitPeakOpacity = Mathf.Clamp01(ConfigBaseOpacity * ConfigHitFlashIntensity);
                if (activeImpacts.Count > 0)
                {
                    float combinedWeight = 0f;
                    for (int i = 0; i < activeImpacts.Count; i++)
                    {
                        var imp = activeImpacts[i];
                        float elapsed = time - imp.time;
                        float decay = Mathf.Clamp01(1f - (elapsed / Mathf.Max(0.1f, ConfigHitFlashDuration)));
                        combinedWeight += imp.intensity * decay;
                    }
                    hitBoost = Mathf.Clamp01(hitPeakOpacity * Mathf.Min(combinedWeight, 1.25f));
                }

                // While taking sustained fire or within fade delay, hold visibility at configured Base Opacity
                if (time - lastHitTime <= ConfigFadeDelay)
                {
                    hitBoost = Mathf.Max(hitBoost, ConfigBaseOpacity);
                }

                targetAlpha = Mathf.Clamp01(Mathf.Max(targetAlpha, hitBoost));

                // Smooth directional transition:
                // - Sharp/instant brightening when hit (targetAlpha > currentFlashAlpha)
                // - Smooth configurable fade-out rate when fire ceases (targetAlpha < currentFlashAlpha)
                if (targetAlpha > currentFlashAlpha)
                {
                    currentFlashAlpha = Mathf.MoveTowards(currentFlashAlpha, targetAlpha, dt * 15.0f);
                }
                else
                {
                    float fadeSpeed = Mathf.Max(0.01f, ConfigFadeOutRate);
                    currentFlashAlpha = Mathf.MoveTowards(currentFlashAlpha, targetAlpha, dt * fadeSpeed);
                }
            }

            // Apply dynamic shader updates
            UpdateMaterialProperties(time, currentFlashAlpha, effectiveColor, isCollapsing);

            // Ellipsoid dynamic transform sync
            if (ellipsoidRenderer != null && ellipsoidRenderer.transform != null)
            {
                ellipsoidRenderer.transform.localPosition = ConfigEllipsoidCenter;
                ellipsoidRenderer.transform.localScale = ConfigEllipsoidRadius;
            }

            // Hull-hugging envelope dynamic standoff sync
            UpdateHullHuggingTransforms();

            UpdateGeometryModeVisibility();
        }

        private void UpdateHullHuggingTransforms()
        {
            if (hullWrapParts.Count == 0) return;

            for (int i = 0; i < hullWrapParts.Count; i++)
            {
                var part = hullWrapParts[i];
                if (part.obj == null) continue;

                Bounds b = part.meshBounds;
                Vector3 size = b.size;
                float maxDim = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                float standoff = (ConfigHullHugScaleMultiplier - 1.0f) + (ConfigHullHugExtrusion * 2f / Mathf.Max(0.5f, maxDim));
                float uniformScale = Mathf.Clamp(1.0f + standoff, 1.01f, 3.0f);

                part.obj.transform.localPosition = Vector3.zero;
                part.obj.transform.localRotation = Quaternion.identity;
                part.obj.transform.localScale = Vector3.one * uniformScale;
            }
        }

        private Color GetEffectiveShieldColor()
        {
            switch (ConfigColorPreset)
            {
                case ShieldColorPreset.StarfleetBlue:
                    return new Color(0.20f, 0.65f, 1.0f, 1.0f);
                case ShieldColorPreset.GalaxyGold:
                    return new Color(1.0f, 0.72f, 0.18f, 1.0f);
                case ShieldColorPreset.EmeraldGreen:
                    return new Color(0.15f, 0.95f, 0.40f, 1.0f);
                case ShieldColorPreset.CrimsonRed:
                    return new Color(1.0f, 0.20f, 0.15f, 1.0f);
                case ShieldColorPreset.AmethystViolet:
                    return new Color(0.75f, 0.25f, 1.0f, 1.0f);
                case ShieldColorPreset.CustomRGB:
                default:
                    return ConfigCustomColor;
            }
        }

        private Color GetEffectiveCollapseColor()
        {
            switch (ConfigCollapseColorPreset)
            {
                case ShieldCollapseColorPreset.WarningCrimson:
                    return new Color(1.0f, 0.12f, 0.08f, 1.0f);
                case ShieldCollapseColorPreset.PlasmaAmber:
                    return new Color(1.0f, 0.58f, 0.08f, 1.0f);
                case ShieldCollapseColorPreset.ElectricWhite:
                    return new Color(0.95f, 0.98f, 1.0f, 1.0f);
                case ShieldCollapseColorPreset.EmeraldDestabilize:
                    return new Color(0.20f, 1.0f, 0.35f, 1.0f);
                case ShieldCollapseColorPreset.AmethystOverload:
                    return new Color(0.90f, 0.22f, 1.0f, 1.0f);
                case ShieldCollapseColorPreset.CustomRGB:
                default:
                    return ConfigCollapseCustomColor;
            }
        }

        private void UpdateMaterialProperties(float time, float alpha, Color baseColor, bool collapsing)
        {
            if (sharedShieldMaterial == null) return;

            // Low shield warning shifts toward amber/crimson when under 25% (if not collapsing)
            if (!collapsing)
            {
                float healthFraction = Mathf.Clamp01(currentShieldHP / Mathf.Max(1f, maxShieldHP));
                if (healthFraction < 0.25f && currentShieldHP > 0f)
                {
                    float warningFlash = 0.5f + 0.5f * Mathf.Sin(time * 12.0f);
                    baseColor = Color.Lerp(new Color(1f, 0.15f, 0.05f, 1f), baseColor, healthFraction * 4f * warningFlash);
                }
            }

            Color tintedColor = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * alpha);
            float emissionScale = collapsing ? (ConfigEmissiveIntensity * Mathf.Max(1.0f, ConfigCollapseIntensity)) : ConfigEmissiveIntensity;
            // Gate emission off cleanly only when shield is fully faded out (alpha ~ 0)
            float visibilityGate = Mathf.Clamp01(alpha / 0.02f);
            Color hdrEmission = new Color(baseColor.r, baseColor.g, baseColor.b, 1.0f) * (emissionScale * visibilityGate);

            Color basePassColor = tintedColor;

            if (sharedShieldMaterial.HasProperty("_BaseColor")) sharedShieldMaterial.SetColor("_BaseColor", basePassColor);
            if (sharedShieldMaterial.HasProperty("_Color")) sharedShieldMaterial.SetColor("_Color", basePassColor);
            if (sharedShieldMaterial.HasProperty("_TintColor")) sharedShieldMaterial.SetColor("_TintColor", tintedColor);
            if (sharedShieldMaterial.HasProperty("_EmissionColor")) sharedShieldMaterial.SetColor("_EmissionColor", hdrEmission);
            if (sharedShieldMaterial.HasProperty("_BaseColorAddSubDiff")) sharedShieldMaterial.SetVector("_BaseColorAddSubDiff", Vector4.zero);

            // Pass impact point vector for shader ripple deformation if supported
            if (activeImpacts.Count > 0)
            {
                var latest = activeImpacts[activeImpacts.Count - 1];
                if (sharedShieldMaterial.HasProperty("_HitPoint"))
                {
                    sharedShieldMaterial.SetVector("_HitPoint", new Vector4(latest.localPos.x, latest.localPos.y, latest.localPos.z, latest.intensity));
                }
            }

            // Apply direct MaterialPropertyBlock to all renderers to guarantee GPU draw visibility
            if (shieldPropertyBlock == null) shieldPropertyBlock = new MaterialPropertyBlock();
            shieldPropertyBlock.SetColor("_BaseColor", basePassColor);
            shieldPropertyBlock.SetColor("_Color", basePassColor);
            shieldPropertyBlock.SetColor("_TintColor", tintedColor);
            shieldPropertyBlock.SetColor("_EmissionColor", hdrEmission);
            shieldPropertyBlock.SetVector("_BaseColorAddSubDiff", Vector4.zero);

            if (ellipsoidRenderer != null)
            {
                ellipsoidRenderer.SetPropertyBlock(shieldPropertyBlock);
            }

            for (int i = 0; i < hullHuggingRenderers.Count; i++)
            {
                var r = hullHuggingRenderers[i];
                if (r != null)
                {
                    int matCount = r.sharedMaterials != null ? r.sharedMaterials.Length : 1;
                    for (int m = 0; m < matCount; m++)
                    {
                        r.SetPropertyBlock(shieldPropertyBlock, m);
                    }
                }
            }
        }

        /// <summary>
        /// Generates a procedural hexagonal energy grid and interference wave texture (128x128).
        /// </summary>
        private Texture2D GenerateProceduralShieldTexture()
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "Procedural_ShieldHex_Tex";
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size * ConfigHexScale;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size * ConfigHexScale;

                    // Hexagonal lattice distance approximation
                    float hexU = Mathf.Repeat(u, 1.0f) - 0.5f;
                    float hexV = Mathf.Repeat(v * 0.866025f, 1.0f) - 0.5f;
                    float dist = Mathf.Max(Mathf.Abs(hexU), Mathf.Abs(hexU * 0.5f + hexV * 0.866025f));
                    float hexEdge = Mathf.SmoothStep(0.38f, 0.48f, dist);

                    // Longitudinal phase wave lines
                    float wave = 0.5f + 0.5f * Mathf.Sin(v * 3.14159f * 2.0f);

                    float alpha = Mathf.Clamp01(hexEdge * 0.65f + wave * 0.35f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Shader FindShieldShader()
        {
            // 1. Search all loaded Shaders in memory (Resources.FindObjectsOfTypeAll includes shaders from all loaded AssetBundles)
            try
            {
                var allShaders = Resources.FindObjectsOfTypeAll<Shader>();
                if (allShaders != null)
                {
                    // Prioritize Universal Render Pipeline/Lit: has NO vertex colors, guaranteeing 100% symmetrical opacity
                    for (int i = 0; i < allShaders.Length; i++)
                    {
                        var s = allShaders[i];
                        if (s == null) continue;
                        if (s.name == "Universal Render Pipeline/Lit")
                        {
                            return s;
                        }
                    }

                    for (int i = 0; i < allShaders.Length; i++)
                    {
                        var s = allShaders[i];
                        if (s == null) continue;
                        if (s.name.Contains("Particles/Unlit") || s.name == "Sprites/Default" ||
                            s.name.Contains("Unlit/Transparent") || s.name.Contains("Mobile/Particles/Additive"))
                        {
                            return s;
                        }
                    }
                }
            }
            catch { }

            // 2. Try Shader.Find
            string[] candidateShaders = new string[]
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Particles/Unlit",
                "Universal Render Pipeline/Unlit",
                "Particles/Standard Unlit",
                "Sprites/Default",
                "Mobile/Particles/Additive",
                "Unlit/Transparent",
                "Unlit/Color"
            };

            foreach (var sName in candidateShaders)
            {
                try
                {
                    var s = Shader.Find(sName);
                    if (s != null) return s;
                }
                catch { }
            }

            // 3. Search loaded Materials in memory for unlit particle shaders
            try
            {
                var allMats = Resources.FindObjectsOfTypeAll<Material>();
                if (allMats != null)
                {
                    for (int i = 0; i < allMats.Length; i++)
                    {
                        var m = allMats[i];
                        if (m != null && m.shader != null)
                        {
                            string sName = m.shader.name;
                            if (sName.Contains("Particles/Unlit") || sName == "Universal Render Pipeline/Unlit" ||
                                m.name.Contains("softGlow_ufo"))
                            {
                                return m.shader;
                            }
                        }
                    }
                }
            }
            catch { }

            // 4. Search ParticleSystemRenderers in the scene
            try
            {
                var psRenderers = FindObjectsOfType<ParticleSystemRenderer>();
                if (psRenderers != null)
                {
                    for (int i = 0; i < psRenderers.Length; i++)
                    {
                        var pr = psRenderers[i];
                        if (pr != null && pr.sharedMaterial != null && pr.sharedMaterial.shader != null)
                        {
                            string sName = pr.sharedMaterial.shader.name;
                            if (!sName.Contains("LaserCone") && !sName.Contains("Hidden") &&
                                (sName.Contains("Unlit") || sName.Contains("Particle")))
                            {
                                return pr.sharedMaterial.shader;
                            }
                        }
                    }
                }
            }
            catch { }

            return null;
        }

        private Material CreateShieldMaterial(Texture2D hexTex)
        {
            Shader shader = FindShieldShader();
            Material mat = null;

            if (shader != null)
            {
                mat = new Material(shader);
                Debug.Log($"[Type12Shield] Created shield material with true unlit shader: {shader.name}");
            }
            else
            {
                // Try borrowing from existing particle material in Resources
                try
                {
                    var mats = Resources.FindObjectsOfTypeAll<Material>();
                    if (mats != null)
                    {
                        for (int i = 0; i < mats.Length; i++)
                        {
                            var m = mats[i];
                            if (m != null && m.shader != null && (m.name.Contains("softGlow") || m.shader.name.Contains("Particles")))
                            {
                                mat = new Material(m);
                                Debug.Log($"[Type12Shield] Cloned material from {m.name} (shader: {m.shader.name})");
                                break;
                            }
                        }
                    }
                }
                catch { }
            }

            if (mat == null)
            {
                var anyRend = GetComponentInChildren<Renderer>();
                if (anyRend != null && anyRend.sharedMaterial != null && anyRend.sharedMaterial.shader != null)
                {
                    mat = new Material(anyRend.sharedMaterial.shader);
                    Debug.Log($"[Type12Shield] Fallback to aircraft renderer shader: {mat.shader.name}");
                }
                else
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default"));
                    Debug.Log($"[Type12Shield] Ultimate fallback to: {mat.shader.name}");
                }
            }

            mat.name = "Type12_StarTrek_Shield_Mat";

            if (hexTex != null)
            {
                mat.mainTexture = hexTex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", hexTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", hexTex);
            }

            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3100; // Transparent additive forcefield queue

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2); // Additive
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0); // Double-sided forcefield
            if (mat.HasProperty("_CullMode")) mat.SetFloat("_CullMode", 0);
            if (mat.HasProperty("_Culling")) mat.SetFloat("_Culling", 0);
            mat.doubleSidedGI = true;
            if (mat.HasProperty("_ZTest")) mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.LessEqual);
            if (mat.HasProperty("_ZOffsetFactor")) mat.SetFloat("_ZOffsetFactor", -3.0f);
            if (mat.HasProperty("_ZOffsetUnits")) mat.SetFloat("_ZOffsetUnits", -3.0f);
            if (mat.HasProperty("_OffsetFactor")) mat.SetFloat("_OffsetFactor", -3.0f);
            if (mat.HasProperty("_OffsetUnits")) mat.SetFloat("_OffsetUnits", -3.0f);

            // Strip lighting, shadows, and reflections so sun angle never causes asymmetrical illumination
            if (mat.HasProperty("_ReceiveShadows")) mat.SetFloat("_ReceiveShadows", 0);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 0);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_SURFACE_TYPE_OPAQUE");
            mat.EnableKeyword("_BLENDMODE_ADD");
            mat.EnableKeyword("_EMISSION");
            mat.EnableKeyword("_DOUBLESIDED_ON");
            mat.EnableKeyword("_RECEIVE_SHADOWS_OFF");
            mat.DisableKeyword("_RECEIVE_SHADOWS_ON");

            // Neutralize vertex colors on Particle shaders:
            // Particles/Unlit multiplies albedo by mesh vertex colors (which are #1C120EFF on wing_R and fuselage).
            // Enabling _COLORADDSUBDIFF_ON with _BaseColorAddSubDiff = (0,0,0,0) makes MixParticleColor multiply particleColor by 0!
            if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", 3);
            if (mat.HasProperty("_BaseColorAddSubDiff")) mat.SetVector("_BaseColorAddSubDiff", Vector4.zero);
            mat.EnableKeyword("_COLORADDSUBDIFF_ON");
            mat.DisableKeyword("_COLOROVERLAY_ON");
            mat.DisableKeyword("_COLORCOLOR_ON");

            mat.SetShaderPassEnabled("SHADOWCASTER", false);
            mat.SetShaderPassEnabled("DepthOnly", false);
            mat.SetShaderPassEnabled("DepthNormals", false);

            Color initialColor = GetEffectiveShieldColor();
            initialColor.a = ConfigBaseOpacity;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", initialColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", initialColor);
            if (mat.HasProperty("_TintColor")) mat.SetColor("_TintColor", initialColor);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(initialColor.r, initialColor.g, initialColor.b, 1.0f) * ConfigEmissiveIntensity);

            return mat;
        }

        /// <summary>
        /// Procedurally generates a smooth geodesic icosphere mesh for the forcefield envelope.
        /// </summary>
        private Mesh GenerateIcosphereMesh(int subdivisions)
        {
            Mesh mesh = new Mesh();
            mesh.name = "Procedural_Icosphere_Shield";

            List<Vector3> vertices = new List<Vector3>();
            List<int> triangles = new List<int>();

            // Golden ratio
            float t = (1.0f + Mathf.Sqrt(5.0f)) / 2.0f;

            // 12 base vertices
            vertices.Add(new Vector3(-1,  t,  0).normalized);
            vertices.Add(new Vector3( 1,  t,  0).normalized);
            vertices.Add(new Vector3(-1, -t,  0).normalized);
            vertices.Add(new Vector3( 1, -t,  0).normalized);

            vertices.Add(new Vector3( 0, -1,  t).normalized);
            vertices.Add(new Vector3( 0,  1,  t).normalized);
            vertices.Add(new Vector3( 0, -1, -t).normalized);
            vertices.Add(new Vector3( 0,  1, -t).normalized);

            vertices.Add(new Vector3( t,  0, -1).normalized);
            vertices.Add(new Vector3( t,  0,  1).normalized);
            vertices.Add(new Vector3(-t,  0, -1).normalized);
            vertices.Add(new Vector3(-t,  0,  1).normalized);

            // 20 base faces
            int[] baseTriangles = new int[]
            {
                0, 11, 5,   0, 5, 1,    0, 1, 7,    0, 7, 10,   0, 10, 11,
                1, 5, 9,    5, 11, 4,   11, 10, 2,  10, 7, 6,   7, 1, 8,
                3, 9, 4,    3, 4, 2,    3, 2, 6,    3, 6, 8,    3, 8, 9,
                4, 9, 5,    2, 4, 11,   6, 2, 10,   8, 6, 7,    9, 8, 1
            };
            triangles.AddRange(baseTriangles);

            // Subdivide
            var middlePointCache = new Dictionary<long, int>();
            for (int i = 0; i < subdivisions; i++)
            {
                List<int> subTriangles = new List<int>();
                for (int j = 0; j < triangles.Count; j += 3)
                {
                    int a = triangles[j];
                    int b = triangles[j + 1];
                    int c = triangles[j + 2];

                    int ab = GetMiddlePoint(a, b, vertices, middlePointCache);
                    int bc = GetMiddlePoint(b, c, vertices, middlePointCache);
                    int ca = GetMiddlePoint(c, a, vertices, middlePointCache);

                    subTriangles.Add(a);  subTriangles.Add(ab); subTriangles.Add(ca);
                    subTriangles.Add(b);  subTriangles.Add(bc); subTriangles.Add(ab);
                    subTriangles.Add(c);  subTriangles.Add(ca); subTriangles.Add(bc);
                    subTriangles.Add(ab); subTriangles.Add(bc); subTriangles.Add(ca);
                }
                triangles = subTriangles;
            }

            // UV mapping and normals
            Vector2[] uvs = new Vector2[vertices.Count];
            Vector3[] normals = new Vector3[vertices.Count];
            for (int i = 0; i < vertices.Count; i++)
            {
                normals[i] = vertices[i];
                float u = Mathf.Atan2(vertices[i].x, vertices[i].z) / (2f * Mathf.PI) + 0.5f;
                float v = vertices[i].y * 0.5f + 0.5f;
                uvs[i] = new Vector2(u, v);
            }

            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);

            return mesh;
        }

        private int GetMiddlePoint(int p1, int p2, List<Vector3> vertices, Dictionary<long, int> cache)
        {
            bool firstIsSmaller = p1 < p2;
            long smallerIndex = firstIsSmaller ? p1 : p2;
            long greaterIndex = firstIsSmaller ? p2 : p1;
            long key = (smallerIndex << 32) + greaterIndex;

            if (cache.TryGetValue(key, out int ret))
            {
                return ret;
            }

            Vector3 point1 = vertices[p1];
            Vector3 point2 = vertices[p2];
            Vector3 middle = new Vector3(
                (point1.x + point2.x) / 2.0f,
                (point1.y + point2.y) / 2.0f,
                (point1.z + point2.z) / 2.0f
            ).normalized;

            int i = vertices.Count;
            vertices.Add(middle);
            cache.Add(key, i);
            return i;
        }
    }

    /// <summary>
    /// Physical IDamageable proxy attached to the shield collider.
    /// Intercepts incoming Physics.Linecast raycasts from Lasers, Phasers, Bullets, and Shrapnel.
    /// Stops hostile energy and projectiles at the forcefield boundary in 3D space.
    /// </summary>
    public class Type12ShieldCollider : MonoBehaviour, IDamageable
    {
        public Type12ShieldVisuals parentShield;
        private ArmorProperties shieldArmor;

        private void Awake()
        {
            shieldArmor = new ArmorProperties
            {
                pierceArmor = 99999f,
                blastArmor = 99999f,
                fireArmor = 99999f,
                pierceTolerance = 99999f,
                blastTolerance = 99999f,
                fireTolerance = 99999f,
                overpressureLimit = 99999f
            };
        }

        public void TakeDamage(float pierceDamage, float blastDamage, float amountAffected, float fireDamage, float ImpactDamage, PersistentID dealerID)
        {
            if (parentShield == null || parentShield.currentShieldHP <= 0f || parentShield.IsShieldOffline()) return;

            float totalDmg = pierceDamage + blastDamage + fireDamage + ImpactDamage;
            parentShield.AbsorbDamage(transform.position, totalDmg);
        }

        public void ApplyDamage(float pierceDamage, float blastDamage, float fireDamage, float impactDamage)
        {
            if (parentShield == null || parentShield.currentShieldHP <= 0f || parentShield.IsShieldOffline()) return;
            parentShield.AbsorbDamage(transform.position, pierceDamage + blastDamage + fireDamage + impactDamage);
        }

        public void TakeShockwave(Vector3 origin, float overpressure, float blastPower)
        {
            if (parentShield == null || parentShield.currentShieldHP <= 0f || parentShield.IsShieldOffline()) return;
            parentShield.AbsorbShockwave(origin, overpressure, blastPower);
        }

        public void Detach(Vector3 velocity, Vector3 relativePos)
        {
            // Forcefield does not physically detach from ship
        }

        public ArmorProperties GetArmorProperties()
        {
            return shieldArmor;
        }

        public Unit GetUnit()
        {
            return parentShield != null ? parentShield.attachedAircraft : null;
        }

        public float GetMass()
        {
            return 100f;
        }

        public Transform GetTransform()
        {
            return transform;
        }
    }
}
