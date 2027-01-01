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
        // Lanes across the skating lane (lateral: negative = inside, positive = outside).
        // Pass 9: more lanes so the jammer can pick the gap between two blockers.
        // Pass 10: lane positions scale with the wider rink.
        private const float S = DerbyConstants.RinkScale;
        private static readonly float[] JammerLanes = { -6.2f * S, -4.2f * S, -2.1f * S, 0f, 2.1f * S, 4.2f * S, 6.2f * S };
        private static readonly float[] WallLaneOffsets = { -4.6f * S, -1.6f * S, 1.6f * S, 4.6f * S };
        private static readonly float[] DefenseLanes = { -6.0f * S, -3.4f * S, -1.0f * S, 1.2f * S };

        // Wall lanes around the opposing jammer's lane, per formation slot (0 = pivot, 1..3 = blockers).
        private static readonly float[] BlockLaneOffsets = { 0f, -2.4f * S, 2.4f * S, 0f };
        // How much further ahead of the jammer each defender sets up. The pivot leads.
        private static readonly float[] BlockLeadExtra = { 1.3f * S, 0f, 0f, -1.7f * S };

        private const float BlockLeadBase = 3.3f;
        private const float BlockLeadPerSpeed = 0.16f;

        public static SkaterInput Think(DerbyGame game, DerbyTrack track, Skater skater)
        {
            if (skater.OutOfBounds) return ThinkReEnter(game, track, skater);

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

            // Pass 9: on Easy the AI jammer does not dash, so the player's blockers can stop her.
            if (game.Difficulty != DerbyDifficulty.Easy && skater.DashCooldown <= 0f && !skater.IsBoosted)
            {
                if ((blockerClose && skater.Speed > 6.5f) ||
                    (!blockerClose && skater.Speed > 13f && game.IsInPack(skater)))
                {
                    input.DashPressed = true;
                }
            }

            // Pass 5: use a movement power (leap or mist dash) to burst down the lane.
            if (skater.PowerReady && (skater.PowerKind == MonsterPower.Leap || skater.PowerKind == MonsterPower.MistDash))
            {
                if (blockerClose || skater.Speed > 5f)
                {
                    input.PowerPressed = true;
                }
            }

            return input;
        }

        private static SkaterInput ThinkBlocker(DerbyGame game, DerbyTrack track, Skater skater)
        {
            TeamId opposingTeam = Other(skater.Team);
            DerbyDifficulty difficulty = game.Difficulty;
            Skater opposingJammer = game.GetJammer(opposingTeam);
            if (opposingJammer != null && (!opposingJammer.IsOnRink || opposingJammer.OutOfBounds)) opposingJammer = null;
            SkaterInput input;
            int formation = Mathf.Clamp(skater.FormationSlot, 0, 3);
            bool inPack = game.IsInPack(skater);

            float jammerDs = opposingJammer != null ? opposingJammer.UnwrappedS - skater.UnwrappedS : 99f;
            float lateralGap = opposingJammer != null ? Mathf.Abs(opposingJammer.Lateral - skater.Lateral) : 99f;
            // Pass 9: a blocker only slows or angles in to block when the jammer is close.
            bool jammerNear = opposingJammer != null &&
                jammerDs > -6f && jammerDs < DerbyAI.EngageRange(difficulty) && lateralGap < 8f;

            if (!inPack && !jammerNear)
            {
                // Out of the engagement zone and the jammer is far: rejoin the pack.
                float lane = Mathf.Clamp(WallLaneOffsets[formation], -LateralLimit, LateralLimit);
                input = SeekTrackPoint(track, skater, game.PackCenterUnwrapped, lane, 5.5f, true);
                input.CruiseSpeed = DerbyFlow.BlockerCruiseSpeed(false);
            }
            else if (jammerNear)
            {
                // Pass 9: angle in to block. Line up a hit at speed. If the jammer is near the
                // inside line, come from her outside and drive her into the infield.
                bool shoveOut = DerbyAI.ShouldShoveOut(opposingJammer.Lateral);
                float offset = shoveOut ? 1.8f : BlockLaneOffsets[formation];
                float lane = Mathf.Clamp(opposingJammer.Lateral + offset, -LateralLimit, LateralLimit);
                float lead = DerbyAI.InterceptLead(opposingJammer.Speed) + BlockLeadExtra[formation] * 0.6f;
                if (difficulty == DerbyDifficulty.Easy) lead *= 0.8f;
                float targetS = opposingJammer.UnwrappedS + lead;
                targetS = Mathf.Clamp(targetS, game.PackCenterUnwrapped - 8f, game.PackCenterUnwrapped + 8f);
                bool allowDash = difficulty != DerbyDifficulty.Easy && (jammerDs > 2.0f || Mathf.Abs(lane - skater.Lateral) > 2.2f);
                input = SeekTrackPoint(track, skater, targetS, lane, 3.0f, allowDash);
                // Slow down to block, but keep moving so the pack never parks.
                input.CruiseSpeed = DerbyFlow.BlockerCruiseSpeed(true);
            }
            else
            {
                // Pass 9: the pack never parks. Keep skating around the oval in the formation
                // lane. Behind the pack centre push on; ahead of it ease back to cruise pace.
                float lane = Mathf.Clamp(DefenseLanes[formation], -LateralLimit, LateralLimit);
                float targetS = skater.UnwrappedS + 6f;
                input = SeekTrackPoint(track, skater, targetS, lane, 99f, false);
                float dsPack = game.PackCenterUnwrapped - skater.UnwrappedS;
                if (dsPack < -4f) input.Throttle = 0f;
                input.CruiseSpeed = DerbyFlow.BlockerCruiseSpeed(false);
            }

            AddBlockIfPossible(game, skater, ref input);
            AddDirtyIfPossible(game, skater, opposingJammer, ref input);
            AddPowerIfPossible(game, skater, opposingJammer, ref input);
            return input;
        }

        private static SkaterInput ThinkReEnter(DerbyGame game, DerbyTrack track, Skater skater)
        {
            // Out of bounds: re-enter behind the exit point to avoid cutting the track.
            float targetS = skater.OutExitS - DerbyConstants.InfieldReEnterTargetBehind;
            return SeekTrackPoint(track, skater, targetS, -2.0f, 99f, false);
        }

        /// <summary>Pass 5: AI checks the ref's cone and holds off a dirty move when watched.</summary>
        private static void AddDirtyIfPossible(DerbyGame game, Skater skater, Skater target, ref SkaterInput input)
        {
            if (target == null || input.Dirty != DirtyMove.None) return;
            Vector3 to = target.GroundPosition - skater.GroundPosition;
            to.y = 0f;
            float distance = to.magnitude;
            bool refSees = game.RefSees(target.GroundPosition);

            if (DerbyAI.CanSneakDirtyMove(refSees, distance, DerbyConstants.ElbowRange, skater.ElbowCooldown) &&
                Vector3.Dot(skater.Forward, to / Mathf.Max(distance, 0.001f)) > 0.1f)
            {
                input.Dirty = DirtyMove.Elbow;
                return;
            }
            if (DerbyAI.CanSneakDirtyMove(refSees, distance, DerbyConstants.TripRange, skater.TripCooldown) &&
                Vector3.Dot(skater.Forward, to / Mathf.Max(distance, 0.001f)) > 0.1f)
            {
                input.Dirty = DirtyMove.Trip;
            }
        }

        /// <summary>Pass 5: AI sneaks offensive powers when the ref is not looking.</summary>
        private static void AddPowerIfPossible(DerbyGame game, Skater skater, Skater target, ref SkaterInput input)
        {
            if (!skater.PowerReady) return;
            MonsterPower power = skater.PowerKind;
            if (power == MonsterPower.None) return;
            TeamId opposingTeam = Other(skater.Team);

            if (power == MonsterPower.Shove || power == MonsterPower.StickyWrap || power == MonsterPower.ShoulderCharge)
            {
                if (target == null) return;
                float range = power == MonsterPower.Shove ? DerbyConstants.PowerShoveRange
                    : (power == MonsterPower.StickyWrap ? DerbyConstants.PowerStickyRange : DerbyConstants.PowerChargeRange);
                Vector3 to = target.GroundPosition - skater.GroundPosition;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance > range) return;
                if (distance > 0.001f && Vector3.Dot(skater.Forward, to / distance) < 0.2f) return;
                bool refSees = game.RefSees(target.GroundPosition);
                if (!refSees || (power == MonsterPower.Shove && DerbyAI.ShouldShoveOut(target.Lateral)))
                {
                    input.PowerPressed = true;
                }
                return;
            }

            if (power == MonsterPower.Dust || power == MonsterPower.WingFlick)
            {
                float range = power == MonsterPower.Dust ? DerbyConstants.PowerDustRange : DerbyConstants.PowerWingRange;
                for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
                {
                    Skater opponent = game.GetSkater(opposingTeam, slot);
                    if (opponent == null || !opponent.IsOnRink) continue;
                    if ((opponent.GroundPosition - skater.GroundPosition).sqrMagnitude > range * range) continue;
                    if (!game.RefSees(opponent.GroundPosition))
                    {
                        input.PowerPressed = true;
                        return;
                    }
                }
            }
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
            float range = DerbyConstants.BlockRange * 0.95f * DerbyAI.BlockRangeScale(game.Difficulty);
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
