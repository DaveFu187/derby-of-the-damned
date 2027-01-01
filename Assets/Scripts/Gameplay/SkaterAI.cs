using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>
    /// Stateless AI that produces the same SkaterInput the player produces.
    /// Jammers pick a gap, blockers and the pivot form a wall, and assigned
    /// play tasks (Wall, Whip, Waterfall) override the normal role.
    /// All distances are in feet (WFTDA flat track scale).
    /// </summary>
    public static class SkaterAI
    {
        // Lanes across the 14 ft skating lane (lateral: negative = inside, positive = outside).
        private static readonly float[] JammerLanes = { -4.2f, -2.1f, 0f, 2.1f, 4.2f };
        private static readonly float[] WallLaneOffsets = { -3.2f, -1.1f, 1.1f, 3.2f };
        private static readonly float[] DefenseLanes = { -4.2f, -2.4f, -0.7f, 0.9f };

        public static SkaterInput Think(DerbyGame game, DerbyTrack track, Skater skater)
        {
            TeamPlayState play = game.PlayFor(skater.Team);

            if (play.Active == PlayType.Wall && (skater == play.WallA || skater == play.WallB))
            {
                return ThinkWall(game, track, skater, play);
            }
            if (play.Active == PlayType.Waterfall && !play.WaterfallConnected && skater == play.WaterfallBlocker)
            {
                return ThinkWaterfall(game, track, skater);
            }

            if (skater.Role == SkaterRole.Jammer)
            {
                return ThinkJammer(game, track, skater);
            }
            return ThinkBlocker(game, track, skater);
        }

        private static float LateralLimit
        {
            get { return DerbyConstants.TrackHalfWidth - DerbyConstants.TrackEdgeMargin; }
        }

        private static SkaterInput BuildSteer(Skater skater, float desiredHeadingDeg, float throttle)
        {
            SkaterInput input = new SkaterInput();
            input.Throttle = throttle;
            input.Steer = Mathf.Clamp(Mathf.DeltaAngle(skater.HeadingDeg, desiredHeadingDeg) / 32f, -1f, 1f);
            return input;
        }

        /// <summary>
        /// Track-aware steering toward a point on the oval. This avoids turning
        /// the wrong way when a target is behind the skater.
        /// </summary>
        private static SkaterInput SeekTrackPoint(
            DerbyTrack track,
            Skater skater,
            float targetUnwrappedS,
            float targetLateral,
            float dashMinDs,
            bool allowDash)
        {
            float ds = targetUnwrappedS - skater.UnwrappedS;
            float lateralDiff = targetLateral - skater.Lateral;
            float tangent = track.TangentHeadingAt(skater.TrackS);

            SkaterInput input = new SkaterInput();

            if (ds < -0.55f)
            {
                input.Throttle = -1f;
                float desired = tangent + Mathf.Clamp(lateralDiff * 8f, -26f, 26f);
                input.Steer = Mathf.Clamp(Mathf.DeltaAngle(skater.HeadingDeg, desired) / 32f, -1f, 1f);
            }
            else
            {
                float desiredOffset = Mathf.Atan2(lateralDiff, Mathf.Max(ds, 0.9f)) * Mathf.Rad2Deg;
                desiredOffset = Mathf.Clamp(desiredOffset, -65f, 65f);
                float desired = tangent + desiredOffset;
                input.Steer = Mathf.Clamp(Mathf.DeltaAngle(skater.HeadingDeg, desired) / 32f, -1f, 1f);
                input.Throttle = ds > 0.55f ? 1f : (skater.Speed < 5.5f ? 1f : -0.35f);
            }

            if (allowDash && ds > dashMinDs && skater.DashCooldown <= 0f && !skater.IsBoosted && Mathf.Abs(lateralDiff) < 2.6f)
            {
                input.DashPressed = true;
            }

            return input;
        }

        private static SkaterInput ThinkJammer(DerbyGame game, DerbyTrack track, Skater skater)
        {
            TeamId opposingTeam = Other(skater.Team);
            float tangent = track.TangentHeadingAt(skater.TrackS);
            float bestLane = skater.Lateral;
            float bestCost = float.MaxValue;

            for (int laneIndex = 0; laneIndex < JammerLanes.Length; laneIndex++)
            {
                float lane = JammerLanes[laneIndex];
                float danger = 0f;

                for (int slot = 1; slot <= 4; slot++)
                {
                    Skater blocker = game.GetSkater(opposingTeam, slot);
                    if (blocker == null) continue;
                    float ds = blocker.UnwrappedS - skater.UnwrappedS;
                    if (ds < -0.9f || ds > 12f) continue;

                    float lateralGap = Mathf.Abs(blocker.Lateral - lane);
                    if (lateralGap < 1.9f)
                    {
                        danger += (1f - Mathf.Clamp01(ds / 12f)) * (1f - lateralGap / 2.2f) + 0.35f;
                    }
                }

                // Prefer the inside line a little, and do not change lanes for small gains.
                float cost = danger - lane * 0.014f + Mathf.Abs(lane - skater.Lateral) * 0.055f;
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestLane = lane;
                }
            }

            float steerOffset = Mathf.Atan2(bestLane - skater.Lateral, 3.5f) * Mathf.Rad2Deg;
            steerOffset = Mathf.Clamp(steerOffset, -55f, 55f);
            SkaterInput input = BuildSteer(skater, tangent + steerOffset, 1f);

            // Dash when a blocker is close and in the way.
            bool blockerClose = false;
            for (int slot = 1; slot <= 4; slot++)
            {
                Skater blocker = game.GetSkater(opposingTeam, slot);
                if (blocker == null) continue;
                float ds = blocker.UnwrappedS - skater.UnwrappedS;
                if (ds > 0.45f && ds < 7.5f && Mathf.Abs(blocker.Lateral - skater.Lateral) < 2.1f)
                {
                    blockerClose = true;
                    break;
                }
            }

            if (blockerClose && skater.Speed > 6.5f && skater.DashCooldown <= 0f && !skater.IsBoosted)
            {
                input.DashPressed = true;
            }

            return input;
        }

        private static SkaterInput ThinkBlocker(DerbyGame game, DerbyTrack track, Skater skater)
        {
            TeamId opposingTeam = Other(skater.Team);
            Skater opposingJammer = game.GetJammer(opposingTeam);
            SkaterInput input;

            if (!game.IsInPack(skater))
            {
                // Out of the engagement zone: rejoin the pack instead of chasing the play.
                float lane = Mathf.Clamp(WallLaneOffsets[skater.FormationSlot], -LateralLimit, LateralLimit);
                input = SeekTrackPoint(track, skater, game.PackCenterUnwrapped, lane, 6.6f, true);
            }
            else if (opposingJammer != null)
            {
                // Defensive wall: four blockers and the pivot line up across the inside
                // lanes about 4.5 ft in front of the opposing jammer. The outside
                // line stays open, so a jammer who reads the wall can skate around it.
                float lane = Mathf.Clamp(DefenseLanes[skater.FormationSlot], -LateralLimit, LateralLimit);
                float rowOffset = (skater.FormationSlot == 0 || skater.FormationSlot == 3) ? 0.8f : 0f;
                float targetS = opposingJammer.UnwrappedS + 4.4f + rowOffset;
                // Hold the wall at cruising speed. Do not chase a jammer who has broken
                // through; that lets a fast jammer lap the pack and score.
                input = SeekTrackPoint(track, skater, targetS, lane, 7.0f, false);
            }
            else
            {
                float lane = Mathf.Clamp(DefenseLanes[skater.FormationSlot], -LateralLimit, LateralLimit);
                input = SeekTrackPoint(track, skater, skater.UnwrappedS + 4.4f, lane, 7.0f, false);
            }

            AddBlockIfPossible(game, skater, ref input);
            return input;
        }

        private static SkaterInput ThinkWall(DerbyGame game, DerbyTrack track, Skater skater, TeamPlayState play)
        {
            Skater opposingJammer = game.GetJammer(Other(skater.Team));
            if (opposingJammer == null) return new SkaterInput();

            float center = Mathf.Clamp(
                opposingJammer.Lateral,
                -DerbyConstants.WallLaneCenterLimit,
                DerbyConstants.WallLaneCenterLimit);
            bool isFirst = skater == play.WallA;
            float lane = Mathf.Clamp(
                center + (isFirst ? -DerbyConstants.WallLaneHalfSeparation : DerbyConstants.WallLaneHalfSeparation),
                -LateralLimit,
                LateralLimit);
            float targetS = opposingJammer.UnwrappedS + DerbyConstants.WallLead;

            SkaterInput input = SeekTrackPoint(track, skater, targetS, lane, 7.0f, true);
            AddBlockIfPossible(game, skater, ref input);
            return input;
        }

        private static SkaterInput ThinkWaterfall(DerbyGame game, DerbyTrack track, Skater skater)
        {
            Skater opposingJammer = game.GetJammer(Other(skater.Team));
            if (opposingJammer == null) return new SkaterInput();

            // Face along the flow of play and drive backward. Because the blocker moves
            // backward, steering toward the jammer's lane needs the opposite lean.
            float lateralDiff = opposingJammer.Lateral - skater.Lateral;
            float tangent = track.TangentHeadingAt(skater.TrackS);
            float desired = tangent - Mathf.Clamp(lateralDiff / 2.0f, -1f, 1f) * 34f;

            SkaterInput input = new SkaterInput();
            input.Throttle = -1f;
            input.AllowReverse = true;
            input.Steer = Mathf.Clamp(Mathf.DeltaAngle(skater.HeadingDeg, desired) / 32f, -1f, 1f);
            return input;
        }

        private static void AddBlockIfPossible(DerbyGame game, Skater skater, ref SkaterInput input)
        {
            if (skater.BlockCooldown > 0f) return;
            if (!game.IsInPack(skater)) return;

            TeamId opposingTeam = Other(skater.Team);
            float range = DerbyConstants.BlockRange * 0.95f;
            for (int slot = 0; slot < 5; slot++)
            {
                Skater opponent = game.GetSkater(opposingTeam, slot);
                if (opponent == null) continue;
                Vector3 delta = opponent.GroundPosition - skater.GroundPosition;
                if (delta.sqrMagnitude <= range * range)
                {
                    input.BlockPressed = true;
                    return;
                }
            }
        }

        private static TeamId Other(TeamId team)
        {
            return team == TeamId.Ghastly ? TeamId.Cryptids : TeamId.Ghastly;
        }
    }
}
