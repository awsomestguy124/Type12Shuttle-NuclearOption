using System;
using UnityEngine;

/// <summary>
/// Hybrid Multi-Mode Seeker for Type-12 Photon Torpedo.
/// Integrates:
/// - Datalink mid-course updates (HQ network + parent platform radar)
/// - Inertial dead-reckoning with distance-scaled diminishing positional error
/// - Active Radar Homing (ARH) with enhanced sensitivity / lower RCS attenuation
/// - Dual-mode IR optical cross-check for high countermeasure resilience
/// - Proportional Navigation (PN) pursuit with acceleration compensation
/// </summary>
public class HybridPhotonSeeker : MissileSeeker
{
    [Header("Operational Envelope")]
    [Tooltip("Maximum engagement lock range for the seeker sensor (in meters).")]
    [SerializeField]
    private float maxEngagementRange = 30000f; // 30 km max

    [Tooltip("Optimal lock range where seeker transitions to high-rate terminal guidance.")]
    [SerializeField]
    private float optimalRange = 10000f; // 10 km optimal

    [Tooltip("Minimum distance before proximity detonator or terminal lock cutoff.")]
    [SerializeField]
    private float minRange = 500f;

    [Header("Guidance & Timing")]
    [SerializeField]
    private float armDelay = 0.5f;

    [SerializeField]
    private float guidanceDelay = 0.5f;

    [SerializeField]
    private float maxLead = 6f;

    [SerializeField]
    private float selfDestructAtSpeed = 180f;

    [SerializeField]
    private float maxGimbalAngle = 85f;

    [SerializeField]
    private float lockPerseverance = 5f;

    [Header("Positional Error Dynamics")]
    [Tooltip("Base positional error (in meters) at long range (30 km).")]
    [SerializeField]
    private float maxPositionalError = 60f;

    [Tooltip("Minimum residual positional error (in meters) at knife-fight / terminal range.")]
    [SerializeField]
    private float minPositionalError = 0.5f;

    [Header("Active Radar (ARH) & RCS Characteristics")]
    [SerializeField]
    private RadarParams radarParameters = new RadarParams(32000f, 10f, 0.05f, 0.2f, 0.02f);

    [Tooltip("Factor mitigating low target RCS (0 = normal RCS physics, 1 = completely immune to stealth/RCS reduction).")]
    [Range(0f, 1f)]
    [SerializeField]
    private float stealthPenetrationFactor = 0.75f;

    [Range(0f, 1f)]
    [SerializeField]
    private float jamTolerance = 0.7f;

    [SerializeField]
    private bool homeOnJam = true;

    [Header("Dual-Mode IR Tracking")]
    [SerializeField]
    private float flareRejection = 3.5f;

    // Tracking states & filters
    private GlobalPosition knownPos;
    private Vector3 knownVel;
    private Vector3 knownAccel;
    private Vector3 positionalErrorVector;

    private float returnStrength;
    private float lastActiveTrackAttempt;
    private float lastDatalinkAttempt;
    private float timeWithoutTrack;
    private float jamAccumulation;
    private float topSpeed;
    private float targetDist = 15000f;

    private bool armed;
    private bool guidance;
    private bool terminalLock;
    private bool achievedLock;
    private bool isJammed;

    // IR subsystem reference
    private IRSource irTarget;
    private float irDazzle;

    public override void Initialize(Unit target, GlobalPosition aimpoint)
    {
        targetUnit = target;
        missile.NetworkseekerMode = Missile.SeekerMode.passive;
        topSpeed = missile.GetWeaponInfo() != null ? missile.GetWeaponInfo().maxSpeed : 1200f;

        positionalErrorVector = UnityEngine.Random.insideUnitSphere;

        if (targetUnit != null)
        {
            if (targetUnit is IRadarReturn)
            {
                targetUnit.onAddRadarChaff += OnTargetChaff;
            }
            if (targetUnit.HasIRSignature())
            {
                targetUnit.onAddIRSource += OnTargetFlare;
                irTarget = targetUnit.GetIRSource();
            }

            if (missile.NetworkHQ != null && missile.NetworkHQ.TryGetKnownPosition(targetUnit, out var pos))
            {
                knownPos = pos;
            }
            else
            {
                knownPos = targetUnit.GlobalPosition();
            }

            knownVel = targetUnit.rb != null ? targetUnit.rb.velocity : Vector3.zero;

            if (proximityFuse)
            {
                Transform partTransform = targetUnit.GetRandomPart() != null ? targetUnit.GetRandomPart().transform : targetUnit.transform;
                missile.SetProxyFuse(partTransform, targetUnit.rb);
            }
        }
        else
        {
            knownPos = missile.GlobalPosition() + missile.transform.forward * 20000f;
            knownVel = Vector3.zero;
        }

        missile.onJam += OnJamReceived;
        missile.onDisableUnit += OnMissileDisabled;

        missile.SetAimpoint(knownPos, knownVel);
        this.StartSlowUpdate(0.5f, SlowChecks);
    }

    public override void Seek()
    {
        if (missile.disabled) return;

        // Arming check
        if (!armed && missile.timeSinceSpawn > armDelay)
        {
            armed = true;
            missile.Arm();
            missile.SetTangible(true);
        }

        // Fin / guidance actuation check
        if (!guidance && missile.timeSinceSpawn > guidanceDelay)
        {
            guidance = true;
            missile.DeployFins();
        }

        if (!guidance)
        {
            missile.SetAimpoint(missile.GlobalPosition() + missile.transform.forward * 10000f, Vector3.zero);
            return;
        }

        // Jam accumulation decay
        jamAccumulation -= Mathf.Max(jamAccumulation, 0.2f) * Mathf.Max(jamTolerance, 0.1f) * Time.deltaTime;
        jamAccumulation = Mathf.Clamp01(jamAccumulation);
        isJammed = jamAccumulation > jamTolerance;

        // IR dazzle decay
        irDazzle = Mathf.Max(0f, irDazzle - Time.deltaTime * 0.8f);

        // Target validation
        if (targetUnit == null || targetUnit.disabled)
        {
            // Extrapolate inertially along last known velocity
            knownPos += knownVel * Time.fixedDeltaTime;
            missile.SetAimpoint(knownPos, Vector3.zero);
            return;
        }

        targetDist = FastMath.Distance(missile.GlobalPosition(), targetUnit.GlobalPosition());

        // Process Guidance Modes (Datalink vs Terminal ARH/IR)
        if (targetDist <= optimalRange || terminalLock)
        {
            TerminalHybridMode();
        }
        else
        {
            DatalinkMidcourseMode();
        }

        // Proportional Navigation (PN) Lead Vector Computation
        Vector3 platformVel = (missile.timeSinceSpawn < 2.5f)
            ? (missile.transform.forward * topSpeed)
            : missile.rb.velocity;

        Vector3 leadVector = TargetCalc.GetLeadVectorWithAccel(
            knownPos,
            missile.GlobalPosition(),
            knownVel,
            platformVel,
            knownAccel,
            maxLead
        );

        // Apply distance-scaled error (error shrinks to near zero as distance approaches 0)
        float normalizedDist = Mathf.Clamp01(targetDist / maxEngagementRange);
        float currentErrorRadius = Mathf.Lerp(minPositionalError, maxPositionalError, normalizedDist);

        // When jammed, residual error expands slightly unless home-on-jam locked
        if (isJammed && !homeOnJam)
        {
            currentErrorRadius *= 2.5f;
        }

        Vector3 dynamicErrorOffset = positionalErrorVector * currentErrorRadius;
        GlobalPosition finalAimpoint = knownPos + leadVector + dynamicErrorOffset;

        // Prevent targeting beneath sea level
        finalAimpoint.y = Mathf.Max(finalAimpoint.y, 0f);

        missile.SetAimpoint(finalAimpoint, knownVel);

        // Debug visualization if enabled in developer settings
        if (PlayerSettings.debugVis)
        {
            GameObject obj = UnityEngine.Object.Instantiate(GameAssets.i.debugArrowGreen, missile.transform);
            Vector3 diff = (finalAimpoint - missile.GlobalPosition());
            obj.transform.rotation = Quaternion.LookRotation(diff);
            obj.transform.localScale = new Vector3(1f, 1f, diff.magnitude);
            UnityEngine.Object.Destroy(obj, 0.05f);
        }
    }

    private void DatalinkMidcourseMode()
    {
        // Update via NetworkHQ datalink
        if (Time.timeSinceLevelLoad - lastDatalinkAttempt > 0.4f)
        {
            lastDatalinkAttempt = Time.timeSinceLevelLoad;

            if (missile.NetworkHQ != null && missile.NetworkHQ.TryGetKnownPosition(targetUnit, out var hqPos))
            {
                knownPos = hqPos;
                if (targetUnit.rb != null)
                {
                    knownVel = targetUnit.rb.velocity;
                }
                timeWithoutTrack = 0f;
            }
            else
            {
                timeWithoutTrack += 0.4f;
            }
        }
        else
        {
            // Inertial propagation between datalink packets
            knownPos += knownVel * Time.fixedDeltaTime;
        }

        // Check if target is entering active radar lock horizon
        if (targetDist <= optimalRange)
        {
            EvaluateActiveRadar();
            if (returnStrength > radarParameters.minSignal)
            {
                terminalLock = true;
                missile.NetworkseekerMode = Missile.SeekerMode.activeLock;
            }
        }
    }

    private void TerminalHybridMode()
    {
        EvaluateActiveRadar();

        bool radarTrackOk = returnStrength > radarParameters.minSignal;
        bool irTrackOk = EvaluateIR();

        if (radarTrackOk || irTrackOk)
        {
            timeWithoutTrack = 0f;
            terminalLock = true;
            missile.NetworkseekerMode = Missile.SeekerMode.activeLock;

            // Direct sensor fusion: combine radar and IR positions
            GlobalPosition actualTargetPos = targetUnit.GlobalPosition();

            // Blend based on active sensors
            knownPos = actualTargetPos;
            Vector3 newVel = (targetUnit.rb != null) ? targetUnit.rb.velocity : Vector3.zero;
            knownAccel = (newVel - knownVel) / Mathf.Max(Time.fixedDeltaTime, 0.001f);
            knownVel = newVel;

            if (!achievedLock && targetUnit is Aircraft aircraft)
            {
                aircraft.RecordDamage(missile.ownerID, 0.001f);
                achievedLock = true;
            }
        }
        else
        {
            // Sensor lock degraded: fall back to inertial dead-reckoning + datalink assist
            timeWithoutTrack += Time.fixedDeltaTime;
            knownPos += knownVel * Time.fixedDeltaTime;

            if (missile.NetworkHQ != null && missile.NetworkHQ.TryGetKnownPosition(targetUnit, out var dlPos))
            {
                knownPos = new GlobalPosition(Vector3.Lerp(knownPos.AsVector3(), dlPos.AsVector3(), 0.5f));
            }

            if (timeWithoutTrack > lockPerseverance)
            {
                // Break lock
                terminalLock = false;
                missile.NetworkseekerMode = Missile.SeekerMode.activeSearch;
            }
        }
    }

    private void EvaluateActiveRadar()
    {
        if (Time.timeSinceLevelLoad - lastActiveTrackAttempt < 0.25f)
        {
            return;
        }
        lastActiveTrackAttempt = Time.timeSinceLevelLoad;

        if (!(targetUnit is IRadarReturn radarTarget))
        {
            returnStrength = 1f; // Target without explicit radar interface (e.g. structures/terrain units)
            return;
        }

        if (isJammed && !homeOnJam)
        {
            returnStrength = 0f;
            return;
        }

        Vector3 targetDir = (targetUnit.transform.position - transform.position).normalized;
        float angleToTarget = Vector3.Angle(transform.forward, targetDir);
        if (angleToTarget > maxGimbalAngle)
        {
            returnStrength = 0f;
            return;
        }

        if (!TargetCalc.LineOfSight(transform, targetUnit.transform, 10f))
        {
            returnStrength = -1f;
            return;
        }

        // Radar return query
        float rawReturn = radarTarget.GetRadarReturn(
            missile.transform.position,
            null,
            missile,
            targetDist,
            0.1f, // Low clutter sensitivity
            radarParameters,
            triggerWarning: true
        );

        // Stealth penetration: boost effective signal if target RCS is small
        if (rawReturn > 0f)
        {
            float boostedReturn = Mathf.Lerp(rawReturn, radarParameters.maxSignal, stealthPenetrationFactor * 0.5f);
            returnStrength = boostedReturn;
        }
        else
        {
            returnStrength = rawReturn;
        }
    }

    private bool EvaluateIR()
    {
        if (irTarget == null || irTarget.transform == null)
        {
            return false;
        }

        if (irDazzle > 1.5f)
        {
            return false;
        }

        if (Vector3.Angle(transform.forward, (irTarget.transform.position - transform.position)) > maxGimbalAngle)
        {
            return false;
        }

        if (Physics.Linecast(transform.position, irTarget.transform.position, PhysicsLayers.StaticsMask))
        {
            return false;
        }

        return true;
    }

    private void SlowChecks()
    {
        if (missile.disabled) return;

        // Self-destruction safety check when running out of kinetic energy or overshooting
        if ((missile.timeSinceSpawn > 6f || (!missile.EngineOn() && missile.timeSinceSpawn > 2f)) &&
            (missile.LosingGround() || missile.MissedTarget() || missile.speed < selfDestructAtSpeed))
        {
            missile.Detonate(missile.rb.velocity, hitArmor: false, hitTerrain: false);
        }
    }

    private void OnJamReceived(Unit.JamEventArgs e)
    {
        float angle = Vector3.Angle(e.jammingUnit.GlobalPosition() - missile.GlobalPosition(), missile.transform.forward);
        if (angle <= maxGimbalAngle)
        {
            jamAccumulation += e.jamAmount;
            if (jamAccumulation >= jamTolerance && homeOnJam)
            {
                // Home-on-Jam guidance re-vectoring
                targetUnit = e.jammingUnit;
                missile.SetTarget(e.jammingUnit);
                knownPos = e.jammingUnit.GlobalPosition();
                knownVel = (e.jammingUnit.rb != null) ? e.jammingUnit.rb.velocity : Vector3.zero;
            }
        }
    }

    private void OnTargetChaff(RadarChaff chaff)
    {
        if (missile.seekerMode == Missile.SeekerMode.activeLock)
        {
            float dist = FastMath.Distance(transform.position, targetUnit.transform.position);
            float distRatio = Mathf.Clamp01(dist / maxEngagementRange);
            // Lower chaff susceptibility at closer range and with high jamTolerance
            float chaffEffect = (1f - distRatio) / (1f + jamTolerance * 2f);
            jamAccumulation += chaffEffect * 0.25f;
        }
    }

    private void OnTargetFlare(IRSource flare)
    {
        if (flare != null && flare.flare)
        {
            irDazzle += 1.0f / Mathf.Max(flareRejection, 0.1f);
        }
    }

    private void OnMissileDisabled(Unit unit)
    {
        if (targetUnit != null)
        {
            targetUnit.onAddRadarChaff -= OnTargetChaff;
            targetUnit.onAddIRSource -= OnTargetFlare;
        }
        missile.onJam -= OnJamReceived;
        missile.onDisableUnit -= OnMissileDisabled;
    }

    public override string GetSeekerType()
    {
        return "HYBRID";
    }

    public override float GetSeekerThreat()
    {
        return 1.8f;
    }

    public override float GetMinSpeed()
    {
        return selfDestructAtSpeed;
    }

    public override GlobalPosition GetEvasionPoint()
    {
        return missile.GlobalPosition();
    }
}
