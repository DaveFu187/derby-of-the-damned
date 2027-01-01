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

    /// <summary>One frame of control for a skater. The player or the AI fills this in.</summary>
    public struct SkaterInput
    {
        public float Throttle;      // +1 accelerate, -1 brake (or reverse when AllowReverse is true)
        public float Steer;         // +1 clockwise / right, -1 counter-clockwise / left
        public bool BlockPressed;   // edge-triggered
        public bool DashPressed;    // edge-triggered
        public bool AllowReverse;   // only the Waterfall play sets this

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
        // WFTDA flat track: 35 ft straights, inside arc radius 12.5 ft, outside arc
        // radius 26.5 ft, so the skating lane is 14 ft wide and the centerline radius
        // is 19.5 ft. Track footprint is 88 ft x 53 ft. A 10 ft officials lane rings it.
        public const float TrackHalfStraight = 17.5f;   // half of the 35 ft straight
        public const float InnerArcRadius = 12.5f;
        public const float OuterArcRadius = 26.5f;
        public const float TrackRadius = (InnerArcRadius + OuterArcRadius) * 0.5f; // 19.5 ft
        public const float TrackWidth = OuterArcRadius - InnerArcRadius;           // 14 ft
        public const float TrackHalfWidth = TrackWidth * 0.5f;                    // 7 ft
        public const float OfficialsLane = 10f;
        public const float TrackEdgeMargin = 1.0f;
        public const float JammerLineBehindPivot = 30f;
        public const float RinkLipHeight = 2.5f;

        // Skaters
        public const float SkaterRadius = 0.8f;
        public const float SkaterMinSeparation = 1.6f;
        public const float GroundY = 0.08f;
        public const float MaxSpeedJammer = 17.8f;   // ft/s
        public const float MaxSpeedBlocker = 12.1f;  // ft/s
        public const float Acceleration = 23.1f;
        public const float BrakeDeceleration = 33f;
        public const float CoastDeceleration = 3.1f;
        public const float SteerRateDegrees = 175f;
        public const float ImpulseDecay = 4.5f;
        public const float MaxImpulseSpeed = 19.8f;

        // Player direct-move feel (WASD, camera-relative). Smoother than the AI steer model:
        // softer acceleration, a smooth turn rate, and a lane-edge assist so pushing
        // across the oval glides along the line instead of stalling on it.
        public const float PlayerAcceleration = 15.5f;
        public const float PlayerTurnRateDegrees = 420f;
        public const float PlayerCoastDeceleration = 2.6f;
        public const float LaneAssistBand = 1.8f;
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
        public const float BlockImpulseJammer = 9.7f;
        public const float BlockImpulseOther = 7.5f;
        public const float BlockSlowJammer = 0.60f;
        public const float BlockSlowOther = 0.80f;

        // Pack / engagement zone (simplified)
        public const float PackClusterRadius = 13.2f;
        public const float PackHalfLength = 14.3f;

        // Plays
        public const float PlayCooldown = 5.0f;

        public const float WallDuration = 5.5f;
        public const float WallLead = 4.8f;
        public const float WallLaneHalfSeparation = 1.4f;
        public const float WallLaneCenterLimit = 3.5f;
        public const float WallBreakDistance = 7.0f;
        public const float WallSpringIdeal = 2.7f;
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

        // Roster art sheet: 64 px cells, 8 directions across, 10 character rows down.
        public const float SpriteCellFeet = 4.8f;
        public const int RosterCellPixels = 64;
        public const int RosterColumns = 8;
        public const int RosterRows = 10;

        // AI
        public const float AiPlayThinkInterval = 0.45f;
        public const float AutoSwitchMinDistance = 18.7f;
        public const float AutoSwitchAdvantage = 8.8f;
        public const float AutoSwitchDelay = 0.8f;
        public const float ManualSwitchGrace = 4.0f;

        // Camera: true isometric angle, orthographic.
        public const float CameraYawDegrees = 45f;
        public const float CameraPitchDegrees = 35f;
        public const float CameraDistance = 300f;
        public const float CameraFitPadding = 3f;

        // Tutorial
        public const string TutorialSeenKey = "DerbyTutorialSeen";
        public const int TutorialStepCount = 6;

        public static readonly Color GhastlyColor = new Color(0.57f, 0.32f, 1.0f, 1f);
        public static readonly Color CryptidsColor = new Color(0.16f, 0.78f, 0.52f, 1f);
        public static readonly Color JammerMarkerColor = new Color(1.0f, 0.83f, 0.22f, 1f);
        public static readonly Color PivotMarkerColor = new Color(0.96f, 0.97f, 1.0f, 1f);
        public static readonly Color SelectionColor = new Color(1.0f, 0.96f, 0.35f, 1f);

        public static Color TeamColor(TeamId team)
        {
            return team == TeamId.Ghastly ? GhastlyColor : CryptidsColor;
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

        public bool IsBoosting { get { return BoostLeft > 0f; } }
        public bool IsCoolingDown { get { return CooldownLeft > 0f; } }
        public bool IsFull { get { return Charge >= 0.999f; } }

        public void Reset()
        {
            Charge = 0f;
            BoostLeft = 0f;
            CooldownLeft = 0f;
            SinceTap = 0f;
            LastPumpAccepted = false;
        }

        /// <summary>Register one tap. Returns true on the tap that fills the bar and starts a sprint.</summary>
        public bool Pump()
        {
            LastPumpAccepted = false;
            if (IsBoosting || IsCoolingDown) return false;
            LastPumpAccepted = true;
            Charge = Mathf.Min(1f, Charge + DerbyConstants.SprintPumpPerTap);
            SinceTap = 0f;
            if (Charge >= 1f)
            {
                BoostLeft = DerbyConstants.SprintDuration;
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

            if (Charge > 0f)
            {
                SinceTap += dt;
                if (SinceTap > DerbyConstants.SprintPumpWindow)
                {
                    Charge = Mathf.Max(0f, Charge - DerbyConstants.SprintPumpDecayPerSecond * dt);
                }
            }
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
    }
}
