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
    }

    /// <summary>All tunable numbers for the first playable slice.</summary>
    public static class DerbyConstants
    {
        // Jam flow
        public const float JamSeconds = 120f;
        public const float PreJamSeconds = 2.5f;
        public const float BannerSeconds = 1.35f;

        // Rink: centerline oval with two straights and two half-circle ends.
        public const float TrackHalfStraight = 11f;
        public const float TrackRadius = 7f;
        public const float TrackWidth = 4.8f;
        public const float TrackHalfWidth = TrackWidth * 0.5f;
        public const float TrackEdgeMargin = 0.45f;
        public const float JammerLineBehindPivot = 2f;

        // Skaters
        public const float SkaterRadius = 0.36f;
        public const float SkaterMinSeparation = 0.72f;
        public const float GroundY = 0.03f;
        public const float MaxSpeedJammer = 8.1f;
        public const float MaxSpeedBlocker = 5.5f;
        public const float Acceleration = 10.5f;
        public const float BrakeDeceleration = 15f;
        public const float CoastDeceleration = 1.4f;
        public const float SteerRateDegrees = 175f;
        public const float ImpulseDecay = 4.5f;
        public const float MaxImpulseSpeed = 9f;

        // Juke dash
        public const float DashSpeedBoost = 4.2f;
        public const float DashMaxMultiplier = 1.32f;
        public const float DashDuration = 0.35f;
        public const float DashImpulse = 2.2f;
        public const float DashCooldown = 1.6f;

        // Blocking
        public const float BlockRange = 1.05f;
        public const float BlockCooldown = 0.65f;
        public const float BlockImpulseJammer = 4.4f;
        public const float BlockImpulseOther = 3.4f;
        public const float BlockSlowJammer = 0.60f;
        public const float BlockSlowOther = 0.80f;

        // Pack / engagement zone (simplified)
        public const float PackClusterRadius = 6.0f;
        public const float PackHalfLength = 6.5f;

        // Plays
        public const float PlayCooldown = 5.0f;

        public const float WallDuration = 5.5f;
        public const float WallLead = 2.2f;
        public const float WallLaneHalfSeparation = 0.62f;
        public const float WallLaneCenterLimit = 1.3f;
        public const float WallBreakDistance = 3.2f;
        public const float WallSpringIdeal = 1.24f;
        public const float WallSpringStrength = 3.0f;

        public const float WhipFlashSeconds = 0.65f;
        public const float WhipSpeedBoost = 4.5f;
        public const float WhipMaxMultiplier = 1.38f;
        public const float WhipBoostSeconds = 1.05f;
        public const float WhipImpulse = 2.0f;

        public const float WaterfallDuration = 3.0f;
        public const float WaterfallFlashSeconds = 0.55f;
        public const float WaterfallContactRange = 1.45f;
        public const float WaterfallBackSpeed = 3.1f;
        public const float WaterfallImpulse = 6.0f;
        public const float WaterfallSlowFactor = 0.42f;

        // AI
        public const float AiPlayThinkInterval = 0.45f;
        public const float AutoSwitchMinDistance = 8.5f;
        public const float AutoSwitchAdvantage = 4.0f;
        public const float AutoSwitchDelay = 0.8f;
        public const float ManualSwitchGrace = 4.0f;

        // Camera
        public const float CameraTiltDegrees = 55f;
        public const float CameraDistance = 40f;
        public const float CameraMinOrthoSize = 15.2f;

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
}
