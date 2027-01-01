using System.Collections.Generic;
using UnityEngine;

namespace DerbyOfTheDamned
{
    public enum TeamId
    {
        Ghastly = 0,
        Cryptids = 1
    }

    public enum SkaterRole
    {
        Jammer = 0,
        Pivot = 1,
        Blocker = 2
    }

    public enum PlayType
    {
        None = 0,
        Wall = 1,
        Whip = 2,
        Waterfall = 3
    }

    public enum JamState
    {
        PreJam = 0,
        Jam = 1,
        RoundOver = 2
    }

    public enum JamEndReason
    {
        None = 0,
        CalledOff = 1,
        TimeExpired = 2
    }

    /// <summary>Pass 9: AI difficulty. Easy is the default and blocks softer.</summary>
    public enum DerbyDifficulty
    {
        Easy = 0,
        Normal = 1
    }

    public enum DirtyMove
    {
        None = 0,
        Elbow = 1,
        Trip = 2,
        BruteCharge = 3
    }

    public enum MonsterPower
    {
        None = 0,
        Leap = 1,
        Shove = 2,
        Dust = 3,
        MistDash = 4,
        StickyWrap = 5,
        SlimeTrail = 6,
        ShoulderCharge = 7,
        WingFlick = 8
    }

    public enum InjuryAction
    {
        SubBench = 0,
        PlayDown = 1
    }

    /// <summary>One frame of control for a skater. The player or the AI fills this in.</summary>
    public struct SkaterInput
    {
        public float Throttle;      // +1 accelerate, -1 brake (or reverse when AllowReverse is true)
        public float Steer;         // +1 clockwise / right, -1 counter-clockwise / left
        public bool BlockPressed;   // edge-triggered
        public bool DashPressed;    // edge-triggered
        public bool AllowReverse;   // only the Waterfall play sets this
        public DirtyMove Dirty;     // AI asks for a dirty move (Pass 5)
        public bool PowerPressed;   // edge-triggered monster power (Pass 5)
        public float CruiseSpeed;   // Pass 9: minimum pace the skater holds (0 = off). Blockers use this.

        // Direct (player) control: move along a flat world direction, camera-relative.
        public bool DirectMove;
        public Vector3 MoveDirection; // flat world vector, Y ignored
    }

    /// <summary>
    /// All tunable numbers for the playable slice.
    /// Track scale is WFTDA flat track in feet: 1 world unit = 1 foot.
    /// </summary>
    public static class DerbyConstants
    {
        // Jam flow
        public const float JamSeconds = 120f;
        public const float PreJamSeconds = 2.5f;
        public const float BannerSeconds = 1.35f;

        // Rink: centerline oval with two straights and two half-circle ends, in feet.
        // Pass 10: the whole rink is scaled up together by RinkScale. Keep every rink
        // dimension, line, rail, officials lane, pit depth and camera framing in the same
        // proportion. Skaters stay the same size, so the skating lane reads wider.
        public const float RinkScale = 1.35f;
        // WFTDA base proportions before the Pass 10 scale: 35 ft straights, 12.5 ft inside
        // arc radius, 32.5 ft outside arc radius (Pass 6), 20 ft lane, 10 ft officials lane.
        public const float TrackHalfStraight = 17.5f * RinkScale;   // half of the straight (23.625 ft)
        public const float InnerArcRadius = 12.5f * RinkScale;      // 16.875 ft
        public const float OuterArcRadius = 32.5f * RinkScale;      // 43.875 ft
        public const float TrackRadius = (InnerArcRadius + OuterArcRadius) * 0.5f; // 30.375 ft
        public const float TrackWidth = OuterArcRadius - InnerArcRadius;           // 27 ft
        public const float TrackHalfWidth = TrackWidth * 0.5f;                    // 13.5 ft
        public const float OfficialsLane = 10f * RinkScale;                        // 13.5 ft
        public const float TrackEdgeMargin = 1.0f * RinkScale;                     // 1.35 ft
        public const float JammerLineBehindPivot = 30f * RinkScale;               // 40.5 ft
        public const float RinkLipHeight = 2.5f * RinkScale;                       // 3.375 ft
        public const float FloorWidth = 240f * RinkScale;                          // 324 ft
        public const float FloorDepth = 180f * RinkScale;                          // 243 ft
        // Pass 10: visible penalty boxes in the pit, one per team, scaled with the rink.
        public const float PenaltyBoxLength = 9f * RinkScale;                      // 12.15 ft
        public const float PenaltyBoxWidth = 5.5f * RinkScale;                     // 7.425 ft
        public const float PenaltyBoxCenterX = 8f * RinkScale;                     // 10.8 ft from centre

        // Skaters
        public const float SkaterRadius = 0.8f;
        public const float SkaterMinSeparation = 1.6f;
        public const float GroundY = 0.08f;
        // Pass 4 (Blitz pace): slightly faster overall skate speeds than Pass 3.
        public const float MaxSpeedJammer = 19.2f;   // ft/s (was 17.8)
        public const float MaxSpeedBlocker = 13.0f;  // ft/s (was 12.1)
        public const float Acceleration = 23.1f;
        public const float BrakeDeceleration = 33f;
        public const float CoastDeceleration = 3.1f;
        public const float SteerRateDegrees = 175f;
        public const float ImpulseDecay = 4.5f;
        public const float MaxImpulseSpeed = 22.0f;

        // Player direct-move feel (WASD, camera-relative). Smoother than the AI steer model:
        // softer acceleration, a smooth turn rate, and a lane-edge assist so pushing
        // across the oval glides along the line instead of stalling on it.
        // Pass 9: snappier player controls. Quicker start-up, quicker turns, and a faster
        // turn rate at low speed. Top speeds stay the same.
        public const float PlayerTurnRateDegrees = 560f;
        public const float PlayerLowSpeedTurnRateDegrees = 760f;
        // Pass 10: pumping is the only way to gain speed. Each tap pushes the skater right
        // away, up to the normal top speed cap. Without pumping she glides to a stop.
        public const float PumpPushPerTap = 3.0f;        // ft/s added per Space pump tap
        public const float PlayerPumpDrag = 3.2f;        // ft/s^2 speed loss while steering and gliding
        public const float PlayerCoastDeceleration = 4.2f; // ft/s^2 speed loss with no direction held
        public const float LaneAssistBand = 1.8f * RinkScale;
        public const float BurstAcceleration = 70f;

        // Juke dash
        public const float DashSpeedBoost = 9.2f;
        public const float DashMaxMultiplier = 1.32f;
        public const float DashDuration = 0.35f;
        public const float DashImpulse = 4.8f;
        public const float DashCooldown = 1.6f;

        // Blocking
        public const float BlockRange = 2.3f;
        public const float BlockCooldown = 0.65f;
        // Pass 9: softer blocks. A block slows and redirects the jammer instead of gluing her.
        public const float BlockImpulseJammer = 8.4f;
        public const float BlockImpulseOther = 7.5f;
        public const float BlockSlowJammer = 0.70f;
        public const float BlockSlowOther = 0.82f;
        // Pass 9: hard block lockout so two clumps do not lock together forever.
        public const float BlockContactCooldown = 1.1f;   // blocker cannot hard block again for this long
        public const float BlockGraceSeconds = 0.8f;      // blocked jammer cannot be hard blocked again yet

        // Pack / engagement zone (simplified), scaled with the rink.
        public const float PackClusterRadius = 13.2f * RinkScale;
        public const float PackHalfLength = 14.3f * RinkScale;

        // Pass 9: real jam flow. Blockers never park: they hold a cruising pace in the pack and
        // only slow or angle in to block when the opposing jammer is close.
        public const float BlockerCruiseSpeed = 9.0f;        // ft/s minimum pace in the pack
        public const float BlockerEngageMinSpeed = 5.5f;     // ft/s minimum pace while angling in to block
        public const float BlockerEngageRangeEasy = 8.5f;    // ft/s along the track where a blocker reacts (Easy)
        public const float BlockerEngageRangeNormal = 13.0f;
        public const float JammerPushThroughMargin = 2.5f;   // ft/s faster than a blocker to drive past her
        public const float TurnTurboMinSpeed = 13.0f;        // ft/s needed to earn the turbo off a turn
        public const float TurnTurboKick = 3.2f;             // ft/s kick on turn exit
        public const float TurnTurboMultiplier = 1.12f;
        public const float TurnTurboSeconds = 0.5f;
        public const float TurnTurboCooldown = 3.5f;
        // Easy AI (default): blockers block less often, from closer, and softer.
        public const float AiBlockChanceEasy = 0.40f;
        public const float AiBlockChanceNormal = 0.85f;
        public const float AiBlockPowerEasy = 0.55f;
        public const float AiBlockPowerNormal = 1.0f;
        public const float AiBlockRangeScaleEasy = 0.85f;
        public const float AiBlockRangeScaleNormal = 1.0f;
        public const DerbyDifficulty DefaultDifficulty = DerbyDifficulty.Easy;

        // Plays
        public const float PlayCooldown = 5.0f;

        public const float WallDuration = 5.5f;
        public const float WallLead = 4.8f * RinkScale;
        public const float WallLaneHalfSeparation = 1.4f * RinkScale;
        public const float WallLaneCenterLimit = 3.5f * RinkScale;
        public const float WallBreakDistance = 7.0f * RinkScale;
        public const float WallSpringIdeal = 2.7f * RinkScale;
        public const float WallSpringStrength = 3.0f;

        public const float WhipFlashSeconds = 0.9f;
        public const float WhipSpeedBoost = 10.5f;
        public const float WhipMaxMultiplier = 1.45f;
        public const float WhipBoostSeconds = 1.1f;
        public const float WhipImpulse = 3.0f;

        public const float WaterfallDuration = 3.0f;
        public const float WaterfallFlashSeconds = 0.55f;
        public const float WaterfallContactRange = 3.2f;
        public const float WaterfallBackSpeed = 6.8f;
        public const float WaterfallImpulse = 13.2f;
        public const float WaterfallSlowFactor = 0.42f;

        // Button-mash sprint: tap Space repeatedly to fill the stamina bar. A full bar
        // starts a short sprint, the bar drains, then the sprint cools down.
        public const float SprintPumpPerTap = 0.11f;
        public const float SprintPumpDecayPerSecond = 0.5f;
        public const float SprintPumpWindow = 0.6f;
        public const float SprintDuration = 1.25f;
        public const float SprintMaxMultiplier = 1.42f;
        public const float SprintBurst = 5.5f;
        public const float SprintCooldown = 1.6f;

        // Rosters, bench and substitution (Pass 4). Each team has 6 skaters:
        // 5 on the rink (jammer, pivot, 3 blockers) and 1 on the bench.
        public const int TeamSkaterCount = 6;
        public const int RinkSkaterCount = 5;
        public const int BenchSlot = 5;
        public const float SubChangeoverSeconds = 1.0f;
        public const float GassedSeconds = 4.0f;
        public const float AiSubCheckSeconds = 0.8f;

        // Referee: skates in the officials lane outside the boundary and watches a cone.
        public const float RefLateral = TrackHalfWidth + OfficialsLane * 0.5f; // 20.25 ft
        public const float RefSpeed = 16f * RinkScale;
        public const float RefHalfAngleDegrees = 15f;   // 30 degree cone
        public const float RefVisionRange = 30f * RinkScale;        // 40.5 ft ahead
        public const float RefLookAheadS = 9f * RinkScale;          // aim point ahead on the track

        // Dirty moves and fouls (Pass 4).
        // Pass 6: longer reach and a wider hit arc so dirty moves clearly land.
        public const float ElbowRange = 4.8f;
        public const float ElbowImpulse = 14.0f;
        public const float ElbowStumbleSeconds = 0.9f;
        public const float ElbowSlowFactor = 0.4f;
        public const float ElbowCooldown = 1.1f;
        public const float TripRange = 4.6f;
        public const float TripImpulse = 10.0f;
        public const float DirtyHitConeDot = -0.25f;
        public const float DirtyHitFlashSeconds = 0.3f;
        public const float TripKnockdownSeconds = 1.5f;
        public const float TripCooldown = 1.4f;
        public const float PenaltySeconds = 15f;

        // Wall slam (Pass 4). The oval boundary is a solid padded wall.
        public const float WallImpactMinSpeed = 7.5f;
        public const float WallImpactMaxSpeed = 18f;
        public const float WallStunMin = 0.5f;
        public const float WallStunMax = 2.8f;      // Pass 5: hard rail hits take a skater out for 2 to 3 s
        public const float WallKnockbackMin = 3.5f;
        public const float WallKnockbackMax = 10.0f;
        public const float WallShakeMin = 0.12f;
        public const float WallShakeMax = 0.62f;
        public const float WallHitCooldown = 0.4f;

        // Pass 5: rail slam, out of bounds, monster powers, arm break.
        public const float RailCrunchMinSpeed = 11f;
        public const float InfieldDepth = 10f * RinkScale;
        public const float InfieldSpeedFactor = 0.55f;
        public const float OutOfBoundsBehind = 0.5f * RinkScale;
        public const float InfieldReEnterTargetBehind = 1.6f * RinkScale;
        public const float AiChaseRangeBehind = 16f * RinkScale;
        public const float AiChaseRangeAhead = 18f * RinkScale;
        public const float ShoveOutLateralThreshold = -6f * RinkScale;
        public const float ArmBreakElbowChance = 0.22f;
        public const float ArmBreakChargeChance = 0.35f;

        // Monster powers: one small power per monster, key Q, on a cooldown.
        public const float PowerLeapSpeedBoost = 9f;
        public const float PowerLeapImpulse = 6f;
        public const float PowerLeapMaxMultiplier = 1.35f;
        public const float PowerLeapSeconds = 0.45f;
        public const float PowerMistSpeedBoost = 6f;
        public const float PowerMistImpulse = 10f;
        public const float PowerMistMaxMultiplier = 1.28f;
        public const float PowerMistSeconds = 0.3f;
        public const float PowerShoveRange = 4.2f;
        public const float PowerShoveImpulse = 17f;
        public const float PowerShoveSlowFactor = 0.4f;
        public const float PowerDustRange = 5.5f;
        public const float PowerDustStumbleSeconds = 0.9f;
        public const float PowerStickyRange = 4.0f;
        public const float PowerStickyHoldSeconds = 1.4f;
        public const float PowerSlimeRadius = 3.6f;
        public const float PowerSlimeSeconds = 4.5f;
        public const float PowerChargeRange = 4.5f;
        public const float PowerChargeImpulse = 16f;
        public const float PowerWingRange = 4.6f;
        public const float PowerWingImpulse = 11f;

        // Roster art sheet: 64 px cells, 8 directions across, 10 character rows down.
        public const float SpriteCellFeet = 4.8f;
        public const int RosterCellPixels = 64;
        public const int RosterColumns = 8;
        public const int RosterRows = 10;

        // AI
        public const float InputBufferSeconds = 0.15f;   // Pass 9: short grace buffer so an early press still fires
        public const float AiPlayThinkInterval = 0.45f;
        public const float AutoSwitchMinDistance = 18.7f * RinkScale;
        public const float AutoSwitchAdvantage = 8.8f * RinkScale;
        public const float AutoSwitchDelay = 0.8f;
        public const float ManualSwitchGrace = 4.0f;

        // Camera: true isometric angle, orthographic.
        public const float CameraYawDegrees = 45f;
        public const float CameraPitchDegrees = 26f;
        public const float CameraOrbitSensitivity = 4f;
        public const float CameraOrbitDeadZone = 0.03f;
        // Pass 9: the camera sits behind the controlled skater's facing and swings with it.
        // Mouse look is a temporary orbit that eases back behind the skater.
        public const float CameraFollowRateDegrees = 200f;       // deg/s swing toward the skater's facing
        public const float CameraOrbitReturnDelay = 0.35f;       // s after the last look input before easing back
        public const float CameraOrbitReturnRateDegrees = 160f;   // deg/s ease back behind the skater

        // Pass 6: pump momentum glide (Pass 10: the pump push is the speed gain).
        public const float SprintMomentumPerTap = 0.09f;
        public const float SprintMomentumDecayPerSecond = 0.45f;
        public const float SprintGlideSeconds = 0.7f;
        public const float SprintGlideMaxMultiplier = 1.14f;
        public const float SprintGlideAcceleration = 12f;
        public const float SprintGlideMinMomentum = 0.08f;
        // Pass 7: camera is about 22% closer so the skaters read big on screen.
        // Pass 10: camera framing scales with the rink.
        public const float CameraDistance = 234f * RinkScale;
        public const float CameraZoom = 0.78f;
        public const float CameraFitPadding = 3f * RinkScale;

        // Tutorial
        public const string TutorialSeenKey = "DerbyTutorialSeen";
        public const int TutorialStepCount = 6;

        // Pass 7 team colours: Ghastly purple/green, Cryptids blue/white.
        public static readonly Color GhastlyColor = new Color(0.57f, 0.32f, 1.0f, 1f);
        public static readonly Color GhastlyAccentColor = new Color(0.42f, 0.95f, 0.52f, 1f);
        public static readonly Color CryptidsColor = new Color(0.20f, 0.58f, 1.0f, 1f);
        public static readonly Color CryptidsAccentColor = new Color(0.94f, 0.97f, 1.0f, 1f);
        public static readonly Color JammerMarkerColor = new Color(1.0f, 0.83f, 0.22f, 1f);
        public static readonly Color PivotMarkerColor = new Color(0.96f, 0.97f, 1.0f, 1f);
        public static readonly Color SelectionColor = new Color(1.0f, 0.96f, 0.35f, 1f);

        public static Color TeamColor(TeamId team)
        {
            return team == TeamId.Ghastly ? GhastlyColor : CryptidsColor;
        }

        public static Color TeamAccentColor(TeamId team)
        {
            return team == TeamId.Ghastly ? GhastlyAccentColor : CryptidsAccentColor;
        }

        public static string TeamName(TeamId team)
        {
            return team == TeamId.Ghastly ? "Ghastly Monsters" : "The Cryptids";
        }

        public static string RoleName(SkaterRole role)
        {
            if (role == SkaterRole.Jammer) return "JAMMER";
            if (role == SkaterRole.Pivot) return "PIVOT";
            return "BLOCKER";
        }

        public static string PlayName(PlayType play)
        {
            if (play == PlayType.Wall) return "WALL";
            if (play == PlayType.Whip) return "WHIP";
            if (play == PlayType.Waterfall) return "WATERFALL";
            return "NONE";
        }
    }

    /// <summary>Camera-relative movement math. Screen up and screen right, flattened on the rink.</summary>
    public static class DerbyControls
    {
        /// <summary>
        /// Flat unit vector that moves a skater toward the top of the screen for this camera
        /// rotation. This is the camera's up axis projected on the ground, NOT camera forward.
        /// </summary>
        public static Vector3 ScreenUpFlat(Quaternion cameraRotation)
        {
            Vector3 up = Vector3.ProjectOnPlane(cameraRotation * Vector3.up, Vector3.up);
            return up.sqrMagnitude > 0.000001f ? up.normalized : Vector3.forward;
        }

        /// <summary>Flat unit vector that moves a skater toward the right of the screen.</summary>
        public static Vector3 ScreenRightFlat(Quaternion cameraRotation)
        {
            Vector3 right = Vector3.ProjectOnPlane(cameraRotation * Vector3.right, Vector3.up);
            return right.sqrMagnitude > 0.000001f ? right.normalized : Vector3.right;
        }

        /// <summary>
        /// Flat world move direction for screen input. horizontal: +1 = right key,
        /// vertical: +1 = up key. Returns Vector3.zero when there is no input.
        /// </summary>
        public static Vector3 CameraRelativeDirection(Quaternion cameraRotation, float horizontal, float vertical)
        {
            Vector3 direction =
                ScreenRightFlat(cameraRotation) * Mathf.Clamp(horizontal, -1f, 1f) +
                ScreenUpFlat(cameraRotation) * Mathf.Clamp(vertical, -1f, 1f);
            direction.y = 0f;
            return direction.sqrMagnitude > 0.000001f ? direction.normalized : Vector3.zero;
        }

        /// <summary>Turn a heading toward a target heading at a fixed rate (degrees per second).</summary>
        public static float TurnHeading(float currentDeg, float targetDeg, float turnRateDegPerSec, float dt)
        {
            float turn = Mathf.MoveTowardsAngle(currentDeg, targetDeg, Mathf.Max(0f, turnRateDegPerSec) * dt);
            return Mathf.Repeat(turn + 180f, 360f) - 180f;
        }

        /// <summary>
        /// Lane-edge assist. When the skater is at the lane edge and the desired direction
        /// pushes outward, blend the direction along the lane tangent with a small inward
        /// nudge, so the skater glides along the line instead of stalling against it.
        /// </summary>
        public static Vector3 LaneAssistDirection(Vector3 desired, Vector3 tangent, Vector3 outward, bool pushingOut)
        {
            if (!pushingOut) return desired;
            float along = Mathf.Max(0f, Vector3.Dot(desired, tangent));
            Vector3 result = tangent * Mathf.Max(along, 0.4f) - outward * 0.3f;
            result.y = 0f;
            return result.sqrMagnitude > 0.000001f ? result.normalized : tangent;
        }
    }

    /// <summary>Pure speed math for bursts (Whip, sprint). Shared with the slice checks.</summary>
    public static class DerbyBoost
    {
        /// <summary>Top speed a Whip burst pulls the jammer toward.</summary>
        public static float WhipTargetSpeed(float baseMaxSpeed)
        {
            return baseMaxSpeed * DerbyConstants.WhipMaxMultiplier;
        }

        /// <summary>Immediate speed after a burst: current speed plus the kick, capped at the boosted top speed.</summary>
        public static float BurstSpeed(float currentSpeed, float baseMaxSpeed, float immediateBoost, float maxMultiplier)
        {
            float cap = baseMaxSpeed * Mathf.Max(1f, maxMultiplier);
            return Mathf.Min(cap, Mathf.Max(0f, currentSpeed) + immediateBoost);
        }

        /// <summary>During a burst, pull the speed toward the boosted target quickly.</summary>
        public static float AdvanceBurstSpeed(float currentSpeed, float targetSpeed, float dt)
        {
            return Mathf.MoveTowards(currentSpeed, targetSpeed, DerbyConstants.BurstAcceleration * dt);
        }

        /// <summary>After a burst ends, ease the speed back to the normal top speed.</summary>
        public static float EaseAfterBurst(float currentSpeed, float normalMaxSpeed, float dt)
        {
            if (currentSpeed <= normalMaxSpeed) return currentSpeed;
            return Mathf.MoveTowards(currentSpeed, normalMaxSpeed, DerbyConstants.BrakeDeceleration * 0.55f * dt);
        }
    }

    /// <summary>
    /// Button-mash sprint state. Taps fill the bar, a full bar starts a short sprint,
    /// the bar drains during the sprint, then the sprint cools down.
    /// </summary>
    public sealed class DerbySprint
    {
        public float Charge;        // 0..1 stamina bar
        public float BoostLeft;     // seconds of sprint left
        public float CooldownLeft;  // seconds until taps count again
        public float SinceTap;      // seconds since the last accepted tap
        public bool LastPumpAccepted;
        public float Momentum;      // 0..1 pump momentum (Pass 6)
        public float GlideLeft;     // seconds of momentum glide left
        public float GlideStrength; // 0..1 strength of the current glide

        public bool IsBoosting { get { return BoostLeft > 0f; } }
        public bool IsCoolingDown { get { return CooldownLeft > 0f; } }
        public bool IsFull { get { return Charge >= 0.999f; } }
        public bool IsGliding { get { return GlideLeft > 0f; } }
        public float GlideFactor
        {
            get { return 1f + (DerbyConstants.SprintGlideMaxMultiplier - 1f) * Mathf.Clamp01(GlideStrength); }
        }

        public void Reset()
        {
            Charge = 0f;
            BoostLeft = 0f;
            CooldownLeft = 0f;
            SinceTap = 0f;
            Momentum = 0f;
            GlideLeft = 0f;
            GlideStrength = 0f;
            LastPumpAccepted = false;
        }

        /// <summary>Register one tap. Returns true on the tap that fills the bar and starts a sprint.</summary>
        public bool Pump()
        {
            LastPumpAccepted = false;
            if (IsBoosting || IsCoolingDown) return false;
            LastPumpAccepted = true;
            Charge = Mathf.Min(1f, Charge + DerbyConstants.SprintPumpPerTap);
            Momentum = Mathf.Min(1f, Momentum + DerbyConstants.SprintMomentumPerTap);
            GlideLeft = 0f;
            GlideStrength = 0f;
            SinceTap = 0f;
            if (Charge >= 1f)
            {
                BoostLeft = DerbyConstants.SprintDuration;
                // The full bar turns into the sprint; the leftover pump is spent.
                Momentum = 0f;
                return true;
            }
            return false;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;

            if (BoostLeft > 0f)
            {
                BoostLeft = Mathf.Max(0f, BoostLeft - dt);
                Charge = Mathf.Clamp01(BoostLeft / DerbyConstants.SprintDuration);
                if (BoostLeft <= 0f)
                {
                    Charge = 0f;
                    CooldownLeft = DerbyConstants.SprintCooldown;
                }
                return;
            }

            if (CooldownLeft > 0f)
            {
                CooldownLeft = Mathf.Max(0f, CooldownLeft - dt);
                return;
            }

            if (GlideLeft > 0f)
            {
                GlideLeft = Mathf.Max(0f, GlideLeft - dt);
                if (GlideLeft <= 0f) GlideStrength = 0f;
            }

            if (Charge > 0f || Momentum > 0f)
            {
                SinceTap += dt;
                if (SinceTap > DerbyConstants.SprintPumpWindow)
                {
                    if (Charge > 0f)
                    {
                        Charge = Mathf.Max(0f, Charge - DerbyConstants.SprintPumpDecayPerSecond * dt);
                    }
                    if (Momentum > 0f)
                    {
                        if (GlideLeft <= 0f && Momentum >= DerbyConstants.SprintGlideMinMomentum)
                        {
                            // Tapping stopped: momentum carries into a short glide.
                            GlideLeft = DerbyConstants.SprintGlideSeconds * Mathf.Clamp01(Momentum);
                            GlideStrength = Mathf.Clamp01(Momentum);
                            Momentum = 0f;
                        }
                        else if (GlideLeft <= 0f)
                        {
                            Momentum = Mathf.Max(0f, Momentum - DerbyConstants.SprintMomentumDecayPerSecond * dt);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Substitution state for one team: a request starts a short changeover, then the
    /// bench skater comes in for the chosen rink slot. Pure state, shared with the checks.
    /// </summary>
    public sealed class DerbySub
    {
        public bool InProgress;
        public float ChangeoverLeft;
        public int OutSlot = -1;   // rink slot 0..4 that is replaced
        public int InSlot = DerbyConstants.BenchSlot;

        public bool Request(int outSlot, int inSlot)
        {
            if (InProgress) return false;
            return Force(outSlot, inSlot);
        }

        /// <summary>Pass 5: a forced sub (injured skater) replaces any sub already in progress.</summary>
        public bool Force(int outSlot, int inSlot)
        {
            if (outSlot < 0 || outSlot >= DerbyConstants.RinkSkaterCount) return false;
            if (inSlot != DerbyConstants.BenchSlot) return false;
            InProgress = true;
            ChangeoverLeft = DerbyConstants.SubChangeoverSeconds;
            OutSlot = outSlot;
            InSlot = inSlot;
            return true;
        }

        /// <summary>Advance the changeover. Returns true on the frame it completes.</summary>
        public bool Tick(float dt)
        {
            if (!InProgress || dt <= 0f) return false;
            ChangeoverLeft = Mathf.Max(0f, ChangeoverLeft - dt);
            if (ChangeoverLeft <= 0f)
            {
                InProgress = false;
                return true;
            }
            return false;
        }

        public void Reset()
        {
            InProgress = false;
            ChangeoverLeft = 0f;
            OutSlot = -1;
            InSlot = DerbyConstants.BenchSlot;
        }
    }

    /// <summary>Referee vision cone math. Shared with the slice checks.</summary>
    public static class DerbyRef
    {
        /// <summary>True when the target is inside the ref's flat vision cone (angle and range).</summary>
        public static bool IsInCone(Vector3 refPosition, Vector3 refForward, Vector3 targetPosition, float halfAngleDegrees, float range)
        {
            Vector3 to = targetPosition - refPosition;
            to.y = 0f;
            float distanceSq = to.sqrMagnitude;
            if (distanceSq > range * range) return false;

            Vector3 forward = refForward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.000001f) return false;
            forward.Normalize();

            if (distanceSq < 0.0001f) return true;
            float cosine = Vector3.Dot(to.normalized, forward);
            return cosine >= Mathf.Cos(Mathf.Clamp(halfAngleDegrees, 0f, 180f) * Mathf.Deg2Rad);
        }
    }

    /// <summary>Foul rule: the referee calls it only when he sees the target at the hit.</summary>
    public static class DerbyFouls
    {
        public static bool RefSees(Vector3 targetPosition, Vector3 refPosition, Vector3 refForward)
        {
            return DerbyRef.IsInCone(
                refPosition,
                refForward,
                targetPosition,
                DerbyConstants.RefHalfAngleDegrees,
                DerbyConstants.RefVisionRange);
        }
    }

    /// <summary>Penalty box: 15 seconds of the jam per foul, plus the foul count per team.</summary>
    public sealed class DerbyPenaltyBox
    {
        private readonly float[] _timers = new float[2 * DerbyConstants.TeamSkaterCount];
        private readonly int[] _fouls = new int[2];

        private static int Index(TeamId team, int slot)
        {
            return (int)team * DerbyConstants.TeamSkaterCount + slot;
        }

        public void Send(TeamId team, int slot)
        {
            _timers[Index(team, slot)] = DerbyConstants.PenaltySeconds;
            _fouls[(int)team]++;
        }

        public bool IsInBox(TeamId team, int slot)
        {
            return _timers[Index(team, slot)] > 0f;
        }

        public float PenaltyLeft(TeamId team, int slot)
        {
            return _timers[Index(team, slot)];
        }

        public int Fouls(TeamId team)
        {
            return _fouls[(int)team];
        }

        /// <summary>Run one jam clock step for one skater. Returns true when the penalty ends now.</summary>
        public bool TickOne(TeamId team, int slot, float dt)
        {
            int index = Index(team, slot);
            if (_timers[index] <= 0f) return false;
            _timers[index] = Mathf.Max(0f, _timers[index] - dt);
            return _timers[index] <= 0f;
        }

        public void Reset()
        {
            for (int i = 0; i < _timers.Length; i++) _timers[i] = 0f;
            _fouls[0] = 0;
            _fouls[1] = 0;
        }
    }

    /// <summary>Wall collision math: hard boundary clamp and impact stun scaling.</summary>
    public static class DerbyWall
    {
        public static float Limit
        {
            get { return DerbyConstants.TrackHalfWidth - DerbyConstants.TrackEdgeMargin; }
        }

        public static float ClampLateral(float lateral)
        {
            float limit = Limit;
            return Mathf.Clamp(lateral, -limit, limit);
        }

        private static float ImpactT(float impactSpeed)
        {
            return Mathf.Clamp01(
                (impactSpeed - DerbyConstants.WallImpactMinSpeed) /
                (DerbyConstants.WallImpactMaxSpeed - DerbyConstants.WallImpactMinSpeed));
        }

        /// <summary>Stun in seconds for a wall impact. Zero below the minimum speed; 0.5 to 1.0 for hard hits.</summary>
        public static float WallStun(float impactSpeed)
        {
            if (impactSpeed <= DerbyConstants.WallImpactMinSpeed) return 0f;
            return Mathf.Lerp(DerbyConstants.WallStunMin, DerbyConstants.WallStunMax, ImpactT(impactSpeed));
        }

        /// <summary>Inward knockback impulse for a wall impact.</summary>
        public static float WallKnockback(float impactSpeed)
        {
            if (impactSpeed <= DerbyConstants.WallImpactMinSpeed) return 0f;
            return Mathf.Lerp(DerbyConstants.WallKnockbackMin, DerbyConstants.WallKnockbackMax, ImpactT(impactSpeed));
        }

        /// <summary>Camera shake amount for a wall impact.</summary>
        public static float ShakeAmount(float impactSpeed)
        {
            if (impactSpeed <= DerbyConstants.WallImpactMinSpeed) return 0f;
            return Mathf.Lerp(DerbyConstants.WallShakeMin, DerbyConstants.WallShakeMax, ImpactT(impactSpeed));
        }

        /// <summary>Pass 5: true when the wall hit is hard enough for the CRUNCH popup.</summary>
        public static bool IsCrunch(float impactSpeed)
        {
            return impactSpeed >= DerbyConstants.RailCrunchMinSpeed;
        }

        /// <summary>Pass 5: outer rail stays solid; the inside line opens into the infield.</summary>
        public static float ClampLateralIncludingInfield(float lateral)
        {
            float outer = Limit;
            float inner = -(DerbyConstants.TrackHalfWidth + DerbyConstants.InfieldDepth);
            return Mathf.Clamp(lateral, inner, outer);
        }

    }

    /// <summary>Pass 10: player skate push model. Pumping is the only way to gain speed.</summary>
    public static class DerbySkatePush
    {
        /// <summary>One pump tap adds a push right away, capped at the speed cap.</summary>
        public static float Pump(float speed, float cap)
        {
            float safeCap = Mathf.Max(0f, cap);
            return Mathf.Min(safeCap, Mathf.Max(0f, speed) + DerbyConstants.PumpPushPerTap);
        }

        /// <summary>No pump: glide toward a stop at the given drag (ft/s^2).</summary>
        public static float Glide(float speed, float drag, float dt)
        {
            return Mathf.MoveTowards(Mathf.Max(0f, speed), 0f, Mathf.Max(0f, drag) * Mathf.Max(0f, dt));
        }

        /// <summary>Number of pump taps needed to reach the cap from a starting speed.</summary>
        public static int TapsToTopSpeed(float fromSpeed, float cap)
        {
            float gap = Mathf.Max(0f, cap) - Mathf.Max(0f, fromSpeed);
            if (gap <= 0f) return 0;
            return Mathf.CeilToInt(gap / Mathf.Max(0.001f, DerbyConstants.PumpPushPerTap));
        }
    }

    /// <summary>Blitz-style hit launch math: fast and boosted hits send the victim further.</summary>
    public static class DerbyImpact
    {
        public static float BlockStrength(float attackerSpeed, bool boosted)
        {
            float strength = Mathf.Clamp(0.95f + Mathf.Max(0f, attackerSpeed) * 0.022f, 0.95f, 1.4f);
            if (boosted) strength *= 1.25f;
            return strength;
        }

        public static float LaunchImpulse(float baseImpulse, float attackerSpeed, bool boosted, bool targetIsJammer)
        {
            float result = baseImpulse * BlockStrength(attackerSpeed, boosted);
            if (targetIsJammer) result *= 1.15f;
            return result;
        }
    }

    /// <summary>Pass 5 AI judgement helpers. Pure math, shared with the slice checks.</summary>
    public static class DerbyAI
    {
        /// <summary>Should a blocker hunt this jammer? jammerAhead &gt; 0 means the jammer is ahead.</summary>
        public static bool ShouldChaseJammer(float jammerAhead, float lateralGap)
        {
            return jammerAhead > -DerbyConstants.AiChaseRangeBehind && jammerAhead < DerbyConstants.AiChaseRangeAhead;
        }

        /// <summary>AI uses a dirty move only when the ref does not see the target.</summary>
        public static bool CanSneakDirtyMove(bool refSeesTarget, float distance, float range, float cooldownLeft)
        {
            return !refSeesTarget && distance <= range && cooldownLeft <= 0f;
        }

        /// <summary>Should the AI aim to drive the opposing jammer over the inside line?</summary>
        public static bool ShouldShoveOut(float jammerLateral)
        {
            return jammerLateral < DerbyConstants.ShoveOutLateralThreshold;
        }

        /// <summary>Lead point ahead of a moving jammer so blockers line up hits at speed.</summary>
        public static float InterceptLead(float jammerSpeed)
        {
            return Mathf.Clamp(2.8f + Mathf.Max(0f, jammerSpeed) * 0.30f, 2.8f, 9.0f);
        }

        /// <summary>Pass 9: how close the opposing jammer must be before a blocker angles in.</summary>
        public static float EngageRange(DerbyDifficulty difficulty)
        {
            return difficulty == DerbyDifficulty.Easy ? DerbyConstants.BlockerEngageRangeEasy : DerbyConstants.BlockerEngageRangeNormal;
        }

        /// <summary>Pass 9: chance that an AI blocker lands a block when one is in range.</summary>
        public static float BlockChance(DerbyDifficulty difficulty)
        {
            return difficulty == DerbyDifficulty.Easy ? DerbyConstants.AiBlockChanceEasy : DerbyConstants.AiBlockChanceNormal;
        }

        /// <summary>Pass 9: strength of an AI block at this difficulty.</summary>
        public static float BlockPowerScale(DerbyDifficulty difficulty)
        {
            return difficulty == DerbyDifficulty.Easy ? DerbyConstants.AiBlockPowerEasy : DerbyConstants.AiBlockPowerNormal;
        }

        /// <summary>Pass 9: range of an AI block at this difficulty.</summary>
        public static float BlockRangeScale(DerbyDifficulty difficulty)
        {
            return difficulty == DerbyDifficulty.Easy ? DerbyConstants.AiBlockRangeScaleEasy : DerbyConstants.AiBlockRangeScaleNormal;
        }
    }

    /// <summary>Pass 9: jam flow rules shared by the game, the AI and the checks.</summary>
    public static class DerbyFlow
    {
        /// <summary>Pass 9: a jammer moving clearly faster can drive past a blocker with her body.</summary>
        public static bool JammerPushesPast(float jammerSpeed, float blockerSpeed)
        {
            return jammerSpeed >= blockerSpeed + DerbyConstants.JammerPushThroughMargin;
        }

        /// <summary>Pass 9: a jammer at pace leaving a turn earns a short turbo.</summary>
        public static bool TurnTurboEarned(float jammerSpeed)
        {
            return jammerSpeed >= DerbyConstants.TurnTurboMinSpeed;
        }

        /// <summary>Pass 9: blockers keep a minimum pace in the pack and never park.</summary>
        public static float BlockerCruiseSpeed(bool jammerNear)
        {
            return jammerNear ? DerbyConstants.BlockerEngageMinSpeed : DerbyConstants.BlockerCruiseSpeed;
        }

        /// <summary>Pass 9: a hard block needs a break before it can lock the jammer again.</summary>
        public static bool CanHardBlock(float blockerContactCooldown, bool jammerHasGrace)
        {
            return blockerContactCooldown <= 0f && !jammerHasGrace;
        }
    }

    /// <summary>Contact math: a blocked jammer loses speed and takes a launch impulse.</summary>
    public static class DerbyContact
    {
        public static float SlowFactor(bool targetIsJammer)
        {
            return targetIsJammer ? DerbyConstants.BlockSlowJammer : DerbyConstants.BlockSlowOther;
        }

        public static float SpeedAfterBlock(float targetSpeed, bool targetIsJammer)
        {
            return Mathf.Max(0f, targetSpeed) * SlowFactor(targetIsJammer);
        }
    }

    /// <summary>Out-of-bounds state for one skater.</summary>
    public sealed class DerbyOutOfBoundsState
    {
        public bool Out;
        public float ExitS;

        public void Reset()
        {
            Out = false;
            ExitS = 0f;
        }
    }

    /// <summary>Pass 5 cutting rule: re-enter behind the exit point or it is cutting the track.</summary>
    public static class DerbyOutOfBounds
    {
        public static bool CrossedInnerLine(float lateral)
        {
            return lateral < -DerbyConstants.TrackHalfWidth;
        }

        public static bool IsLegalReEntry(float exitS, float reEnterS, float trackLength)
        {
            float delta = DerbyTrack.WrapDelta(reEnterS - exitS, trackLength);
            return delta <= -DerbyConstants.OutOfBoundsBehind;
        }

        public static bool IsCutting(float exitS, float reEnterS, float trackLength)
        {
            return !IsLegalReEntry(exitS, reEnterS, trackLength);
        }

        public static bool CanScore(bool outOfBounds)
        {
            return !outOfBounds;
        }
    }

    /// <summary>Pass 5 monster powers: one small power per monster, key Q, on a cooldown.</summary>
    public static class DerbyPower
    {
        public static MonsterPower ForSpecies(string species)
        {
            if (string.IsNullOrEmpty(species)) return MonsterPower.None;
            switch (species.Trim().ToLowerInvariant())
            {
                case "werewolf": return MonsterPower.Leap;
                case "bigfoot": return MonsterPower.Shove;
                case "mothman": return MonsterPower.Dust;
                case "vampire": return MonsterPower.MistDash;
                case "mummy": return MonsterPower.StickyWrap;
                case "ghoul": return MonsterPower.SlimeTrail;
                case "brute": return MonsterPower.ShoulderCharge;
                case "jersey devil": return MonsterPower.WingFlick;
                case "chupacabra": return MonsterPower.Leap;
                case "skeleton": return MonsterPower.Shove;
                case "phantom": return MonsterPower.MistDash;
                case "lake monster": return MonsterPower.Shove;
                default: return MonsterPower.None;
            }
        }

        public static string Name(MonsterPower power)
        {
            switch (power)
            {
                case MonsterPower.Leap: return "LEAP";
                case MonsterPower.Shove: return "HEAVY SHOVE";
                case MonsterPower.Dust: return "BLIND DUST";
                case MonsterPower.MistDash: return "MIST DASH";
                case MonsterPower.StickyWrap: return "STICKY WRAP";
                case MonsterPower.SlimeTrail: return "SLIME TRAIL";
                case MonsterPower.ShoulderCharge: return "SHOULDER CHARGE";
                case MonsterPower.WingFlick: return "WING FLICK";
                default: return "NONE";
            }
        }

        public static float Cooldown(MonsterPower power)
        {
            switch (power)
            {
                case MonsterPower.Leap: return 6f;
                case MonsterPower.Shove: return 5.5f;
                case MonsterPower.Dust: return 7f;
                case MonsterPower.MistDash: return 5f;
                case MonsterPower.StickyWrap: return 7f;
                case MonsterPower.SlimeTrail: return 8f;
                case MonsterPower.ShoulderCharge: return 6.5f;
                case MonsterPower.WingFlick: return 5.5f;
                default: return 0f;
            }
        }

        public static bool IsOffensive(MonsterPower power)
        {
            return power != MonsterPower.None && power != MonsterPower.Leap && power != MonsterPower.MistDash;
        }

        public static string FoulName(MonsterPower power)
        {
            if (power == MonsterPower.Shove) return "SHOVE";
            if (power == MonsterPower.Dust) return "DUST";
            if (power == MonsterPower.StickyWrap) return "WRAP";
            if (power == MonsterPower.SlimeTrail) return "SLIME";
            if (power == MonsterPower.ShoulderCharge) return "CHARGE";
            if (power == MonsterPower.WingFlick) return "WING FLICK";
            return Name(power);
        }

        /// <summary>Grey area: an offensive power is a foul only when the ref sees the target.</summary>
        public static bool IsFoul(MonsterPower power, bool refSeesTarget)
        {
            return IsOffensive(power) && refSeesTarget;
        }
    }

    /// <summary>Cooldown state for one monster power.</summary>
    public sealed class DerbyPowerState
    {
        public MonsterPower Power;
        public float CooldownLeft;
        public float CooldownTotal;

        public DerbyPowerState(MonsterPower power)
        {
            Power = power;
            CooldownTotal = DerbyPower.Cooldown(power);
            CooldownLeft = 0f;
        }

        public bool Ready { get { return Power != MonsterPower.None && CooldownLeft <= 0f; } }
        public bool CoolingDown { get { return CooldownLeft > 0f; } }

        public float ReadyFraction
        {
            get
            {
                if (CooldownTotal <= 0f) return 1f;
                return 1f - Mathf.Clamp01(CooldownLeft / CooldownTotal);
            }
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            CooldownLeft = Mathf.Max(0f, CooldownLeft - dt);
        }

        public bool TryUse()
        {
            if (!Ready) return false;
            CooldownLeft = CooldownTotal;
            return true;
        }

        public void Reset()
        {
            CooldownLeft = 0f;
        }
    }

    /// <summary>Pass 6 dirty hit reach and clear feedback.</summary>
    public static class DerbyDirty
    {
        public const string ElbowKey = "E";
        public const string TripKey = "X";

        public static bool CanReach(Vector3 attackerForward, Vector3 toTarget, float range)
        {
            toTarget.y = 0f;
            attackerForward.y = 0f;
            float distance = toTarget.magnitude;
            if (distance > range) return false;
            if (distance < 0.001f) return true;
            if (attackerForward.sqrMagnitude < 0.0001f) return false;
            return Vector3.Dot(attackerForward.normalized, toTarget / distance) >= DerbyConstants.DirtyHitConeDot;
        }

        public static string PopupName(DirtyMove move)
        {
            if (move == DirtyMove.Elbow) return "ELBOW!";
            if (move == DirtyMove.Trip) return "TRIP!";
            return "MISS";
        }

        public static string KeyLabel(DirtyMove move)
        {
            if (move == DirtyMove.Elbow) return ElbowKey;
            if (move == DirtyMove.Trip) return TripKey;
            return "-";
        }

        /// <summary>HUD status for one dirty move: cooldown, last hit/miss, or ready.</summary>
        public static string StatusText(float cooldownLeft, bool recentFeedback, bool recentHit)
        {
            if (cooldownLeft > 0f) return "COOLDOWN " + cooldownLeft.ToString("0.0") + "s";
            if (recentFeedback) return recentHit ? "HIT!" : "MISS";
            return "READY";
        }
    }

    /// <summary>Pass 6 mouse/controller camera orbit math. Pass 9: the camera follows facing.</summary>
    public static class DerbyOrbit
    {
        public static float ApplyLookYaw(float yawDegrees, float lookInput, float degreesPerUnit, float deadZone)
        {
            if (Mathf.Abs(lookInput) <= Mathf.Max(0f, deadZone)) return Wrap(yawDegrees);
            return Wrap(yawDegrees + lookInput * degreesPerUnit);
        }

        public static float Wrap(float yawDegrees)
        {
            return Mathf.Repeat(yawDegrees + 180f, 360f) - 180f;
        }

        public static Quaternion Rotation(float pitchDegrees, float baseYawDegrees, float orbitYawDegrees)
        {
            return Quaternion.Euler(pitchDegrees, baseYawDegrees + orbitYawDegrees, 0f);
        }

        /// <summary>Pass 9: swing the follow yaw toward the controlled skater's facing heading.</summary>
        public static float FollowYaw(float currentYaw, float skaterHeadingDeg, float rateDegPerSec, float dt)
        {
            float next = Mathf.MoveTowardsAngle(currentYaw, skaterHeadingDeg, Mathf.Max(0f, rateDegPerSec) * Mathf.Max(0f, dt));
            return Wrap(next);
        }

        /// <summary>Pass 9: ease a temporary mouse orbit back behind the skater.</summary>
        public static float ReturnOrbit(float orbitYawDeg, float rateDegPerSec, float dt)
        {
            return Wrap(Mathf.MoveTowardsAngle(orbitYawDeg, 0f, Mathf.Max(0f, rateDegPerSec) * Mathf.Max(0f, dt)));
        }

        /// <summary>Pass 9: yaw the camera sits at behind a skater facing this heading.</summary>
        public static float BehindYaw(float skaterHeadingDeg)
        {
            return Wrap(skaterHeadingDeg);
        }

        /// <summary>Pass 7: middle click is the power key now, so Home is the camera reset.</summary>
        public static bool IsResetPressed(bool homeKey)
        {
            return homeKey;
        }
    }

    public enum GameAction
    {
        Block = 0,
        Elbow = 1,
        Trip = 2,
        Power = 3,
        Whip = 4
    }

    /// <summary>Pass 7 input bindings: mouse buttons, keyboard alternates and controller buttons.</summary>
    public static class DerbyBindings
    {
        public static int MouseButton(GameAction action)
        {
            switch (action)
            {
                case GameAction.Block: return 0;   // left click
                case GameAction.Elbow: return 1;   // right click
                case GameAction.Power: return 2;   // middle click
                case GameAction.Trip: return 3;    // mouse 4, side back
                case GameAction.Whip: return 4;    // mouse 5, side forward
                default: return -1;
            }
        }

        public static string MouseName(GameAction action)
        {
            switch (action)
            {
                case GameAction.Block: return "LEFT CLICK";
                case GameAction.Elbow: return "RIGHT CLICK";
                case GameAction.Power: return "MIDDLE CLICK";
                case GameAction.Trip: return "MOUSE 4";
                case GameAction.Whip: return "MOUSE 5";
                default: return "-";
            }
        }

        public static KeyCode KeyFor(GameAction action)
        {
            switch (action)
            {
                case GameAction.Block: return KeyCode.Space;
                case GameAction.Elbow: return KeyCode.E;
                case GameAction.Trip: return KeyCode.X;
                case GameAction.Power: return KeyCode.Q;
                case GameAction.Whip: return KeyCode.Alpha2;
                default: return KeyCode.None;
            }
        }

        public static string KeyName(GameAction action)
        {
            switch (action)
            {
                case GameAction.Block: return "Space";
                case GameAction.Elbow: return "E";
                case GameAction.Trip: return "X";
                case GameAction.Power: return "Q";
                case GameAction.Whip: return "2";
                default: return "-";
            }
        }

        public static string PadName(GameAction action)
        {
            switch (action)
            {
                case GameAction.Block: return "A";
                case GameAction.Elbow: return "B";
                case GameAction.Trip: return "Y";
                case GameAction.Power: return "LB";
                case GameAction.Whip: return "RB";
                default: return "-";
            }
        }

        public static string PadAxis(GameAction action)
        {
            switch (action)
            {
                case GameAction.Block: return "Pad Block";
                case GameAction.Elbow: return "Pad Elbow";
                case GameAction.Trip: return "Pad Trip";
                case GameAction.Power: return "Pad Power";
                case GameAction.Whip: return "Pad Whip";
                default: return "-";
            }
        }

        /// <summary>HUD clicks and the tutorial overlay must not fire a move.</summary>
        public static bool ActionAllowed(bool pointerOverHud, bool tutorialOpen)
        {
            return !pointerOverHud && !tutorialOpen;
        }

        public static bool PointInAnyRect(Vector2 point, IList<Rect> rects)
        {
            if (rects == null) return false;
            for (int i = 0; i < rects.Count; i++)
            {
                if (rects[i].Contains(point)) return true;
            }
            return false;
        }
    }

    /// <summary>Pass 5 arm break: rare outcome of a dirty hit from behind when the ref is not looking.</summary>
    public static class DerbyArmBreak
    {
        public static float Chance(DirtyMove move)
        {
            if (move == DirtyMove.Elbow) return DerbyConstants.ArmBreakElbowChance;
            if (move == DirtyMove.BruteCharge) return DerbyConstants.ArmBreakChargeChance;
            return 0f;
        }

        public static bool IsFromBehind(Vector3 attackerForward, Vector3 victimForward, Vector3 toVictim)
        {
            toVictim.y = 0f;
            attackerForward.y = 0f;
            victimForward.y = 0f;
            if (toVictim.sqrMagnitude < 0.0001f) return false;
            toVictim.Normalize();
            if (attackerForward.sqrMagnitude < 0.0001f || victimForward.sqrMagnitude < 0.0001f) return false;
            attackerForward.Normalize();
            victimForward.Normalize();

            bool attackerFacesVictim = Vector3.Dot(attackerForward, toVictim) > 0.45f;
            bool attackerBehindVictim = Vector3.Dot(victimForward, -toVictim) < -0.35f;
            return attackerFacesVictim && attackerBehindVictim;
        }

        public static bool CanBreak(DirtyMove move, bool fromBehind, bool refSees, float roll01)
        {
            if (!fromBehind) return false;
            if (refSees) return false; // the ref sees it: major foul and the box instead
            float chance = Chance(move);
            if (chance <= 0f) return false;
            return roll01 >= 0f && roll01 < chance;
        }

        /// <summary>When the ref sees an arm-break attempt, it is a major foul and the box.</summary>
        public static bool IsMajorFoul(DirtyMove move, bool fromBehind, float roll01)
        {
            if (!fromBehind) return false;
            float chance = Chance(move);
            return chance > 0f && roll01 >= 0f && roll01 < chance;
        }

        public static InjuryAction ChooseAction(bool benchInjured)
        {
            return benchInjured ? InjuryAction.PlayDown : InjuryAction.SubBench;
        }
    }

    /// <summary>Pure scoring math shared by DerbyGame and the checks.</summary>
    public static class DerbyScoring
    {
        /// <summary>Lap tier of a jammer's relative progress: floor(relative / trackLength).</summary>
        public static int PassTier(float relativeProgress, float trackLength)
        {
            return Mathf.FloorToInt(relativeProgress / trackLength);
        }

        /// <summary>A pass happens when the jammer's tier goes up.</summary>
        public static bool IsPassEvent(int previousTier, int tier)
        {
            return tier > previousTier;
        }

        /// <summary>An opponent got back ahead when the jammer's tier goes down.</summary>
        public static bool IsLossEvent(int previousTier, int tier)
        {
            return tier < previousTier;
        }

        /// <summary>Pass 9: banner text when the jammer passes a blocker and the score ticks up.</summary>
        public static string PassBanner(int points, string teamName)
        {
            return "PASSED! +" + Mathf.Max(0, points) + " - " + (teamName ?? string.Empty).ToUpperInvariant();
        }
    }
}
