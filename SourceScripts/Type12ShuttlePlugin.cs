using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using NuclearOption.Networking;
using UnityEngine;

[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

namespace Type12ShuttleMod
{
    [BepInPlugin("com.daniel.type12shuttle", "Type-12 Tactical Shuttle", "1.0.0")]
    public class Type12ShuttlePlugin : BaseUnityPlugin
    {
        public static Type12ShuttlePlugin Instance { get; private set; }

        #region Photon Torpedo Settings Enums & Configs
        public enum ExplosionSizePreset
        {
            Vibrant_Concentrated, // Large vibrant fireball (1.8x), small shockwave (0.4x), high pierce damage (2200), tight blast radius (1450)
            Quarter_Demolition,   // Visual 1.0x, Shockwave 1.0x, Yield 1450, Pierce 1800
            Half_Demolition,      // Visual 2.0x, Shockwave 2.0x, Yield 5500, Pierce 2000
            Full_Demolition,      // Visual 4.0x, Shockwave 4.0x, Yield 11000, Pierce 2500
            Custom                // Player adjusts sliders manually
        }

        public ConfigEntry<ExplosionSizePreset> PresetConfig { get; private set; }
        public ConfigEntry<float> FireballScaleConfig { get; private set; }
        public ConfigEntry<float> ShockwaveScaleConfig { get; private set; }
        public ConfigEntry<float> ExplosionVibrancyConfig { get; private set; }
        public ConfigEntry<float> BlastYieldConfig { get; private set; }
        public ConfigEntry<float> PierceDamageConfig { get; private set; }
        public ConfigEntry<float> PlasmaScaleConfig { get; private set; }
        public ConfigEntry<float> TorpedoRevealZoomConfig { get; private set; }
        #endregion

        #region Phaser Cannon Settings Enums & Configs
        public enum PhaserPreset
        {
            Type12_Compression_Beam, // Default: Federation Amber beam, balanced sustained DPS & sweeping shear
            Pulse_Phaser_Defiant,    // High-energy crimson lance with devastating wing-cleaving shearing force
            Overload_Lance_Sovereign,// Blinding golden heavy lance, extreme power and cutting penetration
            Romulan_Disruptor,       // Emerald green disintegrator beam, intense thermal burn and hull slicing
            Point_Defense_Screen,    // Cobalt blue wide-angle rapid defense beam for swatting missiles
            Custom                   // Manual slider configuration
        }

        public enum PhaserColorMode
        {
            Starfleet_Amber,   // Classic Federation warm amber / orange-gold
            Defiant_Crimson,   // High-intensity Defiant scarlet red
            Sovereign_Gold,    // Blinding Sovereign gold
            Disruptor_Green,   // Emerald disruptor green
            Cobalt_Blue,       // Science cobalt / cyan-blue
            Antimatter_Violet, // Exotic antimatter violet
            Custom_RGB         // Controlled by Custom Red, Green, Blue sliders
        }

        public ConfigEntry<PhaserPreset> PhaserPresetConfig { get; private set; }
        public ConfigEntry<PhaserColorMode> PhaserColorConfig { get; private set; }
        public ConfigEntry<bool> PhaserTargetingTestModeConfig { get; private set; }
        public ConfigEntry<bool> PhaserDamageEnabledConfig { get; private set; }
        public ConfigEntry<float> PhaserCustomRedConfig { get; private set; }
        public ConfigEntry<float> PhaserCustomGreenConfig { get; private set; }
        public ConfigEntry<float> PhaserCustomBlueConfig { get; private set; }
        public ConfigEntry<float> PhaserPowerConfig { get; private set; }
        public ConfigEntry<float> PhaserFireDamageConfig { get; private set; }
        public ConfigEntry<float> PhaserBlastDamageConfig { get; private set; }
        public ConfigEntry<float> PhaserRangeConfig { get; private set; }
        public ConfigEntry<float> PhaserGimbalAngleConfig { get; private set; }
        public ConfigEntry<float> PhaserTrackingRateConfig { get; private set; }
        public ConfigEntry<float> PhaserBeamWidthConfig { get; private set; }
        public ConfigEntry<float> PhaserVolumeConfig { get; private set; }
        public ConfigEntry<float> PhaserPitchConfig { get; private set; }

        // Damage, Piercing, Sweeping & Shearing Mechanics
        public ConfigEntry<bool> PhaserPiercingEnabledConfig { get; private set; }
        public ConfigEntry<float> PhaserPiercingDamageConfig { get; private set; }
        public ConfigEntry<float> PhaserBuildingDPSConfig { get; private set; }
        public ConfigEntry<bool> PhaserSweepEnabledConfig { get; private set; }
        public ConfigEntry<bool> PhaserShearingEnabledConfig { get; private set; }
        public ConfigEntry<bool> PhaserContactExplosionsEnabledConfig { get; private set; }
        public ConfigEntry<float> PhaserSweepAngleConfig { get; private set; }
        public ConfigEntry<float> PhaserSweepSpeedConfig { get; private set; }
        public ConfigEntry<float> PhaserShearingDamageConfig { get; private set; }
        public ConfigEntry<float> PhaserShearImpactForceConfig { get; private set; }
        public ConfigEntry<float> PhaserTinyExplosionRadiusConfig { get; private set; }
        public ConfigEntry<float> PhaserTinyExplosionDPSConfig { get; private set; }

        // Visuals & Overheat
        public ConfigEntry<bool> PhaserDynamicGlowConfig { get; private set; }
        public ConfigEntry<bool> PhaserHeatEnabledConfig { get; private set; }
        public ConfigEntry<float> PhaserHeatBuildupRateConfig { get; private set; }
        public ConfigEntry<float> PhaserCoolingRateConfig { get; private set; }
        public ConfigEntry<float> PhaserOverheatCooldownConfig { get; private set; }

        // AI Weapon Permissions & Spikes
        public ConfigEntry<bool> AIPermittedToSpawnShuttleConfig { get; private set; }
        public ConfigEntry<bool> AIPermittedToUsePhaserConfig { get; private set; }
        public ConfigEntry<bool> AIPermittedToUseTorpedoConfig { get; private set; }
        public ConfigEntry<float> TorpedoSpikeScaleConfig { get; private set; }
        public ConfigEntry<float> TorpedoSpikeBrightnessConfig { get; private set; }

        // Star Trek Deflector Shield Settings
        public ConfigEntry<bool> ShieldEnabledConfig { get; private set; }
        public ConfigEntry<Type12ShieldVisuals.STOShieldType> ShieldPresetConfig { get; private set; }
        public ConfigEntry<Type12ShieldVisuals.ShieldGeometryMode> ShieldGeometryConfig { get; private set; }
        public ConfigEntry<Type12ShieldVisuals.ShieldVisibilityMode> ShieldVisibilityConfig { get; private set; }
        public ConfigEntry<Type12ShieldVisuals.ShieldColorPreset> ShieldColorPresetConfig { get; private set; }
        public ConfigEntry<float> ShieldBaseOpacityConfig { get; private set; }
        public ConfigEntry<float> ShieldEmissiveIntensityConfig { get; private set; }
        public ConfigEntry<float> ShieldHitFlashIntensityConfig { get; private set; }
        public ConfigEntry<float> ShieldHitFlashDurationConfig { get; private set; }
        public ConfigEntry<float> ShieldFadeOutRateConfig { get; private set; }
        public ConfigEntry<float> ShieldFadeDelayConfig { get; private set; }
        public ConfigEntry<float> ShieldHexScaleConfig { get; private set; }
        public ConfigEntry<float> ShieldCustomRedConfig { get; private set; }
        public ConfigEntry<float> ShieldCustomGreenConfig { get; private set; }
        public ConfigEntry<float> ShieldCustomBlueConfig { get; private set; }
        public ConfigEntry<float> ShieldRadiusXConfig { get; private set; }
        public ConfigEntry<float> ShieldRadiusYConfig { get; private set; }
        public ConfigEntry<float> ShieldRadiusZConfig { get; private set; }
        public ConfigEntry<float> ShieldHullHugScaleConfig { get; private set; }
        public ConfigEntry<float> ShieldHullHugExtrusionConfig { get; private set; }
        public ConfigEntry<float> ShieldMaxCapacityConfig { get; private set; }
        public ConfigEntry<float> ShieldRechargeRateConfig { get; private set; }
        public ConfigEntry<float> ShieldRechargeDelayConfig { get; private set; }
        public ConfigEntry<bool> ShieldRequireIntactCoreConfig { get; private set; }
        public ConfigEntry<bool> ShieldOfflineWithLandingGearConfig { get; private set; }
        public ConfigEntry<bool> ShieldRechargeWhileGearDownConfig { get; private set; }

        // Damage Category Multipliers
        public ConfigEntry<float> ShieldPierceMultiplierConfig { get; private set; }
        public ConfigEntry<float> ShieldBlastMultiplierConfig { get; private set; }
        public ConfigEntry<float> ShieldEnergyMultiplierConfig { get; private set; }
        public ConfigEntry<float> ShieldImpactMultiplierConfig { get; private set; }
        public ConfigEntry<float> ShieldShockwaveMultiplierConfig { get; private set; }

        // Aircraft Power Supply Integration
        public ConfigEntry<bool> ShieldPowerDrawEnabledConfig { get; private set; }
        public ConfigEntry<float> ShieldRechargePowerRateConfig { get; private set; }
        public ConfigEntry<float> ShieldIdlePowerDrawConfig { get; private set; }

        // Star Trek Deflector Shield Collapse Effects
        public ConfigEntry<bool> ShieldCollapseEnabledConfig { get; private set; }
        public ConfigEntry<Type12ShieldVisuals.ShieldCollapseColorPreset> ShieldCollapseColorPresetConfig { get; private set; }
        public ConfigEntry<float> ShieldCollapseDurationConfig { get; private set; }
        public ConfigEntry<float> ShieldCollapseIntensityConfig { get; private set; }
        public ConfigEntry<float> ShieldCollapseFlickerSpeedConfig { get; private set; }
        public ConfigEntry<float> ShieldCollapseCustomRedConfig { get; private set; }
        public ConfigEntry<float> ShieldCollapseCustomGreenConfig { get; private set; }
        public ConfigEntry<float> ShieldCollapseCustomBlueConfig { get; private set; }

        // Kinetic Force Transfer & Solid Physical Collider Settings
        public ConfigEntry<bool> ShieldSolidColliderConfig { get; private set; }
        public ConfigEntry<bool> ShieldCollideWithGroundConfig { get; private set; }
        public ConfigEntry<float> ShieldKineticTransferConfig { get; private set; }
        #endregion

        private float scanTimer = 0f;

        private void Awake()
        {
            Instance = this;

            try
            {
                var harmony = new Harmony("com.daniel.type12shuttle");
                harmony.PatchAll();
                Logger.LogInfo("Harmony patches for Laser and Gun applied successfully.");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Failed to apply Harmony patches: {ex}");
            }

            #region Torpedo Config Binding
            PresetConfig = Config.Bind(
                "Torpedo Explosion Settings",
                "Preset",
                ExplosionSizePreset.Vibrant_Concentrated,
                "Explosion preset. 'Vibrant_Concentrated' gives a large vibrant fireball with a small tight shockwave and high damage."
            );

            FireballScaleConfig = Config.Bind(
                "Torpedo Explosion Settings",
                "Fireball Size",
                1.8f,
                new ConfigDescription("Visual size multiplier for the explosion fireball, flame burst, and illumination flash.", new AcceptableValueRange<float>(0.5f, 4.0f))
            );

            ShockwaveScaleConfig = Config.Bind(
                "Torpedo Explosion Settings",
                "Shockwave Size",
                0.4f,
                new ConfigDescription("Visual size multiplier for the Wilson condensation cloud and shockwave ring.", new AcceptableValueRange<float>(0.1f, 2.0f))
            );

            ExplosionVibrancyConfig = Config.Bind(
                "Torpedo Explosion Settings",
                "Explosion Vibrancy",
                1.8f,
                new ConfigDescription("Color vibrancy and flash lighting intensity for the explosion core.", new AcceptableValueRange<float>(1.0f, 3.5f))
            );

            BlastYieldConfig = Config.Bind(
                "Torpedo Explosion Settings",
                "Blast Yield (Radius)",
                1450.0f,
                new ConfigDescription("Warhead explosive shockwave radius and force.", new AcceptableValueRange<float>(100.0f, 11000.0f))
            );

            PierceDamageConfig = Config.Bind(
                "Torpedo Explosion Settings",
                "Pierce Damage (Impact Force)",
                2200.0f,
                new ConfigDescription("Warhead direct kinetic armor penetration.", new AcceptableValueRange<float>(100.0f, 5000.0f))
            );

            PlasmaScaleConfig = Config.Bind(
                "Torpedo Plasma Settings",
                "Plasma Scale",
                1.0f,
                new ConfigDescription("Size multiplier for the in-flight torpedo plasma orb.", new AcceptableValueRange<float>(0.1f, 15.0f))
            );

            TorpedoRevealZoomConfig = Config.Bind(
                "Torpedo Plasma Settings",
                "Torpedo Reveal Zoom Distance",
                6.0f,
                new ConfigDescription("Apparent camera distance (in meters) required to see the physical torpedo casing through the plasma. Set to 0 to keep casing always enveloped by blazing plasma.", new AcceptableValueRange<float>(0.0f, 100.0f))
            );

            TorpedoSpikeScaleConfig = Config.Bind(
                "Torpedo Plasma Settings",
                "Spike Size Multiplier",
                1.0f,
                new ConfigDescription("Size multiplier for the radiant 3D corona spikes.", new AcceptableValueRange<float>(0.5f, 5.0f))
            );

            TorpedoSpikeBrightnessConfig = Config.Bind(
                "Torpedo Plasma Settings",
                "Spike Brightness Multiplier",
                1.0f,
                new ConfigDescription("Brightness multiplier for the radiant 3D corona spikes.", new AcceptableValueRange<float>(0.1f, 10.0f))
            );

            PresetConfig.SettingChanged += OnTorpedoPresetChanged;
            PlasmaScaleConfig.SettingChanged += (s, e) => SyncTorpedoConfigs();
            TorpedoSpikeScaleConfig.SettingChanged += (s, e) => SyncTorpedoConfigs();
            TorpedoSpikeBrightnessConfig.SettingChanged += (s, e) => SyncTorpedoConfigs();
            TorpedoRevealZoomConfig.SettingChanged += (s, e) => SyncTorpedoConfigs();
            BlastYieldConfig.SettingChanged += (s, e) => SyncTorpedoConfigs();
            PierceDamageConfig.SettingChanged += (s, e) => SyncTorpedoConfigs();
            FireballScaleConfig.SettingChanged += (s, e) => SyncTorpedoConfigs();
            ShockwaveScaleConfig.SettingChanged += (s, e) => SyncTorpedoConfigs();
            ExplosionVibrancyConfig.SettingChanged += (s, e) => SyncTorpedoConfigs();
            SyncTorpedoConfigs();
            #endregion

            #region AI Weapon & Spawning Permissions
            AIPermittedToSpawnShuttleConfig = Config.Bind(
                "AI Weapon & Spawning Permissions",
                "AI Can Spawn Type-12 Shuttle",
                false,
                "Checkbox toggle: When enabled, AI commanders and airbases are permitted to spawn and fly the Type-12 Tactical Shuttlecraft. When disabled, only human players can spawn it."
            );

            AIPermittedToUsePhaserConfig = Config.Bind(
                "AI Weapon & Spawning Permissions",
                "AI Can Equip Phaser",
                false,
                "Checkbox toggle: When enabled, AI-controlled aircraft are permitted to equip and fire the Type-12 Phaser Cannon. When disabled, AI aircraft cannot equip or fire phasers."
            );

            AIPermittedToUseTorpedoConfig = Config.Bind(
                "AI Weapon & Spawning Permissions",
                "AI Can Equip Photon Torpedoes",
                false,
                "Checkbox toggle: When enabled, AI-controlled aircraft are permitted to equip and launch Photon Torpedoes. When disabled, AI aircraft cannot equip or launch torpedoes."
            );
            #endregion

            #region Phaser Cannon Config Binding
            PhaserPresetConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Preset",
                PhaserPreset.Type12_Compression_Beam,
                "Phaser operational preset. Changing presets automatically updates sliders with balanced Federation/faction configurations."
            );

            PhaserColorConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Beam Color Mode",
                PhaserColorMode.Starfleet_Amber,
                "Active beam color theme. Choose an iconic faction palette or Custom_RGB to use the manual color sliders."
            );

            PhaserTargetingTestModeConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Targeting Test Mode (Zero Damage)",
                false,
                "Checkbox toggle: When enabled, the phaser operates in zero-damage calibration mode. The beam tracks, gimbals, sweeps, and illuminates targets without dealing any structural, thermal, blast, or piercing damage, perfect for safe targeting testing."
            );

            PhaserDamageEnabledConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Enable Phaser Damage",
                true,
                "Master damage toggle: Checkbox to enable or disable all phaser beam damage."
            );

            PhaserPowerConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Beam Power (Watts / DPS)",
                180.0f,
                new ConfigDescription("Continuous output power of the phaser emitter in megawatts / DPS.", new AcceptableValueRange<float>(0.0f, 10000.0f))
            );

            PhaserFireDamageConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Thermal Fire Damage",
                50.0f,
                new ConfigDescription("Thermal damage applied per continuous beam tick. Burns through components, ignites fuel tanks, and overheats target armor.", new AcceptableValueRange<float>(0.0f, 2500.0f))
            );

            PhaserBlastDamageConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Kinetic Blast Damage",
                0.0f,
                new ConfigDescription("Kinetic blast force applied per continuous beam tick. Effective against thick armored bulkheads and bunkers.", new AcceptableValueRange<float>(0.0f, 2500.0f))
            );

            PhaserRangeConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Effective Range (Meters)",
                5000.0f,
                new ConfigDescription("Maximum effective range of the collimated phaser beam before thermal dispersion.", new AcceptableValueRange<float>(100.0f, 50000.0f))
            );

            PhaserGimbalAngleConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Gimbal Tracking Angle (Degrees)",
                20.0f,
                new ConfigDescription("Autonomous boresight alignment cone. 0 = rigid fixed forward cannon, 1.5 = tight fighter boresight assist, 20 = standard tactical phaser gimbal, 45 = wide point-defense tracking.", new AcceptableValueRange<float>(0.0f, 90.0f))
            );

            PhaserTrackingRateConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Target Tracking & Transition Rate (Deg/Sec)",
                90.0f,
                new ConfigDescription("Angular slew rate of the phaser gimbal when transitioning between targets. Smooth transition rate gives a clean, continuous sweeping Star Trek lance across the sky without twitchy flicking.", new AcceptableValueRange<float>(10.0f, 720.0f))
            );

            PhaserBeamWidthConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Beam Width Multiplier",
                1.0f,
                new ConfigDescription("Visual thickness and diameter of the focused phaser particle beam. Expanded range allows anything from a razor-fine laser line to a massive 6-meter capital ship lance.", new AcceptableValueRange<float>(0.05f, 15.0f))
            );

            PhaserVolumeConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Audio Volume",
                2.5f,
                new ConfigDescription("Sound volume of the phaser looping beam audio effect. Values above 1.0 engage multi-channel acoustic boosters.", new AcceptableValueRange<float>(0.0f, 10.0f))
            );

            PhaserPitchConfig = Config.Bind(
                "Phaser Cannon Settings",
                "Audio Pitch",
                1.0f,
                new ConfigDescription("Base playback pitch frequency of the phaser beam sound.", new AcceptableValueRange<float>(0.2f, 3.0f))
            );

            // Piercing, Shearing & Structural Damage Sliders
            PhaserPiercingEnabledConfig = Config.Bind(
                "Phaser Damage & Shearing",
                "Enable Armor Piercing",
                true,
                "Checkbox toggle: When enabled, applies concentrated kinetic armor penetration that cuts through thick hull plating and bulkheads."
            );

            PhaserPiercingDamageConfig = Config.Bind(
                "Phaser Damage & Shearing",
                "Armor Piercing Damage (DPS)",
                180.0f,
                new ConfigDescription("Armor-piercing penetration applied per second of sustained beam focus.", new AcceptableValueRange<float>(0.0f, 5000.0f))
            );

            PhaserBuildingDPSConfig = Config.Bind(
                "Phaser Damage & Shearing",
                "Building & Structure Damage (DPS)",
                35.0f,
                new ConfigDescription("Damage per second applied to buildings, bridges, and static infrastructure. Standard buildings have ~100 HP, so 35 DPS requires ~3 seconds of focused continuous beam exposure to demolish instead of instantly 1-shotting.", new AcceptableValueRange<float>(0.0f, 1000.0f))
            );

            PhaserSweepEnabledConfig = Config.Bind(
                "Phaser Damage & Shearing",
                "Enable Target Sweeping",
                true,
                "Checkbox toggle: When enabled, the phaser beam sweeps back and forth across target airframes instead of locking onto a single point, slicing across wings, engines, and fuselage."
            );

            PhaserShearingEnabledConfig = Config.Bind(
                "Phaser Damage & Shearing",
                "Enable Shearing Damage",
                true,
                "Checkbox toggle: When enabled, the phaser applies concentrated cutting damage and mechanical shear stress that physically snaps and severs wings and control surfaces."
            );

            PhaserContactExplosionsEnabledConfig = Config.Bind(
                "Phaser Damage & Shearing",
                "Enable Contact Explosions",
                true,
                "Checkbox toggle: When enabled, tiny explosive detonations, sparks, and localized blast damage occur continuously at the contact point where the phaser strikes armor."
            );

            PhaserSweepAngleConfig = Config.Bind(
                "Phaser Damage & Shearing",
                "Sweep Width (Degrees)",
                1.2f,
                new ConfigDescription("Transverse angular width of the sweeping slicing beam across the target.", new AcceptableValueRange<float>(0.0f, 25.0f))
            );

            PhaserSweepSpeedConfig = Config.Bind(
                "Phaser Damage & Shearing",
                "Sweep Frequency (Hz)",
                6.0f,
                new ConfigDescription("Speed of the sweeping slicing motion in cycles per second.", new AcceptableValueRange<float>(0.1f, 50.0f))
            );

            PhaserShearingDamageConfig = Config.Bind(
                "Phaser Damage & Shearing",
                "Shearing Cutting Damage (DPS)",
                250.0f,
                new ConfigDescription("Direct cutting armor pierce damage applied as the beam slices across individual airframe parts.", new AcceptableValueRange<float>(0.0f, 10000.0f))
            );

            PhaserShearImpactForceConfig = Config.Bind(
                "Phaser Damage & Shearing",
                "Shearing Impact Force (Joint Stress)",
                1500.0f,
                new ConfigDescription("Mechanical shear stress applied directly to part joints and wing roots. High values cause wings and control surfaces to physically snap and shear off mid-flight!", new AcceptableValueRange<float>(0.0f, 25000.0f))
            );

            PhaserTinyExplosionRadiusConfig = Config.Bind(
                "Phaser Damage & Shearing",
                "Contact Explosion Radius (Meters)",
                1.5f,
                new ConfigDescription("Radius of the tiny contact explosions that occur where the phaser beam strikes target armor.", new AcceptableValueRange<float>(0.1f, 25.0f))
            );

            PhaserTinyExplosionDPSConfig = Config.Bind(
                "Phaser Damage & Shearing",
                "Contact Explosion Blast (DPS)",
                15.0f,
                new ConfigDescription("Explosive blast damage per second delivered by continuous contact micro-bursts.", new AcceptableValueRange<float>(0.0f, 2500.0f))
            );

            PhaserCustomRedConfig = Config.Bind(
                "Phaser Custom Color",
                "Custom Red Channel",
                1.0f,
                new ConfigDescription("Red channel intensity when 'Beam Color Mode' is set to Custom_RGB.", new AcceptableValueRange<float>(0.0f, 10.0f))
            );

            PhaserCustomGreenConfig = Config.Bind(
                "Phaser Custom Color",
                "Custom Green Channel",
                0.4f,
                new ConfigDescription("Green channel intensity when 'Beam Color Mode' is set to Custom_RGB.", new AcceptableValueRange<float>(0.0f, 10.0f))
            );

            PhaserCustomBlueConfig = Config.Bind(
                "Phaser Custom Color",
                "Custom Blue Channel",
                0.1f,
                new ConfigDescription("Blue channel intensity when 'Beam Color Mode' is set to Custom_RGB.", new AcceptableValueRange<float>(0.0f, 10.0f))
            );

            PhaserDynamicGlowConfig = Config.Bind(
                "Phaser Visuals & Overheat",
                "Dynamic Cockpit & Hit Glow",
                true,
                "Enables high-intensity point lights at the aircraft nose and target impact point that dynamically illuminate surroundings."
            );

            PhaserHeatEnabledConfig = Config.Bind(
                "Phaser Visuals & Overheat",
                "Thermal Overheat Mechanics",
                false,
                "When enabled, sustained continuous firing accumulates heat in the emitters until requiring a cooldown cycle. Default false for unlimited firing."
            );

            PhaserHeatBuildupRateConfig = Config.Bind(
                "Phaser Visuals & Overheat",
                "Heat Buildup Rate",
                15.0f,
                new ConfigDescription("Heat accumulation per second of continuous firing.", new AcceptableValueRange<float>(0.0f, 100.0f))
            );

            PhaserCoolingRateConfig = Config.Bind(
                "Phaser Visuals & Overheat",
                "Cooling Rate",
                20.0f,
                new ConfigDescription("Heat dissipated per second when the trigger is released.", new AcceptableValueRange<float>(1.0f, 100.0f))
            );

            PhaserOverheatCooldownConfig = Config.Bind(
                "Phaser Visuals & Overheat",
                "Overheat Lockout Duration (Seconds)",
                3.0f,
                new ConfigDescription("Forced cooldown duration when thermal capacity reaches 100%.", new AcceptableValueRange<float>(0.5f, 20.0f))
            );

            PhaserPresetConfig.SettingChanged += OnPhaserPresetChanged;
            #endregion

            #region Star Trek Deflector Shield Config Binding
            ShieldEnabledConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Shields Enabled",
                true,
                "Enables procedural Star Trek deflector shield forcefields with damage absorption, regeneration, and dynamic impact ripples."
            );

            ShieldPresetConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Shield Class Preset (STO Style)",
                Type12ShieldVisuals.STOShieldType.Standard_Deflector,
                "Select a Star Trek Online shield archetype to auto-configure capacity, recharge rate, delay, and damage resistance multipliers:\n" +
                "- Standard_Deflector: 14k HP, 250 HP/s, 3.0s delay, balanced resistances\n" +
                "- Covariant_Heavy: 45k HP, 140 HP/s, 5.0s delay, heavy damage absorption tank\n" +
                "- Regenerative_Rapid: 9k HP, 850 HP/s, 1.2s delay, rapid combat recovery\n" +
                "- Resilient_Tactical: 24k HP, 380 HP/s, 2.2s delay, hardened tactical array\n" +
                "- Adaptive_MACO: 60k HP, 500 HP/s, 2.0s delay, elite multi-threat fleet array\n" +
                "- Custom: Keep manual slider configurations intact"
            );
            ShieldPresetConfig.SettingChanged += OnShieldPresetChanged;

            ShieldGeometryConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Shield Geometry Mode",
                Type12ShieldVisuals.ShieldGeometryMode.EllipsoidBubble,
                "Forcefield envelope geometry: EllipsoidBubble (Defiant / classic oval forcefield) or HullHugging (Protostar / 32nd-century contour skin)."
            );

            ShieldVisibilityConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Visibility Mode",
                Type12ShieldVisuals.ShieldVisibilityMode.HitOnly,
                "When shields are visible: HitOnly (Star Trek canon: invisible until struck by weapons/debris), AlwaysVisible, CombatOnly, or PulsingAlert."
            );

            ShieldColorPresetConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Shield Color Preset",
                Type12ShieldVisuals.ShieldColorPreset.StarfleetBlue,
                "Color theme for the forcefield energy barrier and impact ripple flashes."
            );

            ShieldBaseOpacityConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Base Opacity",
                0.22f,
                new ConfigDescription("Base forcefield opacity when active/visible.", new AcceptableValueRange<float>(0.02f, 1.0f))
            );

            ShieldEmissiveIntensityConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Emissive Glow Intensity",
                1.0f,
                new ConfigDescription("HDR emissive glow / bloom intensity of the shield forcefield, independent from opacity. Set to 0 for non-emissive translucent shields, or higher for radiant Star Trek bloom.", new AcceptableValueRange<float>(0.0f, 8.0f))
            );

            ShieldHitFlashIntensityConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Impact Flash Intensity",
                1.75f,
                new ConfigDescription("Opacity multiplier relative to Base Opacity when weapons strike the shield (e.g. 1.0 = flash to Base Opacity, 1.75 = 1.75x Base Opacity).", new AcceptableValueRange<float>(0.2f, 5.0f))
            );

            ShieldHitFlashDurationConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Impact Flash Duration (Seconds)",
                0.85f,
                new ConfigDescription("How long impact ripple flashes diffuse across the bubble before fading.", new AcceptableValueRange<float>(0.1f, 3.0f))
            );

            ShieldFadeOutRateConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Shield Fade-Out Speed",
                0.45f,
                new ConfigDescription("Speed at which the forcefield envelope fades away after not being shot at until becoming transparent (Alpha per second). Lower values (e.g. 0.20) create a lingering cinematic fade over several seconds; higher values (e.g. 1.50) fade out quickly.", new AcceptableValueRange<float>(0.05f, 3.0f))
            );

            ShieldFadeDelayConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Shield Fade-Out Delay (Seconds)",
                0.40f,
                new ConfigDescription("How long the shield holds visibility after taking fire before beginning to fade away to transparent.", new AcceptableValueRange<float>(0.0f, 5.0f))
            );

            ShieldHexScaleConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Hex Grid Cellular Density",
                14.0f,
                new ConfigDescription("Density and repetition scale of the procedural hexagonal forcefield energy grid.", new AcceptableValueRange<float>(2.0f, 40.0f))
            );

            ShieldCustomRedConfig = Config.Bind(
                "Star Trek Shield Custom Color",
                "Custom Red Channel",
                0.25f,
                new ConfigDescription("Red channel when 'Shield Color Preset' is set to CustomRGB.", new AcceptableValueRange<float>(0.0f, 1.0f))
            );

            ShieldCustomGreenConfig = Config.Bind(
                "Star Trek Shield Custom Color",
                "Custom Green Channel",
                0.65f,
                new ConfigDescription("Green channel when 'Shield Color Preset' is set to CustomRGB.", new AcceptableValueRange<float>(0.0f, 1.0f))
            );

            ShieldCustomBlueConfig = Config.Bind(
                "Star Trek Shield Custom Color",
                "Custom Blue Channel",
                1.0f,
                new ConfigDescription("Blue channel when 'Shield Color Preset' is set to CustomRGB.", new AcceptableValueRange<float>(0.0f, 1.0f))
            );

            ShieldRadiusXConfig = Config.Bind(
                "Star Trek Shield Dimensions",
                "Bubble Width (Radius X)",
                8.5f,
                new ConfigDescription("Ellipsoid half-width (meters) for Defiant / oval forcefield bubbles.", new AcceptableValueRange<float>(2.0f, 30.0f))
            );

            ShieldRadiusYConfig = Config.Bind(
                "Star Trek Shield Dimensions",
                "Bubble Height (Radius Y)",
                4.2f,
                new ConfigDescription("Ellipsoid half-height (meters) for Defiant / oval forcefield bubbles.", new AcceptableValueRange<float>(1.0f, 20.0f))
            );

            ShieldRadiusZConfig = Config.Bind(
                "Star Trek Shield Dimensions",
                "Bubble Length (Radius Z)",
                14.0f,
                new ConfigDescription("Ellipsoid half-length (meters) for Defiant / oval forcefield bubbles.", new AcceptableValueRange<float>(4.0f, 40.0f))
            );

            ShieldHullHugScaleConfig = Config.Bind(
                "Star Trek Shield Dimensions",
                "Hull-Hugging Scale Multiplier",
                1.15f,
                new ConfigDescription("How far the hull-conforming shield envelope expands outward from the physical airframe. Increase so the glowing forcefield distinctly envelops and sticks out around the fuselage, wings, and engines.", new AcceptableValueRange<float>(1.01f, 3.0f))
            );

            ShieldHullHugExtrusionConfig = Config.Bind(
                "Star Trek Shield Dimensions",
                "Hull-Hugging Surface Offset (Meters)",
                0.25f,
                new ConfigDescription("Direct outward extrusion distance (meters) along vertex normals and bounds. Ensures thin wings and fuselage plates are wrapped in a 3D glowing energy shell that stands off clearly from the hull.", new AcceptableValueRange<float>(0.0f, 3.0f))
            );

            ShieldMaxCapacityConfig = Config.Bind(
                "Star Trek Shield Defense",
                "Shield Capacity (HP)",
                14000.0f,
                new ConfigDescription("Total damage pool absorbed by shields before hull takes damage.", new AcceptableValueRange<float>(500.0f, 150000.0f))
            );

            ShieldRechargeRateConfig = Config.Bind(
                "Star Trek Shield Defense",
                "Recharge Rate (HP/s)",
                250.0f,
                new ConfigDescription("Forcefield regeneration rate per second.", new AcceptableValueRange<float>(10.0f, 2500.0f))
            );

            ShieldRechargeDelayConfig = Config.Bind(
                "Star Trek Shield Defense",
                "Recharge Delay (Seconds)",
                3.0f,
                new ConfigDescription("Delay after taking weapon fire before shield regeneration begins.", new AcceptableValueRange<float>(0.2f, 15.0f))
            );

            ShieldRequireIntactCoreConfig = Config.Bind(
                "Star Trek Shield Defense",
                "Require Intact Core For Shield Regeneration",
                true,
                "Checkbox toggle: When enabled (Star Trek canon), shields permanently cease recharging and collapse if the ship's core (fuselage/cockpit) is destroyed or separated."
            );

            ShieldOfflineWithLandingGearConfig = Config.Bind(
                "Star Trek Deflector Shields",
                "Offline While Landing Gear Down",
                true,
                "Checkbox toggle: When enabled (canon Starfleet flight protocol), deflector shields automatically power down and go completely offline whenever landing gear is extended/down. Shields automatically re-engage when landing gear is retracted."
            );

            ShieldRechargeWhileGearDownConfig = Config.Bind(
                "Star Trek Shield Defense",
                "Allow Shield Recharge While Gear Down",
                false,
                "Checkbox toggle: When disabled, shield capacitors do not regenerate while landing gear is down. When enabled, shields recharge quietly in the background while parked or taxiing."
            );

            #region Star Trek Shield Damage Multipliers
            ShieldPierceMultiplierConfig = Config.Bind(
                "Star Trek Shield Resistances",
                "Pierce & Shrapnel Damage Multiplier",
                0.35f,
                new ConfigDescription("Multiplier for bullet, cannon shell, and missile shrapnel damage taken by shields (0.0 = impervious, 1.0 = full damage).", new AcceptableValueRange<float>(0.0f, 2.0f))
            );

            ShieldBlastMultiplierConfig = Config.Bind(
                "Star Trek Shield Resistances",
                "Blast & Explosive Damage Multiplier",
                0.30f,
                new ConfigDescription("Multiplier for warhead explosive blast damage taken by shields.", new AcceptableValueRange<float>(0.0f, 2.0f))
            );

            ShieldEnergyMultiplierConfig = Config.Bind(
                "Star Trek Shield Resistances",
                "Energy & Fire Damage Multiplier",
                0.40f,
                new ConfigDescription("Multiplier for lasers, incendiary fire, and thermal energy damage taken by shields.", new AcceptableValueRange<float>(0.0f, 2.0f))
            );

            ShieldImpactMultiplierConfig = Config.Bind(
                "Star Trek Shield Resistances",
                "Kinetic Impact Damage Multiplier",
                0.15f,
                new ConfigDescription("Multiplier for high-velocity physical impact force taken by shields.", new AcceptableValueRange<float>(0.0f, 2.0f))
            );

            ShieldShockwaveMultiplierConfig = Config.Bind(
                "Star Trek Shield Resistances",
                "Shockwave Overpressure Multiplier",
                0.04f,
                new ConfigDescription("Multiplier for atmospheric blast wave overpressure taken by shields.", new AcceptableValueRange<float>(0.0f, 1.0f))
            );
            #endregion

            #region Star Trek Shield Power Supply Integration
            ShieldPowerDrawEnabledConfig = Config.Bind(
                "Star Trek Shield Power & Vehicular Integration",
                "Shields Draw Aircraft Power",
                true,
                "Checkbox toggle: When enabled, deflector shields draw vehicular electrical power from the aircraft's PowerSupply to maintain and recharge the forcefield. If power is depleted or engine offline, shield regeneration stalls."
            );

            ShieldRechargePowerRateConfig = Config.Bind(
                "Star Trek Shield Power & Vehicular Integration",
                "Recharge Power Draw (kW)",
                25.0f,
                new ConfigDescription("Electrical power drawn (kW) from the aircraft power supply while actively recharging shields.", new AcceptableValueRange<float>(1.0f, 150.0f))
            );

            ShieldIdlePowerDrawConfig = Config.Bind(
                "Star Trek Shield Power & Vehicular Integration",
                "Idle Field Power Draw (kW)",
                3.0f,
                new ConfigDescription("Baseline electrical power drawn (kW) to hold deflector shields online when not recharging.", new AcceptableValueRange<float>(0.0f, 25.0f))
            );
            #endregion

            ShieldGeometryConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldVisibilityConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldColorPresetConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldBaseOpacityConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldEmissiveIntensityConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldHitFlashIntensityConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldHitFlashDurationConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldFadeOutRateConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldFadeDelayConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldHexScaleConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldCustomRedConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldCustomGreenConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldCustomBlueConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldRadiusXConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldRadiusYConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldRadiusZConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldHullHugScaleConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldHullHugExtrusionConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldMaxCapacityConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldRechargeRateConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldRechargeDelayConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldRequireIntactCoreConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldOfflineWithLandingGearConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldRechargeWhileGearDownConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldPierceMultiplierConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldBlastMultiplierConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldEnergyMultiplierConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldImpactMultiplierConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldShockwaveMultiplierConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldPowerDrawEnabledConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldRechargePowerRateConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldIdlePowerDrawConfig.SettingChanged += (s, e) => SyncShieldConfigs();

            #region Star Trek Shield Collapse Settings
            ShieldCollapseEnabledConfig = Config.Bind(
                "Star Trek Shield Collapse Effects",
                "Enable Collapse Flash",
                true,
                "Enables cinematic shield breakdown effect when shields reach 0% or fail: flashes a configurable color across the entire envelope, before dissolving to invisible."
            );

            ShieldCollapseColorPresetConfig = Config.Bind(
                "Star Trek Shield Collapse Effects",
                "Collapse Color Preset",
                Type12ShieldVisuals.ShieldCollapseColorPreset.WarningCrimson,
                "Color preset when shields collapse: WarningCrimson, PlasmaAmber, ElectricWhite, EmeraldDestabilize, AmethystOverload, or CustomRGB."
            );

            ShieldCollapseDurationConfig = Config.Bind(
                "Star Trek Shield Collapse Effects",
                "Collapse Flash Duration (Seconds)",
                1.35f,
                new ConfigDescription("How long the shield failure flash, electrical flutter, and dissolution lasts before going completely invisible.", new AcceptableValueRange<float>(0.2f, 5.0f))
            );

            ShieldCollapseIntensityConfig = Config.Bind(
                "Star Trek Shield Collapse Effects",
                "Collapse Flash Brightness",
                2.4f,
                new ConfigDescription("Peak brightness multiplier for the shield collapse flash.", new AcceptableValueRange<float>(0.5f, 5.0f))
            );

            ShieldCollapseFlickerSpeedConfig = Config.Bind(
                "Star Trek Shield Collapse Effects",
                "Collapse Energy Flutter (Hz)",
                24.0f,
                new ConfigDescription("Oscillation frequency of the destabilization energy flutter during collapse.", new AcceptableValueRange<float>(5.0f, 60.0f))
            );

            ShieldCollapseCustomRedConfig = Config.Bind(
                "Star Trek Shield Collapse Custom Color",
                "Collapse Custom Red",
                1.0f,
                new ConfigDescription("Red channel when 'Collapse Color Preset' is set to CustomRGB.", new AcceptableValueRange<float>(0.0f, 1.0f))
            );

            ShieldCollapseCustomGreenConfig = Config.Bind(
                "Star Trek Shield Collapse Custom Color",
                "Collapse Custom Green",
                0.2f,
                new ConfigDescription("Green channel when 'Collapse Color Preset' is set to CustomRGB.", new AcceptableValueRange<float>(0.0f, 1.0f))
            );

            ShieldCollapseCustomBlueConfig = Config.Bind(
                "Star Trek Shield Collapse Custom Color",
                "Collapse Custom Blue",
                0.05f,
                new ConfigDescription("Blue channel when 'Collapse Color Preset' is set to CustomRGB.", new AcceptableValueRange<float>(0.0f, 1.0f))
            );

            ShieldCollapseEnabledConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldCollapseColorPresetConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldCollapseDurationConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldCollapseIntensityConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldCollapseFlickerSpeedConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldCollapseCustomRedConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldCollapseCustomGreenConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldCollapseCustomBlueConfig.SettingChanged += (s, e) => SyncShieldConfigs();

            ShieldEnabledConfig.SettingChanged += (s, e) =>
            {
                if (!ShieldEnabledConfig.Value)
                {
                    var activeShields = FindObjectsOfType<Type12ShieldVisuals>();
                    if (activeShields != null)
                    {
                        foreach (var sld in activeShields)
                        {
                            if (sld != null) sld.TriggerShieldCollapse();
                        }
                    }
                }
            };

            ShieldSolidColliderConfig = Config.Bind(
                "Star Trek Shield Physics & Collisions",
                "Enable Solid Physical Forcefield",
                true,
                "Checkbox toggle: When enabled, the shield forms a solid 3D collider that intercepts and blocks hostile lasers, phasers, bullets, and shrapnel before they reach the airframe."
            );

            ShieldCollideWithGroundConfig = Config.Bind(
                "Star Trek Shield Physics & Collisions",
                "Shield Collides With Ground",
                false,
                "Checkbox toggle: When disabled (default & recommended), the shield passes smoothly through terrain, runways, and hangars without causing the aircraft to bounce or explode on spawn. When enabled, the shield physically collides with terrain."
            );

            ShieldKineticTransferConfig = Config.Bind(
                "Star Trek Shield Physics & Collisions",
                "Kinetic Force Transfer Multiplier",
                0.08f,
                new ConfigDescription("How much physical shockwave and explosive blast impulse is transferred to the whole ship (0.0 to 0.5). Disperses force uniformly across the Center of Mass so the ship rocks realistically without ripping wings or control surfaces off.", new AcceptableValueRange<float>(0.0f, 0.50f))
            );

            ShieldSolidColliderConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldCollideWithGroundConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            ShieldKineticTransferConfig.SettingChanged += (s, e) => SyncShieldConfigs();
            #endregion

            SyncShieldConfigs();
            #endregion

            Logger.LogInfo("Type-12 Tactical Shuttle & Phaser Cannon mod loaded with live F1 config support.");
        }

        private void Update()
        {
            scanTimer += Time.deltaTime;
            if (scanTimer >= 0.2f)
            {
                scanTimer = 0f;
                DiscoverPhaserWeapons();
                DiscoverPhotonTorpedoes();
                DiscoverShuttleShields();
            }
        }

        private void DiscoverPhaserWeapons()
        {
            var lasers = FindObjectsOfType<Laser>();
            if (lasers == null) return;

            for (int i = 0; i < lasers.Length; i++)
            {
                var l = lasers[i];
                if (l == null) continue;
                if (l.GetComponent<Type12PhaserController>() != null) continue;

                bool isPhaser = false;
                if (l.info != null && !string.IsNullOrEmpty(l.info.weaponName) && l.info.weaponName.IndexOf("Phaser", StringComparison.OrdinalIgnoreCase) >= 0)
                    isPhaser = true;
                else if (l.gameObject.name.IndexOf("Phaser", StringComparison.OrdinalIgnoreCase) >= 0)
                    isPhaser = true;

                if (isPhaser)
                {
                    l.gameObject.AddComponent<Type12PhaserController>();
                }
            }
        }

        private void DiscoverPhotonTorpedoes()
        {
            var missiles = FindObjectsOfType<Missile>();
            if (missiles == null) return;

            for (int i = 0; i < missiles.Length; i++)
            {
                var m = missiles[i];
                if (m != null)
                {
                    CheckAndAttachTorpedoPlasma(m);
                }
            }
        }

        private static readonly System.Reflection.FieldInfo fMissileInfo = typeof(Missile).GetField("info", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        private static readonly System.Collections.Generic.HashSet<int> processedTorpedoIds = new System.Collections.Generic.HashSet<int>();

        public static void CheckAndAttachTorpedoPlasma(Missile m)
        {
            if (m == null) return;
            int id = m.GetInstanceID();
            if (processedTorpedoIds.Contains(id)) return;

            if (m.GetComponentInParent<TorpedoPlasmaEffect>() != null || m.GetComponentInChildren<TorpedoPlasmaEffect>() != null)
            {
                processedTorpedoIds.Add(id);
                return;
            }

            bool isPhoton = false;
            WeaponInfo info = fMissileInfo?.GetValue(m) as WeaponInfo;
            if (info != null && !string.IsNullOrEmpty(info.weaponName) && info.weaponName.IndexOf("Photon", StringComparison.OrdinalIgnoreCase) >= 0)
                isPhoton = true;
            else if (!string.IsNullOrEmpty(m.unitName) && m.unitName.IndexOf("Photon", StringComparison.OrdinalIgnoreCase) >= 0)
                isPhoton = true;
            else if (m.gameObject.name.IndexOf("Photon", StringComparison.OrdinalIgnoreCase) >= 0)
                isPhoton = true;

            if (isPhoton)
            {
                processedTorpedoIds.Add(id);
                try
                {
                    if (Instance != null) Instance.Logger.LogInfo($"[Type12Mod] Discovered Photon Torpedo: {m.gameObject.name}. Attaching TorpedoPlasmaEffect.");
                    m.gameObject.AddComponent<TorpedoPlasmaEffect>();
                }
                catch (Exception ex)
                {
                    if (Instance != null) Instance.Logger.LogError($"[Type12Mod] Error attaching TorpedoPlasmaEffect: {ex}");
                }
            }
        }

        private void OnTorpedoPresetChanged(object sender, EventArgs e)
        {
            switch (PresetConfig.Value)
            {
                case ExplosionSizePreset.Vibrant_Concentrated:
                    FireballScaleConfig.Value = 1.8f;
                    ShockwaveScaleConfig.Value = 0.4f;
                    ExplosionVibrancyConfig.Value = 1.8f;
                    BlastYieldConfig.Value = 1450.0f;
                    PierceDamageConfig.Value = 2200.0f;
                    break;
                case ExplosionSizePreset.Quarter_Demolition:
                    FireballScaleConfig.Value = 1.0f;
                    ShockwaveScaleConfig.Value = 1.0f;
                    ExplosionVibrancyConfig.Value = 1.0f;
                    BlastYieldConfig.Value = 1450.0f;
                    PierceDamageConfig.Value = 1800.0f;
                    break;
                case ExplosionSizePreset.Half_Demolition:
                    FireballScaleConfig.Value = 2.0f;
                    ShockwaveScaleConfig.Value = 2.0f;
                    ExplosionVibrancyConfig.Value = 1.4f;
                    BlastYieldConfig.Value = 5500.0f;
                    PierceDamageConfig.Value = 2000.0f;
                    break;
                case ExplosionSizePreset.Full_Demolition:
                    FireballScaleConfig.Value = 4.0f;
                    ShockwaveScaleConfig.Value = 4.0f;
                    ExplosionVibrancyConfig.Value = 2.0f;
                    BlastYieldConfig.Value = 11000.0f;
                    PierceDamageConfig.Value = 2500.0f;
                    break;
                case ExplosionSizePreset.Custom:
                    break;
            }
            SyncTorpedoConfigs();
        }

        private void SyncTorpedoConfigs()
        {
            if (PlasmaScaleConfig != null)
                TorpedoPlasmaEffect.ConfigPlasmaScale = PlasmaScaleConfig.Value;
            if (TorpedoSpikeScaleConfig != null)
                TorpedoPlasmaEffect.ConfigSpikeScale = TorpedoSpikeScaleConfig.Value;
            if (TorpedoSpikeBrightnessConfig != null)
                TorpedoPlasmaEffect.ConfigSpikeBrightness = TorpedoSpikeBrightnessConfig.Value;
            if (TorpedoRevealZoomConfig != null)
                TorpedoPlasmaEffect.ConfigRevealThreshold = TorpedoRevealZoomConfig.Value;
            if (BlastYieldConfig != null)
                TorpedoPlasmaEffect.ConfigBlastYield = BlastYieldConfig.Value;
            if (PierceDamageConfig != null)
                TorpedoPlasmaEffect.ConfigPierceDamage = PierceDamageConfig.Value;
            if (FireballScaleConfig != null)
                Type12ShuttleMod.ExplosionScaleController.ConfigFireballScale = FireballScaleConfig.Value;
            if (ShockwaveScaleConfig != null)
                Type12ShuttleMod.ExplosionScaleController.ConfigShockwaveScale = ShockwaveScaleConfig.Value;
            if (ExplosionVibrancyConfig != null)
                Type12ShuttleMod.ExplosionScaleController.ConfigVibrancy = ExplosionVibrancyConfig.Value;
        }

        private void OnShieldPresetChanged(object sender, EventArgs e)
        {
            switch (ShieldPresetConfig.Value)
            {
                case Type12ShieldVisuals.STOShieldType.Standard_Deflector:
                    ShieldMaxCapacityConfig.Value = 14000.0f;
                    ShieldRechargeRateConfig.Value = 250.0f;
                    ShieldRechargeDelayConfig.Value = 3.0f;
                    ShieldPierceMultiplierConfig.Value = 0.35f;
                    ShieldBlastMultiplierConfig.Value = 0.30f;
                    ShieldEnergyMultiplierConfig.Value = 0.40f;
                    ShieldImpactMultiplierConfig.Value = 0.15f;
                    ShieldShockwaveMultiplierConfig.Value = 0.04f;
                    break;
                case Type12ShieldVisuals.STOShieldType.Covariant_Heavy:
                    ShieldMaxCapacityConfig.Value = 45000.0f;
                    ShieldRechargeRateConfig.Value = 140.0f;
                    ShieldRechargeDelayConfig.Value = 5.0f;
                    ShieldPierceMultiplierConfig.Value = 0.20f;
                    ShieldBlastMultiplierConfig.Value = 0.15f;
                    ShieldEnergyMultiplierConfig.Value = 0.30f;
                    ShieldImpactMultiplierConfig.Value = 0.10f;
                    ShieldShockwaveMultiplierConfig.Value = 0.02f;
                    break;
                case Type12ShieldVisuals.STOShieldType.Regenerative_Rapid:
                    ShieldMaxCapacityConfig.Value = 9000.0f;
                    ShieldRechargeRateConfig.Value = 850.0f;
                    ShieldRechargeDelayConfig.Value = 1.2f;
                    ShieldPierceMultiplierConfig.Value = 0.40f;
                    ShieldBlastMultiplierConfig.Value = 0.35f;
                    ShieldEnergyMultiplierConfig.Value = 0.45f;
                    ShieldImpactMultiplierConfig.Value = 0.20f;
                    ShieldShockwaveMultiplierConfig.Value = 0.06f;
                    break;
                case Type12ShieldVisuals.STOShieldType.Resilient_Tactical:
                    ShieldMaxCapacityConfig.Value = 24000.0f;
                    ShieldRechargeRateConfig.Value = 380.0f;
                    ShieldRechargeDelayConfig.Value = 2.2f;
                    ShieldPierceMultiplierConfig.Value = 0.15f;
                    ShieldBlastMultiplierConfig.Value = 0.18f;
                    ShieldEnergyMultiplierConfig.Value = 0.20f;
                    ShieldImpactMultiplierConfig.Value = 0.10f;
                    ShieldShockwaveMultiplierConfig.Value = 0.03f;
                    break;
                case Type12ShieldVisuals.STOShieldType.Adaptive_MACO:
                    ShieldMaxCapacityConfig.Value = 60000.0f;
                    ShieldRechargeRateConfig.Value = 500.0f;
                    ShieldRechargeDelayConfig.Value = 2.0f;
                    ShieldPierceMultiplierConfig.Value = 0.08f;
                    ShieldBlastMultiplierConfig.Value = 0.08f;
                    ShieldEnergyMultiplierConfig.Value = 0.15f;
                    ShieldImpactMultiplierConfig.Value = 0.05f;
                    ShieldShockwaveMultiplierConfig.Value = 0.01f;
                    break;
                case Type12ShieldVisuals.STOShieldType.Custom:
                    break;
            }
            SyncShieldConfigs();
        }

        private void SyncShieldConfigs()
        {
            if (ShieldPresetConfig != null)
                Type12ShieldVisuals.ConfigShieldPreset = ShieldPresetConfig.Value;
            if (ShieldGeometryConfig != null)
                Type12ShieldVisuals.ConfigGeometryMode = ShieldGeometryConfig.Value;
            if (ShieldVisibilityConfig != null)
                Type12ShieldVisuals.ConfigVisibilityMode = ShieldVisibilityConfig.Value;
            if (ShieldColorPresetConfig != null)
                Type12ShieldVisuals.ConfigColorPreset = ShieldColorPresetConfig.Value;
            if (ShieldBaseOpacityConfig != null)
                Type12ShieldVisuals.ConfigBaseOpacity = ShieldBaseOpacityConfig.Value;
            if (ShieldEmissiveIntensityConfig != null)
                Type12ShieldVisuals.ConfigEmissiveIntensity = ShieldEmissiveIntensityConfig.Value;
            if (ShieldHitFlashIntensityConfig != null)
                Type12ShieldVisuals.ConfigHitFlashIntensity = ShieldHitFlashIntensityConfig.Value;
            if (ShieldHitFlashDurationConfig != null)
                Type12ShieldVisuals.ConfigHitFlashDuration = ShieldHitFlashDurationConfig.Value;
            if (ShieldFadeOutRateConfig != null)
                Type12ShieldVisuals.ConfigFadeOutRate = ShieldFadeOutRateConfig.Value;
            if (ShieldFadeDelayConfig != null)
                Type12ShieldVisuals.ConfigFadeDelay = ShieldFadeDelayConfig.Value;
            if (ShieldHexScaleConfig != null)
                Type12ShieldVisuals.ConfigHexScale = ShieldHexScaleConfig.Value;

            if (ShieldCustomRedConfig != null && ShieldCustomGreenConfig != null && ShieldCustomBlueConfig != null)
            {
                Type12ShieldVisuals.ConfigCustomColor = new Color(
                    ShieldCustomRedConfig.Value,
                    ShieldCustomGreenConfig.Value,
                    ShieldCustomBlueConfig.Value,
                    1.0f
                );
            }

            if (ShieldRadiusXConfig != null && ShieldRadiusYConfig != null && ShieldRadiusZConfig != null)
            {
                Type12ShieldVisuals.ConfigEllipsoidRadius = new Vector3(
                    ShieldRadiusXConfig.Value,
                    ShieldRadiusYConfig.Value,
                    ShieldRadiusZConfig.Value
                );
            }

            if (ShieldCollapseEnabledConfig != null)
                Type12ShieldVisuals.ConfigCollapseEnabled = ShieldCollapseEnabledConfig.Value;
            if (ShieldCollapseColorPresetConfig != null)
                Type12ShieldVisuals.ConfigCollapseColorPreset = ShieldCollapseColorPresetConfig.Value;
            if (ShieldCollapseDurationConfig != null)
                Type12ShieldVisuals.ConfigCollapseDuration = ShieldCollapseDurationConfig.Value;
            if (ShieldCollapseIntensityConfig != null)
                Type12ShieldVisuals.ConfigCollapseIntensity = ShieldCollapseIntensityConfig.Value;
            if (ShieldCollapseFlickerSpeedConfig != null)
                Type12ShieldVisuals.ConfigCollapseFlickerSpeed = ShieldCollapseFlickerSpeedConfig.Value;

            if (ShieldCollapseCustomRedConfig != null && ShieldCollapseCustomGreenConfig != null && ShieldCollapseCustomBlueConfig != null)
            {
                Type12ShieldVisuals.ConfigCollapseCustomColor = new Color(
                    ShieldCollapseCustomRedConfig.Value,
                    ShieldCollapseCustomGreenConfig.Value,
                    ShieldCollapseCustomBlueConfig.Value,
                    1.0f
                );
            }

            if (ShieldSolidColliderConfig != null)
                Type12ShieldVisuals.ConfigSolidColliderEnabled = ShieldSolidColliderConfig.Value;
            if (ShieldCollideWithGroundConfig != null)
                Type12ShieldVisuals.ConfigShieldCollideWithGround = ShieldCollideWithGroundConfig.Value;
            if (ShieldHullHugScaleConfig != null)
                Type12ShieldVisuals.ConfigHullHugScaleMultiplier = ShieldHullHugScaleConfig.Value;
            if (ShieldHullHugExtrusionConfig != null)
                Type12ShieldVisuals.ConfigHullHugExtrusion = ShieldHullHugExtrusionConfig.Value;
            if (ShieldKineticTransferConfig != null)
                Type12ShieldVisuals.ConfigKineticTransferMultiplier = ShieldKineticTransferConfig.Value;
            if (ShieldRequireIntactCoreConfig != null)
                Type12ShieldVisuals.ConfigRequireIntactCore = ShieldRequireIntactCoreConfig.Value;
            if (ShieldOfflineWithLandingGearConfig != null)
                Type12ShieldVisuals.ConfigOfflineWithLandingGear = ShieldOfflineWithLandingGearConfig.Value;
            if (ShieldRechargeWhileGearDownConfig != null)
                Type12ShieldVisuals.ConfigRechargeWhileGearDown = ShieldRechargeWhileGearDownConfig.Value;

            if (ShieldPierceMultiplierConfig != null)
                Type12ShieldVisuals.ConfigShieldPierceMultiplier = ShieldPierceMultiplierConfig.Value;
            if (ShieldBlastMultiplierConfig != null)
                Type12ShieldVisuals.ConfigShieldBlastMultiplier = ShieldBlastMultiplierConfig.Value;
            if (ShieldEnergyMultiplierConfig != null)
                Type12ShieldVisuals.ConfigShieldEnergyMultiplier = ShieldEnergyMultiplierConfig.Value;
            if (ShieldImpactMultiplierConfig != null)
                Type12ShieldVisuals.ConfigShieldImpactMultiplier = ShieldImpactMultiplierConfig.Value;
            if (ShieldShockwaveMultiplierConfig != null)
                Type12ShieldVisuals.ConfigShieldShockwaveMultiplier = ShieldShockwaveMultiplierConfig.Value;

            if (ShieldPowerDrawEnabledConfig != null)
                Type12ShieldVisuals.ConfigShieldPowerDrawEnabled = ShieldPowerDrawEnabledConfig.Value;
            if (ShieldRechargePowerRateConfig != null)
                Type12ShieldVisuals.ConfigShieldRechargePowerRate = ShieldRechargePowerRateConfig.Value;
            if (ShieldIdlePowerDrawConfig != null)
                Type12ShieldVisuals.ConfigShieldIdlePowerDraw = ShieldIdlePowerDrawConfig.Value;

            // Sync live shields on existing aircraft
            var allShields = FindObjectsOfType<Type12ShieldVisuals>();
            if (allShields != null)
            {
                foreach (var s in allShields)
                {
                    if (s == null) continue;
                    if (ShieldMaxCapacityConfig != null)
                    {
                        s.maxShieldHP = ShieldMaxCapacityConfig.Value;
                        s.currentShieldHP = Mathf.Min(s.currentShieldHP, s.maxShieldHP);
                    }
                    if (ShieldRechargeRateConfig != null) s.rechargeRate = ShieldRechargeRateConfig.Value;
                    if (ShieldRechargeDelayConfig != null) s.rechargeDelay = ShieldRechargeDelayConfig.Value;
                }
            }
        }

        private void DiscoverShuttleShields()
        {
            if (ShieldEnabledConfig != null && !ShieldEnabledConfig.Value) return;

            var aircrafts = FindObjectsOfType<Aircraft>();
            if (aircrafts == null) return;

            for (int i = 0; i < aircrafts.Length; i++)
            {
                var ac = aircrafts[i];
                if (ac == null) continue;
                if (ac.GetComponent<Type12ShieldVisuals>() != null) continue;

                // Check if this is the Type-12 Tactical Shuttle
                bool isType12 = false;
                if (ac.definition != null && !string.IsNullOrEmpty(ac.definition.unitName) &&
                    (ac.definition.unitName.IndexOf("Type-12", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     ac.definition.unitName.IndexOf("Shuttle", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    isType12 = true;
                }
                else if (!string.IsNullOrEmpty(ac.unitName) &&
                         (ac.unitName.IndexOf("Type-12", StringComparison.OrdinalIgnoreCase) >= 0 ||
                          ac.unitName.IndexOf("Shuttle", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    isType12 = true;
                }
                else if (ac.gameObject.name.IndexOf("Type12", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         ac.gameObject.name.IndexOf("Shuttle", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    isType12 = true;
                }

                if (isType12)
                {
                    try
                    {
                        int extLayer = LayerMask.NameToLayer("CockpitAndExternal");
                        if (extLayer < 0) extLayer = 14;
                        var airframeParts = ac.GetComponentsInChildren<MeshFilter>(true);
                        if (airframeParts != null)
                        {
                            foreach (var p in airframeParts)
                            {
                                if (p != null && p.gameObject.layer == 3 &&
                                    p.gameObject.name.IndexOf("cockpit_int", StringComparison.OrdinalIgnoreCase) < 0 &&
                                    p.gameObject.name.IndexOf("canopy_int", StringComparison.OrdinalIgnoreCase) < 0 &&
                                    p.gameObject.name.IndexOf("tacscreen", StringComparison.OrdinalIgnoreCase) < 0 &&
                                    p.gameObject.name.IndexOf("pilot", StringComparison.OrdinalIgnoreCase) < 0 &&
                                    p.gameObject.name.IndexOf("seat", StringComparison.OrdinalIgnoreCase) < 0)
                                {
                                    p.gameObject.layer = extLayer;
                                }
                            }
                        }

                        var shield = ac.gameObject.AddComponent<Type12ShieldVisuals>();
                        if (ShieldMaxCapacityConfig != null) shield.maxShieldHP = ShieldMaxCapacityConfig.Value;
                        if (ShieldRechargeRateConfig != null) shield.rechargeRate = ShieldRechargeRateConfig.Value;
                        if (ShieldRechargeDelayConfig != null) shield.rechargeDelay = ShieldRechargeDelayConfig.Value;
                        Logger.LogInfo($"[Type12Mod] Attached Star Trek Deflector Shield to {ac.gameObject.name}");
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError($"[Type12Mod] Failed to attach Type12ShieldVisuals: {ex}");
                    }
                }
            }
        }

        private void OnPhaserPresetChanged(object sender, EventArgs e)
        {
            switch (PhaserPresetConfig.Value)
            {
                case PhaserPreset.Type12_Compression_Beam:
                    PhaserColorConfig.Value = PhaserColorMode.Starfleet_Amber;
                    PhaserTargetingTestModeConfig.Value = false;
                    PhaserDamageEnabledConfig.Value = true;
                    PhaserPowerConfig.Value = 180.0f;
                    PhaserFireDamageConfig.Value = 50.0f;
                    PhaserBlastDamageConfig.Value = 0.0f;
                    PhaserPiercingEnabledConfig.Value = true;
                    PhaserPiercingDamageConfig.Value = 180.0f;
                    PhaserBuildingDPSConfig.Value = 35.0f;
                    PhaserRangeConfig.Value = 7500.0f;
                    PhaserGimbalAngleConfig.Value = 20.0f;
                    PhaserTrackingRateConfig.Value = 90.0f;
                    PhaserBeamWidthConfig.Value = 1.0f;
                    PhaserVolumeConfig.Value = 2.2f;
                    PhaserPitchConfig.Value = 1.0f;
                    PhaserSweepEnabledConfig.Value = true;
                    PhaserShearingEnabledConfig.Value = true;
                    PhaserContactExplosionsEnabledConfig.Value = true;
                    PhaserSweepAngleConfig.Value = 1.2f;
                    PhaserSweepSpeedConfig.Value = 6.0f;
                    PhaserShearingDamageConfig.Value = 250.0f;
                    PhaserShearImpactForceConfig.Value = 1500.0f;
                    PhaserTinyExplosionRadiusConfig.Value = 1.5f;
                    PhaserTinyExplosionDPSConfig.Value = 15.0f;
                    break;

                case PhaserPreset.Pulse_Phaser_Defiant:
                    PhaserColorConfig.Value = PhaserColorMode.Defiant_Crimson;
                    PhaserTargetingTestModeConfig.Value = false;
                    PhaserDamageEnabledConfig.Value = true;
                    PhaserPowerConfig.Value = 350.0f;
                    PhaserFireDamageConfig.Value = 30.0f;
                    PhaserBlastDamageConfig.Value = 25.0f;
                    PhaserPiercingEnabledConfig.Value = true;
                    PhaserPiercingDamageConfig.Value = 350.0f;
                    PhaserBuildingDPSConfig.Value = 55.0f;
                    PhaserRangeConfig.Value = 5000.0f;
                    PhaserGimbalAngleConfig.Value = 25.0f;
                    PhaserTrackingRateConfig.Value = 120.0f;
                    PhaserBeamWidthConfig.Value = 1.3f;
                    PhaserVolumeConfig.Value = 2.8f;
                    PhaserPitchConfig.Value = 0.95f;
                    PhaserSweepEnabledConfig.Value = true;
                    PhaserShearingEnabledConfig.Value = true;
                    PhaserContactExplosionsEnabledConfig.Value = true;
                    PhaserSweepAngleConfig.Value = 1.8f;
                    PhaserSweepSpeedConfig.Value = 10.0f;
                    PhaserShearingDamageConfig.Value = 450.0f;
                    PhaserShearImpactForceConfig.Value = 3000.0f;
                    PhaserTinyExplosionRadiusConfig.Value = 2.2f;
                    PhaserTinyExplosionDPSConfig.Value = 30.0f;
                    break;

                case PhaserPreset.Overload_Lance_Sovereign:
                    PhaserColorConfig.Value = PhaserColorMode.Sovereign_Gold;
                    PhaserTargetingTestModeConfig.Value = false;
                    PhaserDamageEnabledConfig.Value = true;
                    PhaserPowerConfig.Value = 600.0f;
                    PhaserFireDamageConfig.Value = 120.0f;
                    PhaserBlastDamageConfig.Value = 10.0f;
                    PhaserPiercingEnabledConfig.Value = true;
                    PhaserPiercingDamageConfig.Value = 700.0f;
                    PhaserBuildingDPSConfig.Value = 90.0f;
                    PhaserRangeConfig.Value = 12000.0f;
                    PhaserGimbalAngleConfig.Value = 15.0f;
                    PhaserTrackingRateConfig.Value = 60.0f;
                    PhaserBeamWidthConfig.Value = 2.2f;
                    PhaserVolumeConfig.Value = 3.5f;
                    PhaserPitchConfig.Value = 0.85f;
                    PhaserSweepEnabledConfig.Value = true;
                    PhaserShearingEnabledConfig.Value = true;
                    PhaserContactExplosionsEnabledConfig.Value = true;
                    PhaserSweepAngleConfig.Value = 0.6f;
                    PhaserSweepSpeedConfig.Value = 4.0f;
                    PhaserShearingDamageConfig.Value = 800.0f;
                    PhaserShearImpactForceConfig.Value = 4500.0f;
                    PhaserTinyExplosionRadiusConfig.Value = 2.8f;
                    PhaserTinyExplosionDPSConfig.Value = 50.0f;
                    break;

                case PhaserPreset.Romulan_Disruptor:
                    PhaserColorConfig.Value = PhaserColorMode.Disruptor_Green;
                    PhaserTargetingTestModeConfig.Value = false;
                    PhaserDamageEnabledConfig.Value = true;
                    PhaserPowerConfig.Value = 250.0f;
                    PhaserFireDamageConfig.Value = 90.0f;
                    PhaserBlastDamageConfig.Value = 0.0f;
                    PhaserPiercingEnabledConfig.Value = true;
                    PhaserPiercingDamageConfig.Value = 260.0f;
                    PhaserBuildingDPSConfig.Value = 40.0f;
                    PhaserRangeConfig.Value = 6500.0f;
                    PhaserGimbalAngleConfig.Value = 20.0f;
                    PhaserTrackingRateConfig.Value = 80.0f;
                    PhaserBeamWidthConfig.Value = 1.1f;
                    PhaserVolumeConfig.Value = 2.4f;
                    PhaserPitchConfig.Value = 1.05f;
                    PhaserSweepEnabledConfig.Value = true;
                    PhaserShearingEnabledConfig.Value = true;
                    PhaserContactExplosionsEnabledConfig.Value = true;
                    PhaserSweepAngleConfig.Value = 1.5f;
                    PhaserSweepSpeedConfig.Value = 7.5f;
                    PhaserShearingDamageConfig.Value = 320.0f;
                    PhaserShearImpactForceConfig.Value = 1800.0f;
                    PhaserTinyExplosionRadiusConfig.Value = 1.8f;
                    PhaserTinyExplosionDPSConfig.Value = 20.0f;
                    break;

                case PhaserPreset.Point_Defense_Screen:
                    PhaserColorConfig.Value = PhaserColorMode.Cobalt_Blue;
                    PhaserTargetingTestModeConfig.Value = false;
                    PhaserDamageEnabledConfig.Value = true;
                    PhaserPowerConfig.Value = 100.0f;
                    PhaserFireDamageConfig.Value = 30.0f;
                    PhaserBlastDamageConfig.Value = 0.0f;
                    PhaserPiercingEnabledConfig.Value = true;
                    PhaserPiercingDamageConfig.Value = 80.0f;
                    PhaserBuildingDPSConfig.Value = 15.0f;
                    PhaserRangeConfig.Value = 10000.0f;
                    PhaserGimbalAngleConfig.Value = 45.0f;
                    PhaserTrackingRateConfig.Value = 180.0f;
                    PhaserBeamWidthConfig.Value = 0.7f;
                    PhaserVolumeConfig.Value = 1.8f;
                    PhaserPitchConfig.Value = 1.2f;
                    PhaserSweepEnabledConfig.Value = false;
                    PhaserShearingEnabledConfig.Value = false;
                    PhaserContactExplosionsEnabledConfig.Value = false;
                    PhaserSweepAngleConfig.Value = 0.3f;
                    PhaserSweepSpeedConfig.Value = 4.0f;
                    PhaserShearingDamageConfig.Value = 120.0f;
                    PhaserShearImpactForceConfig.Value = 600.0f;
                    PhaserTinyExplosionRadiusConfig.Value = 1.0f;
                    PhaserTinyExplosionDPSConfig.Value = 8.0f;
                    break;

                case PhaserPreset.Custom:
                    break;
            }
        }
    }

    [HarmonyPatch(typeof(Laser), "AttachToUnit")]
    public static class LaserAttachToUnitPatch
    {
        private static readonly System.Reflection.FieldInfo fPowerSupply = typeof(Laser).GetField("powerSupply", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private static readonly System.Reflection.FieldInfo fVehicularPowerSupply = typeof(Laser).GetField("vehicularPowerSupply", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private static readonly System.Reflection.FieldInfo fBeamRenderer = typeof(Laser).GetField("beamRenderer", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        [HarmonyPrefix]
        public static bool Prefix(Laser __instance, Unit unit)
        {
            try
            {
                __instance.attachedUnit = unit;
                PowerSupply ps = unit != null ? unit.GetPowerSupply() : null;
                fPowerSupply?.SetValue(__instance, ps);
                if (ps != null)
                {
                    ps.AddUser();
                }
                else
                {
                    // Aircraft without a dedicated PowerSupply component (e.g. KR-67 Ifrit)
                    // bypass the generator check and draw directly from vehicular power
                    fVehicularPowerSupply?.SetValue(__instance, true);
                }

                if (unit != null)
                {
                    unit.onDisableUnit += (u) =>
                    {
                        if (__instance != null)
                        {
                            var renderer = fBeamRenderer?.GetValue(__instance) as Renderer;
                            if (renderer != null)
                                renderer.enabled = false;
                        }
                    };
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Type12ShuttleMod] Error in Laser.AttachToUnit patch: {ex}");
            }
            return false; // Skip vanilla method to avoid NullReferenceException on null powerSupply
        }
    }

    [HarmonyPatch(typeof(Laser), "FixedUpdate")]
    public static class LaserFixedUpdatePatch
    {
        [HarmonyPrefix]
        public static bool Prefix(Laser __instance)
        {
            var controller = __instance.GetComponent<Type12PhaserController>();
            if (controller != null)
            {
                controller.ExecutePhaserFixedUpdate();
                return false; // Skip vanilla method for custom phasers
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Gun), "Fire")]
    public static class GunFirePatch
    {
        private static readonly System.Reflection.FieldInfo fMount = typeof(Weapon).GetField("mount", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);

        [HarmonyPrefix]
        public static bool Prefix(Gun __instance)
        {
            WeaponMount mount = fMount?.GetValue(__instance) as WeaponMount;
            if (mount != null && mount.jsonKey == "Type12_Phaser_internal")
            {
                return false;
            }
            if (__instance.info != null && __instance.info.energy)
            {
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Missile), "Awake")]
    public static class MissileAwakePatch
    {
        [HarmonyPostfix]
        public static void Postfix(Missile __instance)
        {
            if (__instance == null) return;
            Type12ShuttlePlugin.CheckAndAttachTorpedoPlasma(__instance);
        }
    }

    [HarmonyPatch(typeof(Missile), "StartMissile")]
    public static class MissileStartMissilePatch
    {
        [HarmonyPostfix]
        public static void Postfix(Missile __instance)
        {
            if (__instance == null) return;
            Type12ShuttlePlugin.CheckAndAttachTorpedoPlasma(__instance);
        }
    }

    public static class Type12WeaponStationHelper
    {
        internal static readonly System.Reflection.FieldInfo fMount = typeof(Weapon).GetField("mount", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);

        public static bool IsPhaserStation(WeaponStation station)
        {
            if (station == null) return false;
            if (station.WeaponInfo != null && !string.IsNullOrEmpty(station.WeaponInfo.weaponName) && station.WeaponInfo.weaponName.IndexOf("Phaser", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            if (station.Weapons != null)
            {
                for (int i = 0; i < station.Weapons.Count; i++)
                {
                    var w = station.Weapons[i];
                    if (w == null) continue;
                    if (w.GetComponent<Type12PhaserController>() != null) return true;
                    if (w.gameObject.name.IndexOf("Phaser", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                    var m = fMount?.GetValue(w) as WeaponMount;
                    if (m != null && m.jsonKey == "Type12_Phaser_internal") return true;
                }
            }
            return false;
        }

        public static bool IsPhotonTorpedoStation(WeaponStation station)
        {
            if (station == null) return false;
            if (station.WeaponInfo != null && !string.IsNullOrEmpty(station.WeaponInfo.weaponName))
            {
                if (station.WeaponInfo.weaponName.IndexOf("Photon Torpedo", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    station.WeaponInfo.weaponName.IndexOf("Torpedo", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            if (station.Weapons != null)
            {
                for (int i = 0; i < station.Weapons.Count; i++)
                {
                    var w = station.Weapons[i];
                    if (w == null) continue;
                    if (w.gameObject.name.IndexOf("Torpedo", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                    var m = fMount?.GetValue(w) as WeaponMount;
                    if (m != null && !string.IsNullOrEmpty(m.jsonKey) && m.jsonKey.StartsWith("Type12_PhotonTorpedo", StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            return false;
        }

        public static bool IsPhaserMount(WeaponMount mount)
        {
            if (mount == null) return false;
            if (mount.jsonKey == "Type12_Phaser_internal") return true;
            if (!string.IsNullOrEmpty(mount.mountName) && mount.mountName.IndexOf("Phaser", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (!string.IsNullOrEmpty(mount.name) && mount.name.IndexOf("Phaser", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (mount.info != null && !string.IsNullOrEmpty(mount.info.weaponName) && mount.info.weaponName.IndexOf("Phaser", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (mount.prefab != null && mount.prefab.name.IndexOf("Phaser", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        public static bool IsPhotonTorpedoMount(WeaponMount mount)
        {
            if (mount == null) return false;
            if (!string.IsNullOrEmpty(mount.jsonKey) && mount.jsonKey.StartsWith("Type12_PhotonTorpedo", StringComparison.OrdinalIgnoreCase)) return true;
            if (!string.IsNullOrEmpty(mount.mountName) && mount.mountName.IndexOf("Photon Torpedo", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (!string.IsNullOrEmpty(mount.name) && (mount.name.IndexOf("PhotonTorpedo", StringComparison.OrdinalIgnoreCase) >= 0 || mount.name.IndexOf("Photon_Torpedo", StringComparison.OrdinalIgnoreCase) >= 0)) return true;
            if (mount.info != null && !string.IsNullOrEmpty(mount.info.weaponName) && (mount.info.weaponName.IndexOf("Photon Torpedo", StringComparison.OrdinalIgnoreCase) >= 0 || mount.info.weaponName.IndexOf("Torpedo", StringComparison.OrdinalIgnoreCase) >= 0)) return true;
            if (mount.prefab != null && (mount.prefab.name.IndexOf("PhotonTorpedo", StringComparison.OrdinalIgnoreCase) >= 0 || mount.prefab.name.IndexOf("Photon_Torpedo", StringComparison.OrdinalIgnoreCase) >= 0)) return true;
            return false;
        }
    }

    [HarmonyPatch(typeof(WeaponStation), "Fire", new Type[] { typeof(Unit), typeof(Unit) })]
    public static class WeaponStationFirePatch
    {
        [HarmonyPrefix]
        public static bool Prefix(WeaponStation __instance, Unit owner, Unit target)
        {
            if (__instance == null || owner == null || Type12ShuttlePlugin.Instance == null) return true;

            // Check if firing unit is an AI aircraft
            if (owner is Aircraft aircraft && aircraft.Player == null)
            {
                if (Type12WeaponStationHelper.IsPhaserStation(__instance))
                {
                    if (Type12ShuttlePlugin.Instance.AIPermittedToUsePhaserConfig != null && !Type12ShuttlePlugin.Instance.AIPermittedToUsePhaserConfig.Value)
                    {
                        return false; // Prevent AI from firing phaser
                    }
                }
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(WeaponStation), "LaunchMount", new Type[] { typeof(Unit), typeof(Unit), typeof(GlobalPosition) })]
    public static class WeaponStationLaunchMountPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(WeaponStation __instance, Unit owner, Unit target, GlobalPosition aimpoint)
        {
            if (__instance == null || owner == null || Type12ShuttlePlugin.Instance == null) return true;

            // Check if firing unit is an AI aircraft
            if (owner is Aircraft aircraft && aircraft.Player == null)
            {
                if (Type12WeaponStationHelper.IsPhotonTorpedoStation(__instance))
                {
                    if (Type12ShuttlePlugin.Instance.AIPermittedToUseTorpedoConfig != null && !Type12ShuttlePlugin.Instance.AIPermittedToUseTorpedoConfig.Value)
                    {
                        return false; // Prevent AI from launching torpedo
                    }
                }
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(WeaponManager), "LoadHardpointSet", new Type[] { typeof(HardpointSet), typeof(WeaponMount) })]
    public static class WeaponManagerLoadHardpointSetPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(WeaponManager __instance, HardpointSet hardpointSet, ref WeaponMount weaponMount)
        {
            if (__instance == null || weaponMount == null || Type12ShuttlePlugin.Instance == null)
                return true;

            var aircraft = __instance.GetComponent<Aircraft>();
            if (aircraft == null) return true;

            // Check if this aircraft is AI-controlled
            if (aircraft.Player == null)
            {
                var plugin = Type12ShuttlePlugin.Instance;
                if (Type12WeaponStationHelper.IsPhaserMount(weaponMount))
                {
                    if (plugin.AIPermittedToUsePhaserConfig != null && !plugin.AIPermittedToUsePhaserConfig.Value)
                    {
                        weaponMount = null;
                        hardpointSet.RemoveMounts();
                        return false; // Skip equipping Phaser on AI hardpoint!
                    }
                }
                else if (Type12WeaponStationHelper.IsPhotonTorpedoMount(weaponMount))
                {
                    if (plugin.AIPermittedToUseTorpedoConfig != null && !plugin.AIPermittedToUseTorpedoConfig.Value)
                    {
                        weaponMount = null;
                        hardpointSet.RemoveMounts();
                        return false; // Skip equipping Photon Torpedo on AI hardpoint!
                    }
                }
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(WeaponChecker), "GetAvailableWeaponsNonAlloc", new Type[] { typeof(Player), typeof(HardpointSet), typeof(Airbase), typeof(FactionHQ), typeof(bool), typeof(List<WeaponMount>) })]
    public static class WeaponCheckerGetAvailableWeaponsPatch
    {
        [HarmonyPostfix]
        public static void Postfix(Player player, List<WeaponMount> outAvailable)
        {
            if (player == null && outAvailable != null && Type12ShuttlePlugin.Instance != null)
            {
                var plugin = Type12ShuttlePlugin.Instance;
                for (int i = outAvailable.Count - 1; i >= 0; i--)
                {
                    var mount = outAvailable[i];
                    if (mount == null) continue;
                    if (Type12WeaponStationHelper.IsPhaserMount(mount) && plugin.AIPermittedToUsePhaserConfig != null && !plugin.AIPermittedToUsePhaserConfig.Value)
                    {
                        outAvailable.RemoveAt(i);
                    }
                    else if (Type12WeaponStationHelper.IsPhotonTorpedoMount(mount) && plugin.AIPermittedToUseTorpedoConfig != null && !plugin.AIPermittedToUseTorpedoConfig.Value)
                    {
                        outAvailable.RemoveAt(i);
                    }
                }
            }
        }
    }

    [HarmonyPatch(typeof(StandardLoadout), "AllowedByHQ", new Type[] { typeof(WeaponManager), typeof(FactionHQ) })]
    public static class StandardLoadoutAllowedByHQPatch
    {
        [HarmonyPostfix]
        public static void Postfix(StandardLoadout __instance, ref bool __result)
        {
            if (!__result || __instance == null || __instance.loadout == null || __instance.loadout.weapons == null || Type12ShuttlePlugin.Instance == null)
                return;

            var plugin = Type12ShuttlePlugin.Instance;
            bool phaserAllowed = plugin.AIPermittedToUsePhaserConfig == null || plugin.AIPermittedToUsePhaserConfig.Value;
            bool torpedoAllowed = plugin.AIPermittedToUseTorpedoConfig == null || plugin.AIPermittedToUseTorpedoConfig.Value;

            if (!phaserAllowed || !torpedoAllowed)
            {
                for (int i = 0; i < __instance.loadout.weapons.Count; i++)
                {
                    var w = __instance.loadout.weapons[i];
                    if (w == null) continue;
                    if (!phaserAllowed && Type12WeaponStationHelper.IsPhaserMount(w))
                    {
                        __result = false;
                        return;
                    }
                    if (!torpedoAllowed && Type12WeaponStationHelper.IsPhotonTorpedoMount(w))
                    {
                        __result = false;
                        return;
                    }
                }
            }
        }
    }

    public static class Type12SpawnHelper
    {
        public static bool IsType12Definition(AircraftDefinition definition)
        {
            if (definition == null) return false;
            if (!string.IsNullOrEmpty(definition.unitName) &&
                (definition.unitName.IndexOf("Type-12", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 definition.unitName.IndexOf("Type12", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 definition.unitName.IndexOf("Shuttle", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return true;
            }
            if (!string.IsNullOrEmpty(definition.name) &&
                (definition.name.IndexOf("Type-12", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 definition.name.IndexOf("Type12", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 definition.name.IndexOf("Shuttle", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return true;
            }
            if (!string.IsNullOrEmpty(definition.jsonKey) &&
                (definition.jsonKey.IndexOf("Type-12", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 definition.jsonKey.IndexOf("Type12", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 definition.jsonKey.IndexOf("Shuttle", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return true;
            }
            if (definition.unitPrefab != null && IsType12Prefab(definition.unitPrefab))
            {
                return true;
            }
            return false;
        }

        public static bool IsType12Prefab(GameObject prefab)
        {
            if (prefab == null) return false;
            string name = prefab.name;
            return name.IndexOf("Type-12", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Type12", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Shuttle", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    [HarmonyPatch(typeof(Airbase), "TrySpawnAircraft", new Type[] {
        typeof(Player),
        typeof(AircraftDefinition),
        typeof(LiveryKey),
        typeof(NuclearOption.SavedMission.Loadout),
        typeof(float)
    })]
    public static class AirbaseTrySpawnAircraftPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(Player player, AircraftDefinition definition, ref Airbase.TrySpawnResult __result)
        {
            if (player == null && definition != null)
            {
                var plugin = Type12ShuttlePlugin.Instance;
                if (plugin != null && plugin.AIPermittedToSpawnShuttleConfig != null && !plugin.AIPermittedToSpawnShuttleConfig.Value)
                {
                    if (Type12SpawnHelper.IsType12Definition(definition))
                    {
                        __result = default(Airbase.TrySpawnResult);
                        return false; // AI commanders and airbases are forbidden from spawning Type-12 Shuttlecraft
                    }
                }
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Spawner), "SpawnAircraft", new Type[] {
        typeof(Player),
        typeof(GameObject),
        typeof(NuclearOption.SavedMission.Loadout),
        typeof(float),
        typeof(LiveryKey),
        typeof(GlobalPosition),
        typeof(Quaternion),
        typeof(Vector3),
        typeof(Hangar),
        typeof(FactionHQ),
        typeof(string),
        typeof(float),
        typeof(float)
    })]
    public static class SpawnerSpawnAircraftPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(Player player, GameObject prefab, ref Aircraft __result)
        {
            if (player == null && prefab != null)
            {
                var plugin = Type12ShuttlePlugin.Instance;
                if (plugin != null && plugin.AIPermittedToSpawnShuttleConfig != null && !plugin.AIPermittedToSpawnShuttleConfig.Value)
                {
                    if (Type12SpawnHelper.IsType12Prefab(prefab))
                    {
                        __result = null;
                        return false; // Block AI spawning of Type-12 Shuttlecraft in Spawner
                    }
                }
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(LoadoutSelector), "CurrentLivery", MethodType.Getter)]
    public static class LoadoutSelectorCurrentLiveryPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(LoadoutSelector __instance, ref LiveryKey __result)
        {
            var options = Traverse.Create(__instance).Field("liveryOptions").GetValue<List<(LiveryKey, string)>>();
            if (options == null || options.Count == 0)
            {
                __result = new LiveryKey(0);
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(LoadoutSelector), "RefreshLiveryOptions", new Type[] { typeof(TMPro.TMP_Dropdown), typeof(List<(LiveryKey, string)>), typeof(AircraftDefinition), typeof(string), typeof(bool), typeof(bool) })]
    public static class LoadoutSelectorRefreshLiveryOptionsPatch
    {
        [HarmonyPostfix]
        public static void Postfix(TMPro.TMP_Dropdown liveryDropdown, List<(LiveryKey, string)> liveryOptions, AircraftDefinition aircraft)
        {
            if (liveryOptions != null && liveryOptions.Count == 0)
            {
                var defaultKey = new LiveryKey(0);
                liveryOptions.Add((defaultKey, "Standard"));
                if (liveryDropdown != null)
                {
                    liveryDropdown.ClearOptions();
                    liveryDropdown.options.Add(new TMPro.TMP_Dropdown.OptionData("Standard"));
                    liveryDropdown.SetValueWithoutNotify(0);
                    liveryDropdown.RefreshShownValue();
                }
            }
        }
    }

    [HarmonyPatch(typeof(UnitPart), "TakeDamage", new Type[] { typeof(float), typeof(float), typeof(float), typeof(float), typeof(float), typeof(PersistentID) })]
    public static class UnitPartTakeDamagePatch
    {
        [HarmonyPrefix]
        public static bool Prefix(UnitPart __instance, ref float pierceDamage, ref float blastDamage, ref float amountAffected, ref float fireDamage, ref float impactDamage, PersistentID dealerID)
        {
            if (__instance == null || __instance.parentUnit == null) return true;

            // If this part is already separated/detached, it is no longer covered by the ship's forcefield
            if (__instance.IsDetached())
                return true;

            // Check if shields are globally enabled
            if (Type12ShuttlePlugin.Instance != null && Type12ShuttlePlugin.Instance.ShieldEnabledConfig != null && !Type12ShuttlePlugin.Instance.ShieldEnabledConfig.Value)
                return true;

            var shield = __instance.parentUnit.GetComponent<Type12ShieldVisuals>() ?? __instance.parentUnit.GetComponentInChildren<Type12ShieldVisuals>();
            if (shield == null || !shield.isActiveAndEnabled || shield.currentShieldHP <= 0f || shield.IsShieldOffline())
                return true;

            // Scale incoming damage by shield category resistance multipliers (Star Trek Online shield mechanics)
            float effectivePierce = pierceDamage * Type12ShieldVisuals.ConfigShieldPierceMultiplier;
            float effectiveBlast = blastDamage * Type12ShieldVisuals.ConfigShieldBlastMultiplier;
            float effectiveEnergy = fireDamage * Type12ShieldVisuals.ConfigShieldEnergyMultiplier;
            float effectiveImpact = impactDamage * Type12ShieldVisuals.ConfigShieldImpactMultiplier;
            float totalIncoming = effectivePierce + effectiveBlast + effectiveEnergy + effectiveImpact;

            if (totalIncoming <= 0.001f)
                return true;

            Vector3 hitPos = __instance.transform != null ? __instance.transform.position : __instance.parentUnit.transform.position;
            float remaining = shield.AbsorbDamage(hitPos, totalIncoming);

            // Transfer kinetic projectile impulse smoothly to aircraft Rigidbody at Center of Mass
            // ONLY apply to hostile projectile impacts (dealerID != None), NEVER to ground, runway, or landing gear contact!
            if (impactDamage > 0.1f && dealerID != PersistentID.None && shield.attachedAircraft != null && shield.attachedAircraft.rb != null && Type12ShieldVisuals.ConfigKineticTransferMultiplier > 0.001f)
            {
                string partName = __instance.gameObject.name.ToLowerInvariant();
                if (!partName.Contains("gear") && !partName.Contains("wheel") && !partName.Contains("sprung") && !partName.Contains("bumpstop"))
                {
                    Vector3 shipCOM = shield.attachedAircraft.rb.worldCenterOfMass;
                    Vector3 diff = hitPos - shipCOM;
                    if (diff.sqrMagnitude > 0.01f)
                    {
                        Vector3 hitDir = diff.normalized;
                        float maxImpulse = shield.attachedAircraft.rb.mass * 5.0f; // Gentle shudder threshold
                        float kineticImpulse = Mathf.Clamp(impactDamage * Type12ShieldVisuals.ConfigKineticTransferMultiplier, 0f, maxImpulse);
                        shield.attachedAircraft.rb.AddForce(-hitDir * kineticImpulse, ForceMode.Impulse);
                    }
                }
            }

            if (remaining <= 0.001f)
            {
                // Fully absorbed by Star Trek deflector shield! Prevent all physical part damage
                return false;
            }

            // Partially absorbed - reduce damage values proportionately
            float ratio = remaining / totalIncoming;
            pierceDamage *= ratio;
            blastDamage *= ratio;
            fireDamage *= ratio;
            impactDamage *= ratio;

            return true;
        }
    }

    [HarmonyPatch(typeof(UnitPart), "TakeShockwave", new Type[] { typeof(Vector3), typeof(float), typeof(float) })]
    public static class UnitPartTakeShockwavePatch
    {
        [HarmonyPrefix]
        public static bool Prefix(UnitPart __instance, Vector3 origin, float overpressure, float blastPower)
        {
            if (__instance == null || __instance.parentUnit == null) return true;

            // If this part is already separated/detached, it is no longer covered by the ship's forcefield
            if (__instance.IsDetached())
                return true;

            // Check if shields are globally enabled
            if (Type12ShuttlePlugin.Instance != null && Type12ShuttlePlugin.Instance.ShieldEnabledConfig != null && !Type12ShuttlePlugin.Instance.ShieldEnabledConfig.Value)
                return true;

            var shield = __instance.parentUnit.GetComponent<Type12ShieldVisuals>() ?? __instance.parentUnit.GetComponentInChildren<Type12ShieldVisuals>();
            if (shield == null || !shield.isActiveAndEnabled || shield.currentShieldHP <= 0f || shield.IsShieldOffline())
                return true;

            // Scale incoming shockwave overpressure by shield shockwave resistance multiplier
            float effectiveOverpressure = overpressure * Type12ShieldVisuals.ConfigShieldShockwaveMultiplier;

            // Route shockwave to shield for uniform whole-body dispersal and damage absorption
            shield.AbsorbShockwave(origin, effectiveOverpressure, blastPower);

            // Block vanilla part-level shockwave force that rips wings and control surfaces off!
            return false;
        }
    }

    [HarmonyPatch(typeof(Pilot), "TakeGForceDamage")]
    public static class PilotTakeGForceDamagePatch
    {
        [HarmonyPrefix]
        public static bool Prefix(Pilot __instance)
        {
            if (__instance == null || __instance.aircraft == null) return true;

            if (Type12ShuttlePlugin.Instance != null && Type12ShuttlePlugin.Instance.ShieldEnabledConfig != null && !Type12ShuttlePlugin.Instance.ShieldEnabledConfig.Value)
                return true;

            var shield = __instance.aircraft.GetComponent<Type12ShieldVisuals>() ?? __instance.aircraft.GetComponentInChildren<Type12ShieldVisuals>();
            if (shield == null || !shield.isActiveAndEnabled || shield.currentShieldHP <= 0f || shield.IsShieldOffline())
                return true;

            // Starfleet Inertial Dampening Field (IDF) neutralizes lethal G-forces completely
            return false;
        }
    }

    [HarmonyPatch(typeof(Pilot), "TakeDamage", new Type[] { typeof(float), typeof(float), typeof(float), typeof(float), typeof(float), typeof(PersistentID) })]
    public static class PilotTakeDamagePatch
    {
        [HarmonyPrefix]
        public static bool Prefix(Pilot __instance, ref float pierceDamage, ref float blastDamage, ref float amountAffected, ref float fireDamage, ref float impactDamage, PersistentID dealerID)
        {
            if (__instance == null || __instance.aircraft == null) return true;

            if (Type12ShuttlePlugin.Instance != null && Type12ShuttlePlugin.Instance.ShieldEnabledConfig != null && !Type12ShuttlePlugin.Instance.ShieldEnabledConfig.Value)
                return true;

            var shield = __instance.aircraft.GetComponent<Type12ShieldVisuals>() ?? __instance.aircraft.GetComponentInChildren<Type12ShieldVisuals>();
            if (shield == null || !shield.isActiveAndEnabled || shield.currentShieldHP <= 0f || shield.IsShieldOffline())
                return true;

            // Pilot inside the cockpit is shielded by the ship's deflector envelope
            float totalIncoming = pierceDamage + blastDamage + fireDamage + impactDamage;
            if (totalIncoming > 0.001f)
            {
                shield.AbsorbDamage(__instance.transform.position, totalIncoming);
            }
            return false; // Pilot takes 0 physical damage
        }
    }

    [HarmonyPatch(typeof(Pilot), "ApplyDamage", new Type[] { typeof(float), typeof(float), typeof(float), typeof(float) })]
    public static class PilotApplyDamagePatch
    {
        [HarmonyPrefix]
        public static bool Prefix(Pilot __instance)
        {
            if (__instance == null || __instance.aircraft == null) return true;

            if (Type12ShuttlePlugin.Instance != null && Type12ShuttlePlugin.Instance.ShieldEnabledConfig != null && !Type12ShuttlePlugin.Instance.ShieldEnabledConfig.Value)
                return true;

            var shield = __instance.aircraft.GetComponent<Type12ShieldVisuals>() ?? __instance.aircraft.GetComponentInChildren<Type12ShieldVisuals>();
            if (shield == null || !shield.isActiveAndEnabled || shield.currentShieldHP <= 0f || shield.IsShieldOffline())
                return true;

            // Block direct damage application to the pilot while shields are online
            return false;
        }
    }
}


