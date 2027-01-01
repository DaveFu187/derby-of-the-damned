#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace DerbyOfTheDamned.EditorTools
{
    /// <summary>
    /// Headless checks for the WFTDA track scale, camera-relative movement math,
    /// scoring pass math and isometric camera fit. Run from the menu
    /// Derby > Run Slice Checks, or in batch mode:
    /// Unity -batchMode -quit -projectPath . -executeMethod DerbyOfTheDamned.EditorTools.DerbySliceChecks.RunBatch
    /// </summary>
    public static class DerbySliceChecks
    {
        private static readonly List<string> Failures = new List<string>();
        private static int _passed;

        private static void Check(bool condition, string label)
        {
            if (condition)
            {
                _passed++;
            }
            else
            {
                Failures.Add(label);
                Debug.LogError("DERBY CHECK FAIL: " + label);
            }
        }

        private static void CheckNear(float actual, float expected, float tolerance, string label)
        {
            Check(Mathf.Abs(actual - expected) <= tolerance, label + " (got " + actual + ", want " + expected + ")");
        }

        [MenuItem("Derby/Run Slice Checks")]
        public static void RunFromMenu()
        {
            Run();
        }

        public static void RunBatch()
        {
            bool ok = Run();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool Run()
        {
            Failures.Clear();
            _passed = 0;

            CheckTrackDimensions();
            CheckTrackGeometry();
            CheckStartPositions();
            CheckCameraRelativeMovement();
            CheckScoringMath();
            CheckCameraFit();
            CheckTutorialContent();
            CheckMovementFeel();
            CheckWhipBoost();
            CheckSprintStamina();
            CheckRosterArt();
            CheckRostersAndSubs();
            CheckRefereeCone();
            CheckDirtyMovesAndFouls();
            CheckWallCollision();
            CheckBlitzPaceAndLaunch();
            CheckHarderAi();
            CheckRailSlam();
            CheckOutOfBounds();
            CheckMonsterPowers();
            CheckArmBreak();
            CheckForwardAlwaysForward();
            CheckMomentumGlide();
            CheckMouseOrbitCamera();
            CheckDirtyHitReach();
            CheckPitEntry();
            CheckMouseAndPadBindings();
            CheckAnimationStrips();
            CheckPass9Flow();
            CheckNoDuplicateMonstersOnTeam();
            CheckCameraFollowsFacing();
            CheckPass9Controls();
            CheckPass10RinkScale();
            CheckPass10Pump();

            Debug.Log("DERBY CHECKS: " + _passed + " passed, " + Failures.Count + " failed.");
            for (int i = 0; i < Failures.Count; i++)
            {
                Debug.LogError("DERBY CHECK FAILED: " + Failures[i]);
            }
            return Failures.Count == 0;
        }

        // ---------- 1. WFTDA track scale ----------
        private static void CheckTrackDimensions()
        {
            DerbyTrack track = new DerbyTrack();

            // Pass 10: the whole rink is scaled up together by RinkScale (1.35).
            float s = DerbyConstants.RinkScale;
            CheckNear(s, 1.35f, 0.001f, "Pass 10: rink scale is 1.35");
            CheckNear(DerbyConstants.TrackHalfStraight * 2f, 35f * s, 0.001f, "Straights scale with the rink (35 x 1.35 ft)");
            CheckNear(DerbyConstants.InnerArcRadius, 12.5f * s, 0.001f, "Inside arc radius scales (12.5 x 1.35 ft)");
            CheckNear(DerbyConstants.OuterArcRadius, 32.5f * s, 0.001f, "Outside arc radius scales (32.5 x 1.35 ft)");
            CheckNear(DerbyConstants.TrackRadius, 22.5f * s, 0.001f, "Centerline radius scales (22.5 x 1.35 ft)");
            CheckNear(DerbyConstants.TrackWidth, 20f * s, 0.001f, "Track lane scales to 27 ft wide");
            Check(DerbyConstants.TrackWidth > 20f, "Pass 10 widens the skating lane past Pass 6 (" + DerbyConstants.TrackWidth + " ft)");
            CheckNear(DerbyConstants.TrackHalfWidth, 10f * s, 0.001f, "Half lane is 13.5 ft");
            CheckNear(DerbyConstants.JammerLineBehindPivot, 30f * s, 0.001f, "Jammer line scales to 40.5 ft behind the pivot line");

            float expectedLength = 4f * (17.5f * s) + 2f * Mathf.PI * (22.5f * s);
            CheckNear(track.Length, expectedLength, 0.01f, "Centerline length = 4*halfStraight + 2*pi*trackRadius");
            CheckNear(track.Length, 211.37f * s, 0.1f, "Centerline length scales to about " + (211.37f * s).ToString("0.0") + " ft");

            float insidePerimeter = 4f * (17.5f * s) + 2f * Mathf.PI * (12.5f * s);
            CheckNear(insidePerimeter, 148.54f * s, 0.1f, "Inside perimeter scales to about 200.5 ft");

            float footprintLength = 35f * s + 2f * 32.5f * s;
            float footprintWidth = 2f * 32.5f * s;
            CheckNear(footprintLength, 100f * s, 0.001f, "Track footprint scales to 135 ft long");
            CheckNear(footprintWidth, 65f * s, 0.001f, "Track footprint scales to 87.75 ft wide");
            CheckNear(DerbyConstants.OfficialsLane, 10f * s, 0.001f, "Officials lane scales to 13.5 ft");
            CheckNear(footprintLength + 2f * DerbyConstants.OfficialsLane, 120f * s, 0.001f, "Padded footprint scales to 162 ft long");
            CheckNear(footprintWidth + 2f * DerbyConstants.OfficialsLane, 85f * s, 0.001f, "Padded footprint scales to 114.75 ft wide");
            CheckNear(DerbyConstants.FloorWidth, 240f * s, 0.001f, "Floor slab scales with the rink (324 ft)");
            CheckNear(DerbyConstants.FloorDepth, 180f * s, 0.001f, "Floor slab depth scales with the rink (243 ft)");
            CheckNear(DerbyConstants.RinkLipHeight, 2.5f * s, 0.001f, "Rail lip height scales with the rink");

            // Pivot line at s=0, jammer line scaled behind it along the track.
            float jammerLineS = track.Length - DerbyConstants.JammerLineBehindPivot;
            float gap = DerbyTrack.WrapDelta(0f - jammerLineS, track.Length);
            CheckNear(gap, 30f * s, 0.01f, "Distance along the track from jammer line to pivot line scales to 40.5 ft");
            Check(jammerLineS > 0f && jammerLineS < track.Length, "Jammer line sits inside the track loop");
        }

        // ---------- 2. Track geometry sanity ----------
        private static void CheckTrackGeometry()
        {
            DerbyTrack track = new DerbyTrack();
            float limit = DerbyConstants.TrackHalfWidth - DerbyConstants.TrackEdgeMargin;

            for (int i = 0; i < 64; i++)
            {
                float s = track.Length * i / 64f;
                float lateral = Mathf.Lerp(-limit, limit, (i % 5) / 4f);
                Vector3 p = track.PositionAt(s, lateral);
                float wrappedS;
                float projectedLateral;
                track.Project(p, out wrappedS, out projectedLateral);

                float ds = Mathf.Abs(DerbyTrack.WrapDelta(wrappedS - s, track.Length));
                Check(ds < 0.05f, "Project round-trips s at sample " + i);
                Check(Mathf.Abs(projectedLateral - lateral) < 0.05f, "Project round-trips lateral at sample " + i);

                Vector3 tangent = track.TangentAt(s);
                CheckNear(tangent.magnitude, 1f, 0.001f, "Tangent is unit length at sample " + i);
            }

            // Arc radii: mid of the right turn is s = 2L + ArcLength/2, phi = 0 -> point at (L + radius, 0).
            float arcLength = Mathf.PI * DerbyConstants.TrackRadius;
            float arcMid = 2f * DerbyConstants.TrackHalfStraight + arcLength * 0.5f;
            Vector3 inner = track.PositionAt(arcMid, -DerbyConstants.TrackHalfWidth);
            Vector3 outer = track.PositionAt(arcMid, DerbyConstants.TrackHalfWidth);
            CheckNear(inner.x - DerbyConstants.TrackHalfStraight, 12.5f * DerbyConstants.RinkScale, 0.01f, "Inside arc radius at the turn scales (16.875 ft)");
            CheckNear(outer.x - DerbyConstants.TrackHalfStraight, 32.5f * DerbyConstants.RinkScale, 0.01f, "Outside arc radius at the turn scales (43.875 ft)");
            CheckNear(outer.x - inner.x, 20f * DerbyConstants.RinkScale, 0.01f, "Lane width through the turn scales to 27 ft");

            // Counter-clockwise travel: tangent on the bottom straight is +X.
            Vector3 bottomTangent = track.TangentAt(1f);
            CheckNear(bottomTangent.x, 1f, 0.001f, "Bottom straight travels +X");
        }

        // ---------- 3. Start positions on the scaled rink ----------
        private static void CheckStartPositions()
        {
            DerbyTrack track = new DerbyTrack();
            float s = DerbyConstants.RinkScale;
            float[,] startS = { { -32f * s, 6f * s, 3f * s, 3f * s, 6f * s }, { -34f * s, 6f * s, 3f * s, 3f * s, 6f * s } };
            float[,] startLateral = { { -1.0f * s, -0.9f * s, -2.5f * s, 0.9f * s, 2.5f * s }, { 1.0f * s, 0.9f * s, -0.9f * s, 2.5f * s, -2.5f * s } };
            float limit = DerbyConstants.TrackHalfWidth - DerbyConstants.TrackEdgeMargin;

            for (int t = 0; t < 2; t++)
            {
                for (int slot = 0; slot < 5; slot++)
                {
                    float lateral = startLateral[t, slot];
                    Check(Mathf.Abs(lateral) <= limit, "Start lateral inside lane t" + t + " slot" + slot);

                    if (slot == 0)
                    {
                        float behind = DerbyTrack.WrapDelta(-DerbyConstants.JammerLineBehindPivot, startS[t, slot]);
                        Check(behind > 0f, "Jammer starts behind the jammer line t" + t);
                    }
                    else
                    {
                        Check(startS[t, slot] > 0f, "Pack starts ahead of the pivot line t" + t + " slot" + slot);
                    }
                }
            }

            // All ten start positions are at least the minimum skater separation apart.
            for (int ta = 0; ta < 2; ta++)
            {
                for (int sa = 0; sa < 5; sa++)
                {
                    Vector3 pa = track.PositionAt(startS[ta, sa], startLateral[ta, sa]);
                    for (int tb = ta; tb < 2; tb++)
                    {
                        for (int sb = tb == ta ? sa + 1 : 0; sb < 5; sb++)
                        {
                            Vector3 pb = track.PositionAt(startS[tb, sb], startLateral[tb, sb]);
                            Check(Vector3.Distance(pa, pb) >= DerbyConstants.SkaterMinSeparation,
                                "Start separation t" + ta + "s" + sa + " vs t" + tb + "s" + sb);
                        }
                    }
                }
            }
        }

        // ---------- 4. Camera-relative movement ----------
        private static void CheckCameraRelativeMovement()
        {
            // Test with the real scene camera rotation and with a second rotation.
            Quaternion[] rotations =
            {
                Quaternion.Euler(DerbyConstants.CameraPitchDegrees, DerbyConstants.CameraYawDegrees, 0f),
                Quaternion.Euler(50f, 0f, 0f),
                Quaternion.Euler(35f, 120f, 0f)
            };

            for (int r = 0; r < rotations.Length; r++)
            {
                Quaternion rotation = rotations[r];
                Vector3 camUp = rotation * Vector3.up;
                Vector3 camRight = rotation * Vector3.right;
                Vector3 camForward = rotation * Vector3.forward;

                Vector3 upFlat = DerbyControls.ScreenUpFlat(rotation);
                Vector3 rightFlat = DerbyControls.ScreenRightFlat(rotation);

                CheckNear(upFlat.y, 0f, 0.0001f, "Screen up is flat r" + r);
                CheckNear(rightFlat.y, 0f, 0.0001f, "Screen right is flat r" + r);
                CheckNear(upFlat.magnitude, 1f, 0.001f, "Screen up is unit r" + r);
                CheckNear(rightFlat.magnitude, 1f, 0.001f, "Screen right is unit r" + r);

                // Screen up really moves toward the top of the screen, and not downward.
                Check(Vector3.Dot(upFlat, camUp) > 0f, "Pressing up moves toward the top of the screen r" + r);
                Check(Vector3.Dot(rightFlat, camRight) > 0f, "Pressing right moves toward screen right r" + r);

                // The camera looks down into the rink: its forward vector has a negative Y, and
                // its flat projection points to the top of the screen. Screen up must match that.
                Check(camForward.y < -0.1f, "Camera forward points down into the rink r" + r);
                Vector3 forwardFlat = Vector3.ProjectOnPlane(camForward, Vector3.up).normalized;
                Check(Vector3.Dot(upFlat, forwardFlat) > 0.99f, "Screen up matches the flat camera forward r" + r);

                // Up and right are perpendicular on the rink.
                CheckNear(Vector3.Dot(upFlat, rightFlat), 0f, 0.001f, "Screen up and right are perpendicular r" + r);

                // W: screen up only. Check in camera space: x ~ 0, y > 0.
                Vector3 w = DerbyControls.CameraRelativeDirection(rotation, 0f, 1f);
                CheckNear(Vector3.Dot(w, camRight), 0f, 0.001f, "W has no sideways screen drift r" + r);
                Check(Vector3.Dot(w, camUp) > 0.3f, "W goes up the screen r" + r);

                // D: screen right only.
                Vector3 d = DerbyControls.CameraRelativeDirection(rotation, 1f, 0f);
                Check(Vector3.Dot(d, camRight) > 0.3f, "D goes right on the screen r" + r);
                CheckNear(Vector3.Dot(d, camUp), 0f, 0.001f, "D has no vertical screen drift r" + r);

                // S and A are the exact opposites.
                Vector3 s = DerbyControls.CameraRelativeDirection(rotation, 0f, -1f);
                Vector3 a = DerbyControls.CameraRelativeDirection(rotation, -1f, 0f);
                Check(Vector3.Dot(s, w) < -0.99f, "S is opposite W r" + r);
                Check(Vector3.Dot(a, d) < -0.99f, "A is opposite D r" + r);
                Check(Vector3.Dot(a, camRight) < -0.3f, "A goes left on the screen r" + r);

                // Diagonals are normalized and between the axes.
                Vector3 wd = DerbyControls.CameraRelativeDirection(rotation, 1f, 1f);
                CheckNear(wd.magnitude, 1f, 0.001f, "Diagonal is unit length r" + r);
                Check(Vector3.Dot(wd, camRight) > 0.3f && Vector3.Dot(wd, camUp) > 0.2f, "W+D goes up-right on the screen r" + r);

                // No keys = no movement.
                Vector3 none = DerbyControls.CameraRelativeDirection(rotation, 0f, 0f);
                CheckNear(none.magnitude, 0f, 0.0001f, "No keys gives zero direction r" + r);
            }

            // Explicit numbers for the real scene camera (pitch 35, yaw 45).
            // Screen up flat is (+0.707, 0, +0.707), screen right is (+0.707, 0, -0.707).
            Quaternion sceneRotation = Quaternion.Euler(35f, 45f, 0f);
            Vector3 sceneUp = DerbyControls.ScreenUpFlat(sceneRotation);
            Vector3 sceneRight = DerbyControls.ScreenRightFlat(sceneRotation);
            CheckNear(sceneUp.x, 0.7071f, 0.001f, "Scene camera screen up X = +0.707");
            CheckNear(sceneUp.z, 0.7071f, 0.001f, "Scene camera screen up Z = +0.707");
            CheckNear(sceneRight.x, 0.7071f, 0.001f, "Scene camera screen right X = +0.707");
            CheckNear(sceneRight.z, -0.7071f, 0.001f, "Scene camera screen right Z = -0.707");

            // A skater driven by W actually moves up the screen in world space.
            Vector3 start = new Vector3(0f, 0f, 0f);
            Vector3 moved = start + DerbyControls.CameraRelativeDirection(sceneRotation, 0f, 1f) * 10f;
            Vector3 screenOffset = moved - start;
            Check(Vector3.Dot(screenOffset, sceneRotation * Vector3.up) > 5f, "W moves a skater up the screen in the scene camera");
            Check(Vector3.Dot(screenOffset, sceneRotation * Vector3.right) < 0.01f, "W does not drift sideways in the scene camera");
        }

        // ---------- 5. Scoring pass math on the new track length ----------
        private static void CheckScoringMath()
        {
            DerbyTrack track = new DerbyTrack();
            float length = track.Length;

            // Start: jammer at -32, first pack skater at +3. Relative progress is negative.
            float relative = -32f - 3f;
            int tier = DerbyScoring.PassTier(relative, length);
            Check(tier == -1, "Jammer starts one tier behind the pack");

            // Passing the first opponent crosses relative = 0 (tier goes from -1 to 0).
            int next = DerbyScoring.PassTier(0.5f, length);
            Check(DerbyScoring.IsPassEvent(tier, next), "Crossing relative 0 is an initial pass");
            tier = next;

            // Re-passing after losing a place: relative dips below 0, then crosses back.
            int lost = DerbyScoring.PassTier(-1f, length);
            Check(DerbyScoring.IsLossEvent(tier, lost), "Dropping behind relative 0 is a loss event");
            int regained = DerbyScoring.PassTier(0.2f, length);
            Check(DerbyScoring.IsPassEvent(lost, regained), "Re-crossing relative 0 is a clean re-pass");

            // Next lap: crossing relative = trackLength is the first scoring pass.
            int lap1 = DerbyScoring.PassTier(length * 1.01f, length);
            Check(DerbyScoring.IsPassEvent(0, lap1), "Crossing relative = track length is a scoring pass");
            Check(lap1 == 1, "A full lap puts the jammer on tier 1");

            // Simulate one full scoring trip with 4 opponents spread over 14 ft.
            float jammerS = 0f;
            float[] opponents = { 3f, 8f, 12f, 5f };
            bool[] passed = new bool[4];
            float[] prevRel = new float[4];
            int points = 0;
            for (int i = 0; i < 4; i++)
            {
                prevRel[i] = jammerS - opponents[i];
            }

            // Advance the jammer 2.5 laps in small steps. Trip 0 (first lap) scores nothing;
            // trip 1 (the second lap) scores at most 1 point per opponent.
            int trip = 0;
            int tripPasses = 0;
            int initialPassed = 0;
            bool[] initialFlags = new bool[4];
            float step = 0.25f;
            for (float moved = 0f; moved < length * 2.5f; moved += step)
            {
                jammerS += step;
                for (int i = 0; i < 4; i++)
                {
                    float rel = jammerS - opponents[i];
                    int prevTier = DerbyScoring.PassTier(prevRel[i], length);
                    int curTier = DerbyScoring.PassTier(rel, length);
                    if (DerbyScoring.IsPassEvent(prevTier, curTier))
                    {
                        if (trip == 0)
                        {
                            // Only the crossing at relative 0 is the initial pass; a later
                            // crossing on the same trip is already a scoring pass.
                            if (curTier == 0 && !initialFlags[i])
                            {
                                initialFlags[i] = true;
                                initialPassed++;
                                if (initialPassed == 4)
                                {
                                    trip = 1;
                                    tripPasses = 0;
                                    for (int k = 0; k < 4; k++) passed[k] = false;
                                    initialPassed = 0;
                                }
                                prevRel[i] = rel;
                                continue;
                            }
                        }
                        if (trip > 0 && !passed[i])
                        {
                            passed[i] = true;
                            tripPasses++;
                            points++;
                            if (tripPasses == 4)
                            {
                                trip++;
                                tripPasses = 0;
                                for (int k = 0; k < 4; k++) passed[k] = false;
                            }
                        }
                    }
                    else if (DerbyScoring.IsLossEvent(prevTier, curTier) && trip == 0 && curTier < 0)
                    {
                        initialFlags[i] = false;
                    }
                    prevRel[i] = rel;
                }
            }

            // Starting just behind the pack: initial pass of 4 scores nothing. Then two full
            // scoring laps inside 2.5 laps: 4 + 4 = 8 points, and the trip advances to 3.
            Check(points == 8, "2.5 laps from start scores exactly 8 points (got " + points + ")");
            Check(trip == 3, "Scoring trip advances after all four opponents are passed");
        }

        // ---------- 6. Isometric camera fit ----------
        private static void CheckCameraFit()
        {
            Quaternion rotation = Quaternion.Euler(DerbyConstants.CameraPitchDegrees, DerbyConstants.CameraYawDegrees, 0f);
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;

            float halfX = DerbyTrack.L + DerbyConstants.OuterArcRadius + DerbyConstants.OfficialsLane;
            float halfZ = DerbyConstants.OuterArcRadius + DerbyConstants.OfficialsLane;
            float maxX = 0f;
            float maxY = 0f;

            for (int ix = -1; ix <= 1; ix += 2)
            {
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    for (int iy = 0; iy < 2; iy++)
                    {
                        float y = iy == 0 ? -DerbyConstants.RinkLipHeight : 7.5f;
                        Vector3 p = new Vector3(ix * halfX, y, iz * halfZ);
                        maxX = Mathf.Max(maxX, Mathf.Abs(Vector3.Dot(p, right)));
                        maxY = Mathf.Max(maxY, Mathf.Abs(Vector3.Dot(p, up)));
                    }
                }
            }

            float[] aspects = { 16f / 9f, 4f / 3f, 21f / 9f };
            for (int i = 0; i < aspects.Length; i++)
            {
                float full = Mathf.Max(maxY, maxX / aspects[i]) + DerbyConstants.CameraFitPadding;
                float size = full * DerbyConstants.CameraZoom;
                Check(size < full, "Camera is zoomed in at aspect " + aspects[i]);
                Check(size > full * 0.7f, "Camera zoom keeps most of the rink in view at aspect " + aspects[i]);
            }

            // Pass 7: ortho size is 20 to 25 percent smaller than the full-rink fit.
            float full169 = Mathf.Max(maxY, maxX / (16f / 9f)) + DerbyConstants.CameraFitPadding;
            float size169 = full169 * DerbyConstants.CameraZoom;
            Check(size169 > 40f && size169 < 100f, "Ortho size for the zoomed rink is sane (" + size169 + ")");
            CheckNear(DerbyConstants.CameraDistance, 234f * DerbyConstants.RinkScale, 0.001f, "Camera distance scales with the rink");
            CheckNear(DerbyConstants.CameraFitPadding, 3f * DerbyConstants.RinkScale, 0.001f, "Camera fit padding scales with the rink");
            Check(size169 < full169 * 0.82f && size169 > full169 * 0.72f, "Camera is about 20 to 25 percent closer (" + size169 + " vs " + full169 + ")");

            // Isometric angle: camera looks down, yaw 45.
            Vector3 forward = rotation * Vector3.forward;
            Check(forward.y < -0.35f, "Camera looks down at the rink");
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            CheckNear(yaw, 45f, 0.01f, "Camera yaw is 45 degrees");
            float pitch = -Mathf.Asin(forward.y) * Mathf.Rad2Deg;
            Check(pitch >= 25f && pitch <= 30f, "Camera pitch is a lower isometric view (25 to 30 degrees, got " + pitch + ")");
            CheckNear(pitch, DerbyConstants.CameraPitchDegrees, 0.01f, "Camera pitch matches the constant");
        }

        // ---------- 7. Tutorial content ----------
        private static void CheckTutorialContent()
        {
            Check(DerbyConstants.TutorialStepCount == 6, "Tutorial has 6 steps (a to f)");
            Check(!string.IsNullOrEmpty(DerbyConstants.TutorialSeenKey), "Tutorial save flag has a key");
        }

        // ---------- 8. Player movement feel ----------
        private static void CheckMovementFeel()
        {
            float turnRate = DerbyConstants.PlayerTurnRateDegrees;
            Check(turnRate >= 500f, "Pass 9: player turn rate is quicker (" + turnRate + " deg/s)");
            Check(DerbyConstants.PumpPushPerTap > 0f, "Pass 10: every pump tap pushes speed (" + DerbyConstants.PumpPushPerTap + " ft/s)");
            Check(DerbyConstants.PlayerPumpDrag < DerbyConstants.PlayerCoastDeceleration,
                "Pass 10: holding a direction glides longer than coasting with no input");

            // Heading turns smoothly toward the key direction instead of snapping.
            float dt = 1f / 60f;
            float heading = DerbyControls.TurnHeading(0f, 90f, turnRate, dt);
            Check(heading > 0f && heading < 90f, "Player heading turns smoothly, not instantly (got " + heading + ")");
            CheckNear(heading, turnRate * dt, 0.01f, "Turn step matches the turn rate");

            // A 90 degree turn finishes in a fraction of a second.
            int frames = 0;
            while (Mathf.Abs(Mathf.DeltaAngle(heading, 90f)) > 0.1f && frames < 600)
            {
                heading = DerbyControls.TurnHeading(heading, 90f, turnRate, dt);
                frames++;
            }
            Check(frames > 0 && frames < 30, "A 90 degree turn completes in under half a second (" + frames + " frames)");
            CheckNear(heading, 90f, 0.1f, "Turn reaches the target heading");

            // Turning the long way wraps cleanly across the 180 degree seam.
            float wrapped = DerbyControls.TurnHeading(170f, -170f, turnRate, dt);
            Check(Mathf.Abs(Mathf.DeltaAngle(wrapped, 170f)) < turnRate * dt + 0.01f, "Turn takes the short way across the seam");
            Check(wrapped > 170f || wrapped < -170f, "Turn crosses 180 degrees the short way (got " + wrapped + ")");

            // Lane-edge assist: pushing across the lane at the edge glides along it.
            Vector3 tangent = new Vector3(1f, 0f, 0f);
            Vector3 outward = new Vector3(0f, 0f, -1f);
            Vector3 sideways = new Vector3(0.2f, 0f, -0.98f).normalized;
            Vector3 assisted = DerbyControls.LaneAssistDirection(sideways, tangent, outward, true);
            CheckNear(assisted.magnitude, 1f, 0.001f, "Lane assist direction is unit length");
            Check(assisted.x > 0.65f, "Lane assist turns a sideways push along the lane (x=" + assisted.x + ")");
            Check(Vector3.Dot(assisted, outward) < 0f, "Lane assist nudges back inside the lane");
            Check(DerbyControls.LaneAssistDirection(sideways, tangent, outward, false) == sideways,
                "Lane assist does nothing away from the edge");

            // Lane assist works in the other lane direction too.
            Vector3 other = DerbyControls.LaneAssistDirection(new Vector3(-0.2f, 0f, -0.98f).normalized, -tangent, outward, true);
            Check(other.x < -0.65f, "Lane assist follows the travel direction on the other side");
        }

        // ---------- 9. Whip boost ----------
        private static void CheckWhipBoost()
        {
            float baseMax = DerbyConstants.MaxSpeedJammer;
            float cap = DerbyBoost.WhipTargetSpeed(baseMax);

            Check(DerbyConstants.WhipMaxMultiplier >= 1.3f, "Whip raises the jammer speed cap by a clear margin (x" + DerbyConstants.WhipMaxMultiplier + ")");
            Check(DerbyConstants.WhipBoostSeconds >= 0.85f && DerbyConstants.WhipBoostSeconds <= 1.25f,
                "Whip burst lasts about 1 second (" + DerbyConstants.WhipBoostSeconds + " s)");
            CheckNear(cap, baseMax * DerbyConstants.WhipMaxMultiplier, 0.001f, "Whip target speed is base max times the multiplier");
            Check(cap > baseMax * 1.3f, "Whip target speed is well above normal jammer top speed (" + cap + " vs " + baseMax + ")");

            // The immediate kick from a normal skating speed.
            float startSpeed = baseMax * 0.7f;
            float kicked = DerbyBoost.BurstSpeed(startSpeed, baseMax, DerbyConstants.WhipSpeedBoost, DerbyConstants.WhipMaxMultiplier);
            Check(kicked > startSpeed + 5f, "Whip gives an immediate speed jump (" + startSpeed + " -> " + kicked + ")");
            Check(kicked <= cap + 0.001f, "Whip kick stays under the boosted cap");

            // The speed keeps rising after the Whip and reaches the boosted cap.
            float dt = 1f / 60f;
            float speed = kicked;
            float elapsed = 0f;
            while (elapsed < DerbyConstants.WhipBoostSeconds)
            {
                speed = DerbyBoost.AdvanceBurstSpeed(speed, cap, dt);
                elapsed += dt;
            }
            Check(speed > kicked, "Jammer speed keeps rising after Whip (" + kicked + " -> " + speed + ")");
            Check(speed > baseMax * 1.3f, "Jammer speed after Whip is far above normal top speed (" + speed + ")");
            CheckNear(speed, cap, 0.5f, "Whip reaches the boosted cap within its duration");

            // From a standing start, a Whip still launches the jammer.
            float standing = DerbyBoost.BurstSpeed(0f, baseMax, DerbyConstants.WhipSpeedBoost, DerbyConstants.WhipMaxMultiplier);
            Check(standing >= DerbyConstants.WhipSpeedBoost - 0.001f, "Whip works from a standing start (" + standing + ")");

            // After the burst, speed eases back to normal.
            float eased = speed;
            for (int i = 0; i < 60; i++) eased = DerbyBoost.EaseAfterBurst(eased, baseMax, dt);
            Check(eased <= baseMax + 0.01f, "Speed eases back to normal after the Whip ends (" + eased + ")");
            Check(eased < speed, "Speed drops after the Whip ends");

            // Whip cannot be spammed: the play cooldown gates every play, including Whip.
            Check(DerbyConstants.PlayCooldown >= 3f, "Play cooldown caps Whip spam (" + DerbyConstants.PlayCooldown + " s)");
            Check(DerbyConstants.WhipFlashSeconds <= DerbyConstants.WhipBoostSeconds + 0.001f,
                "Whip tether flash does not outlast the boost");

            // The lane direction used for the burst is a unit vector along the track.
            DerbyTrack track = new DerbyTrack();
            CheckNear(track.TangentAt(0f).magnitude, 1f, 0.001f, "Whip lane direction is unit length");
        }

        // ---------- 10. Sprint stamina ----------
        private static void CheckSprintStamina()
        {
            Check(DerbyConstants.SprintPumpPerTap > 0f && DerbyConstants.SprintPumpPerTap < 0.5f,
                "One Space tap fills a small part of the stamina bar");
            Check(DerbyConstants.SprintMaxMultiplier > 1.2f, "Sprint raises the speed cap (x" + DerbyConstants.SprintMaxMultiplier + ")");
            Check(DerbyConstants.SprintDuration >= 0.8f && DerbyConstants.SprintDuration <= 1.6f,
                "Sprint is a short burst (" + DerbyConstants.SprintDuration + " s)");
            Check(DerbyConstants.SprintCooldown >= 1f, "Sprint has a cooldown (" + DerbyConstants.SprintCooldown + " s)");

            DerbySprint sprint = new DerbySprint();
            Check(!sprint.IsBoosting && !sprint.IsCoolingDown && sprint.Charge == 0f, "Sprint starts empty");

            bool triggered = sprint.Pump();
            Check(!triggered, "One tap does not start a sprint");
            Check(sprint.Charge > 0f && sprint.Charge < 1f, "One tap fills part of the stamina bar (" + sprint.Charge + ")");
            Check(sprint.LastPumpAccepted, "A tap on an empty bar is accepted");

            int taps = 1;
            while (!sprint.IsBoosting && taps < 100)
            {
                if (sprint.Pump()) break;
                taps++;
            }
            Check(sprint.IsBoosting, "Repeated taps fill the bar and start a sprint");
            Check(taps >= 5 && taps <= 15, "Sprint needs a quick mash of about 9 to 10 taps (got " + taps + ")");

            // Taps during the sprint do not stack, and the bar drains.
            float fullCharge = sprint.Charge;
            Check(fullCharge >= 0.999f, "Bar is full when the sprint starts");
            bool stacked = sprint.Pump();
            Check(!stacked && !sprint.LastPumpAccepted, "Taps during a sprint do not stack");
            sprint.Tick(DerbyConstants.SprintDuration * 0.5f);
            Check(sprint.IsBoosting, "Sprint is still active halfway through");
            Check(sprint.Charge < fullCharge && sprint.Charge > 0f, "Bar drains while sprinting (" + sprint.Charge + ")");

            // Sprint ends and enters cooldown.
            sprint.Tick(DerbyConstants.SprintDuration);
            Check(!sprint.IsBoosting, "Sprint ends after its short duration");
            Check(sprint.IsCoolingDown, "Sprint enters cooldown after the boost");
            Check(sprint.Charge <= 0.001f, "Bar is empty after the sprint");

            sprint.Pump();
            Check(!sprint.LastPumpAccepted && sprint.Charge <= 0.001f, "Taps during cooldown do not charge the bar");
            Check(!sprint.IsBoosting, "Taps during cooldown do not start a sprint");

            sprint.Tick(DerbyConstants.SprintCooldown + 0.1f);
            Check(!sprint.IsCoolingDown, "Cooldown ends after the cooldown time");
            sprint.Pump();
            Check(sprint.Charge > 0f, "Bar fills again after cooldown");

            // Unused charge decays when tapping stops.
            float before = sprint.Charge;
            sprint.Tick(DerbyConstants.SprintPumpWindow + 0.5f);
            Check(sprint.Charge < before, "Unused stamina decays when tapping stops (" + before + " -> " + sprint.Charge + ")");

            // Reset clears everything.
            sprint.Pump();
            sprint.Reset();
            Check(sprint.Charge == 0f && !sprint.IsBoosting && !sprint.IsCoolingDown, "Sprint reset clears the bar and timers");

            // The sprint burst raises speed.
            float baseMax = DerbyConstants.MaxSpeedBlocker;
            float sped = DerbyBoost.BurstSpeed(baseMax * 0.6f, baseMax, DerbyConstants.SprintBurst, DerbyConstants.SprintMaxMultiplier);
            Check(sped > baseMax * 0.6f + 3f, "Sprint burst raises the skater speed (" + sped + ")");
        }

        // ---------- 11. Roster sprite sheet ----------
        private static void CheckRosterArt()
        {
            Check(DerbyArt.SheetAvailable, "Roster sheet loads from Resources/" + DerbyArt.ResourcePath);
            Texture2D sheet = DerbyArt.Sheet;
            if (sheet == null) return;

            Check(sheet.width == 512 && sheet.height == 640, "Roster sheet is 512 x 640 (got " + sheet.width + " x " + sheet.height + ")");
            Check(sheet.filterMode == FilterMode.Point, "Roster sheet uses point filter");
            Check(sheet.mipmapCount <= 1, "Roster sheet has no mipmaps");

            float cellFeet = DerbyConstants.RosterCellPixels / DerbyArt.PixelsPerUnit;
            Check(cellFeet >= 4.5f && cellFeet <= 5f, "A 64 px cell is about 4.5 to 5 ft tall (" + cellFeet + ") ft");

            // Row mapping: Cryptids ozzy/abbot/pickles/jersey/chupa, Ghastly mummy/vlad/bones/ghoul/brute.
            Check(DerbyArt.RowFor(TeamId.Cryptids, 0) == 0, "Cryptids jammer uses ozzy (row 0)");
            Check(DerbyArt.RowFor(TeamId.Cryptids, 1) == 1, "Cryptids pivot uses abbot (row 1)");
            Check(DerbyArt.RowFor(TeamId.Cryptids, 2) == 2, "Cryptids blocker 1 uses pickles (row 2)");
            Check(DerbyArt.RowFor(TeamId.Cryptids, 3) == 3, "Cryptids blocker 2 uses jersey (row 3)");
            Check(DerbyArt.RowFor(TeamId.Cryptids, 4) == 4, "Cryptids blocker 3 uses chupa (row 4)");
            Check(DerbyArt.RowFor(TeamId.Ghastly, 0) == 5, "Ghastly jammer uses mummy (row 5)");
            Check(DerbyArt.RowFor(TeamId.Ghastly, 1) == 7, "Ghastly pivot uses vlad (row 7)");
            Check(DerbyArt.RowFor(TeamId.Ghastly, 2) == 6, "Ghastly blocker 1 uses bones (row 6)");
            Check(DerbyArt.RowFor(TeamId.Ghastly, 3) == 8, "Ghastly blocker 2 uses ghoul (row 8)");
            Check(DerbyArt.RowFor(TeamId.Ghastly, 4) == 9, "Ghastly blocker 3 uses brute (row 9)");

            // All ten roster rows are used once.
            bool[] usedRows = new bool[10];
            for (int t = 0; t < 2; t++)
            {
                for (int slot = 0; slot < 5; slot++)
                {
                    int row = DerbyArt.RowFor((TeamId)t, slot);
                    Check(row >= 0 && row < 10 && !usedRows[row], "Row " + row + " is used by exactly one skater");
                    if (row >= 0 && row < 10) usedRows[row] = true;
                }
            }

            // Every row and every direction slices into a 64 px sprite sized about 4.8 ft.
            for (int row = 0; row < DerbyConstants.RosterRows; row++)
            {
                for (int dir = 0; dir < DerbyConstants.RosterColumns; dir++)
                {
                    Sprite sprite = DerbyArt.GetSprite(row, dir);
                    Check(sprite != null, "Sprite exists r" + row + " d" + dir);
                    if (sprite == null) continue;
                    CheckNear(sprite.rect.width, 64f, 0.01f, "Sprite width is 64 px r" + row + " d" + dir);
                    CheckNear(sprite.rect.height, 64f, 0.01f, "Sprite height is 64 px r" + row + " d" + dir);
                    CheckNear(sprite.bounds.size.y, cellFeet, 0.01f, "Sprite is " + cellFeet + " ft tall r" + row + " d" + dir);
                }
            }

            // Row 0 (ozzy) must come from the top strip of the sheet.
            Sprite ozzy = DerbyArt.GetSprite(0, 0);
            Check(ozzy != null && Mathf.Abs(ozzy.rect.y - 576f) < 0.01f, "Top sheet row (ozzy) maps to the top of the texture");

            // 8 direction picker: clockwise from south on screen, seen through the scene camera.
            Quaternion rotation = Quaternion.Euler(DerbyConstants.CameraPitchDegrees, DerbyConstants.CameraYawDegrees, 0f);
            Vector3 up = DerbyControls.ScreenUpFlat(rotation);
            Vector3 right = DerbyControls.ScreenRightFlat(rotation);
            Check(DerbyArt.DirectionIndex(up, rotation) == 4, "Facing screen up picks north (4)");
            Check(DerbyArt.DirectionIndex(right, rotation) == 2, "Facing screen right picks east (2)");
            Check(DerbyArt.DirectionIndex(-up, rotation) == 0, "Facing screen down picks south (0)");
            Check(DerbyArt.DirectionIndex(-right, rotation) == 6, "Facing screen left picks west (6)");
            Check(DerbyArt.DirectionIndex((up + right).normalized, rotation) == 3, "Facing up-right picks north-east (3)");
            Check(DerbyArt.DirectionIndex((right - up).normalized, rotation) == 1, "Facing down-right picks south-east (1)");
            Check(DerbyArt.DirectionIndex((-right + up).normalized, rotation) == 5, "Facing up-left picks north-west (5)");
            Check(DerbyArt.DirectionIndex((-right - up).normalized, rotation) == 7, "Facing down-left picks south-west (7)");
        }

        // ---------- 12. Six-skater rosters and the sub swap ----------
        private static void CheckRostersAndSubs()
        {
            Check(DerbyConstants.TeamSkaterCount == 6, "Each team has 6 skaters");
            Check(DerbyConstants.RinkSkaterCount == 5, "Each team has 5 skaters on the rink");
            Check(DerbyConstants.BenchSlot == 5, "Slot 5 is the bench skater");
            Check(DerbyConstants.SubChangeoverSeconds >= 0.8f && DerbyConstants.SubChangeoverSeconds <= 1.2f,
                "Sub changeover is about 1 second (" + DerbyConstants.SubChangeoverSeconds + " s)");

            // Bench art reuses the pivot sprite; slots 0..4 keep their wired rows.
            Check(DerbyArt.RowFor(TeamId.Cryptids, DerbyConstants.BenchSlot) == 1, "Cryptids bench reuses the pivot sprite row (1)");
            Check(DerbyArt.RowFor(TeamId.Ghastly, DerbyConstants.BenchSlot) == 7, "Ghastly bench reuses the pivot sprite row (7)");
            Check(DerbyArt.BenchRowFor(TeamId.Cryptids) == 1, "BenchRowFor Cryptids is the pivot row");
            Check(DerbyArt.BenchRowFor(TeamId.Ghastly) == 7, "BenchRowFor Ghastly is the pivot row");
            Check(DerbyArt.RowFor(TeamId.Cryptids, 0) == 0 && DerbyArt.RowFor(TeamId.Cryptids, 4) == 4,
                "Wired Cryptids rows 0..4 are unchanged");
            Check(DerbyArt.RowFor(TeamId.Ghastly, 0) == 5 && DerbyArt.RowFor(TeamId.Ghastly, 4) == 9,
                "Wired Ghastly rows 0..4 are unchanged");

            DerbySub sub = new DerbySub();
            Check(!sub.InProgress && sub.ChangeoverLeft == 0f, "Sub starts idle");
            Check(sub.Request(0, DerbyConstants.BenchSlot), "Sub request for the jammer is accepted");
            Check(sub.InProgress, "Sub request starts the changeover");
            CheckNear(sub.ChangeoverLeft, DerbyConstants.SubChangeoverSeconds, 0.001f, "Changeover timer is the full 1 second");
            Check(sub.OutSlot == 0 && sub.InSlot == DerbyConstants.BenchSlot, "Sub remembers the rink slot and bench slot");
            Check(!sub.Request(2, DerbyConstants.BenchSlot), "A second sub request during changeover is rejected");
            Check(!sub.Tick(0.5f), "Changeover is not done after half a second");
            Check(sub.InProgress, "Changeover still runs at half a second");
            Check(sub.Tick(0.5f), "Changeover completes at one second");
            Check(!sub.InProgress, "Sub is idle after the changeover");
            Check(sub.OutSlot == 0, "Out slot stays readable for the swap");
            Check(sub.Request(4, DerbyConstants.BenchSlot), "Sub request works for a blocker slot");
            sub.Reset();
            Check(!sub.InProgress && sub.OutSlot == -1, "Sub reset clears the changeover");

            Check(!sub.Request(DerbyConstants.BenchSlot, DerbyConstants.BenchSlot), "Cannot sub the bench skater for itself");
            Check(!sub.Request(-1, DerbyConstants.BenchSlot), "Invalid out slot is rejected");
            Check(!sub.Request(2, 3), "Only the bench slot can come in");
        }

        // ---------- 13. Referee vision cone ----------
        private static void CheckRefereeCone()
        {
            float half = DerbyConstants.RefHalfAngleDegrees;
            float range = DerbyConstants.RefVisionRange;
            Check(half * 2f >= 25f && half * 2f <= 35f, "Ref cone is 25 to 35 degrees wide (" + (half * 2f) + " deg)");
            CheckNear(range, 30f * DerbyConstants.RinkScale, 0.01f, "Ref cone range scales with the rink (" + range + " ft)");

            Vector3 refPos = Vector3.zero;
            Vector3 forward = Vector3.forward;
            Check(DerbyRef.IsInCone(refPos, forward, new Vector3(0f, 0f, 20f), half, range), "Target 20 ft dead ahead is in the cone");
            Vector3 insideEdge = Quaternion.Euler(0f, 10f, 0f) * Vector3.forward * 20f;
            Check(DerbyRef.IsInCone(refPos, forward, insideEdge, half, range), "Target 10 deg off centre is in the cone");
            Vector3 outsideEdge = Quaternion.Euler(0f, 20f, 0f) * Vector3.forward * 20f;
            Check(!DerbyRef.IsInCone(refPos, forward, outsideEdge, half, range), "Target 20 deg off centre is outside the cone");
            Check(!DerbyRef.IsInCone(refPos, forward, new Vector3(0f, 0f, -10f), half, range), "Target behind the ref is outside the cone");
            Check(!DerbyRef.IsInCone(refPos, forward, new Vector3(0f, 0f, range + 2f), half, range), "Target past the cone range is out of range");
            Check(!DerbyRef.IsInCone(refPos, forward, new Vector3(0f, 0f, -30f), half, range), "Target behind the ref is out of the cone");
            Check(DerbyRef.IsInCone(refPos, forward, new Vector3(0f, 0f, range - 1f), half, range), "Target just inside the cone range is still in range");

            // The ref skates in the officials lane outside the boundary.
            Check(DerbyConstants.RefLateral > DerbyConstants.TrackHalfWidth, "Ref lateral is outside the rink boundary");
            Check(DerbyConstants.RefLateral < DerbyConstants.TrackHalfWidth + DerbyConstants.OfficialsLane,
                "Ref lateral is inside the 10 ft officials lane");
            DerbyTrack track = new DerbyTrack();
            for (int i = 0; i < 32; i++)
            {
                float s = track.Length * i / 32f;
                Vector3 p = track.PositionAt(s, DerbyConstants.RefLateral);
                float projectedS;
                float projectedLateral;
                track.Project(p, out projectedS, out projectedLateral);
                CheckNear(projectedLateral, DerbyConstants.RefLateral, 0.05f, "Ref lane round-trips lateral at sample " + i);
                Check(projectedLateral > DerbyConstants.TrackHalfWidth, "Ref stays outside the boundary all around the oval at sample " + i);
                Check(projectedLateral < DerbyConstants.TrackHalfWidth + DerbyConstants.OfficialsLane,
                    "Ref stays inside the officials lane all around the oval at sample " + i);
            }
            Check(DerbyConstants.RefSpeed > 0f, "Ref skates to follow the pack");
        }

        // ---------- 14. Dirty moves, fouls and penalty box ----------
        private static void CheckDirtyMovesAndFouls()
        {
            Check(DerbyConstants.ElbowImpulse > DerbyConstants.BlockImpulseOther, "Elbow is stronger than a normal block");
            Check(DerbyConstants.TripKnockdownSeconds >= 1.3f && DerbyConstants.TripKnockdownSeconds <= 1.7f,
                "Trip drops the target for about 1.5 seconds (" + DerbyConstants.TripKnockdownSeconds + " s)");
            Check(DerbyConstants.ElbowStumbleSeconds > 0.4f && DerbyConstants.ElbowStumbleSeconds < 1.5f, "Elbow stumbles the target briefly");
            Check(DerbyConstants.ElbowCooldown > 0f && DerbyConstants.TripCooldown > 0f, "Dirty moves have separate cooldowns");
            Check(DerbyConstants.PenaltySeconds == 15f, "Penalty box is 15 seconds of the jam");

            // Foul called only when the target is in the ref's cone at the hit.
            Vector3 refPos = Vector3.zero;
            Vector3 refForward = Vector3.forward;
            Check(DerbyFouls.RefSees(new Vector3(0f, 0f, 15f), refPos, refForward), "Foul is called when the target is in the cone");
            Check(!DerbyFouls.RefSees(new Vector3(0f, 0f, -15f), refPos, refForward), "No foul when the ref faces away");
            Check(!DerbyFouls.RefSees(new Vector3(0f, 0f, DerbyConstants.RefVisionRange + 2f), refPos, refForward), "No foul when the target is out of the ref's range");
            Check(!DerbyFouls.RefSees(new Vector3(15f, 0f, 2f), refPos, refForward), "No foul when the target is off to the side");

            DerbyPenaltyBox box = new DerbyPenaltyBox();
            Check(box.Fouls(TeamId.Ghastly) == 0 && box.Fouls(TeamId.Cryptids) == 0, "Foul counts start at zero");
            Check(!box.IsInBox(TeamId.Ghastly, 2), "Nobody starts in the box");
            box.Send(TeamId.Ghastly, 2);
            Check(box.IsInBox(TeamId.Ghastly, 2), "A foul sends the fouler to the box");
            Check(box.Fouls(TeamId.Ghastly) == 1, "A foul adds one to the team foul count");
            Check(box.Fouls(TeamId.Cryptids) == 0, "The other team's foul count is unchanged");
            CheckNear(box.PenaltyLeft(TeamId.Ghastly, 2), 15f, 0.001f, "Penalty timer starts at 15 seconds");
            Check(!box.IsInBox(TeamId.Ghastly, 1), "Only the fouler sits in the box");
            Check(!box.TickOne(TeamId.Ghastly, 2, 5f), "Penalty is still running after 5 seconds");
            Check(!box.TickOne(TeamId.Ghastly, 2, 9f), "Penalty is still running after 14 seconds");
            CheckNear(box.PenaltyLeft(TeamId.Ghastly, 2), 1f, 0.001f, "Penalty has 1 second left after 14 seconds");
            Check(box.TickOne(TeamId.Ghastly, 2, 1.1f), "Penalty ends after 15 seconds");
            Check(!box.IsInBox(TeamId.Ghastly, 2), "Fouler leaves the box when the penalty ends");
            Check(!box.TickOne(TeamId.Ghastly, 2, 1f), "Empty penalty does not tick again");
            box.Send(TeamId.Cryptids, 0);
            Check(box.Fouls(TeamId.Cryptids) == 1 && box.IsInBox(TeamId.Cryptids, 0), "Cryptids fouls are tracked too");
            box.Reset();
            Check(box.Fouls(TeamId.Ghastly) == 0 && box.Fouls(TeamId.Cryptids) == 0 && !box.IsInBox(TeamId.Cryptids, 0),
                "Penalty box reset clears timers and foul counts");
        }

        // ---------- 15. Wall collision ----------
        private static void CheckWallCollision()
        {
            DerbyTrack track = new DerbyTrack();
            float limit = DerbyWall.Limit;
            Check(limit <= DerbyConstants.TrackHalfWidth, "Wall limit is inside the boundary line");

            // Push a skater hard past both edges at every point of the oval: the clamp
            // must always keep the skater inside the wall.
            bool anyOutside = false;
            for (int i = 0; i < 64; i++)
            {
                float s = track.Length * i / 64f;
                for (float push = -30f; push <= 30f; push += 1.5f)
                {
                    float clamped = DerbyWall.ClampLateral(push);
                    if (Mathf.Abs(clamped) > limit + 0.001f) anyOutside = true;
                    Vector3 p = track.PositionAt(s, clamped);
                    float wrappedS;
                    float projectedLateral;
                    track.Project(p, out wrappedS, out projectedLateral);
                    if (Mathf.Abs(projectedLateral) > DerbyConstants.TrackHalfWidth + 0.01f) anyOutside = true;
                }
            }
            Check(!anyOutside, "No skater can pass through or drift outside the wall");
            CheckNear(DerbyWall.ClampLateral(50f), limit, 0.001f, "Clamp at the outside wall is the limit");
            CheckNear(DerbyWall.ClampLateral(-50f), -limit, 0.001f, "Clamp at the inside wall is the negative limit");
            CheckNear(DerbyWall.ClampLateral(2f), 2f, 0.001f, "Clamp does nothing inside the lane");

            // Stun scales with impact speed.
            Check(DerbyWall.WallStun(0f) == 0f, "A slow touch gives no wall stun");
            Check(DerbyWall.WallStun(DerbyConstants.WallImpactMinSpeed) == 0f, "Impact at the minimum speed gives no stun");
            float soft = DerbyWall.WallStun(DerbyConstants.WallImpactMinSpeed + 0.5f);
            float mid = DerbyWall.WallStun(13f);
            float hard = DerbyWall.WallStun(DerbyConstants.WallImpactMaxSpeed);
            Check(soft >= DerbyConstants.WallStunMin - 0.001f && soft < mid && mid < hard, "Wall stun scales with impact speed");
            CheckNear(hard, DerbyConstants.WallStunMax, 0.001f, "Hard impact gives the maximum stun");
            Check(hard >= 2.0f && hard <= 3.0f, "Hard rail hit can take a skater out for 2 to 3 seconds (" + hard + " s)");
            Check(DerbyWall.WallStun(60f) <= DerbyConstants.WallStunMax + 0.001f, "Wall stun is capped at the max");

            float knockSoft = DerbyWall.WallKnockback(DerbyConstants.WallImpactMinSpeed + 0.5f);
            float knockHard = DerbyWall.WallKnockback(DerbyConstants.WallImpactMaxSpeed);
            Check(knockSoft > 0f && knockSoft < knockHard, "Wall knockback scales with impact speed");
            float shakeSoft = DerbyWall.ShakeAmount(DerbyConstants.WallImpactMinSpeed + 0.5f);
            float shakeHard = DerbyWall.ShakeAmount(DerbyConstants.WallImpactMaxSpeed);
            Check(shakeSoft > 0f && shakeSoft < shakeHard, "Screen shake scales with impact speed");
            Check(DerbyWall.WallStun(0f) == 0f && DerbyWall.ShakeAmount(0f) == 0f, "A gentle wall contact has no effect");
        }

        // ---------- 16. Blitz pace and hit launch ----------
        private static void CheckBlitzPaceAndLaunch()
        {
            Check(DerbyConstants.MaxSpeedJammer > 17.8f && DerbyConstants.MaxSpeedJammer <= 24f,
                "Jammer top speed is faster than Pass 3 (" + DerbyConstants.MaxSpeedJammer + ")");
            Check(DerbyConstants.MaxSpeedBlocker > 12.1f && DerbyConstants.MaxSpeedBlocker <= 18f,
                "Blocker top speed is faster than Pass 3 (" + DerbyConstants.MaxSpeedBlocker + ")");
            Check(DerbyConstants.MaxSpeedJammer > DerbyConstants.MaxSpeedBlocker, "Jammers are still the fastest skaters");

            float slowHit = DerbyImpact.LaunchImpulse(DerbyConstants.BlockImpulseJammer, 3f, false, true);
            float fastHit = DerbyImpact.LaunchImpulse(DerbyConstants.BlockImpulseJammer, 12f, false, true);
            float boostedHit = DerbyImpact.LaunchImpulse(DerbyConstants.BlockImpulseJammer, 12f, true, true);
            float normalOther = DerbyImpact.LaunchImpulse(DerbyConstants.BlockImpulseOther, 12f, false, false);
            Check(fastHit > slowHit, "A faster block hit launches the victim further");
            Check(boostedHit > fastHit, "A whip or sprint hit launches harder than a normal hit");
            Check(boostedHit > DerbyConstants.BlockImpulseJammer * 1.5f, "A big boosted hit on a jammer is a real launch");
            Check(boostedHit <= DerbyConstants.MaxImpulseSpeed, "Hit launch stays under the impulse speed cap");
            Check(DerbyImpact.BlockStrength(13f, false) > 1.15f, "A full-speed block is stronger than Pass 3");
            Check(normalOther > 0f, "Normal blocks still land");
            Check(DerbyImpact.BlockStrength(0f, false) > 0f, "A standing block still lands");
        }

        // ---------- 17. Pass 5: harder AI and real contact ----------
        private static void CheckHarderAi()
        {
            Check(DerbyAI.ShouldChaseJammer(2f, 1f), "AI chases a jammer just ahead");
            Check(DerbyAI.ShouldChaseJammer(12f, 3f), "AI chases a jammer ahead within range");
            Check(DerbyAI.ShouldChaseJammer(-10f, 2f), "AI chases a jammer that slipped just behind");
            Check(!DerbyAI.ShouldChaseJammer(40f, 2f), "AI does not chase a jammer far away");
            Check(!DerbyAI.ShouldChaseJammer(-40f, 2f), "AI does not chase far behind");

            // AI checks the ref cone: dirty move only when the ref looks away.
            Check(DerbyAI.CanSneakDirtyMove(false, 2f, DerbyConstants.ElbowRange, 0f),
                "AI uses a dirty move when the ref is not looking at the target");
            Check(!DerbyAI.CanSneakDirtyMove(true, 2f, DerbyConstants.ElbowRange, 0f),
                "AI holds off a dirty move when the ref is watching");
            Check(!DerbyAI.CanSneakDirtyMove(false, 9f, DerbyConstants.ElbowRange, 0f),
                "AI does not elbow out of range");
            Check(!DerbyAI.CanSneakDirtyMove(false, 2f, DerbyConstants.ElbowRange, 0.5f),
                "AI waits for the dirty move cooldown");

            // AI shoves the opposing jammer out when he is near the inside line.
            Check(DerbyAI.ShouldShoveOut(DerbyConstants.ShoveOutLateralThreshold - 1f), "AI aims to shove out a jammer near the inside line");
            Check(!DerbyAI.ShouldShoveOut(1f), "AI does not try to shove out a jammer in mid-lane");

            // Jammer loses speed when blocked (real contact).
            float jammerSpeed = 15f;
            float after = DerbyContact.SpeedAfterBlock(jammerSpeed, true);
            Check(after < jammerSpeed, "Jammer loses speed when blocked (" + jammerSpeed + " -> " + after + ")");
            CheckNear(after, jammerSpeed * DerbyConstants.BlockSlowJammer, 0.001f,
                "Blocked jammer is slowed by the jammer block factor");
            Check(DerbyContact.SpeedAfterBlock(10f, false) < 10f, "Blocked blocker also loses speed");
            float hitImpulse = DerbyImpact.LaunchImpulse(DerbyConstants.BlockImpulseJammer, 12f, false, true);
            Check(hitImpulse > 0f, "A blocked jammer is also launched by the hit");

            // AI leads a fast jammer further so it lines up the hit at speed.
            Check(DerbyAI.InterceptLead(18f) > DerbyAI.InterceptLead(3f), "AI leads a fast jammer further to line up the hit");
            Check(DerbyAI.InterceptLead(0f) > 0f, "AI still leads a slow jammer a little");
        }

        // ---------- 18. Pass 5: rail slam ----------
        private static void CheckRailSlam()
        {
            Check(DerbyConstants.WallStunMax >= 2f && DerbyConstants.WallStunMax <= 3f,
                "Big rail hits take a skater out for 2 to 3 seconds (" + DerbyConstants.WallStunMax + " s max)");

            float soft = DerbyWall.WallStun(DerbyConstants.WallImpactMinSpeed + 0.5f);
            float mid = DerbyWall.WallStun(13f);
            float hard = DerbyWall.WallStun(DerbyConstants.WallImpactMaxSpeed);
            float huge = DerbyWall.WallStun(40f);
            Check(soft > 0f && soft < mid && mid < hard, "Rail slam stun scales with impact speed");
            Check(hard > soft * 2f, "A hard rail hit stuns much longer than a soft one");
            CheckNear(hard, DerbyConstants.WallStunMax, 0.001f, "Hard rail impact gives the maximum stun");
            Check(huge <= DerbyConstants.WallStunMax + 0.001f, "Rail stun is capped at the max");

            Check(DerbyWall.WallKnockback(DerbyConstants.WallImpactMaxSpeed) >
                  DerbyWall.WallKnockback(DerbyConstants.WallImpactMinSpeed + 0.5f),
                "Rail knockback scales with impact speed");
            Check(DerbyWall.ShakeAmount(DerbyConstants.WallImpactMaxSpeed) >
                  DerbyWall.ShakeAmount(DerbyConstants.WallImpactMinSpeed + 0.5f),
                "Rail screen shake scales with impact speed");
            Check(DerbyWall.ShakeAmount(DerbyConstants.WallImpactMaxSpeed) > 0.4f,
                "A hard rail hit gives a big screen shake");

            Check(DerbyWall.IsCrunch(DerbyConstants.RailCrunchMinSpeed), "A hard rail hit triggers the CRUNCH popup");
            Check(DerbyWall.IsCrunch(16f), "A 16 ft/s rail hit shows CRUNCH");
            Check(!DerbyWall.IsCrunch(4f), "A slow wall touch does not show CRUNCH");
        }

        // ---------- 19. Pass 5: out of bounds and cutting ----------
        private static void CheckOutOfBounds()
        {
            DerbyTrack track = new DerbyTrack();
            float half = DerbyConstants.TrackHalfWidth;

            Check(DerbyOutOfBounds.CrossedInnerLine(-half - 0.5f), "Crossing the inside line puts a skater out of bounds");
            Check(!DerbyOutOfBounds.CrossedInnerLine(-half + 0.5f), "A skater inside the lane is not out of bounds");
            Check(!DerbyOutOfBounds.CrossedInnerLine(half + 1f), "The outer side is the rail, not the infield");

            // Legal re-entry: behind the exit point. Ahead is cutting the track.
            Check(DerbyOutOfBounds.IsLegalReEntry(10f, 8f, track.Length), "Re-entry behind the exit point is legal");
            Check(DerbyOutOfBounds.IsLegalReEntry(10f, 9f, track.Length), "Re-entry 1 ft behind the exit point is legal");
            Check(!DerbyOutOfBounds.IsLegalReEntry(10f, 11f, track.Length), "Re-entry ahead of the exit point is illegal");
            Check(!DerbyOutOfBounds.IsLegalReEntry(10f, 10.1f, track.Length), "Re-entry at the exit point is illegal");
            Check(DerbyOutOfBounds.IsCutting(10f, 12f, track.Length), "Re-entering ahead is cutting the track");
            Check(!DerbyOutOfBounds.IsCutting(10f, 8f, track.Length), "A legal re-entry is not cutting");
            Check(DerbyOutOfBounds.IsLegalReEntry(track.Length - 1f, track.Length - 3f, track.Length),
                "Legal re-entry wraps across the track start");
            Check(DerbyOutOfBounds.IsCutting(track.Length - 1f, 1f, track.Length),
                "Re-entry ahead across the track start is cutting");

            // Out-of-bounds skaters are slower and cannot score.
            Check(DerbyConstants.InfieldSpeedFactor > 0f && DerbyConstants.InfieldSpeedFactor < 1f,
                "Out-of-bounds skaters are slower (" + DerbyConstants.InfieldSpeedFactor + "x)");
            Check(DerbyConstants.InfieldSpeedFactor <= 0.7f, "The out-of-bounds slow is clear");
            Check(!DerbyOutOfBounds.CanScore(true), "An out-of-bounds jammer cannot score");
            Check(DerbyOutOfBounds.CanScore(false), "A jammer on the track can score");

            // Infield is not a pass-through: outer rail stays solid, infield has a limit.
            float outer = DerbyWall.Limit;
            float inner = -(half + DerbyConstants.InfieldDepth);
            CheckNear(DerbyWall.ClampLateralIncludingInfield(50f), outer, 0.001f, "Outer rail stays solid");
            CheckNear(DerbyWall.ClampLateralIncludingInfield(-50f), inner, 0.001f, "Infield movement has a limit");
            Check(inner < -half, "The infield limit is beyond the inside boundary line");
            Check(DerbyWall.ClampLateralIncludingInfield(-half - 1f) < -half, "A skater can be pushed over the inside line");
            CheckNear(DerbyWall.ClampLateralIncludingInfield(2f), 2f, 0.001f, "Clamp does nothing inside the lane");
        }

        // ---------- 20. Pass 5: one monster power per monster, with cooldown ----------
        private static void CheckMonsterPowers()
        {
            Check(DerbyPower.ForSpecies("werewolf") == MonsterPower.Leap, "Werewolf power is a long leap");
            Check(DerbyPower.ForSpecies("bigfoot") == MonsterPower.Shove, "Bigfoot power is a heavy shove");
            Check(DerbyPower.ForSpecies("mothman") == MonsterPower.Dust, "Mothman power is blinding dust");
            Check(DerbyPower.ForSpecies("vampire") == MonsterPower.MistDash, "Vampire power is a mist dash");
            Check(DerbyPower.ForSpecies("mummy") == MonsterPower.StickyWrap, "Mummy power is a sticky wrap");
            Check(DerbyPower.ForSpecies("ghoul") == MonsterPower.SlimeTrail, "Ghoul power is a slime trail");
            Check(DerbyPower.ForSpecies("brute") == MonsterPower.ShoulderCharge, "Brute power is a shoulder charge");
            Check(DerbyPower.ForSpecies("Jersey Devil") == MonsterPower.WingFlick, "Jersey Devil power is a wing flick");

            // Every monster on the two rosters has one power.
            string[] roster =
            {
                "mummy", "vampire", "skeleton", "ghoul", "brute", "phantom",
                "werewolf", "bigfoot", "mothman", "Jersey Devil", "chupacabra", "lake monster"
            };
            for (int i = 0; i < roster.Length; i++)
            {
                MonsterPower power = DerbyPower.ForSpecies(roster[i]);
                Check(power != MonsterPower.None, "Monster " + roster[i] + " has a power");
                Check(!string.IsNullOrEmpty(DerbyPower.Name(power)), "Power for " + roster[i] + " has a name");
                Check(DerbyPower.Cooldown(power) >= 3f && DerbyPower.Cooldown(power) <= 12f,
                    "Power for " + roster[i] + " has a sensible cooldown (" + DerbyPower.Cooldown(power) + " s)");
            }
            Check(DerbyPower.ForSpecies("") == MonsterPower.None, "Unknown species has no power");

            // Cooldown state.
            DerbyPowerState state = new DerbyPowerState(MonsterPower.Leap);
            float total = DerbyPower.Cooldown(MonsterPower.Leap);
            Check(state.Ready && !state.CoolingDown, "Power starts ready");
            CheckNear(state.ReadyFraction, 1f, 0.001f, "Ready power bar is full");
            Check(state.TryUse(), "A ready power can be used");
            Check(!state.Ready && state.CoolingDown, "Using the power starts its cooldown");
            CheckNear(state.CooldownLeft, total, 0.001f, "Cooldown starts at the full time");
            Check(!state.TryUse(), "A power cannot be used again during cooldown");
            state.Tick(total * 0.5f);
            Check(!state.Ready, "Power is still cooling after half the time");
            Check(state.ReadyFraction > 0.4f && state.ReadyFraction < 0.6f, "Cooldown bar fills up as it cools");
            state.Tick(total);
            Check(state.Ready, "Power is ready after its cooldown");
            CheckNear(state.CooldownLeft, 0f, 0.001f, "Cooldown ends at zero");
            state.TryUse();
            state.Reset();
            Check(state.Ready, "Power reset clears the cooldown");

            // Grey area: each power is a foul only if the ref sees it.
            MonsterPower[] powers =
            {
                MonsterPower.Leap, MonsterPower.Shove, MonsterPower.Dust, MonsterPower.MistDash,
                MonsterPower.StickyWrap, MonsterPower.SlimeTrail, MonsterPower.ShoulderCharge, MonsterPower.WingFlick
            };
            for (int i = 0; i < powers.Length; i++)
            {
                MonsterPower power = powers[i];
                if (DerbyPower.IsOffensive(power))
                {
                    Check(DerbyPower.IsFoul(power, true), DerbyPower.Name(power) + " is a foul when the ref sees it");
                    Check(!DerbyPower.IsFoul(power, false), DerbyPower.Name(power) + " is no foul when the ref looks away");
                }
                else
                {
                    Check(!DerbyPower.IsFoul(power, true) && !DerbyPower.IsFoul(power, false),
                        DerbyPower.Name(power) + " is a movement power, not a foul");
                }
            }
        }

        // ---------- 21. Pass 5: arm break ----------
        private static void CheckArmBreak()
        {
            float elbowChance = DerbyArmBreak.Chance(DirtyMove.Elbow);
            float chargeChance = DerbyArmBreak.Chance(DirtyMove.BruteCharge);
            Check(elbowChance > 0f && elbowChance < 0.5f, "Elbow arm break is a rare outcome (" + elbowChance + ")");
            Check(chargeChance > 0f && chargeChance < 0.5f, "Brute charge arm break is a rare outcome (" + chargeChance + ")");
            Check(DerbyArmBreak.Chance(DirtyMove.Trip) == 0f, "A trip cannot break an arm");
            Check(DerbyArmBreak.Chance(DirtyMove.None) == 0f, "A normal hit cannot break an arm");

            // From behind: attacker behind the victim, both facing the same way.
            Vector3 forward = Vector3.forward;
            Vector3 attackerToVictim = new Vector3(0f, 0f, 2f);
            Check(DerbyArmBreak.IsFromBehind(forward, forward, attackerToVictim), "A hit from behind is detected");
            Check(!DerbyArmBreak.IsFromBehind(forward, -forward, attackerToVictim), "A face-to-face hit is not from behind");
            Check(!DerbyArmBreak.IsFromBehind(-forward, forward, attackerToVictim), "An attacker facing away is not from behind");
            Check(!DerbyArmBreak.IsFromBehind(forward, forward, new Vector3(0f, 0f, -2f)), "An attacker in front is not behind");

            // Arm break only out of the ref cone.
            Check(DerbyArmBreak.CanBreak(DirtyMove.Elbow, true, false, 0f), "An unseen elbow from behind can break an arm");
            Check(!DerbyArmBreak.CanBreak(DirtyMove.Elbow, true, true, 0f), "An arm break never happens when the ref sees it");
            Check(!DerbyArmBreak.CanBreak(DirtyMove.Elbow, false, false, 0f), "An elbow from the front cannot break an arm");
            Check(!DerbyArmBreak.CanBreak(DirtyMove.Elbow, true, false, 0.99f), "A high roll does not break an arm");
            Check(DerbyArmBreak.CanBreak(DirtyMove.BruteCharge, true, false, 0f), "An unseen brute charge from behind can break an arm");
            Check(!DerbyArmBreak.CanBreak(DirtyMove.BruteCharge, true, true, 0f), "A seen brute charge does not break an arm");
            Check(!DerbyArmBreak.CanBreak(DirtyMove.None, true, false, 0f), "A normal hit never breaks an arm");

            // If the ref sees the arm break attempt: major foul and the penalty box.
            Check(DerbyArmBreak.IsMajorFoul(DirtyMove.Elbow, true, 0.01f), "A seen arm break is a major foul");
            Check(!DerbyArmBreak.IsMajorFoul(DirtyMove.Elbow, false, 0.01f), "A normal seen elbow is a normal foul");
            Check(!DerbyArmBreak.IsMajorFoul(DirtyMove.Elbow, true, 0.9f), "A high roll is a normal seen elbow");

            // Arm break: must sub the bench skater, or play down if the bench is hurt.
            Check(DerbyArmBreak.ChooseAction(false) == InjuryAction.SubBench, "An arm break forces the bench skater in");
            Check(DerbyArmBreak.ChooseAction(true) == InjuryAction.PlayDown, "With no healthy bench the team plays down");

            // The forced sub replaces any sub in progress and brings the bench skater in for the injured slot.
            DerbySub sub = new DerbySub();
            Check(sub.Request(1, DerbyConstants.BenchSlot), "A normal sub can start before the injury");
            Check(sub.Force(3, DerbyConstants.BenchSlot), "An arm break forces a sub even if one is in progress");
            Check(sub.InProgress && sub.OutSlot == 3, "The forced sub targets the injured slot");
            CheckNear(sub.ChangeoverLeft, DerbyConstants.SubChangeoverSeconds, 0.001f, "The forced sub uses the 1 second changeover");
            Check(!sub.Tick(0.5f), "The forced sub is not done after half a second");
            Check(sub.Tick(0.5f), "The forced sub completes at one second");
            sub.Reset();
            Check(!sub.Force(DerbyConstants.BenchSlot, DerbyConstants.BenchSlot), "An injured bench slot cannot be forced in");
            Check(!sub.Force(-1, DerbyConstants.BenchSlot), "Invalid injured slot is rejected");
        }

        // ---------- 22. Pass 10: forward is always forward (no back-skate mode) ----------
        private static void CheckForwardAlwaysForward()
        {
            // Any of 360 degrees is just a move direction. The skater faces it and skates
            // forward. The old S backpedal flip is gone.
            for (int deg = 0; deg < 360; deg += 15)
            {
                Vector3 dir = new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad), 0f, Mathf.Cos(deg * Mathf.Deg2Rad));
                float heading = DerbyTrack.HeadingDegrees(dir);
                Vector3 forward = new Vector3(Mathf.Sin(heading * Mathf.Deg2Rad), 0f, Mathf.Cos(heading * Mathf.Deg2Rad));
                Check(Vector3.Dot(forward, dir) > 0.999f, "Move direction " + deg + " deg is also the facing (forward)");
            }

            // Pressing the opposite key is a 180 degree turn, not a backwards gear.
            DerbyTrack track = new DerbyTrack();
            float startHeading = track.TangentHeadingAt(0f);
            Vector3 startForward = new Vector3(Mathf.Sin(startHeading * Mathf.Deg2Rad), 0f, Mathf.Cos(startHeading * Mathf.Deg2Rad));
            float opposite = DerbyTrack.HeadingDegrees(-startForward);
            Check(Mathf.Abs(Mathf.DeltaAngle(startHeading, opposite)) > 179f, "The opposite direction is a 180 degree turn");

            float turned = startHeading;
            float turnRate = DerbyConstants.PlayerTurnRateDegrees;
            int frames = 0;
            while (Mathf.Abs(Mathf.DeltaAngle(turned, opposite)) > 0.1f && frames < 600)
            {
                turned = DerbyControls.TurnHeading(turned, opposite, turnRate, 1f / 60f);
                frames++;
            }
            Check(frames > 0 && frames < 60, "A 180 degree turn-around takes under one second (" + frames + " frames)");
            CheckNear(DerbyOrbit.BehindYaw(turned), opposite, 0.2f, "Camera sits behind the skater after a turn-around");
        }

        // ---------- 23. Pass 6: pump momentum and glide ----------
        private static void CheckMomentumGlide()
        {
            Check(DerbyConstants.PumpPushPerTap > 0f, "Each pump tap gives a push");
            Check(DerbyConstants.SprintGlideSeconds > 0.2f && DerbyConstants.SprintGlideSeconds < 1.5f,
                "Momentum glide is a short glide (" + DerbyConstants.SprintGlideSeconds + " s)");
            Check(DerbyConstants.SprintGlideMaxMultiplier > 1f && DerbyConstants.SprintGlideMaxMultiplier < DerbyConstants.SprintMaxMultiplier,
                "Momentum glide is smaller than the sprint");

            DerbySprint sprint = new DerbySprint();
            for (int i = 0; i < 3; i++)
            {
                sprint.Pump();
                Check(sprint.LastPumpAccepted, "Pump tap " + i + " accepted");
                sprint.Tick(DerbyConstants.SprintPumpWindow * 0.5f);
            }
            Check(sprint.Momentum > 0f, "Pump taps build momentum");
            Check(!sprint.IsGliding, "No glide while still tapping");
            float glideStart = sprint.Momentum;

            // Stop tapping: after the pump window the momentum turns into a glide.
            sprint.Tick(DerbyConstants.SprintPumpWindow + 0.05f);
            Check(sprint.IsGliding, "Momentum carries into a glide when tapping stops");
            Check(sprint.GlideLeft > 0f && sprint.GlideLeft <= DerbyConstants.SprintGlideSeconds + 0.001f,
                "Glide time is short (" + sprint.GlideLeft + " s)");
            Check(sprint.GlideFactor > 1f && sprint.GlideFactor <= DerbyConstants.SprintGlideMaxMultiplier + 0.001f,
                "Glide gives a small speed boost (" + sprint.GlideFactor + ")");
            Check(sprint.GlideStrength > 0f && sprint.GlideStrength <= glideStart + 0.001f,
                "Glide strength comes from momentum");
            sprint.Tick(sprint.GlideLeft + 0.05f);
            Check(!sprint.IsGliding && sprint.GlideLeft <= 0.001f, "Glide ends after its short time");
            CheckNear(sprint.GlideFactor, 1f, 0.0001f, "Speed boost ends when the glide ends");

            // A full bar still gives the sprint as before.
            sprint.Reset();
            while (!sprint.IsBoosting) sprint.Pump();
            Check(sprint.IsBoosting, "A full bar still starts the sprint");
            CheckNear(sprint.Momentum, 0f, 0.001f, "The sprint spends the pump momentum");
        }

        // ---------- 24. Pass 6: mouse orbit camera ----------
        private static void CheckMouseOrbitCamera()
        {
            float pitch = DerbyConstants.CameraPitchDegrees;
            Check(pitch >= 25f && pitch <= 30f, "Camera pitch is 25 to 30 degrees (" + pitch + ")");
            CheckNear(DerbyConstants.CameraYawDegrees, 45f, 0.001f, "Camera yaw stays 45 degrees");
            Check(DerbyConstants.CameraOrbitDeadZone > 0f, "Mouse orbit has a small dead zone");

            float yaw = 0f;
            yaw = DerbyOrbit.ApplyLookYaw(yaw, 0f, 4f, 0.03f);
            CheckNear(yaw, 0f, 0.001f, "No mouse input does not move the camera");
            yaw = DerbyOrbit.ApplyLookYaw(yaw, 0.02f, 4f, 0.03f);
            CheckNear(yaw, 0f, 0.001f, "Input inside the dead zone does not move the camera");
            yaw = DerbyOrbit.ApplyLookYaw(yaw, 10f, 4f, 0.03f);
            CheckNear(yaw, 40f, 0.001f, "Mouse input orbits the camera yaw");
            yaw = DerbyOrbit.ApplyLookYaw(yaw, -10f, 4f, 0.03f);
            CheckNear(yaw, 0f, 0.001f, "Opposite mouse input orbits back");
            yaw = DerbyOrbit.ApplyLookYaw(170f, 10f, 4f, 0.03f);
            Check(yaw >= -180f && yaw <= 180f, "Orbit yaw wraps cleanly (" + yaw + ")");
            CheckNear(yaw, -150f, 0.001f, "Orbit yaw crosses the 180 degree seam the short way");

            Check(DerbyOrbit.IsResetPressed(true), "Home key resets the camera");
            Check(!DerbyOrbit.IsResetPressed(false), "No camera reset without Home (middle click is the power key)");

            // Rotation follows yaw and pitch.
            Quaternion baseRot = DerbyOrbit.Rotation(pitch, 45f, 0f);
            Quaternion orbitRot = DerbyOrbit.Rotation(pitch, 45f, 60f);
            float baseYaw = Mathf.Atan2((baseRot * Vector3.forward).x, (baseRot * Vector3.forward).z) * Mathf.Rad2Deg;
            float orbitYaw = Mathf.Atan2((orbitRot * Vector3.forward).x, (orbitRot * Vector3.forward).z) * Mathf.Rad2Deg;
            CheckNear(baseYaw, 45f, 0.05f, "Base camera yaw is 45 degrees");
            CheckNear(orbitYaw, 105f, 0.05f, "Orbit adds yaw to the base camera");

            // Screen-relative steering follows the orbit yaw: diagonals stay diagonal on screen.
            Quaternion cam = DerbyOrbit.Rotation(pitch, 45f, 32f);
            Vector3 up = DerbyControls.ScreenUpFlat(cam);
            Vector3 right = DerbyControls.ScreenRightFlat(cam);
            Vector3 diag = DerbyControls.CameraRelativeDirection(cam, 1f, 1f);
            CheckNear(diag.magnitude, 1f, 0.001f, "Two keys give a unit diagonal");
            CheckNear(Vector3.Dot(diag, right), 0.7071f, 0.01f, "W+D diagonal lines up with screen right");
            CheckNear(Vector3.Dot(diag, up), 0.7071f, 0.01f, "W+D diagonal lines up with screen up");
            CheckNear(Vector3.Dot(up, right), 0f, 0.001f, "Screen up and right stay perpendicular after orbit");
            Check(Vector3.Dot(up, cam * Vector3.up) > 0f, "Up key still moves toward the top of the screen after orbit");

            // The facing arrow uses the skater heading = move direction, so it matches the keys.
            float moveHeading = DerbyTrack.HeadingDegrees(diag);
            Vector3 facing = new Vector3(Mathf.Sin(moveHeading * Mathf.Deg2Rad), 0f, Mathf.Cos(moveHeading * Mathf.Deg2Rad));
            Check(Vector3.Dot(facing, diag) > 0.999f, "Facing arrow heading matches the steering direction");
        }

        // ---------- 25. Pass 6: dirty hit reach and connect ----------
        private static void CheckDirtyHitReach()
        {
            Check(DerbyConstants.ElbowRange >= 4.2f, "Elbow reach is longer (" + DerbyConstants.ElbowRange + " ft)");
            Check(DerbyConstants.TripRange >= 4.2f, "Trip reach is longer (" + DerbyConstants.TripRange + " ft)");
            Check(DerbyConstants.ElbowRange <= 6f && DerbyConstants.TripRange <= 6f, "Dirty reach is still short and fair");
            Check(DerbyConstants.DirtyHitConeDot < 0.1f, "Dirty hit arc is wider than a narrow front cone");

            Vector3 forward = Vector3.forward;
            Check(DerbyDirty.CanReach(forward, new Vector3(0f, 0f, 4f), DerbyConstants.ElbowRange), "Elbow connects at 4 ft in front");
            Check(DerbyDirty.CanReach(forward, new Vector3(0f, 0f, 4f), DerbyConstants.TripRange), "Trip connects at 4 ft in front");
            Check(!DerbyDirty.CanReach(forward, new Vector3(0f, 0f, 6f), DerbyConstants.ElbowRange), "Elbow misses at 6 ft");
            Check(DerbyDirty.CanReach(forward, new Vector3(2.5f, 0f, 2f), DerbyConstants.ElbowRange), "Elbow connects to the side");
            Check(DerbyDirty.CanReach(forward, new Vector3(-2f, 0f, 3f), DerbyConstants.ElbowRange), "Dirty hit connects slightly behind to the side");
            Check(!DerbyDirty.CanReach(forward, new Vector3(0f, 0f, -3f), DerbyConstants.ElbowRange), "Dirty move misses a target directly behind");
            Check(!DerbyDirty.CanReach(forward, new Vector3(0f, 0f, 3f), 2f), "A shorter range still misses");

            Check(DerbyDirty.PopupName(DirtyMove.Elbow) == "ELBOW!", "Elbow shows an ELBOW! popup");
            Check(DerbyDirty.PopupName(DirtyMove.Trip) == "TRIP!", "Trip shows a TRIP! popup");
            Check(DerbyDirty.KeyLabel(DirtyMove.Elbow) == "E", "Elbow key is E");
            Check(DerbyDirty.KeyLabel(DirtyMove.Trip) == "X", "Trip key is X");
            Check(DerbyConstants.DirtyHitFlashSeconds > 0f, "Dirty hit flashes the victim");
            Check(DerbyConstants.ElbowStumbleSeconds > 0.4f, "Elbow stumbles the victim");
            Check(DerbyConstants.TripKnockdownSeconds >= 1.3f, "Trip knocks the victim down");

            Check(DerbyDirty.StatusText(0f, false, false) == "READY", "HUD shows READY when the move is ready");
            Check(DerbyDirty.StatusText(0.6f, false, false).StartsWith("COOLDOWN"), "HUD shows cooldown when the move is cooling");
            Check(DerbyDirty.StatusText(0f, true, true) == "HIT!", "HUD shows HIT! when the move connected");
            Check(DerbyDirty.StatusText(0f, true, false) == "MISS", "HUD shows MISS when the move missed");
        }

        // ---------- 26. Pass 10: the pit is open (no invisible wall at the inside line) ----------
        private static void CheckPitEntry()
        {
            float half = DerbyConstants.TrackHalfWidth;
            float inner = -(half + DerbyConstants.InfieldDepth);
            CheckNear(DerbyConstants.InfieldDepth, 10f * DerbyConstants.RinkScale, 0.001f, "Pit depth scales with the rink (13.5 ft)");
            CheckNear(DerbyWall.Limit, half - DerbyConstants.TrackEdgeMargin, 0.001f, "Outer rail limit scales with the rink");

            // No soft edge and no clamp on the inside line: skating straight in is allowed.
            CheckNear(DerbyWall.ClampLateralIncludingInfield(-half - 0.5f), -half - 0.5f, 0.001f, "A skater can cross the inside line into the pit");
            CheckNear(DerbyWall.ClampLateralIncludingInfield(-half - 1f), -half - 1f, 0.001f, "Crossing the inside line is not clamped");
            Check(DerbyWall.ClampLateralIncludingInfield(-half - 1f) < -half, "The pit is beyond the inside line");
            CheckNear(DerbyWall.ClampLateralIncludingInfield(-500f), inner, 0.001f, "The pit has a depth limit, far past the inside line");
            CheckNear(DerbyWall.ClampLateralIncludingInfield(500f), DerbyWall.Limit, 0.001f, "The outer rail is still solid");
            Check(DerbyConstants.InfieldDepth >= 10f, "There is real room in the pit (" + DerbyConstants.InfieldDepth + " ft)");

            // Existing rules still apply: out of bounds, slow, no score, re-enter behind.
            Check(DerbyOutOfBounds.CrossedInnerLine(-half - 0.1f), "Crossing the inside line puts the skater out of bounds");
            Check(!DerbyOutOfBounds.CrossedInnerLine(-half + 0.5f), "A skater inside the lane is still in bounds");
            Check(DerbyConstants.InfieldSpeedFactor > 0f && DerbyConstants.InfieldSpeedFactor < 1f, "The pit slows the skater (" + DerbyConstants.InfieldSpeedFactor + "x)");
            Check(!DerbyOutOfBounds.CanScore(true), "A jammer in the pit cannot score");
            DerbyTrack track = new DerbyTrack();
            Check(DerbyOutOfBounds.IsLegalReEntry(10f, 8f, track.Length), "Re-entering behind the exit point is legal");
            Check(DerbyOutOfBounds.IsCutting(10f, 12f, track.Length), "Re-entering ahead of the exit point is cutting the track");
            Check(DerbyOutOfBounds.IsCutting(10f, 10.2f, track.Length), "Re-entering at the exit point is cutting the track");
        }

        // ---------- 27. Pass 7: mouse and controller bindings, zoom, team markers ----------
        private static void CheckMouseAndPadBindings()
        {
            // Mouse buttons: left block, right elbow, middle power, mouse 4 trip, mouse 5 whip.
            Check(DerbyBindings.MouseButton(GameAction.Block) == 0, "Left click (mouse 0) is block");
            Check(DerbyBindings.MouseButton(GameAction.Elbow) == 1, "Right click (mouse 1) is elbow");
            Check(DerbyBindings.MouseButton(GameAction.Power) == 2, "Middle click (mouse 2) is monster power");
            Check(DerbyBindings.MouseButton(GameAction.Trip) == 3, "Mouse 4 (side back, button 3) is trip");
            Check(DerbyBindings.MouseButton(GameAction.Whip) == 4, "Mouse 5 (side forward, button 4) is whip");
            Check(DerbyBindings.MouseName(GameAction.Block).Contains("LEFT"), "Block mouse label is LEFT CLICK");
            Check(DerbyBindings.MouseName(GameAction.Elbow).Contains("RIGHT"), "Elbow mouse label is RIGHT CLICK");
            Check(DerbyBindings.MouseName(GameAction.Power).Contains("MIDDLE"), "Power mouse label is MIDDLE CLICK");
            Check(DerbyBindings.MouseName(GameAction.Trip).Contains("4"), "Trip mouse label is MOUSE 4");
            Check(DerbyBindings.MouseName(GameAction.Whip).Contains("5"), "Whip mouse label is MOUSE 5");

            // Keyboard alternates stay working.
            Check(DerbyBindings.KeyFor(GameAction.Block) == KeyCode.Space, "Space is still the block key");
            Check(DerbyBindings.KeyFor(GameAction.Elbow) == KeyCode.E, "E is still the elbow key");
            Check(DerbyBindings.KeyFor(GameAction.Power) == KeyCode.Q, "Q is still the power key");
            Check(DerbyBindings.KeyFor(GameAction.Trip) == KeyCode.X, "X is still the trip key");
            Check(DerbyBindings.KeyFor(GameAction.Whip) == KeyCode.Alpha2, "2 is still the whip key");

            // Controller face buttons and shoulders.
            Check(DerbyBindings.PadName(GameAction.Block) == "A", "Pad A is block");
            Check(DerbyBindings.PadName(GameAction.Elbow) == "B", "Pad B is elbow");
            Check(DerbyBindings.PadName(GameAction.Trip) == "Y", "Pad Y is trip");
            Check(DerbyBindings.PadName(GameAction.Power) == "LB", "Pad LB is power");
            Check(DerbyBindings.PadName(GameAction.Whip) == "RB", "Pad RB is whip");
            for (int i = 0; i < 5; i++)
            {
                GameAction action = (GameAction)i;
                Check(DerbyBindings.MouseButton(action) >= 0, "Action " + action + " has a mouse button");
                Check(DerbyBindings.KeyFor(action) != KeyCode.None, "Action " + action + " has a key alternate");
                Check(!string.IsNullOrEmpty(DerbyBindings.PadAxis(action)), "Action " + action + " has a pad axis");
            }

            // HUD clicks and the tutorial must not fire a move.
            Check(DerbyBindings.ActionAllowed(false, false), "A click on the rink fires a move");
            Check(!DerbyBindings.ActionAllowed(true, false), "A click on the HUD does not fire a move");
            Check(!DerbyBindings.ActionAllowed(false, true), "No move fires while the tutorial is open");
            List<Rect> hudRects = new List<Rect> { new Rect(0f, 0f, 300f, 150f), new Rect(1600f, 900f, 300f, 160f) };
            Check(DerbyBindings.PointInAnyRect(new Vector2(100f, 50f), hudRects), "Pointer inside a HUD panel is over the HUD");
            Check(!DerbyBindings.PointInAnyRect(new Vector2(800f, 500f), hudRects), "Pointer on the rink is not over the HUD");
            Check(!DerbyBindings.PointInAnyRect(new Vector2(100f, 50f), null), "Null HUD rect list is safe");

            // Pass 7 camera distance: about 20 to 25 percent closer, lower pitch kept.
            float baseDistance = 300f * DerbyConstants.RinkScale;
            Check(DerbyConstants.CameraDistance < baseDistance * 0.81f && DerbyConstants.CameraDistance > baseDistance * 0.74f,
                "Camera distance is 20 to 25 percent closer on the scaled rink (" + DerbyConstants.CameraDistance + ")");
            Check(DerbyConstants.CameraZoom < 0.81f && DerbyConstants.CameraZoom > 0.74f,
                "Camera ortho zoom is 20 to 25 percent closer (" + DerbyConstants.CameraZoom + ")");
            Check(DerbyConstants.CameraPitchDegrees >= 25f && DerbyConstants.CameraPitchDegrees <= 30f,
                "Lower isometric pitch is kept");

            // Pass 7 team readability: distinct team colour and accent.
            Color ghastly = DerbyConstants.TeamColor(TeamId.Ghastly);
            Color cryptids = DerbyConstants.TeamColor(TeamId.Cryptids);
            Check(ghastly != cryptids, "The two teams have different colours");
            Check(ghastly.b > ghastly.g, "Ghastly is purple (blue over green)");
            Check(cryptids.b > cryptids.r, "Cryptids is blue (blue over red)");
            Check(DerbyConstants.TeamAccentColor(TeamId.Ghastly) != DerbyConstants.TeamAccentColor(TeamId.Cryptids),
                "The two teams have different accent colours");
            Color ghastlyAccent = DerbyConstants.TeamAccentColor(TeamId.Ghastly);
            Color cryptidsAccent = DerbyConstants.TeamAccentColor(TeamId.Cryptids);
            Check(ghastlyAccent.g > ghastlyAccent.r && ghastlyAccent.g > ghastlyAccent.b, "Ghastly accent is green");
            Check(cryptidsAccent.r > 0.8f && cryptidsAccent.g > 0.8f && cryptidsAccent.b > 0.8f, "Cryptids accent is white");
        }

        // ---------- 29. Pass 9: jam flow, blockers cruise, jammer gets past ----------
        private static void CheckPass9Flow()
        {
            // Difficulty: Easy is the default and is softer than Normal.
            Check(DerbyConstants.DefaultDifficulty == DerbyDifficulty.Easy, "Pass 9: Easy AI difficulty is the default");
            Check(DerbyAI.BlockChance(DerbyDifficulty.Easy) < DerbyAI.BlockChance(DerbyDifficulty.Normal),
                "Easy AI blockers land fewer blocks (" + DerbyAI.BlockChance(DerbyDifficulty.Easy) + " vs " + DerbyAI.BlockChance(DerbyDifficulty.Normal) + ")");
            Check(DerbyAI.BlockPowerScale(DerbyDifficulty.Easy) < DerbyAI.BlockPowerScale(DerbyDifficulty.Normal),
                "Easy AI blocks hit softer (" + DerbyAI.BlockPowerScale(DerbyDifficulty.Easy) + " vs " + DerbyAI.BlockPowerScale(DerbyDifficulty.Normal) + ")");
            Check(DerbyAI.BlockRangeScale(DerbyDifficulty.Easy) < DerbyAI.BlockRangeScale(DerbyDifficulty.Normal),
                "Easy AI blockers block from closer");
            Check(DerbyAI.EngageRange(DerbyDifficulty.Easy) < DerbyAI.EngageRange(DerbyDifficulty.Normal),
                "Easy AI blockers react later (" + DerbyAI.EngageRange(DerbyDifficulty.Easy) + " vs " + DerbyAI.EngageRange(DerbyDifficulty.Normal) + " ft)");
            Check(DerbyAI.EngageRange(DerbyDifficulty.Easy) > 0f, "Easy AI still reacts when the jammer is near");

            // Blockers never park: minimum cruising speed in the pack.
            Check(DerbyConstants.BlockerCruiseSpeed > 0f && DerbyConstants.BlockerCruiseSpeed < DerbyConstants.MaxSpeedBlocker,
                "Blockers have a cruising speed below their top speed (" + DerbyConstants.BlockerCruiseSpeed + " of " + DerbyConstants.MaxSpeedBlocker + " ft/s)");
            Check(DerbyConstants.BlockerCruiseSpeed >= 8f, "Blocker cruise speed is a real pace, not a crawl (" + DerbyConstants.BlockerCruiseSpeed + " ft/s)");
            Check(DerbyConstants.BlockerEngageMinSpeed > 0f && DerbyConstants.BlockerEngageMinSpeed < DerbyConstants.BlockerCruiseSpeed,
                "A blocker slows when she angles in to block, but still moves (" + DerbyConstants.BlockerEngageMinSpeed + " ft/s)");
            CheckNear(DerbyFlow.BlockerCruiseSpeed(false), DerbyConstants.BlockerCruiseSpeed, 0.001f, "Blocker cruise speed is used when the jammer is far");
            CheckNear(DerbyFlow.BlockerCruiseSpeed(true), DerbyConstants.BlockerEngageMinSpeed, 0.001f, "Blocker engage speed is used when the jammer is near");

            // Blocking slows and redirects, it does not glue the jammer in place.
            Check(DerbyConstants.BlockSlowJammer > 0.60f && DerbyConstants.BlockSlowJammer < 1f,
                "Pass 9: a blocked jammer keeps more speed than Pass 8 (" + DerbyConstants.BlockSlowJammer + " of her speed)");
            Check(DerbyConstants.BlockImpulseJammer < 9.7f && DerbyConstants.BlockImpulseJammer > 4f,
                "Pass 9: a block pushes the jammer less than Pass 8 (" + DerbyConstants.BlockImpulseJammer + ")");
            Check(DerbyConstants.BlockContactCooldown > DerbyConstants.BlockCooldown,
                "Hard block contact has a longer cooldown than a normal block (" + DerbyConstants.BlockContactCooldown + " vs " + DerbyConstants.BlockCooldown + " s)");
            Check(DerbyConstants.BlockGraceSeconds > 0.3f && DerbyConstants.BlockGraceSeconds < DerbyConstants.BlockContactCooldown,
                "The blocked jammer has a short grace window before another hard block (" + DerbyConstants.BlockGraceSeconds + " s)");
            Check(DerbyFlow.CanHardBlock(0f, false), "A hard block lands when both timers are clear");
            Check(!DerbyFlow.CanHardBlock(0.5f, false), "A blocker on contact cooldown cannot hard block");
            Check(!DerbyFlow.CanHardBlock(0f, true), "A jammer on grace cannot be hard blocked again");

            // Jammer ways past: push-through when clearly faster, and turbo off a turn.
            Check(DerbyConstants.JammerPushThroughMargin > 0f, "Push-through needs a clear speed advantage");
            Check(DerbyFlow.JammerPushesPast(16f, 11f), "A clearly faster jammer drives past a blocker with her body");
            Check(DerbyFlow.JammerPushesPast(19.2f, 13f), "A top-speed jammer drives past a cruising blocker");
            Check(!DerbyFlow.JammerPushesPast(12f, 11f), "A jammer barely faster does not drive through");
            Check(!DerbyFlow.JammerPushesPast(9f, 11f), "A slower jammer does not drive through");

            DerbyTrack track = new DerbyTrack();
            Check(track.IsInTurn(track.Length * 0.3f), "The middle of the track arc counts as a turn");
            Check(track.IsInTurn(track.Length * 0.8f), "The second turn counts as a turn");
            Check(!track.IsInTurn(2f), "The straight after the start line is not a turn");
            Check(DerbyFlow.TurnTurboEarned(DerbyConstants.TurnTurboMinSpeed), "A jammer at the turbo speed earns it off the turn");
            Check(!DerbyFlow.TurnTurboEarned(DerbyConstants.TurnTurboMinSpeed - 0.1f), "A slower jammer does not earn the turn turbo");
            Check(DerbyConstants.TurnTurboKick > 0f && DerbyConstants.TurnTurboMultiplier > 1f && DerbyConstants.TurnTurboCooldown > 1f,
                "The turn turbo is a short boost on a cooldown");

            // Score tick feedback.
            Check(DerbyScoring.PassBanner(1, "Ghastly Monsters") == "PASSED! +1 - GHASTLY MONSTERS", "Passing a blocker shows a PASSED! +1 banner");
            Check(DerbyScoring.PassBanner(2, "The Cryptids") == "PASSED! +2 - THE CRYPTIDS", "Two passes in one frame show +2");
        }

        // ---------- 30. Pass 9: no team ever shows two of the same monster ----------
        private static void CheckNoDuplicateMonstersOnTeam()
        {
            string[][] skaterNames =
            {
                new[] { "Mummy", "Vlad", "Bones", "Ghoul", "Brute", "Spectre" },
                new[] { "Ozzy", "Abbot", "Pickles", "Jersey", "Chupa", "Nessie" }
            };
            string[][] skaterSpecies =
            {
                new[] { "mummy", "vampire", "skeleton", "ghoul", "brute", "phantom" },
                new[] { "werewolf", "bigfoot", "mothman", "Jersey Devil", "chupacabra", "lake monster" }
            };

            bool[] usedRows = new bool[DerbyConstants.RosterRows];
            for (int t = 0; t < 2; t++)
            {
                TeamId team = (TeamId)t;

                // Spawn: the five rink slots use five different monsters, each once.
                int[] rinkRows = new int[5];
                string[] rinkNames = new string[5];
                string[] rinkSpecies = new string[5];
                for (int slot = 0; slot < 5; slot++)
                {
                    rinkRows[slot] = DerbyArt.RowFor(team, slot);
                    rinkNames[slot] = skaterNames[t][slot];
                    rinkSpecies[slot] = skaterSpecies[t][slot];
                }

                for (int slot = 0; slot < 5; slot++)
                {
                    Check(rinkRows[slot] >= 0 && rinkRows[slot] < DerbyConstants.RosterRows, "Pass 9: rink slot " + slot + " on team " + t + " has a valid art row");
                    if (rinkRows[slot] >= 0 && rinkRows[slot] < DerbyConstants.RosterRows)
                    {
                        Check(!usedRows[rinkRows[slot]], "Pass 9: art row " + rinkRows[slot] + " is used by only one team slot");
                        usedRows[rinkRows[slot]] = true;
                    }
                    for (int other = slot + 1; other < 5; other++)
                    {
                        Check(rinkRows[slot] != rinkRows[other], "Pass 9: team " + t + " has no duplicate monster art at spawn (slots " + slot + " and " + other + ")");
                        Check(rinkNames[slot] != rinkNames[other], "Pass 9: team " + t + " has no duplicate monster name at spawn");
                        Check(rinkSpecies[slot] != rinkSpecies[other], "Pass 9: team " + t + " has no duplicate monster species at spawn");
                    }
                }

                // The bench art row is the pivot row. That is safe only because a sub keeps
                // the outgoing slot's monster art instead of copying the bench row onto the track.
                int benchRow = DerbyArt.RowFor(team, DerbyConstants.BenchSlot);
                Check(benchRow == DerbyArt.RowFor(team, 1), "Pass 9: bench art row matches the pivot row on team " + t);
                Check(DerbyArt.SubIncomingRow(DerbyArt.RowFor(team, 2)) != benchRow,
                    "Pass 9: a substituted blocker does not copy the pivot's monster art (team " + t + ")");
                Check(DerbyArt.SubIncomingRow(DerbyArt.RowFor(team, 3)) != benchRow,
                    "Pass 9: a substituted blocker 2 does not copy the pivot's monster art (team " + t + ")");
                Check(DerbyArt.SubIncomingRow(DerbyArt.RowFor(team, 0)) == DerbyArt.RowFor(team, 0),
                    "Pass 9: a substituted jammer keeps the jammer's monster art (team " + t + ")");

                // Simulate three rounds of subs into every rink slot: rows on the rink stay unique.
                string benchName = skaterNames[t][DerbyConstants.BenchSlot];
                for (int round = 0; round < 3; round++)
                {
                    for (int slot = 0; slot < 5; slot++)
                    {
                        int incomingRow = DerbyArt.SubIncomingRow(rinkRows[slot]);
                        rinkRows[slot] = incomingRow;
                        string swapName = rinkNames[slot];
                        rinkNames[slot] = benchName;
                        benchName = swapName;

                        for (int a = 0; a < 5; a++)
                        {
                            for (int b = a + 1; b < 5; b++)
                            {
                                Check(rinkRows[a] != rinkRows[b],
                                    "Pass 9: sub round " + round + " team " + t + " leaves no duplicate monster art on the rink");
                                Check(rinkNames[a] != rinkNames[b],
                                    "Pass 9: sub round " + round + " team " + t + " leaves no duplicate monster name on the rink");
                            }
                        }
                    }
                }
            }

            int totalUsed = 0;
            for (int i = 0; i < usedRows.Length; i++)
            {
                if (usedRows[i]) totalUsed++;
            }
            Check(totalUsed == 10, "Pass 9: all ten monsters are used once across both teams (got " + totalUsed + ")");
            Check(DerbyArt.SubIncomingRow(-5) == 0 && DerbyArt.SubIncomingRow(99) == DerbyConstants.RosterRows - 1,
                "Pass 9: SubIncomingRow clamps a bad row");
        }

        // ---------- 31. Pass 9: camera follows the controlled skater's facing ----------
        private static void CheckCameraFollowsFacing()
        {
            float pitch = DerbyConstants.CameraPitchDegrees;
            Check(DerbyConstants.CameraFollowRateDegrees > 0f, "Pass 9: the camera swings toward the skater's facing");
            Check(DerbyConstants.CameraOrbitReturnDelay > 0f, "Pass 9: mouse orbit holds for a moment before returning");
            Check(DerbyConstants.CameraOrbitReturnRateDegrees > 0f, "Pass 9: mouse orbit eases back behind the skater");

            // Follow yaw moves toward the heading at the follow rate and arrives.
            float yaw = DerbyOrbit.FollowYaw(0f, 90f, 200f, 0.25f);
            CheckNear(yaw, 50f, 0.01f, "Follow yaw steps toward the skater's heading at the follow rate");
            yaw = DerbyOrbit.FollowYaw(yaw, 90f, 200f, 1f);
            CheckNear(yaw, 90f, 0.01f, "Follow yaw reaches the skater's heading");
            float wrapped = DerbyOrbit.FollowYaw(170f, -170f, 200f, 0.05f);
            Check(Mathf.Abs(Mathf.DeltaAngle(wrapped, 180f)) < 0.01f, "Follow yaw takes the short way across the seam");
            CheckNear(DerbyOrbit.BehindYaw(135f), 135f, 0.001f, "The camera yaw behind a facing is that facing heading");

            // For any facing, the camera sits behind the skater's back and looks where she faces.
            float[] headings = { 0f, 45f, 90f, 180f, -135f };
            for (int i = 0; i < headings.Length; i++)
            {
                float heading = headings[i];
                Vector3 skaterForward = new Vector3(Mathf.Sin(heading * Mathf.Deg2Rad), 0f, Mathf.Cos(heading * Mathf.Deg2Rad));
                Quaternion rotation = DerbyOrbit.Rotation(pitch, DerbyOrbit.BehindYaw(heading), 0f);
                Vector3 camFlat = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up).normalized;
                Check(Vector3.Dot(camFlat, skaterForward) > 0.999f, "Camera looks the way the skater faces at heading " + heading);
                Vector3 pivot = new Vector3(10f, 0f, -5f);
                Vector3 camPosition = pivot - rotation * Vector3.forward * DerbyConstants.CameraDistance;
                Vector3 camToSkater = Vector3.ProjectOnPlane(pivot - camPosition, Vector3.up).normalized;
                Check(Vector3.Dot(camToSkater, skaterForward) > 0.999f, "Camera sits behind the skater's back at heading " + heading);
            }

            // Pass 10: turning around to skate the other way swings the camera behind the new facing.
            float turnFacing = 135f;
            CheckNear(DerbyOrbit.BehindYaw(turnFacing), turnFacing, 0.001f, "After a turn-around the camera sits behind the new facing");
            float swung = DerbyOrbit.FollowYaw(0f, turnFacing, DerbyConstants.CameraFollowRateDegrees, 1f);
            CheckNear(swung, turnFacing, 0.01f, "Follow yaw swings to a turned-around facing");

            // Mouse orbit is temporary: it eases back to zero, never back past zero.
            CheckNear(DerbyOrbit.ReturnOrbit(40f, 160f, 0.1f), 24f, 0.01f, "Orbit eases back toward behind the skater");
            CheckNear(DerbyOrbit.ReturnOrbit(40f, 160f, 1f), 0f, 0.01f, "Orbit returns fully behind the skater");
            CheckNear(DerbyOrbit.ReturnOrbit(-40f, 160f, 0.1f), -24f, 0.01f, "Orbit eases back from the other side");
            CheckNear(DerbyOrbit.ReturnOrbit(0f, 160f, 0.1f), 0f, 0.01f, "No orbit stays zero");
        }

        // ---------- 32. Pass 9: snappier player controls ----------
        private static void CheckPass9Controls()
        {
            CheckNear(DerbyConstants.MaxSpeedJammer, 19.2f, 0.001f, "Pass 9: jammer top speed is unchanged");
            CheckNear(DerbyConstants.MaxSpeedBlocker, 13.0f, 0.001f, "Pass 9: blocker top speed is unchanged");
            Check(DerbyConstants.PlayerTurnRateDegrees > 420f, "Pass 9: player turn rate is quicker than Pass 8 (" + DerbyConstants.PlayerTurnRateDegrees + " vs 420 deg/s)");
            Check(DerbyConstants.PlayerLowSpeedTurnRateDegrees > DerbyConstants.PlayerTurnRateDegrees,
                "Pass 9: steering is faster at low speed (" + DerbyConstants.PlayerLowSpeedTurnRateDegrees + " deg/s at rest)");

            float dt = 1f / 60f;
            Check(DerbyConstants.PlayerCoastDeceleration > 0f, "Without a pump the skater slows to a stop (" + DerbyConstants.PlayerCoastDeceleration + " ft/s^2)");

            // Low speed turn rate is used at rest and blends to the top-speed rate.
            float lowRate = Mathf.Lerp(DerbyConstants.PlayerLowSpeedTurnRateDegrees, DerbyConstants.PlayerTurnRateDegrees, 0f);
            float highRate = Mathf.Lerp(DerbyConstants.PlayerLowSpeedTurnRateDegrees, DerbyConstants.PlayerTurnRateDegrees, 1f);
            CheckNear(lowRate, DerbyConstants.PlayerLowSpeedTurnRateDegrees, 0.001f, "At rest the low-speed turn rate applies");
            CheckNear(highRate, DerbyConstants.PlayerTurnRateDegrees, 0.001f, "At top speed the normal turn rate applies");
            float slowStep = DerbyControls.TurnHeading(0f, 90f, lowRate, dt);
            float fastStep = DerbyControls.TurnHeading(0f, 90f, highRate, dt);
            Check(slowStep > fastStep, "A slow skater turns further per frame than a fast one");

            Check(DerbyConstants.InputBufferSeconds > 0f && DerbyConstants.InputBufferSeconds <= 0.3f,
                "Pass 9: a short press buffer keeps an early press (" + DerbyConstants.InputBufferSeconds + " s)");
        }

        // ---------- 33. Pass 10: whole rink scaled up, skater still reads against the lane ----------
        private static void CheckPass10RinkScale()
        {
            float s = DerbyConstants.RinkScale;
            CheckNear(s, 1.35f, 0.001f, "Pass 10: rink scale is 1.35");
            CheckNear(DerbyConstants.TrackWidth, 27f, 0.001f, "The skating lane is 27 ft wide (was 20 ft)");
            CheckNear(DerbyConstants.OfficialsLane, 13.5f, 0.001f, "The officials lane scales to 13.5 ft");
            CheckNear(DerbyConstants.RefLateral, 13.5f + 6.75f, 0.001f, "The ref lane centre scales with the rink");
            CheckNear(DerbyConstants.RefVisionRange, 40.5f, 0.001f, "The ref vision range scales to 40.5 ft");
            CheckNear(DerbyConstants.RefSpeed, 16f * s, 0.001f, "The ref speed scales to keep up on the bigger rink");
            CheckNear(DerbyConstants.PackHalfLength, 14.3f * s, 0.001f, "The engagement zone scales with the rink");
            CheckNear(DerbyConstants.PackClusterRadius, 13.2f * s, 0.001f, "The pack cluster radius scales with the rink");
            CheckNear(DerbyConstants.WaterfallContactRange, 3.2f, 0.001f, "Skater contact reaches stay tied to skater size");
            CheckNear(DerbyConstants.BlockRange, 2.3f, 0.001f, "Block reach stays tied to skater size");
            CheckNear(DerbyConstants.PenaltyBoxLength, 9f * s, 0.001f, "Penalty box length scales with the rink");
            CheckNear(DerbyConstants.PenaltyBoxWidth, 5.5f * s, 0.001f, "Penalty box width scales with the rink");
            Check(DerbyConstants.PenaltyBoxCenterX + DerbyConstants.PenaltyBoxLength * 0.5f < DerbyConstants.TrackHalfStraight,
                "Penalty boxes fit inside the pit");
            CheckNear(DerbyConstants.CameraDistance, 234f * s, 0.001f, "Camera distance scales with the rink");

            // A skater's size against the wider lane: she stays the same size, the lane is bigger.
            float skaterWidth = DerbyConstants.SkaterRadius * 2f;
            float skaterHeight = DerbyConstants.RosterCellPixels / DerbyArt.PixelsPerUnit;
            CheckNear(skaterHeight, 4.8f, 0.001f, "A skater is still 4.8 ft tall");
            Check(DerbyConstants.TrackWidth >= skaterWidth * 12f, "The lane fits at least 12 skater widths (" + (DerbyConstants.TrackWidth / skaterWidth).ToString("0.0") + ")");
            Check(DerbyConstants.TrackWidth >= skaterHeight * 4f, "The lane is at least 4 skater heights wide (" + (DerbyConstants.TrackWidth / skaterHeight).ToString("0.0") + ")");
            Check(DerbyConstants.TrackWidth - 2f * DerbyConstants.TrackEdgeMargin >= DerbyConstants.SkaterMinSeparation * 10f,
                "The usable lane has room for a pack to spread out");
        }

        // ---------- 34. Pass 10: every pump is speed, pump to skate ----------
        private static void CheckPass10Pump()
        {
            float cap = DerbyConstants.MaxSpeedJammer;
            Check(DerbyConstants.PumpPushPerTap > 0f, "Every pump tap has a speed push (" + DerbyConstants.PumpPushPerTap + " ft/s)");
            Check(DerbyConstants.PlayerPumpDrag > 0f, "Gliding bleeds speed without pumping (" + DerbyConstants.PlayerPumpDrag + " ft/s^2)");
            Check(DerbyConstants.PlayerCoastDeceleration > 0f, "No input coast bleeds speed (" + DerbyConstants.PlayerCoastDeceleration + " ft/s^2)");

            // One tap from rest moves the skater right away.
            float speed = DerbySkatePush.Pump(0f, cap);
            CheckNear(speed, DerbyConstants.PumpPushPerTap, 0.001f, "One pump tap from rest gives speed right away");

            // Every tap adds speed, capped at top speed.
            float prev = speed;
            bool everyTapPushes = true;
            int taps = 1;
            while (speed < cap - 0.001f && taps < 100)
            {
                prev = speed;
                speed = DerbySkatePush.Pump(speed, cap);
                if (speed <= prev) everyTapPushes = false;
                taps++;
            }
            Check(everyTapPushes, "Every pump tap adds speed until the cap");
            CheckNear(speed, cap, 0.001f, "Pumping reaches the top speed cap exactly");
            Check(taps >= 4 && taps <= 10, "Top speed takes about 7 taps from rest (got " + taps + ")");
            CheckNear(DerbySkatePush.TapsToTopSpeed(0f, cap), taps, 0, "TapsToTopSpeed matches the tap loop");
            CheckNear(DerbySkatePush.Pump(cap, cap), cap, 0.001f, "Pumping at the cap does not go past top speed");
            CheckNear(DerbySkatePush.Pump(cap + 5f, cap), cap, 0.001f, "The cap is a hard top speed ceiling");
            Check(DerbySkatePush.Pump(cap - 0.5f, cap) <= cap, "A tap near the cap stops at the cap");
            Check(DerbySkatePush.Pump(cap * 0.5f, cap) > cap * 0.5f, "A tap at half speed raises speed immediately");

            // Without pumping, holding a direction still glides down to a stop.
            float dt = 1f / 60f;
            float glide = cap;
            int frames = 0;
            while (glide > 0.001f && frames < 2000)
            {
                float next = DerbySkatePush.Glide(glide, DerbyConstants.PlayerPumpDrag, dt);
                Check(next <= glide, "Gliding never adds speed");
                glide = next;
                frames++;
            }
            Check(glide <= 0.001f, "Without pumping the skater comes to a stop");
            float stopSeconds = frames * dt;
            Check(stopSeconds > 1f && stopSeconds < 8f, "Coasting to a stop takes a few seconds (" + stopSeconds.ToString("0.0") + " s from top speed)");
            CheckNear(DerbySkatePush.Glide(0f, DerbyConstants.PlayerPumpDrag, dt), 0f, 0.001f, "A stopped skater stays stopped without pumping");

            // One tap from rest gives a short glide, not a stop in one frame.
            float afterTap = DerbySkatePush.Pump(0f, cap);
            float glideTime = afterTap / DerbyConstants.PlayerPumpDrag;
            Check(glideTime > 0.5f && glideTime < 2f, "One tap glides for about " + glideTime.ToString("0.0") + " s, which is not a chore");
        }

        // ---------- 28. Pass 8: per-monster animation strips and sheet fallback ----------
        private static void CheckAnimationStrips()
        {
            string[] moves = { "run", "punch", "block", "elbow", "trip", "knockdown", "wallslam", "waterfall" };
            string[] keys = { "ozzy", "abbot", "pickles", "jersey", "chupa", "mummy", "bones", "vlad", "ghoul", "brute" };

            Check(DerbyAnim.MoveNames.Length == moves.Length, "There are 8 strip move names");
            for (int m = 0; m < moves.Length; m++)
            {
                Check(DerbyAnim.MoveNames[m] == moves[m], "Strip move " + m + " is " + moves[m]);
                Check(DerbyAnim.MoveName((DerbyMove)(m + 1)) == moves[m], "DerbyMove " + (m + 1) + " maps to strip " + moves[m]);
            }
            Check(DerbyAnim.MoveName(DerbyMove.None) == "", "No move has no strip name");
            Check(DerbyAnim.GetClip(0, DerbyMove.None) == null, "No-move strip is null");
            Check(DerbyAnim.ResourcePath(0, "run") == "DerbyArt/anim/anim_ozzy_run", "Ozzy run resource path");
            Check(DerbyAnim.ResourcePath(7, "elbow") == "DerbyArt/anim/anim_vlad_elbow", "Vlad elbow resource path");
            Check(DerbyAnim.ResourcePath(99, "run") == null, "Out-of-range row has no resource path");

            int loaded = 0;
            for (int row = 0; row < DerbyConstants.RosterRows; row++)
            {
                Check(DerbyAnim.MonsterForRow(row) == keys[row], "Row " + row + " animation key is " + keys[row]);
                for (int m = 0; m < moves.Length; m++)
                {
                    string move = moves[m];
                    DerbyClip clip = DerbyAnim.GetClip(row, move);
                    Check(clip != null, "Strip loads " + keys[row] + " " + move);
                    if (clip == null) continue;
                    loaded++;
                    int expectedCount = move == "knockdown" ? 16 : 8;
                    Check(clip.Count == expectedCount, keys[row] + " " + move + " has " + expectedCount + " frames (got " + clip.Count + ")");
                    Check(clip.Fps > 0f, keys[row] + " " + move + " has a positive fps");
                    Check(clip.FrameWidth > 0 && clip.FrameHeight > 0, keys[row] + " " + move + " has a frame size");
                    Check(clip.Frames[0] != null && clip.Frames[clip.Count - 1] != null, keys[row] + " " + move + " frames are sprites");
                    if (clip.Count > 0 && clip.Frames[0] != null)
                    {
                        Texture2D tex = clip.Frames[0].texture;
                        Check(tex != null && tex.width == clip.FrameWidth * clip.Count && tex.height == clip.FrameHeight,
                            keys[row] + " " + move + " strip is one row of frames");
                        CheckNear(clip.Frames[0].rect.width, clip.FrameWidth, 0.01f, keys[row] + " " + move + " frame width");
                        CheckNear(clip.Frames[0].bounds.size.y, clip.FrameHeight / DerbyArt.PixelsPerUnit, 0.01f,
                            keys[row] + " " + move + " keeps sheet pixel scale");
                        Check(tex != null && tex.filterMode == FilterMode.Point, keys[row] + " " + move + " strip uses point filter");
                    }
                }
            }
            Check(loaded == moves.Length * DerbyConstants.RosterRows, "All 80 strips load in Resources/DerbyArt/anim");

            // Missing strips fall back: null clip, and the roster sheet still slices.
            Check(DerbyAnim.GetClip(0, "nosuchmove") == null, "Unknown move strip is null (sheet fallback)");
            Check(DerbyAnim.GetClip(2, "punch2") == null, "Unknown move name is null for any row");
            Check(DerbyAnim.GetClip(-1, "run") == null, "Row below range returns null");
            Check(DerbyAnim.GetClip(DerbyConstants.RosterRows, "run") == null, "Row above range returns null");
            Check(DerbyAnim.MonsterForRow(-1) == null && DerbyAnim.MonsterForRow(10) == null, "Out-of-range monster key is null");
            Check(!DerbyAnim.HasClip(0, "fly"), "HasClip is false for a missing strip");
            Check(DerbyAnim.HasClip(0, "run"), "HasClip is true for Ozzy run");
            Check(DerbyArt.GetSprite(0, 0) != null, "Roster sheet sprite still slices when a strip is missing");

            // Frame timing: run loops, one-shots hold the last frame.
            Check(DerbyAnim.FrameAt(DerbyMove.Run, 8, 0f, 12f) == 0, "Run starts on frame 0");
            Check(DerbyAnim.FrameAt(DerbyMove.Run, 8, 0.75f, 12f) == 1, "Run wraps: frame 9 of 8 is frame 1");
            Check(DerbyAnim.FrameAt(DerbyMove.Run, 8, 10f, 12f) < 8, "Run keeps looping");
            Check(DerbyAnim.FrameAt(DerbyMove.Knockdown, 16, 0f, 12f) == 0, "Knockdown starts on frame 0");
            Check(DerbyAnim.FrameAt(DerbyMove.Knockdown, 16, 10f, 12f) == 15, "One-shot holds its last frame");
            Check(DerbyAnim.FrameAt(DerbyMove.Elbow, 8, -5f, 12f) == 0, "Negative time clamps to frame 0");
            Check(DerbyAnim.FrameAt(DerbyMove.Run, 0, 1f, 12f) == 0, "Zero frame count is safe");
        }
    }
}
#endif
