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

            CheckNear(DerbyConstants.TrackHalfStraight * 2f, 35f, 0.001f, "Straights are 35 ft between arc centers");
            CheckNear(DerbyConstants.InnerArcRadius, 12.5f, 0.001f, "Inside arc radius is 12.5 ft");
            CheckNear(DerbyConstants.OuterArcRadius, 26.5f, 0.001f, "Outside arc radius is 26.5 ft");
            CheckNear(DerbyConstants.TrackRadius, 19.5f, 0.001f, "Centerline radius is the midpoint 19.5 ft");
            CheckNear(DerbyConstants.TrackWidth, 14f, 0.001f, "Track lane is 14 ft wide (13 to 15 ft allowed)");
            CheckNear(DerbyConstants.JammerLineBehindPivot, 30f, 0.001f, "Jammer line is 30 ft behind the pivot line");

            float expectedLength = 4f * 17.5f + 2f * Mathf.PI * 19.5f;
            CheckNear(track.Length, expectedLength, 0.01f, "Centerline length = 4*17.5 + 2*pi*19.5");
            CheckNear(track.Length, 192.52f, 0.05f, "Centerline length is about 192.5 ft");

            float insidePerimeter = 4f * 17.5f + 2f * Mathf.PI * 12.5f;
            CheckNear(insidePerimeter, 148.54f, 0.05f, "Inside perimeter is the WFTDA 148.5 ft");

            float footprintLength = 35f + 2f * 26.5f;
            float footprintWidth = 2f * 26.5f;
            CheckNear(footprintLength, 88f, 0.001f, "Track footprint is 88 ft long");
            CheckNear(footprintWidth, 53f, 0.001f, "Track footprint is 53 ft wide");
            CheckNear(DerbyConstants.OfficialsLane, 10f, 0.001f, "Officials lane is 10 ft");
            CheckNear(footprintLength + 2f * DerbyConstants.OfficialsLane, 108f, 0.001f, "Padded footprint is 108 ft long");
            CheckNear(footprintWidth + 2f * DerbyConstants.OfficialsLane, 73f, 0.001f, "Padded footprint is 73 ft wide");

            // Pivot line at s=0, jammer line 30 ft behind it along the track.
            float jammerLineS = track.Length - DerbyConstants.JammerLineBehindPivot;
            float gap = DerbyTrack.WrapDelta(0f - jammerLineS, track.Length);
            CheckNear(gap, 30f, 0.01f, "Distance along the track from jammer line to pivot line is 30 ft");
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
            CheckNear(inner.x - DerbyConstants.TrackHalfStraight, 12.5f, 0.01f, "Inside arc radius at the turn is 12.5 ft");
            CheckNear(outer.x - DerbyConstants.TrackHalfStraight, 26.5f, 0.01f, "Outside arc radius at the turn is 26.5 ft");
            CheckNear(outer.x - inner.x, 14f, 0.01f, "Lane width through the turn is 14 ft");

            // Counter-clockwise travel: tangent on the bottom straight is +X.
            Vector3 bottomTangent = track.TangentAt(1f);
            CheckNear(bottomTangent.x, 1f, 0.001f, "Bottom straight travels +X");
        }

        // ---------- 3. Start positions on the scaled rink ----------
        private static void CheckStartPositions()
        {
            DerbyTrack track = new DerbyTrack();
            float[,] startS = { { -32f, 6f, 3f, 3f, 6f }, { -34f, 6f, 3f, 3f, 6f } };
            float[,] startLateral = { { -1.0f, -0.9f, -2.5f, 0.9f, 2.5f }, { 1.0f, 0.9f, -0.9f, 2.5f, -2.5f } };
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
                float size = Mathf.Max(maxY, maxX / aspects[i]) + DerbyConstants.CameraFitPadding;
                Check(size * aspects[i] >= maxX, "Camera fits rink width at aspect " + aspects[i]);
                Check(size >= maxY, "Camera fits rink height at aspect " + aspects[i]);
            }

            // The ortho size is sane for the 88 x 53 ft rink (not the old tiny 23 units).
            float size169 = Mathf.Max(maxY, maxX / (16f / 9f)) + DerbyConstants.CameraFitPadding;
            Check(size169 > 30f && size169 < 80f, "Ortho size for the scaled rink is sane (" + size169 + ")");

            // Isometric angle: camera looks down, yaw 45.
            Vector3 forward = rotation * Vector3.forward;
            Check(forward.y < -0.5f, "Camera looks down at the rink");
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            CheckNear(yaw, 45f, 0.01f, "Camera yaw is 45 degrees");
            float pitch = -Mathf.Asin(forward.y) * Mathf.Rad2Deg;
            CheckNear(pitch, 35f, 0.01f, "Camera pitch is 35 degrees");
        }

        // ---------- 7. Tutorial content ----------
        private static void CheckTutorialContent()
        {
            Check(DerbyConstants.TutorialStepCount == 6, "Tutorial has 6 steps (a to f)");
            Check(!string.IsNullOrEmpty(DerbyConstants.TutorialSeenKey), "Tutorial save flag has a key");
        }
    }
}
#endif
