using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>
    /// Geometry for the flat oval track. All gameplay progress is measured along the
    /// centerline (s) and across it (lateral: negative = inside, positive = outside).
    /// Counter-clockwise: bottom straight to the right, up the right turn, top straight
    /// to the left, down the left turn.
    /// </summary>
    public sealed class DerbyTrack
    {
        public const float L = DerbyConstants.TrackHalfStraight;
        public const float R = DerbyConstants.TrackRadius;
        public const float HalfWidth = DerbyConstants.TrackHalfWidth;

        public float Length { get; private set; }
        public float ArcLength { get; private set; }

        public DerbyTrack()
        {
            ArcLength = Mathf.PI * R;
            Length = 4f * L + 2f * ArcLength;
        }

        public static float WrapS(float s, float length)
        {
            return Mathf.Repeat(s, length);
        }

        /// <summary>Shortest signed difference target - current on a loop of the given length.</summary>
        public static float WrapDelta(float delta, float length)
        {
            return Mathf.Repeat(delta + length * 0.5f, length) - length * 0.5f;
        }

        /// <summary>World position at a centerline distance and lateral lane offset. Y is 0.</summary>
        public Vector3 PositionAt(float unwrappedS, float lateral)
        {
            float s = Mathf.Repeat(unwrappedS, Length);
            float x;
            float z;

            if (s < 2f * L)
            {
                x = -L + s;
                z = -R - lateral;
            }
            else if (s < 2f * L + ArcLength)
            {
                float phi = -Mathf.PI * 0.5f + (s - 2f * L) / R;
                float radius = R + lateral;
                x = L + radius * Mathf.Cos(phi);
                z = radius * Mathf.Sin(phi);
            }
            else if (s < 4f * L + ArcLength)
            {
                float u = s - (2f * L + ArcLength);
                x = L - u;
                z = R + lateral;
            }
            else
            {
                float phi = Mathf.PI * 0.5f + (s - (4f * L + ArcLength)) / R;
                float radius = R + lateral;
                x = -L + radius * Mathf.Cos(phi);
                z = radius * Mathf.Sin(phi);
            }

            return new Vector3(x, 0f, z);
        }

        /// <summary>Unit tangent in the direction of travel at wrapped or unwrapped s.</summary>
        public Vector3 TangentAt(float unwrappedS)
        {
            float s = Mathf.Repeat(unwrappedS, Length);
            if (s < 2f * L) return new Vector3(1f, 0f, 0f);
            if (s < 2f * L + ArcLength)
            {
                float phi = -Mathf.PI * 0.5f + (s - 2f * L) / R;
                return new Vector3(-Mathf.Sin(phi), 0f, Mathf.Cos(phi));
            }
            if (s < 4f * L + ArcLength) return new Vector3(-1f, 0f, 0f);

            float leftPhi = Mathf.PI * 0.5f + (s - (4f * L + ArcLength)) / R;
            return new Vector3(-Mathf.Sin(leftPhi), 0f, Mathf.Cos(leftPhi));
        }

        /// <summary>Pass 9: true when this centreline position is in one of the two turns.</summary>
        public bool IsInTurn(float unwrappedS)
        {
            float s = Mathf.Repeat(unwrappedS, Length);
            return (s >= 2f * L && s < 2f * L + ArcLength) || s >= 4f * L + ArcLength;
        }

        /// <summary>Heading in degrees for a direction vector (0 = +Z, 90 = +X).</summary>
        public static float HeadingDegrees(Vector3 direction)
        {
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        public float TangentHeadingAt(float unwrappedS)
        {
            return HeadingDegrees(TangentAt(unwrappedS));
        }

        /// <summary>Project any world point (Y ignored) onto track coordinates.</summary>
        public void Project(Vector3 point, out float wrappedS, out float lateral)
        {
            float x = point.x;
            float z = point.z;
            float s;

            if (x >= -L && x <= L)
            {
                if (z <= 0f)
                {
                    // Bottom straight: travel +X, outside is -Z.
                    s = x + L;
                    lateral = -z - R;
                }
                else
                {
                    // Top straight: travel -X, outside is +Z.
                    s = 2f * L + ArcLength + (L - x);
                    lateral = z - R;
                }
            }
            else if (x > L)
            {
                float dx = x - L;
                float phi = Mathf.Atan2(z, dx); // -pi/2 .. pi/2
                s = 2f * L + R * (phi + Mathf.PI * 0.5f);
                lateral = Mathf.Sqrt(dx * dx + z * z) - R;
            }
            else
            {
                float dx = x + L;
                float phi = Mathf.Atan2(z, dx); // -pi .. pi
                if (phi < Mathf.PI * 0.5f) phi += 2f * Mathf.PI;
                s = 4f * L + ArcLength + R * (phi - Mathf.PI * 0.5f);
                lateral = Mathf.Sqrt(dx * dx + z * z) - R;
            }

            wrappedS = Mathf.Repeat(s, Length);
        }
    }
}
