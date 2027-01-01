using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>
    /// Stateless AI that produces the same SkaterInput the player produces.
    /// Jammers attack gaps and dash, blockers pick the opposing jammer's lane and skate
    /// into the gap in front of him to wall and hit, the pivot leads the wall, and
    /// assigned play tasks (Wall, Whip, Waterfall) override the normal role.
    /// All distances are in feet (WFTDA flat track scale).
    /// </summary>
    public static class SkaterAI
    {
        // Lanes across the 14 ft skating lane (lateral: negative = inside, positive = outside).
        private static readonly float[] JammerLanes = { -4.2f, -2.1f, 0f, 2.1f, 4.2f };
        private static readonly float[] WallLaneOffsets = { -3.2f, -1.1f, 1.1f, 3.2f };
        private static readonly float[] DefenseLanes = { -4.2f, -2.4f, -0.7f, 0.9f };

        // Wall lanes around the opposing jammer's lane, per formation slot (0 = pivot, 1..3 = blockers).
        private static readonly float[] BlockLaneOffsets = { 0f, -1.8f, 1.8f, 0f };
        // How much further ahead of the jammer each defender sets up. The pivot leads.
        private static readonly float[] BlockLeadExtra = { 1.3f, 0f, 0f, -1.7f };

        private const float BlockLeadBase = 3.3f;
        private const float BlockLeadPerSpeed = 0.16f;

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
                    if (blocker == null || !blocker.IsOnRink) continue;
                    float ds = blocker.UnwrappedS - skater.UnwrappedS;
                    if (ds < -0.9f || ds > 14f) continue;

                    float lateralGap = Mathf.Abs(blocker.Lateral - lane);
                    if (lateralGap < 2.1f)
                    {
                        danger += (1f - Mathf.Clamp01(ds / 14f)) * (1f - lateralGap / 2.4f) + 0.35f;
                    }
                }

                // Prefer the inside line a little, and commit to a gap when one is clearly open.
                float cost = danger - lane * 0.014f + Mathf.Abs(lane - skater.Lateral) * 0.04f;
                if (cost < bestCost)
                {
                    bestCost = cost;
                    bestLane = lane;
                }
            }

            float steerOffset = Mathf.Atan2(bestLane - skater.Lateral, 3.0f) * Mathf.Rad2Deg;
            steerOffset = Mathf.Clamp(steerOffset, -60f, 60f);
            SkaterInput input = BuildSteer(skater, tangent + steerOffset, 1f);

            // Dash when a blocker is close and in the way, or dash down an open gap.
            bool blockerClose = false;
            for (int slot = 1; slot <= 4; slot++)
            {
                Skater blocker = game.GetSkater(opposingTeam, slot);
                if (blocker == null || !blocker.IsOnRink) continue;
                float ds = blocker.UnwrappedS - skater.UnwrappedS;
                if (ds > 0.45f && ds < 8.5f && Mathf.Abs(blocker.Lateral - skater.Lateral) < 2.1f)
                {
                    blockerClose = true;
                    break;
                }
            }

            if (skater.DashCooldown <= 0f && !skater.IsBoosted)
            {
                if ((blockerClose && skater.Speed > 6.5f) ||
                    (!blockerClose && skater.Speed > 13f && game.IsInPack(skater)))
                {
                    input.DashPressed = true;
                }
            }

            return input;
        }

        private static SkaterInput ThinkBlocker(DerbyGame game, DerbyTrack track, Skater skater)
        {
            TeamId opposingTeam = Other(skater.Team);
            Skater opposingJammer = game.GetJammer(opposingTeam);
            if (opposingJammer != null && !opposingJammer.IsOnRink) opposingJammer = null;
            SkaterInput input;
            int formation = Mathf.Clamp(skater.FormationSlot, 0, 3);

            if (!game.IsInPack(skater))
            {
                // Out of the engagement zone: rejoin the pack instead of chasing the play.
                float lane = Mathf.Clamp(WallLaneOffsets[formation], -LateralLimit, LateralLimit);
                input = SeekTrackPoint(track, skater, game.PackCenterUnwrapped, lane, 5.5f, true);
            }
            else if (opposingJammer != null)
            {
                float ds = opposingJammer.UnwrappedS - skater.UnwrappedS; // > 0: jammer ahead of blocker
                bool jammerNear = ds > -11f && ds < 11f;
                float lead = BlockLeadBase + Mathf.Max(0f, opposingJammer.Speed) * BlockLeadPerSpeed;

                if (jammerNear)
                {
                    // Attack the jammer: pick the lane he is in, skate into the gap in front
                    // of him, then wall him with the body and hit with the block.
                    float lane = Mathf.Clamp(
                        opposingJammer.Lateral + BlockLaneOffsets[formation],
                        -LateralLimit,
                        LateralLimit);
                    float targetS = opposingJammer.UnwrappedS + lead + BlockLeadExtra[formation];
                    bool allowDash = ds > 2.5f || Mathf.Abs(lane - skater.Lateral) > 2.4f;
                    input = SeekTrackPoint(track, skater, targetS, lane, 3.5f, allowDash);
                }
                else
                {
                    // Jammer is far away: hold a wall in front of him, kept near the pack.
                    float lane = Mathf.Clamp(DefenseLanes[formation], -LateralLimit, LateralLimit);
                    float targetS = opposingJammer.UnwrappedS + lead + BlockLeadExtra[formation];
                    float cap = game.PackCenterUnwrapped + 7f;
                    float floor = game.PackCenterUnwrapped - 7f;
                    targetS = Mathf.Clamp(targetS, floor, cap);
                    input = SeekTrackPoint(track, skater, targetS, lane, 8.0f, false);
                }
            }
            else
            {
                float lane = Mathf.Clamp(DefenseLanes[formation], -LateralLimit, LateralLimit);
                input = SeekTrackPoint(track, skater, skater.UnwrappedS + 4.4f, lane, 7.0f, false);
            }

            AddBlockIfPossible(game, skater, ref input);
            return input;
        }

        private static SkaterInput ThinkWall(DerbyGame game, DerbyTrack track, Skater skater, TeamPlayState play)
        {
            Skater opposingJammer = game.GetJammer(Other(skater.Team));
            if (opposingJammer == null || !opposingJammer.IsOnRink) return new SkaterInput();

            float center = Mathf.Clamp(
                opposingJammer.Lateral,
                -DerbyConstants.WallLaneCenterLimit,
                DerbyConstants.WallLaneCenterLimit);
            bool isPivot = skater == play.WallA;
            float lane = Mathf.Clamp(
                center + (isPivot ? -DerbyConstants.WallLaneHalfSeparation : DerbyConstants.WallLaneHalfSeparation),
                -LateralLimit,
                LateralLimit);
            // The pivot leads the wall a little; his partner closes the other half of the lane.
            float targetS = opposingJammer.UnwrappedS + DerbyConstants.WallLead + (isPivot ? 0.9f : 0f);

            SkaterInput input = SeekTrackPoint(track, skater, targetS, lane, 5.5f, true);
            AddBlockIfPossible(game, skater, ref input);
            return input;
        }

        private static SkaterInput ThinkWaterfall(DerbyGame game, DerbyTrack track, Skater skater)
        {
            Skater opposingJammer = game.GetJammer(Other(skater.Team));
            if (opposingJammer == null || !opposingJammer.IsOnRink) return new SkaterInput();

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
                if (opponent == null || !opponent.IsOnRink) continue;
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
