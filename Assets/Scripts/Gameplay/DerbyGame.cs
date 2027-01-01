using System.Collections.Generic;
using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>
    /// Runs the whole slice at runtime: builds the graybox rink, creates the two teams,
    /// runs the jam clock, reads player input, drives AI, and applies the rules.
    /// </summary>
    public sealed class DerbyGame : MonoBehaviour
    {
        public const TeamId PlayerTeam = TeamId.Ghastly;

        private sealed class JammerTracker
        {
            public bool[] InitialPassed = new bool[4];
            public bool[] PassedThisTrip = new bool[4];
            public float[] PrevRel = new float[4];
            public int Trip;            // 0 = initial pass, 1+ = scoring trips
            public int TripPassCount;
        }

        private struct BannerEvent
        {
            public string Text;
            public Color Color;
        }

        // Names follow the roster sheet rows. Slot order: jammer, pivot, blockers 1-3, bench.
        private static readonly string[][] SkaterNames =
        {
            new[] { "Mummy", "Vlad", "Bones", "Ghoul", "Brute", "Spectre" },
            new[] { "Ozzy", "Abbot", "Pickles", "Jersey", "Chupa", "Nessie" }
        };

        private static readonly string[][] SkaterSpecies =
        {
            new[] { "mummy", "vampire", "skeleton", "ghoul", "brute", "phantom" },
            new[] { "werewolf", "bigfoot", "mothman", "Jersey Devil", "chupacabra", "lake monster" }
        };

        // Start slots per team, indexed [team, teamSlot]. Slot 0 jammer, 1 pivot, 2-4 blockers,
        // slot 5 bench (starts off the rink). Feet on the track: jammers start behind the jammer
        // line, the pack starts past the pivot line. Pass 10: scaled with the rink (x1.35).
        private const float S = DerbyConstants.RinkScale;
        private static readonly float[,] StartS =
        {
            { -32f * S, 6f * S, 3f * S, 3f * S, 6f * S, 0f },
            { -34f * S, 6f * S, 3f * S, 3f * S, 6f * S, 0f }
        };

        private static readonly float[,] StartLateral =
        {
            { -1.0f * S, -0.9f * S, -2.5f * S, 0.9f * S, 2.5f * S, 0f },
            { 1.0f * S, 0.9f * S, -0.9f * S, 2.5f * S, -2.5f * S, 0f }
        };

        private DerbyTrack _track;
        private Camera _camera;
        private Transform _worldRoot;
        private Skater[][] _teamSkaters;
        private TeamPlayState[] _plays;
        private JammerTracker[] _trackers;
        private LineRenderer[] _wallLines;
        private LineRenderer[] _whipLines;

        private readonly int[] _score = new int[2];
        private readonly Queue<BannerEvent> _bannerQueue = new Queue<BannerEvent>();
        private string _currentBanner = string.Empty;
        private Color _currentBannerColor = Color.white;
        private float _bannerTimer;

        private JamState _state;
        private JamEndReason _endReason;
        private float _timeLeft;
        private float _preJamTimeLeft;
        private int _leadTeam = -1;
        private int _controlledSlot;
        private float _manualSwitchGrace;
        private float _autoSwitchTimer;
        private float _noLeadWarnTimer;
        private float _aiPlayTimer;
        private int _aiPreJamCursor;

        // Button-mash sprint for the player-controlled skater.
        private readonly DerbySprint _sprint = new DerbySprint();

        // Pass 4: bench subs, referee, fouls and penalty box, wall slam feedback.
        private readonly DerbySub[] _subs = { new DerbySub(), new DerbySub() };
        private readonly DerbyPenaltyBox _penaltyBox = new DerbyPenaltyBox();
        private readonly float[,] _savedS = new float[2, 6];
        private readonly float[,] _savedLateral = new float[2, 6];
        private Referee _referee;
        private Skater _refWatched;
        private float _aiSubTimer;
        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeStrength;
        private Vector3 _cameraBasePosition;

        // Pass 5: slime patches left by the ghoul power.
        private sealed class SlimePatch
        {
            public Skater Owner;
            public Vector3 Position;
            public float TimeLeft;
            public float Radius;
            public float SlipCooldown;
        }
        private readonly List<SlimePatch> _slimePatches = new List<SlimePatch>();

        // Pass 6: camera orbit and dirty move feedback.
        private float _orbitYaw;
        // Pass 9: camera follows the controlled skater's facing; mouse orbit eases back.
        private float _followYaw;
        private float _orbitIdleTimer;
        private float _dashBuffer;
        private readonly float[] _scoreFlash = new float[2];
        private readonly int[] _lastPassPoints = new int[2];
        private DerbyHud _hud;
        private bool _pointerOverHud;
        private DirtyMove _dirtyLastMove = DirtyMove.None;
        private bool _dirtyLastHit;
        private float _dirtyFeedbackTimer;

        // Tutorial overlay
        private bool _tutorialOpen;
        private int _tutorialStep;

        // ---------- Public read-only state for the HUD ----------
        public JamState State { get { return _state; } }
        public JamEndReason EndReason { get { return _endReason; } }
        public float TimeLeft { get { return _timeLeft; } }
        public float PreJamTimeLeft { get { return _preJamTimeLeft; } }
        public int LeadTeam { get { return _leadTeam; } }
        public int PlayerControlledSlot { get { return _controlledSlot; } }
        public float PackCenterUnwrapped { get; private set; }
        public int PackMemberCount { get; private set; }
        public float BannerTimer { get { return _bannerTimer; } }
        public string CurrentBanner { get { return _currentBanner; } }
        public Color CurrentBannerColor { get { return _currentBannerColor; } }
        public float BannerAlpha
        {
            get
            {
                if (_bannerTimer <= 0f) return 0f;
                return Mathf.Clamp01(_bannerTimer / 0.3f);
            }
        }
        public Skater ControlledSkater
        {
            get { return GetSkater(PlayerTeam, _controlledSlot); }
        }
        public bool PlayerHasLead
        {
            get { return _state == JamState.Jam && _leadTeam == (int)PlayerTeam; }
        }

        public int ScoreGhastly { get { return _score[(int)TeamId.Ghastly]; } }
        public int ScoreCryptids { get { return _score[(int)TeamId.Cryptids]; } }

        public int GetScore(TeamId team) { return _score[(int)team]; }
        public float JammerLineS { get { return _track.Length - DerbyConstants.JammerLineBehindPivot; } }

        public Skater GetSkater(TeamId team, int teamSlot)
        {
            if (_teamSkaters == null) return null;
            return _teamSkaters[(int)team][teamSlot];
        }

        public Skater GetJammer(TeamId team)
        {
            return GetSkater(team, 0);
        }

        public TeamPlayState PlayFor(TeamId team)
        {
            return _plays[(int)team];
        }

        public int GetInitialPassCount(TeamId team)
        {
            JammerTracker tracker = _trackers[(int)team];
            int count = 0;
            for (int i = 0; i < 4; i++)
            {
                if (tracker.InitialPassed[i]) count++;
            }
            return count;
        }

        public int GetTripPassCount(TeamId team)
        {
            return _trackers[(int)team].TripPassCount;
        }

        public int GetTripNumber(TeamId team)
        {
            return _trackers[(int)team].Trip;
        }

        // ---------- Bench, referee and fouls (HUD reads these) ----------
        public Skater BenchSkater { get { return GetSkater(PlayerTeam, DerbyConstants.BenchSlot); } }
        public string BenchName
        {
            get
            {
                Skater bench = BenchSkater;
                return bench != null ? bench.DisplayName : "-";
            }
        }
        public float PlayerSubChangeoverLeft { get { return _subs[(int)PlayerTeam].ChangeoverLeft; } }
        public bool PlayerSubInProgress { get { return _subs[(int)PlayerTeam].InProgress; } }
        public int FoulsGhastly { get { return _penaltyBox.Fouls(TeamId.Ghastly); } }
        public int FoulsCryptids { get { return _penaltyBox.Fouls(TeamId.Cryptids); } }
        public string RefWatchingName
        {
            get { return _refWatched != null ? _refWatched.DisplayName : string.Empty; }
        }
        public bool RefWatchingSomeone { get { return _refWatched != null; } }
        public float PenaltyLeftFor(TeamId team, int slot) { return _penaltyBox.PenaltyLeft(team, slot); }
        public bool IsInPenaltyBox(TeamId team, int slot) { return _penaltyBox.IsInBox(team, slot); }

        // ---------- Pass 5: monster power, out of bounds, ref sense (HUD and AI read these) ----------
        public MonsterPower ControlledPower
        {
            get { Skater skater = ControlledSkater; return skater != null ? skater.PowerKind : MonsterPower.None; }
        }
        public string ControlledPowerName { get { return DerbyPower.Name(ControlledPower); } }
        public float ControlledPowerCooldownLeft
        {
            get { Skater skater = ControlledSkater; return skater != null ? skater.PowerCooldownLeft : 0f; }
        }
        public float ControlledPowerFraction
        {
            get { Skater skater = ControlledSkater; return skater != null ? skater.PowerReadyFraction : 1f; }
        }
        public bool ControlledPowerReady
        {
            get { Skater skater = ControlledSkater; return skater != null && skater.PowerReady; }
        }
        public bool ControlledOutOfBounds
        {
            get { Skater skater = ControlledSkater; return skater != null && skater.OutOfBounds; }
        }
        public Vector3 RefPosition { get { return _referee != null ? _referee.Position : Vector3.zero; } }
        public Vector3 RefForward { get { return _referee != null ? _referee.Forward : Vector3.forward; } }
        public bool RefSees(Vector3 targetPosition)
        {
            return _referee != null && DerbyFouls.RefSees(targetPosition, _referee.Position, _referee.Forward);
        }

        // ---------- Pass 9 read-only state ----------
        public DerbyDifficulty Difficulty { get; private set; }
        public string DifficultyName { get { return Difficulty == DerbyDifficulty.Easy ? "EASY" : "NORMAL"; } }
        public float ScoreFlash(TeamId team) { return _scoreFlash[(int)team]; }
        public int LastPassPoints(TeamId team) { return _lastPassPoints[(int)team]; }

        // ---------- Pass 6 read-only state (HUD reads these) ----------
        public float OrbitYaw { get { return _orbitYaw; } }
        public bool SprintGliding { get { return _sprint.IsGliding; } }
        public float SprintGlideLeft { get { return _sprint.GlideLeft; } }
        public string ElbowStatus { get { return DirtyStatusFor(DirtyMove.Elbow); } }
        public string TripStatus { get { return DirtyStatusFor(DirtyMove.Trip); } }
        public string DirtyStatusFor(DirtyMove move)
        {
            Skater skater = ControlledSkater;
            if (skater == null) return "-";
            float cooldown = move == DirtyMove.Elbow ? skater.ElbowCooldown : skater.TripCooldown;
            bool recent = _dirtyFeedbackTimer > 0f && _dirtyLastMove == move;
            return DerbyDirty.StatusText(cooldown, recent, _dirtyLastHit);
        }

        // ---------- Sprint (HUD reads these) ----------
        public float SprintCharge { get { return _sprint.Charge; } }
        public bool SprintActive { get { return _sprint.IsBoosting; } }
        public bool SprintCoolingDown { get { return _sprint.IsCoolingDown; } }
        public bool SprintReady { get { return _sprint.IsFull; } }

        // ---------- Tutorial ----------
        public bool TutorialOpen { get { return _tutorialOpen; } }
        public int TutorialStep { get { return _tutorialStep; } }

        public void OpenTutorial()
        {
            _tutorialOpen = true;
            _tutorialStep = 0;
            Time.timeScale = 0f;
        }

        public void NextTutorialStep()
        {
            if (!_tutorialOpen) return;
            _tutorialStep++;
            if (_tutorialStep >= DerbyConstants.TutorialStepCount) CloseTutorial();
        }

        public void PreviousTutorialStep()
        {
            if (!_tutorialOpen) return;
            _tutorialStep = Mathf.Max(0, _tutorialStep - 1);
        }

        public void CloseTutorial()
        {
            _tutorialOpen = false;
            _tutorialStep = 0;
            Time.timeScale = 1f;
            PlayerPrefs.SetInt(DerbyConstants.TutorialSeenKey, 1);
            PlayerPrefs.Save();
        }

        private void OnDestroy()
        {
            if (_tutorialOpen) Time.timeScale = 1f;
        }

        // ---------- Unity lifecycle ----------
        private void Awake()
        {
            _track = new DerbyTrack();
            _trackers = new JammerTracker[2];
            _trackers[0] = new JammerTracker();
            _trackers[1] = new JammerTracker();
            _plays = new TeamPlayState[2];
            _plays[0] = new TeamPlayState();
            _plays[1] = new TeamPlayState();
            Difficulty = DerbyConstants.DefaultDifficulty;

            EnsureCameraAndLight();
            BuildWorld();
            CreateSkaters();
            CreateReferee();
            CreateHud();

            _aiPreJamCursor = 0;
            ResetRound();

            // First Play: open the tutorial. After Skip or Finish, the flag stops it.
            if (PlayerPrefs.GetInt(DerbyConstants.TutorialSeenKey, 0) == 0) OpenTutorial();
        }

        private void EnsureCameraAndLight()
        {
            Camera cam = Camera.main;
            if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                GameObject camObject = new GameObject("Derby Camera");
                camObject.tag = "MainCamera";
                cam = camObject.AddComponent<Camera>();
            }

            _camera = cam;
            _camera.orthographic = true;
            _camera.nearClipPlane = 0.3f;
            _camera.farClipPlane = 1200f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.045f, 0.05f, 0.065f, 1f);
            // Classic isometric angle: yaw 45, pitch 35, looking down at the rink.
            _camera.transform.rotation = DerbyOrbit.Rotation(DerbyConstants.CameraPitchDegrees, DerbyConstants.CameraYawDegrees, 0f);
            _camera.transform.position = new Vector3(0f, 0f, 0f) - _camera.transform.forward * DerbyConstants.CameraDistance;
            _cameraBasePosition = _camera.transform.position;
            FitCamera();

            bool hasListener = _camera.GetComponent<AudioListener>() != null;
            if (!hasListener) hasListener = Object.FindFirstObjectByType<AudioListener>() != null;
            if (!hasListener) _camera.gameObject.AddComponent<AudioListener>();

            Light light = Object.FindFirstObjectByType<Light>();
            if (light == null)
            {
                GameObject lightObject = new GameObject("Derby Light");
                light = lightObject.AddComponent<Light>();
            }
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            light.color = Color.white;
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            light.enabled = true;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.4f, 0.42f, 0.48f, 1f);
        }

        private void FitCamera()
        {
            if (_camera == null) return;
            float aspect = Mathf.Max(0.5f, _camera.aspect);

            // Project the rink plus officials lane onto the camera's right and up axes.
            float halfX = DerbyTrack.L + DerbyConstants.OuterArcRadius + DerbyConstants.OfficialsLane;
            float halfZ = DerbyConstants.OuterArcRadius + DerbyConstants.OfficialsLane;
            Vector3 right = _camera.transform.right;
            Vector3 up = _camera.transform.up;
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

            // Pass 7: zoomed in so skaters read big on screen.
            _camera.orthographicSize = (Mathf.Max(maxY, maxX / aspect) + DerbyConstants.CameraFitPadding) * DerbyConstants.CameraZoom;
        }

        private void BuildWorld()
        {
            GameObject world = new GameObject("DerbyWorld");
            _worldRoot = world.transform;

            Material floorMaterial = DerbyVisuals.CreateMaterial("Floor", new Color(0.06f, 0.065f, 0.085f), false);
            Material infieldMaterial = DerbyVisuals.CreateMaterial("Infield", new Color(0.13f, 0.15f, 0.21f), false);
            Material trackMaterial = DerbyVisuals.CreateMaterial("Track", new Color(0.35f, 0.39f, 0.48f), false);
            Material laneMaterial = DerbyVisuals.CreateMaterial("OfficialsLane", new Color(0.19f, 0.21f, 0.27f), false);
            Material lipMaterial = DerbyVisuals.CreateMaterial("RinkLip", new Color(0.09f, 0.1f, 0.14f), false);
            Material boundaryMaterial = DerbyVisuals.CreateMaterial("BoundaryLine", new Color(0.88f, 0.9f, 0.95f), true);
            Material pivotLineMaterial = DerbyVisuals.CreateMaterial("PivotLine", new Color(0.95f, 0.96f, 1f), true);
            Material jammerLineMaterial = DerbyVisuals.CreateMaterial("JammerLine", new Color(1f, 0.82f, 0.25f), true);

            // Floor slab under the raised rink platform. The platform lip and floor give
            // the scene visible height in the isometric view.
            float floorY = -DerbyConstants.RinkLipHeight;
            DerbyVisuals.CreatePrimitive(
                PrimitiveType.Cube,
                "Floor",
                _worldRoot,
                new Vector3(0f, floorY - 0.5f, 0f),
                new Vector3(DerbyConstants.FloorWidth, 1f, DerbyConstants.FloorDepth),
                floorMaterial);

            const int segments = 192;
            float outerLateral = DerbyConstants.TrackHalfWidth + DerbyConstants.OfficialsLane;

            GameObject trackObject = new GameObject("TrackRing");
            trackObject.transform.SetParent(_worldRoot, false);
            MeshFilter trackFilter = trackObject.AddComponent<MeshFilter>();
            trackFilter.sharedMesh = DerbyVisuals.CreateTrackRingMesh(_track, 0f, segments);
            trackObject.AddComponent<MeshRenderer>().sharedMaterial = trackMaterial;

            GameObject laneObject = new GameObject("OfficialsLane");
            laneObject.transform.SetParent(_worldRoot, false);
            MeshFilter laneFilter = laneObject.AddComponent<MeshFilter>();
            laneFilter.sharedMesh = DerbyVisuals.CreateTrackBandMesh(_track, DerbyConstants.TrackHalfWidth, outerLateral, -0.01f, segments, "OfficialsLane");
            laneObject.AddComponent<MeshRenderer>().sharedMaterial = laneMaterial;

            GameObject infieldObject = new GameObject("Infield");
            infieldObject.transform.SetParent(_worldRoot, false);
            MeshFilter infieldFilter = infieldObject.AddComponent<MeshFilter>();
            infieldFilter.sharedMesh = DerbyVisuals.CreateInfieldMesh(_track, 0f, segments);
            infieldObject.AddComponent<MeshRenderer>().sharedMaterial = infieldMaterial;

            GameObject lipObject = new GameObject("RinkLip");
            lipObject.transform.SetParent(_worldRoot, false);
            MeshFilter lipFilter = lipObject.AddComponent<MeshFilter>();
            lipFilter.sharedMesh = DerbyVisuals.CreateTrackWallMesh(_track, outerLateral, 0f, floorY, segments, "RinkLip");
            lipObject.AddComponent<MeshRenderer>().sharedMaterial = lipMaterial;

            BuildBoundaryLine("OuterBoundary", DerbyConstants.TrackHalfWidth, boundaryMaterial);
            BuildBoundaryLine("OfficialsLaneEdge", outerLateral, boundaryMaterial);
            BuildBoundaryLine("InnerBoundary", -DerbyConstants.TrackHalfWidth, boundaryMaterial);
            BuildAcrossTrackLine("PivotStartLine", 0f, pivotLineMaterial, 0.4f * DerbyConstants.RinkScale);
            BuildAcrossTrackLine("JammerStartLine", _track.Length - DerbyConstants.JammerLineBehindPivot, jammerLineMaterial, 0.35f * DerbyConstants.RinkScale);

            // Pass 10: visible penalty boxes in the pit, one per team, scaled with the rink.
            BuildPenaltyBoxes();

            Material lineGold = DerbyVisuals.CreateMaterial("PlayLink", new Color(1f, 0.86f, 0.3f), true);
            Material lineGhastly = DerbyVisuals.CreateMaterial("WhipLinkGhastly", DerbyConstants.GhastlyColor, true);
            Material lineCryptids = DerbyVisuals.CreateMaterial("WhipLinkCryptids", DerbyConstants.CryptidsColor, true);

            _wallLines = new LineRenderer[2];
            _whipLines = new LineRenderer[2];
            for (int t = 0; t < 2; t++)
            {
                _wallLines[t] = DerbyVisuals.CreateLine("WallLink_" + t, _worldRoot, lineGold, 0.2f, false, 2);
                _whipLines[t] = DerbyVisuals.CreateLine("WhipLink_" + t, _worldRoot, t == 0 ? lineGhastly : lineCryptids, 0.25f, false, 2);
                _wallLines[t].enabled = false;
                _whipLines[t].enabled = false;
            }
        }

        /// <summary>Pass 10: two marked penalty boxes in the infield, scaled with the rink.</summary>
        private void BuildPenaltyBoxes()
        {
            BuildPenaltyBox(
                "PenaltyBox_Ghastly",
                -DerbyConstants.PenaltyBoxCenterX,
                DerbyVisuals.CreateMaterial("PenaltyBoxGhastly", new Color(0.30f, 0.18f, 0.52f, 1f), false));
            BuildPenaltyBox(
                "PenaltyBox_Cryptids",
                DerbyConstants.PenaltyBoxCenterX,
                DerbyVisuals.CreateMaterial("PenaltyBoxCryptids", new Color(0.12f, 0.26f, 0.46f, 1f), false));
        }

        private void BuildPenaltyBox(string name, float centerX, Material fillMaterial)
        {
            GameObject box = new GameObject(name);
            box.transform.SetParent(_worldRoot, false);
            float length = DerbyConstants.PenaltyBoxLength;
            float width = DerbyConstants.PenaltyBoxWidth;
            DerbyVisuals.CreatePrimitive(
                PrimitiveType.Cube,
                name + "_Fill",
                box.transform,
                new Vector3(centerX, 0.02f, 0f),
                new Vector3(length, 0.04f, width),
                fillMaterial);

            Material outlineMaterial = DerbyVisuals.CreateMaterial(name + "_Line", new Color(0.88f, 0.9f, 0.95f), true);
            float hl = length * 0.5f;
            float hw = width * 0.5f;
            LineRenderer outline = DerbyVisuals.CreateLine(name + "_Outline", box.transform, outlineMaterial, 0.22f * DerbyConstants.RinkScale, true, 4);
            outline.SetPosition(0, new Vector3(centerX - hl, 0.06f, -hw));
            outline.SetPosition(1, new Vector3(centerX + hl, 0.06f, -hw));
            outline.SetPosition(2, new Vector3(centerX + hl, 0.06f, hw));
            outline.SetPosition(3, new Vector3(centerX - hl, 0.06f, hw));
        }

        private void BuildBoundaryLine(string name, float lateral, Material material)
        {
            const int samples = 192;
            LineRenderer line = DerbyVisuals.CreateLine(name, _worldRoot, material, 0.35f, true, samples);
            for (int i = 0; i < samples; i++)
            {
                float s = _track.Length * i / samples;
                Vector3 p = _track.PositionAt(s, lateral);
                line.SetPosition(i, new Vector3(p.x, 0.03f, p.z));
            }
        }

        private void BuildAcrossTrackLine(string name, float unwrappedS, Material material, float width)
        {
            LineRenderer line = DerbyVisuals.CreateLine(name, _worldRoot, material, width, false, 2);
            Vector3 a = _track.PositionAt(unwrappedS, -DerbyConstants.TrackHalfWidth);
            Vector3 b = _track.PositionAt(unwrappedS, DerbyConstants.TrackHalfWidth);
            line.SetPosition(0, new Vector3(a.x, 0.04f, a.z));
            line.SetPosition(1, new Vector3(b.x, 0.04f, b.z));
        }

        private void CreateSkaters()
        {
            GameObject skatersRoot = new GameObject("Skaters");
            skatersRoot.transform.SetParent(_worldRoot, false);

            _teamSkaters = new Skater[2][];
            for (int t = 0; t < 2; t++)
            {
                _teamSkaters[t] = new Skater[DerbyConstants.TeamSkaterCount];
                TeamId team = (TeamId)t;
                for (int slot = 0; slot < DerbyConstants.TeamSkaterCount; slot++)
                {
                    SkaterRole role = slot == 0 ? SkaterRole.Jammer : (slot == 1 ? SkaterRole.Pivot : SkaterRole.Blocker);
                    int formationSlot = slot == 0 ? -1 : Mathf.Min(slot - 1, 3);

                    GameObject go = new GameObject(DerbyConstants.TeamName(team) + "_" + SkaterNames[t][slot]);
                    go.transform.SetParent(skatersRoot.transform, false);
                    Skater skater = go.AddComponent<Skater>();
                    skater.Initialize(
                        this,
                        _track,
                        _camera,
                        team,
                        role,
                        SkaterNames[t][slot],
                        SkaterSpecies[t][slot],
                        slot,
                        formationSlot);
                    _teamSkaters[t][slot] = skater;
                }
            }
        }

        private void CreateReferee()
        {
            GameObject go = new GameObject("Referee");
            go.transform.SetParent(_worldRoot, false);
            _referee = go.AddComponent<Referee>();
            _referee.Initialize(_track);
        }

        private void CreateHud()
        {
            GameObject hudObject = new GameObject("DerbyHUD");
            _hud = hudObject.AddComponent<DerbyHud>();
            _hud.Initialize(this);
        }

        // ---------- Round and jam flow ----------
        public void ResetRound()
        {
            _state = JamState.PreJam;
            _endReason = JamEndReason.None;
            _timeLeft = DerbyConstants.JamSeconds;
            _preJamTimeLeft = DerbyConstants.PreJamSeconds;
            _score[0] = 0;
            _score[1] = 0;
            _leadTeam = -1;
            _controlledSlot = 0;
            _manualSwitchGrace = 0f;
            _autoSwitchTimer = 0f;
            _noLeadWarnTimer = 0f;
            _aiPlayTimer = DerbyConstants.AiPlayThinkInterval;
            _bannerQueue.Clear();
            _currentBanner = string.Empty;
            _currentBannerColor = Color.white;
            _bannerTimer = 0f;
            _sprint.Reset();
            _penaltyBox.Reset();
            _subs[0].Reset();
            _subs[1].Reset();
            _aiSubTimer = 0f;
            _refWatched = null;
            _shakeTimer = 0f;
            _shakeStrength = 0f;
            _slimePatches.Clear();
            _dirtyLastMove = DirtyMove.None;
            _dirtyFeedbackTimer = 0f;
            _orbitYaw = 0f;
            _orbitIdleTimer = 0f;
            _dashBuffer = 0f;
            _scoreFlash[0] = 0f;
            _scoreFlash[1] = 0f;
            _lastPassPoints[0] = 0;
            _lastPassPoints[1] = 0;

            for (int t = 0; t < 2; t++)
            {
                TeamId team = (TeamId)t;
                for (int slot = 0; slot < DerbyConstants.TeamSkaterCount; slot++)
                {
                    Skater skater = _teamSkaters[t][slot];
                    skater.ResetToStart(StartS[t, slot], StartLateral[t, slot]);
                    skater.SetOnRink(true);
                    skater.SetSelected(false);
                    if (slot == DerbyConstants.BenchSlot)
                    {
                        skater.SetOnRink(false);
                    }
                }

                _plays[t].ClearActive();
                _plays[t].Queued = PlayType.None;
                _plays[t].CooldownLeft = 0f;
            }

            // The AI queues a different play before each whistle: Wall, Whip, Waterfall.
            _aiPreJamCursor = (_aiPreJamCursor % 3) + 1;
            _plays[(int)TeamId.Cryptids].Queued = (PlayType)_aiPreJamCursor;

            UpdatePack();
            ResetJammerTrackers();
            UpdateSelectionVisual();
            _followYaw = ControlledSkater != null ? ControlledSkater.HeadingDeg : 0f;

            Debug.Log("Derby of the Damned: new jam ready.");
        }

        private void StartJam()
        {
            _state = JamState.Jam;
            _timeLeft = DerbyConstants.JamSeconds;
            _aiPlayTimer = DerbyConstants.AiPlayThinkInterval;
            AddBanner("SKATE!", Color.white);

            for (int t = 0; t < 2; t++)
            {
                TeamPlayState play = _plays[t];
                if (play.Queued == PlayType.None) continue;
                PlayType queued = play.Queued;
                play.Queued = PlayType.None;
                TryStartPlay((TeamId)t, queued);
            }

            Debug.Log("Derby of the Damned: jam started.");
        }

        private void EndJam(JamEndReason reason)
        {
            if (_state == JamState.RoundOver) return;

            _state = JamState.RoundOver;
            _endReason = reason;
            _timeLeft = Mathf.Max(0f, _timeLeft);

            for (int t = 0; t < 2; t++)
            {
                _plays[t].ClearActive();
                _plays[t].Queued = PlayType.None;
                _plays[t].CooldownLeft = 0f;
            }

            for (int t = 0; t < 2; t++)
            {
                for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
                {
                    _teamSkaters[t][slot].Tick(0f, new SkaterInput(), true);
                }
            }

            ShowBannerNow(
                reason == JamEndReason.CalledOff ? "JAM CALLED OFF" : "TIME EXPIRED",
                reason == JamEndReason.CalledOff ? Color.white : new Color(1f, 0.72f, 0.35f));

            if (reason == JamEndReason.CalledOff)
            {
                PlayerTeamLeadCallOffCount++;
            }

            Debug.Log("Derby of the Damned: jam over (" + reason + "). Ghastly " + ScoreGhastly + " - " + ScoreCryptids + " Cryptids.");
        }

        /// <summary>Diagnostic counter, not shown in the HUD.</summary>
        public int PlayerTeamLeadCallOffCount { get; private set; }

        private void ResetJammerTrackers()
        {
            for (int t = 0; t < 2; t++)
            {
                TeamId team = (TeamId)t;
                TeamId opposing = Other(team);
                Skater jammer = GetJammer(team);
                JammerTracker tracker = _trackers[t];
                tracker.Trip = 0;
                tracker.TripPassCount = 0;

                for (int i = 0; i < 4; i++)
                {
                    Skater opponent = GetSkater(opposing, i + 1);
                    tracker.InitialPassed[i] = false;
                    tracker.PassedThisTrip[i] = false;
                    tracker.PrevRel[i] = jammer.UnwrappedS - opponent.UnwrappedS;
                }
            }
        }

        private static TeamId Other(TeamId team)
        {
            return team == TeamId.Ghastly ? TeamId.Cryptids : TeamId.Ghastly;
        }

        // ---------- Frame update ----------
        private void Update()
        {
            if (_tutorialOpen)
            {
                if (Time.timeScale != 0f) Time.timeScale = 0f;
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            HandleCameraOrbit(dt);
            _pointerOverHud = _hud != null && _hud.PointerOverHud(Input.mousePosition);
            UpdateBannerTimer(dt);
            _noLeadWarnTimer = Mathf.Max(0f, _noLeadWarnTimer - dt);
            _manualSwitchGrace = Mathf.Max(0f, _manualSwitchGrace - dt);
            _dirtyFeedbackTimer = Mathf.Max(0f, _dirtyFeedbackTimer - dt);
            _dashBuffer = Mathf.Max(0f, _dashBuffer - dt);
            _scoreFlash[0] = Mathf.Max(0f, _scoreFlash[0] - dt);
            _scoreFlash[1] = Mathf.Max(0f, _scoreFlash[1] - dt);

            if (_state == JamState.RoundOver)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.R))
                {
                    ResetRound();
                }
                return;
            }

            if (_state == JamState.PreJam)
            {
                _preJamTimeLeft -= dt;
                HandleTabSwitch();
                HandlePlayKeys();
                UpdateReferee(dt);
                for (int t = 0; t < 2; t++)
                {
                    for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
                    {
                        Skater preJamSkater = _teamSkaters[t][slot];
                        if (preJamSkater.IsOnRink) preJamSkater.Tick(dt, new SkaterInput(), true);
                    }
                }
                if (_preJamTimeLeft <= 0f)
                {
                    _preJamTimeLeft = 0f;
                    StartJam();
                }
                return;
            }

            // Jam is live.
            _timeLeft -= dt;
            if (_timeLeft <= 0f)
            {
                _timeLeft = 0f;
                EndJam(JamEndReason.TimeExpired);
                return;
            }

            HandleTabSwitch();
            HandleAutoSwitch(dt);
            HandlePlayKeys();
            HandleSubKey();
            _sprint.Tick(dt);
            UpdateSprintGlide(dt);
            if (Input.GetKeyDown(KeyCode.C)) TryPlayerCallOff();
            if (ActionDown(GameAction.Power)) TryPlayerPower();
            if (_state != JamState.Jam) return;

            UpdatePack();
            UpdatePlayTimers(dt);
            UpdateAutoPlayCalling(dt);
            UpdateSubs(dt);
            UpdateAiSubs(dt);
            UpdatePenaltyBox(dt);

            for (int t = 0; t < 2; t++)
            {
                TeamId team = (TeamId)t;
                for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
                {
                    Skater skater = _teamSkaters[t][slot];
                    if (!skater.IsOnRink) continue;
                    SkaterInput input;
                    if (team == PlayerTeam && slot == _controlledSlot)
                    {
                        input = ReadPlayerInput();
                    }
                    else
                    {
                        input = SkaterAI.Think(this, _track, skater);
                    }
                    skater.Tick(dt, input, false);
                }
            }

            ResolveCollisions();
            UpdatePack();
            UpdateReferee(dt);
            HandleDirtyKeys();
            UpdateSlimePatches(dt);
            UpdateJammerPasses();

            if (_timeLeft <= 0f)
            {
                _timeLeft = 0f;
                EndJam(JamEndReason.TimeExpired);
            }
        }

        private void LateUpdate()
        {
            UpdateCameraPose(Mathf.Min(Time.deltaTime, 0.05f));
            FitCamera();
            UpdatePlayLines();
            UpdateScreenShake();
        }

        // ---------- Pass 6: camera orbit (mouse / right stick). Pass 9: eases back behind the skater. ----------
        private void HandleCameraOrbit(float dt)
        {
            float lookX = ReadAxisSafe("Mouse X") + ReadAxisSafe("Look X");
            bool looking = Mathf.Abs(lookX) > DerbyConstants.CameraOrbitDeadZone;
            _orbitYaw = DerbyOrbit.ApplyLookYaw(
                _orbitYaw, lookX, DerbyConstants.CameraOrbitSensitivity, DerbyConstants.CameraOrbitDeadZone);
            if (looking)
            {
                // Mouse look is a temporary orbit: hold it while the player looks, then return.
                _orbitIdleTimer = DerbyConstants.CameraOrbitReturnDelay;
            }
            else if (_orbitIdleTimer > 0f)
            {
                _orbitIdleTimer = Mathf.Max(0f, _orbitIdleTimer - dt);
            }
            else
            {
                _orbitYaw = DerbyOrbit.ReturnOrbit(_orbitYaw, DerbyConstants.CameraOrbitReturnRateDegrees, dt);
            }
            bool reset = DerbyOrbit.IsResetPressed(Input.GetKeyDown(KeyCode.Home));
            if (reset) _orbitYaw = 0f;
        }

        /// <summary>Pass 7: mouse button, keyboard alternate or controller face button, guarded from HUD clicks.</summary>
        private bool ActionDown(GameAction action)
        {
            if (!DerbyBindings.ActionAllowed(_pointerOverHud, _tutorialOpen)) return false;
            if (Input.GetMouseButtonDown(DerbyBindings.MouseButton(action))) return true;
            if (Input.GetKeyDown(DerbyBindings.KeyFor(action))) return true;
            return ReadButtonDown(DerbyBindings.PadAxis(action));
        }

        private static bool ReadButtonDown(string axisName)
        {
            try
            {
                return Input.GetButtonDown(axisName);
            }
            catch (System.ArgumentException)
            {
                return false;
            }
        }

        private static float ReadAxisSafe(string axisName)
        {
            try
            {
                return Input.GetAxisRaw(axisName);
            }
            catch (System.ArgumentException)
            {
                return 0f;
            }
        }

        private void UpdateCameraPose(float dt)
        {
            if (_camera == null) return;
            Skater controlled = ControlledSkater;
            if (controlled != null && controlled.IsOnRink)
            {
                // Pass 9: anchor the camera behind the skater's back and swing with her facing.
                _followYaw = DerbyOrbit.FollowYaw(
                    _followYaw,
                    DerbyOrbit.BehindYaw(controlled.HeadingDeg),
                    DerbyConstants.CameraFollowRateDegrees,
                    dt);
            }
            Quaternion rotation = DerbyOrbit.Rotation(
                DerbyConstants.CameraPitchDegrees, _followYaw, _orbitYaw);
            Vector3 pivot = Vector3.zero;
            if (controlled != null && controlled.IsOnRink) pivot = controlled.GroundPosition;
            _cameraBasePosition = pivot - rotation * Vector3.forward * DerbyConstants.CameraDistance;
            _camera.transform.rotation = rotation;
            _camera.transform.position = _cameraBasePosition;
        }

        // ---------- Pass 6: pump momentum glide ----------
        private void UpdateSprintGlide(float dt)
        {
            bool gliding = _sprint.IsGliding;
            if (gliding)
            {
                Skater controlled = ControlledSkater;
                if (controlled != null && controlled.IsOnRink)
                {
                    controlled.ApplySpeedBoost(_sprint.GlideFactor, 0.12f);
                    controlled.AddImpulse(controlled.Forward * (DerbyConstants.SprintGlideAcceleration * _sprint.GlideStrength * dt));
                }
            }
        }

        private SkaterInput ReadPlayerInput()
        {
            SkaterInput input = new SkaterInput();

            bool up = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            bool down = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);

            float horizontal = (right ? 1f : 0f) - (left ? 1f : 0f);
            float vertical = (up ? 1f : 0f) - (down ? 1f : 0f);

            // Camera-relative: the skater moves toward screen up / screen right no matter
            // what the camera angle is. Screen up is the camera's up axis flattened on the rink.
            input.DirectMove = true;
            input.MoveDirection = DerbyControls.CameraRelativeDirection(_camera.transform.rotation, horizontal, vertical);
            input.Throttle = vertical;
            input.Steer = horizontal;
            // Pass 9: keys are read every frame. A 0.15 second grace buffer keeps an early
            // dash press and fires it on the first frame the dash is ready, so no press is eaten.
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
            {
                _dashBuffer = DerbyConstants.InputBufferSeconds;
            }
            if (_dashBuffer > 0f && (ControlledSkater == null || ControlledSkater.DashCooldown <= 0f))
            {
                input.DashPressed = true;
                _dashBuffer = 0f;
            }
            // Pass 7: left click or Space or pad A blocks.
            input.BlockPressed = ActionDown(GameAction.Block);
            input.AllowReverse = false;

            // Pass 6: controller left stick steers too (same screen-relative motion).
            float padX = ReadAxisSafe("Horizontal");
            float padY = ReadAxisSafe("Vertical");
            if (Mathf.Abs(padX) > 0.2f) horizontal = Mathf.Clamp(padX, -1f, 1f);
            if (Mathf.Abs(padY) > 0.2f) vertical = Mathf.Clamp(padY, -1f, 1f);
            input.Throttle = vertical;
            input.Steer = horizontal;
            input.MoveDirection = DerbyControls.CameraRelativeDirection(_camera.transform.rotation, horizontal, vertical);

            // Pass 10: every key is a direction on screen. The skater turns to face it and
            // always skates forward, so S just turns around and skates the other way.
            // Tap Space to pump the skates. Every tap gives a speed push right away;
            // a full pump bar still starts a short sprint. Blockers still block on Space.
            if (Input.GetKeyDown(KeyCode.Space)) HandleSprintPump();
            return input;
        }

        private void HandleSprintPump()
        {
            Skater controlled = ControlledSkater;
            if (controlled == null) return;
            // Pass 10: every pump tap gives a speed push right away, even while the bar is
            // filling, sprinting or cooling down. The top speed cap still applies.
            controlled.AddPumpPush();
            DerbySfx.PlayPump(controlled.GroundPosition);
            if (_sprint.Pump())
            {
                controlled.AddSprintBurst();
                DerbySfx.PlaySprint(controlled.GroundPosition);
                AddBanner("SPRINT!", DerbyConstants.SelectionColor);
            }
        }

        // ---------- Control switching ----------
        private void HandleTabSwitch()
        {
            if (!Input.GetKeyDown(KeyCode.Tab)) return;

            for (int i = 0; i < DerbyConstants.RinkSkaterCount; i++)
            {
                _controlledSlot = (_controlledSlot + 1) % DerbyConstants.RinkSkaterCount;
                Skater candidate = _teamSkaters[(int)PlayerTeam][_controlledSlot];
                if (candidate.IsOnRink) break;
            }
            _manualSwitchGrace = DerbyConstants.ManualSwitchGrace;
            _autoSwitchTimer = 0f;
            UpdateSelectionVisual();
        }

        /// <summary>If the controlled skater left the rink (penalty box), take the next active skater.</summary>
        private void EnsureControlledSkaterActive()
        {
            Skater current = ControlledSkater;
            if (current != null && current.IsOnRink) return;

            for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
            {
                Skater candidate = _teamSkaters[(int)PlayerTeam][slot];
                if (candidate.IsOnRink)
                {
                    _controlledSlot = slot;
                    break;
                }
            }
            _autoSwitchTimer = 0f;
            UpdateSelectionVisual();
        }

        private void HandleAutoSwitch(float dt)
        {
            if (_manualSwitchGrace > 0f)
            {
                _autoSwitchTimer = 0f;
                return;
            }

            Skater current = ControlledSkater;
            if (current == null || !current.IsOnRink) return;
            // The user keeps the jammer. Auto switch only helps a blocker or pivot
            // who has fallen out of the action.
            if (current.Role == SkaterRole.Jammer)
            {
                _autoSwitchTimer = 0f;
                return;
            }

            float currentDistance = Mathf.Abs(current.UnwrappedS - PackCenterUnwrapped);
            Skater best = null;
            float bestDistance = currentDistance;

            for (int slot = 1; slot < DerbyConstants.RinkSkaterCount; slot++)
            {
                if (slot == _controlledSlot) continue;
                Skater mate = _teamSkaters[(int)PlayerTeam][slot];
                if (!mate.IsOnRink) continue;
                float distance = Mathf.Abs(mate.UnwrappedS - PackCenterUnwrapped);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = mate;
                }
            }

            bool shouldSwitch =
                currentDistance > DerbyConstants.AutoSwitchMinDistance &&
                best != null &&
                bestDistance < currentDistance - DerbyConstants.AutoSwitchAdvantage;

            if (shouldSwitch)
            {
                _autoSwitchTimer += dt;
                if (_autoSwitchTimer >= DerbyConstants.AutoSwitchDelay)
                {
                    _controlledSlot = best.TeamSlot;
                    _autoSwitchTimer = 0f;
                    UpdateSelectionVisual();
                }
            }
            else
            {
                _autoSwitchTimer = 0f;
            }
        }

        private void UpdateSelectionVisual()
        {
            for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
            {
                Skater skater = _teamSkaters[(int)PlayerTeam][slot];
                skater.SetSelected(slot == _controlledSlot && skater.IsOnRink);
            }
        }

        // ---------- Pack, blocking, collisions ----------
        private void UpdatePack()
        {
            // The pack is the largest cluster of non-jammers. Pick the candidate
            // whose neighborhood (PackClusterRadius along the track) holds the most blockers.
            float bestCenter = PackCenterUnwrapped;
            int bestCount = -1;

            for (int t = 0; t < 2; t++)
            {
                for (int slot = 1; slot < DerbyConstants.RinkSkaterCount; slot++)
                {
                    Skater candidateSkater = _teamSkaters[t][slot];
                    if (!candidateSkater.IsOnRink || candidateSkater.OutOfBounds) continue;
                    float candidate = candidateSkater.UnwrappedS;
                    float sum = 0f;
                    int count = 0;
                    for (int t2 = 0; t2 < 2; t2++)
                    {
                        for (int slot2 = 1; slot2 < DerbyConstants.RinkSkaterCount; slot2++)
                        {
                            Skater otherSkater = _teamSkaters[t2][slot2];
                            if (!otherSkater.IsOnRink || otherSkater.OutOfBounds) continue;
                            float other = otherSkater.UnwrappedS;
                            if (Mathf.Abs(other - candidate) <= DerbyConstants.PackClusterRadius)
                            {
                                sum += other;
                                count++;
                            }
                        }
                    }

                    if (count > bestCount)
                    {
                        bestCount = count;
                        bestCenter = count > 0 ? sum / count : candidate;
                    }
                }
            }

            PackCenterUnwrapped = bestCenter;
            PackMemberCount = bestCount;
        }

        public bool IsInPack(Skater skater)
        {
            if (skater == null || skater.OutOfBounds || skater.IsInjured) return false;
            return Mathf.Abs(skater.UnwrappedS - PackCenterUnwrapped) <= DerbyConstants.PackHalfLength;
        }

        /// <summary>Called by a skater when the block key or AI block fires.</summary>
        public void TryBlock(Skater blocker)
        {
            if (_state != JamState.Jam) return;
            if (blocker == null || !blocker.IsOnRink) return;
            if (blocker.Role == SkaterRole.Jammer) return;
            if (blocker.BlockCooldown > 0f) return;
            if (!IsInPack(blocker)) return;

            blocker.StartBlockCooldown();
            blocker.StartActionAnim(DerbyMove.Block, DerbyAnim.BlockAnimSeconds);

            // Pass 9: AI blockers on Easy reach for the hit and sometimes miss. Player blocks always land.
            bool aiBlock = blocker != ControlledSkater;
            if (aiBlock && Random.value > DerbyAI.BlockChance(Difficulty)) return;

            TeamId opposing = Other(blocker.Team);
            Skater best = null;
            float bestDistanceSq = DerbyConstants.BlockRange * DerbyConstants.BlockRange;

            for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
            {
                Skater target = _teamSkaters[(int)opposing][slot];
                if (!target.IsOnRink) continue;
                Vector3 delta = target.GroundPosition - blocker.GroundPosition;
                float distanceSq = delta.sqrMagnitude;
                if (distanceSq <= bestDistanceSq)
                {
                    bestDistanceSq = distanceSq;
                    best = target;
                }
            }

            if (best == null) return;

            Vector3 pushDirection = best.GroundPosition - blocker.GroundPosition;
            pushDirection.y = 0f;
            if (pushDirection.sqrMagnitude < 0.0001f)
            {
                pushDirection = blocker.Forward;
            }
            pushDirection.Normalize();

            bool targetIsJammer = best.Role == SkaterRole.Jammer;

            // Pass 9: block contact cooldown. After a hard block the jammer is briefly safe from
            // another hard block, so two clumps cannot lock together forever.
            if (targetIsJammer && best.HasBlockGrace)
            {
                best.AddImpulse(pushDirection * (DerbyConstants.BlockImpulseJammer * 0.2f));
                blocker.AddImpulse(-pushDirection * 0.5f);
                return;
            }

            // Blitz pace: fast and boosted (whip, sprint, dash) hits launch the victim harder.
            float baseImpulse = targetIsJammer ? DerbyConstants.BlockImpulseJammer : DerbyConstants.BlockImpulseOther;
            float impulse = DerbyImpact.LaunchImpulse(baseImpulse, blocker.Speed, blocker.IsBoosted, targetIsJammer);
            if (aiBlock) impulse *= DerbyAI.BlockPowerScale(Difficulty);

            best.ReceiveBlock(
                pushDirection * impulse,
                DerbyContact.SlowFactor(targetIsJammer));
            blocker.AddImpulse(-pushDirection * 1.0f);
            if (targetIsJammer)
            {
                best.StartBlockGrace();
                blocker.StartBlockContactCooldown();
            }
        }

        private void ResolveCollisions()
        {
            float minDistance = DerbyConstants.SkaterMinSeparation;

            for (int iteration = 0; iteration < 2; iteration++)
            {
                for (int ta = 0; ta < 2; ta++)
                {
                    for (int sa = 0; sa < DerbyConstants.RinkSkaterCount; sa++)
                    {
                        Skater a = _teamSkaters[ta][sa];
                        if (!a.IsOnRink) continue;
                        for (int tb = ta; tb < 2; tb++)
                        {
                            int firstSb = tb == ta ? sa + 1 : 0;
                            for (int sb = firstSb; sb < DerbyConstants.RinkSkaterCount; sb++)
                            {
                                Skater b = _teamSkaters[tb][sb];
                                if (!b.IsOnRink) continue;
                                Vector3 delta = b.GroundPosition - a.GroundPosition;
                                float distance = delta.magnitude;
                                if (distance >= minDistance) continue;

                                Vector3 normal;
                                if (distance > 0.0001f)
                                {
                                    normal = delta / distance;
                                }
                                else
                                {
                                    normal = new Vector3(1f, 0f, 0f);
                                    distance = 0f;
                                }

                                float penetration = minDistance - distance;
                                a.ShiftOnTrack(-normal * (penetration * 0.5f));
                                b.ShiftOnTrack(normal * (penetration * 0.5f));

                                // Pass 9: a jammer moving clearly faster drives past the blocker with her
                                // body. The blocker slides off her line to the side; the jammer keeps pace.
                                if (a.Role != b.Role && (a.Role == SkaterRole.Jammer || b.Role == SkaterRole.Jammer))
                                {
                                    Skater jammer = a.Role == SkaterRole.Jammer ? a : b;
                                    Skater blocker = jammer == a ? b : a;
                                    Vector3 jammerToBlocker = blocker.GroundPosition - jammer.GroundPosition;
                                    jammerToBlocker.y = 0f;
                                    bool inFront = jammerToBlocker.sqrMagnitude < 0.0001f ||
                                        Vector3.Dot(jammer.Forward, jammerToBlocker.normalized) > 0.1f;
                                    if (inFront && DerbyFlow.JammerPushesPast(jammer.Speed, blocker.Speed))
                                    {
                                        float side = blocker.Lateral >= jammer.Lateral ? 1f : -1f;
                                        Vector3 lateralDir = _track.PositionAt(blocker.TrackS, side) - _track.PositionAt(blocker.TrackS, 0f);
                                        lateralDir.y = 0f;
                                        if (lateralDir.sqrMagnitude > 0.0001f) lateralDir.Normalize();
                                        float drive = penetration * 0.35f + (iteration == 0 ? 0.18f : 0f);
                                        blocker.ShiftOnTrack(lateralDir * drive);
                                        blocker.AddImpulse(lateralDir * 2.2f);
                                        if (iteration == 0) jammer.ScaleSpeed(0.97f);
                                    }
                                }

                                if (iteration == 0)
                                {
                                    Vector3 relativeVelocity = b.Velocity - a.Velocity;
                                    float alongNormal = Vector3.Dot(relativeVelocity, normal);
                                    if (alongNormal < 0f)
                                    {
                                        float bump = -alongNormal * 0.45f + 0.33f;
                                        a.AddImpulse(-normal * bump);
                                        b.AddImpulse(normal * bump);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        // ---------- Jammer passes and scoring ----------
        private void UpdateJammerPasses()
        {
            int[] pointsThisFrame = new int[2];

            for (int t = 0; t < 2; t++)
            {
                TeamId team = (TeamId)t;
                TeamId opposing = Other(team);
                Skater jammer = GetJammer(team);
                JammerTracker tracker = _trackers[t];

                // Pass 5: an out-of-bounds or off-rink jammer cannot score. Freeze the
                // tracker at the current relative positions until he is back in play.
                if (jammer.OutOfBounds || !jammer.IsOnRink)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Skater skippedOpponent = GetSkater(opposing, i + 1);
                        tracker.PrevRel[i] = jammer.UnwrappedS - skippedOpponent.UnwrappedS;
                    }
                    continue;
                }

                for (int i = 0; i < 4; i++)
                {
                    Skater opponent = GetSkater(opposing, i + 1);
                    float relative = jammer.UnwrappedS - opponent.UnwrappedS;
                    float previous = tracker.PrevRel[i];

                    // A physical pass happens every time relative progress crosses a
                    // multiple of one track length: rel = 0 on the first pass, then
                    // rel = trackLength on the next lap, and so on. Tier is that lap count.
                    int previousTier = DerbyScoring.PassTier(previous, _track.Length);
                    int tier = DerbyScoring.PassTier(relative, _track.Length);

                    if (DerbyScoring.IsPassEvent(previousTier, tier))
                    {
                        // The jammer just passed this opponent.
                        if (tracker.Trip == 0)
                        {
                            tracker.InitialPassed[i] = true;
                            if (AllTrue(tracker.InitialPassed, 4))
                            {
                                tracker.Trip = 1;
                                tracker.TripPassCount = 0;
                                ClearFlags(tracker.PassedThisTrip);

                                if (_leadTeam < 0)
                                {
                                    _leadTeam = t;
                                    AddBanner("LEAD JAMMER - " + DerbyConstants.TeamName(team).ToUpper(), DerbyConstants.JammerMarkerColor);
                                }
                            }
                        }
                        else
                        {
                            if (!tracker.PassedThisTrip[i])
                            {
                                tracker.PassedThisTrip[i] = true;
                                tracker.TripPassCount++;
                                _score[t]++;
                                pointsThisFrame[t]++;
                                _scoreFlash[t] = 0.7f;
                                _lastPassPoints[t] = pointsThisFrame[t];

                                if (AllTrue(tracker.PassedThisTrip, 4))
                                {
                                    tracker.Trip++;
                                    tracker.TripPassCount = 0;
                                    ClearFlags(tracker.PassedThisTrip);
                                }
                            }
                        }
                    }
                    else if (DerbyScoring.IsLossEvent(previousTier, tier))
                    {
                        // The opponent got back ahead. On the initial trip that blocker
                        // must be passed cleanly again. On a scoring trip the point
                        // already earned for this blocker stays earned.
                        if (tracker.Trip == 0)
                        {
                            tracker.InitialPassed[i] = false;
                        }
                    }

                    tracker.PrevRel[i] = relative;
                }
            }

            for (int t = 0; t < 2; t++)
            {
                if (pointsThisFrame[t] > 0)
                {
                    AddBanner(
                        DerbyScoring.PassBanner(pointsThisFrame[t], DerbyConstants.TeamName((TeamId)t)),
                        DerbyConstants.TeamColor((TeamId)t));
                }
            }
        }

        private static bool AllTrue(bool[] flags, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (!flags[i]) return false;
            }
            return true;
        }

        private static void ClearFlags(bool[] flags)
        {
            for (int i = 0; i < flags.Length; i++) flags[i] = false;
        }

        // ---------- Banners ----------
        public void AddBanner(string text, Color color)
        {
            BannerEvent banner = new BannerEvent();
            banner.Text = text;
            banner.Color = color;
            _bannerQueue.Enqueue(banner);
        }

        private void ShowBannerNow(string text, Color color)
        {
            _bannerQueue.Clear();
            _currentBanner = text;
            _currentBannerColor = color;
            _bannerTimer = DerbyConstants.BannerSeconds + 0.4f;
        }

        private void UpdateBannerTimer(float dt)
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= dt;
                if (_bannerTimer > 0f) return;
            }

            if (_bannerQueue.Count > 0)
            {
                BannerEvent next = _bannerQueue.Dequeue();
                _currentBanner = next.Text;
                _currentBannerColor = next.Color;
                _bannerTimer = DerbyConstants.BannerSeconds;
            }
            else
            {
                _currentBanner = string.Empty;
                _bannerTimer = 0f;
            }
        }

        // ---------- Playbook ----------
        private void HandlePlayKeys()
        {
            PlayType wanted = PlayType.None;
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) wanted = PlayType.Wall;
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) wanted = PlayType.Whip;
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) wanted = PlayType.Waterfall;
            else if (ActionDown(GameAction.Whip)) wanted = PlayType.Whip;

            if (wanted == PlayType.None) return;

            TeamPlayState play = _plays[(int)PlayerTeam];
            if (_state == JamState.PreJam)
            {
                play.Queued = wanted;
                AddBanner("PLAY QUEUED: " + DerbyConstants.PlayName(wanted), DerbyConstants.TeamColor(PlayerTeam));
                return;
            }

            if (_state != JamState.Jam) return;

            if (play.Active != PlayType.None)
            {
                AddBanner("PLAY ALREADY ACTIVE", new Color(0.8f, 0.82f, 0.86f));
                return;
            }
            if (play.CooldownLeft > 0f)
            {
                AddBanner("PLAY NOT READY", new Color(0.8f, 0.82f, 0.86f));
                return;
            }

            TryStartPlay(PlayerTeam, wanted);
        }

        /// <summary>
        /// Start a play now, or queue it before the whistle. Returns false when the
        /// play cannot start (busy, cooling down, or no valid teammate for the job).
        /// </summary>
        public bool TryStartPlay(TeamId team, PlayType play)
        {
            if (play == PlayType.None) return false;
            TeamPlayState state = _plays[(int)team];

            if (state.Active != PlayType.None || state.CooldownLeft > 0f) return false;

            if (_state == JamState.PreJam)
            {
                state.Queued = play;
                return true;
            }
            if (_state != JamState.Jam) return false;

            bool started = ActivatePlay(team, state, play);
            if (!started && team == PlayerTeam)
            {
                AddBanner("PLAY NOT AVAILABLE: " + DerbyConstants.PlayName(play), new Color(0.85f, 0.75f, 0.6f));
            }
            return started;
        }

        private bool ActivatePlay(TeamId team, TeamPlayState state, PlayType play)
        {
            if (play == PlayType.Wall)
            {
                Skater[] pair = FindWallPair(team);
                if (pair == null || pair.Length < 2) return false;

                state.Active = PlayType.Wall;
                state.ActiveTimeLeft = DerbyConstants.WallDuration;
                state.WallA = pair[0]; // pivot leads the wall
                state.WallB = pair[1];
                return true;
            }

            if (play == PlayType.Whip)
            {
                Skater jammer = GetJammer(team);
                if (jammer == null) return false;
                Skater whipper = FindNearestNonJammer(team, jammer.UnwrappedS, true);
                if (whipper == null) return false;

                // Whip is immediate: the nearest eligible blocker slings the jammer
                // forward right away. The tether is drawn while the play flashes.
                state.Active = PlayType.Whip;
                state.WhipBlocker = whipper;
                state.WhipConnected = false;
                state.ActiveTimeLeft = DerbyConstants.WhipFlashSeconds;
                TriggerWhip(team, state);
                return true;
            }

            if (play == PlayType.Waterfall)
            {
                Skater opposingJammer = GetJammer(Other(team));
                if (opposingJammer == null) return false;
                Skater blocker = FindWaterfallBlocker(team, opposingJammer);
                if (blocker == null) return false;

                state.Active = PlayType.Waterfall;
                state.WaterfallBlocker = blocker;
                state.WaterfallConnected = false;
                state.ActiveTimeLeft = DerbyConstants.WaterfallDuration;
                return true;
            }

            return false;
        }

        /// <summary>
        /// The Wall play pairs the pivot with the nearest available blocker. The pivot
        /// leads the wall (WallA); the blocker fills the other half of the lane (WallB).
        /// The player-controlled skater is skipped when possible so the AI can run the wall.
        /// </summary>
        private Skater[] FindWallPair(TeamId team)
        {
            Skater reference = GetJammer(Other(team));
            float referenceS = reference != null ? reference.UnwrappedS : PackCenterUnwrapped;
            bool excludeControlled = team == PlayerTeam;

            Skater pivot = _teamSkaters[(int)team][1];
            if (excludeControlled && pivot == ControlledSkater) pivot = null;

            Skater partner = null;
            float bestDistance = float.MaxValue;
            for (int slot = 1; slot < 5; slot++)
            {
                Skater mate = _teamSkaters[(int)team][slot];
                if (mate == pivot) continue;
                if (excludeControlled && mate == ControlledSkater) continue;
                float distance = Mathf.Abs(mate.UnwrappedS - referenceS);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    partner = mate;
                }
            }

            if (pivot == null && partner == null) return null;

            // If the pivot was busy or controlled, fall back to the two nearest non-jammers.
            if (pivot == null)
            {
                pivot = partner;
                partner = null;
                bestDistance = float.MaxValue;
                for (int slot = 1; slot < 5; slot++)
                {
                    Skater mate = _teamSkaters[(int)team][slot];
                    if (mate == pivot) continue;
                    if (excludeControlled && mate == ControlledSkater) continue;
                    float distance = Mathf.Abs(mate.UnwrappedS - referenceS);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        partner = mate;
                    }
                }
            }

            if (partner == null) return null;
            return new[] { pivot, partner };
        }

        private Skater FindNearestNonJammer(TeamId team, float referenceS, bool excludeControlled)
        {
            Skater best = null;
            float bestDistance = float.MaxValue;

            for (int slot = 1; slot < 5; slot++)
            {
                Skater mate = _teamSkaters[(int)team][slot];
                if (excludeControlled && team == PlayerTeam && mate == ControlledSkater) continue;
                float distance = Mathf.Abs(mate.UnwrappedS - referenceS);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = mate;
                }
            }
            return best;
        }

        /// <summary>A Waterfall blocker must start in front of the opposing jammer and within 9 m.</summary>
        private Skater FindWaterfallBlocker(TeamId team, Skater opposingJammer)
        {
            Skater best = null;
            float bestCost = float.MaxValue;

            for (int slot = 1; slot < 5; slot++)
            {
                Skater mate = _teamSkaters[(int)team][slot];
                if (team == PlayerTeam && mate == ControlledSkater) continue;

                float ahead = DerbyTrack.WrapDelta(mate.UnwrappedS - opposingJammer.UnwrappedS, _track.Length);
                if (ahead < 0.9f || ahead > 19.8f) continue;

                // Prefer a blocker who is both close ahead and in a similar lane, so the
                // short backward charge has a good chance to meet the jammer.
                float cost = ahead + 2.0f * Mathf.Abs(mate.Lateral - opposingJammer.Lateral);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = mate;
                }
            }
            return best;
        }

        private void UpdatePlayTimers(float dt)
        {
            for (int t = 0; t < 2; t++)
            {
                TeamPlayState state = _plays[t];
                TeamId team = (TeamId)t;

                if (state.Active != PlayType.None)
                {
                    state.ActiveTimeLeft -= dt;

                    if (state.Active == PlayType.Wall)
                    {
                        UpdateWall(team, state, dt);
                    }
                    else if (state.Active == PlayType.Waterfall)
                    {
                        if (!state.WaterfallConnected) CheckWaterfallContact(team, state);
                    }

                    if (state.Active != PlayType.None && state.ActiveTimeLeft <= 0f)
                    {
                        EndActivePlay(team, state);
                    }
                }

                if (state.Active == PlayType.None && state.CooldownLeft > 0f)
                {
                    state.CooldownLeft = Mathf.Max(0f, state.CooldownLeft - dt);
                }
            }
        }

        private void UpdateWall(TeamId team, TeamPlayState state, float dt)
        {
            Skater a = state.WallA;
            Skater b = state.WallB;
            if (a == null || b == null)
            {
                EndActivePlay(team, state);
                return;
            }

            Vector3 delta = b.GroundPosition - a.GroundPosition;
            float distance = delta.magnitude;

            if (distance > DerbyConstants.WallBreakDistance)
            {
                EndActivePlay(team, state);
                AddBanner("WALL BROKEN", new Color(0.8f, 0.82f, 0.86f));
                return;
            }

            if (distance > 0.001f)
            {
                // A spring pulls the two blockers toward the ideal lane width, and pushes
                // them apart if they get too close.
                Vector3 direction = delta / distance;
                float error = distance - DerbyConstants.WallSpringIdeal;
                float strength = Mathf.Clamp(error * DerbyConstants.WallSpringStrength, -2.5f, 2.5f);
                Vector3 change = direction * (strength * dt);
                a.AddTetherVelocity(change);
                b.AddTetherVelocity(-change);
            }
        }

        private void TriggerWhip(TeamId team, TeamPlayState state)
        {
            if (state.WhipConnected) return;
            Skater jammer = GetJammer(team);
            Skater whipper = state.WhipBlocker;
            if (jammer == null || whipper == null)
            {
                EndActivePlay(team, state);
                return;
            }

            state.WhipConnected = true;
            state.ActiveTimeLeft = DerbyConstants.WhipFlashSeconds;

            // The burst drives the jammer forward along his lane for about one second.
            Vector3 laneForward = _track.TangentAt(jammer.TrackS);
            jammer.StartWhipBurst(laneForward);
            whipper.AddImpulse(-laneForward * 2.2f);
            DerbySfx.PlayWhip(jammer.GroundPosition);

            AddBanner(DerbyConstants.TeamName(team).ToUpper() + " WHIP!", DerbyConstants.TeamColor(team));
        }

        private void CheckWaterfallContact(TeamId team, TeamPlayState state)
        {
            Skater jammer = GetJammer(Other(team));
            Skater blocker = state.WaterfallBlocker;
            if (jammer == null || blocker == null)
            {
                EndActivePlay(team, state);
                return;
            }

            float distance = Vector3.Distance(jammer.GroundPosition, blocker.GroundPosition);
            if (distance <= DerbyConstants.WaterfallContactRange)
            {
                TriggerWaterfall(team, state, jammer, blocker);
            }
        }

        private void TriggerWaterfall(TeamId team, TeamPlayState state, Skater jammer, Skater blocker)
        {
            if (state.WaterfallConnected) return;

            state.WaterfallConnected = true;
            state.ActiveTimeLeft = DerbyConstants.WaterfallFlashSeconds;

            Vector3 pushDirection = -_track.TangentAt(jammer.TrackS);
            jammer.ReceiveBlock(
                pushDirection * DerbyConstants.WaterfallImpulse,
                DerbyConstants.WaterfallSlowFactor);
            jammer.StartWaterfallAnim(DerbyAnim.WaterfallAnimSeconds);
            blocker.ScaleSpeed(0.25f);
            blocker.AddImpulse(-pushDirection * 2.0f);

            AddBanner(DerbyConstants.TeamName(team).ToUpper() + " WATERFALL!", DerbyConstants.TeamColor(team));
        }

        private void EndActivePlay(TeamId team, TeamPlayState state)
        {
            state.ClearActive();
            state.CooldownLeft = DerbyConstants.PlayCooldown;
        }

        // ---------- AI play calling ----------
        private void UpdateAutoPlayCalling(float dt)
        {
            _aiPlayTimer -= dt;
            if (_aiPlayTimer > 0f) return;
            _aiPlayTimer = DerbyConstants.AiPlayThinkInterval;

            TeamId team = TeamId.Cryptids;
            TeamPlayState state = _plays[(int)team];
            if (state.Active != PlayType.None || state.CooldownLeft > 0f) return;

            Skater opposingJammer = GetJammer(PlayerTeam);
            Skater ownJammer = GetJammer(team);
            if (opposingJammer == null || !opposingJammer.IsOnRink) return;

            // Waterfall: a Cryptids blocker is just in front of the player's jammer.
            if (opposingJammer.Speed > 4.4f)
            {
                Skater waterfall = FindWaterfallBlocker(team, opposingJammer);
                if (waterfall != null)
                {
                    float ahead = DerbyTrack.WrapDelta(waterfall.UnwrappedS - opposingJammer.UnwrappedS, _track.Length);
                    if (ahead >= 0.9f && ahead <= 11f)
                    {
                        if (TryStartPlay(team, PlayType.Waterfall)) return;
                    }
                }
            }

            // Whip: the Cryptids jammer is near a teammate blocker. He calls for the
            // sling as soon as he is close, even at low speed, so he attacks gaps fast.
            if (ownJammer != null && ownJammer.IsOnRink)
            {
                Skater whipper = FindNearestNonJammer(team, ownJammer.UnwrappedS, false);
                if (whipper != null)
                {
                    float distance = Vector3.Distance(ownJammer.GroundPosition, whipper.GroundPosition);
                    bool nearForWhip = distance <= 14.5f && (ownJammer.Speed > 2.0f || distance <= 9.5f);
                    if (nearForWhip && opposingJammer != null && opposingJammer.UnwrappedS > ownJammer.UnwrappedS - 6f)
                    {
                        if (TryStartPlay(team, PlayType.Whip)) return;
                    }
                }
            }

            // Wall: the basic defensive play, available almost any time.
            if (opposingJammer.Speed > 5.5f)
            {
                TryStartPlay(team, PlayType.Wall);
            }
        }

        // ---------- Visual links for plays ----------
        private void UpdatePlayLines()
        {
            if (_wallLines == null || _whipLines == null) return;

            for (int t = 0; t < 2; t++)
            {
                TeamPlayState state = _plays[t];
                TeamId team = (TeamId)t;

                bool showWall = state.Active == PlayType.Wall && state.WallA != null && state.WallB != null;
                _wallLines[t].enabled = showWall;
                if (showWall)
                {
                    _wallLines[t].SetPosition(0, state.WallA.GroundPosition + Vector3.up * 3.2f);
                    _wallLines[t].SetPosition(1, state.WallB.GroundPosition + Vector3.up * 3.2f);
                }

                Skater jammer = GetJammer(team);
                bool showWhip = state.Active == PlayType.Whip && state.WhipConnected && state.WhipBlocker != null && jammer != null;
                if (showWhip)
                {
                    float tetherDistance = Vector3.Distance(state.WhipBlocker.GroundPosition, jammer.GroundPosition);
                    // Only draw the link when the blocker is close enough for the sling to read.
                    showWhip = tetherDistance <= 22f;
                }
                _whipLines[t].enabled = showWhip;
                if (showWhip)
                {
                    _whipLines[t].SetPosition(0, state.WhipBlocker.GroundPosition + Vector3.up * 3.1f);
                    _whipLines[t].SetPosition(1, jammer.GroundPosition + Vector3.up * 3.1f);
                }
            }
        }

        private void TryPlayerCallOff()
        {
            if (_state != JamState.Jam) return;

            if (_leadTeam != (int)PlayerTeam)
            {
                if (_noLeadWarnTimer <= 0f)
                {
                    AddBanner("NO LEAD JAMMER", new Color(0.82f, 0.82f, 0.86f));
                    _noLeadWarnTimer = 0.9f;
                }
                return;
            }

            EndJam(JamEndReason.CalledOff);
        }

        // ---------- Pass 4: bench subs ----------
        private void HandleSubKey()
        {
            if (!Input.GetKeyDown(KeyCode.B)) return;
            RequestPlayerSub();
        }

        public bool RequestPlayerSub()
        {
            if (_state != JamState.Jam) return false;
            DerbySub sub = _subs[(int)PlayerTeam];
            if (sub.InProgress)
            {
                AddBanner("CHANGEOVER - WAIT", new Color(0.8f, 0.82f, 0.86f));
                return false;
            }
            if (_penaltyBox.IsInBox(PlayerTeam, _controlledSlot))
            {
                AddBanner("CANNOT SUB FROM THE BOX", new Color(0.8f, 0.82f, 0.86f));
                return false;
            }
            if (BenchSkater == null || BenchSkater.IsInjured)
            {
                AddBanner("BENCH IS HURT", new Color(0.8f, 0.82f, 0.86f));
                return false;
            }
            if (!sub.Request(_controlledSlot, DerbyConstants.BenchSlot)) return false;

            AddBanner("SUB: " + BenchName.ToUpper() + " IN", DerbyConstants.TeamColor(PlayerTeam));
            return true;
        }

        private void UpdateSubs(float dt)
        {
            for (int t = 0; t < 2; t++)
            {
                DerbySub sub = _subs[t];
                if (!sub.InProgress) continue;
                if (sub.Tick(dt))
                {
                    CompleteSub((TeamId)t, sub.OutSlot);
                }
            }
        }

        private void CompleteSub(TeamId team, int rinkSlot)
        {
            if (rinkSlot < 0 || rinkSlot >= DerbyConstants.RinkSkaterCount) return;
            Skater rinkSkater = _teamSkaters[(int)team][rinkSlot];
            Skater benchSkater = _teamSkaters[(int)team][DerbyConstants.BenchSlot];

            // Swap the characters. The rink slot keeps its role (jammer, pivot, blocker).
            // Pass 5: an injured character goes to the bench and stays hurt for the jam.
            string rinkName = rinkSkater.DisplayName;
            string rinkSpecies = rinkSkater.Species;
            int rinkRow = rinkSkater.ArtRow;
            bool rinkInjured = rinkSkater.IsInjured;
            bool benchInjured = benchSkater.IsInjured;
            // Pass 9: the incoming skater wears the slot's monster art, so a team never shows
            // two of the same monster on the rink (a sub could put a second Vlad on the track).
            int incomingRow = DerbyArt.SubIncomingRow(rinkRow);
            rinkSkater.SetCharacter(benchSkater.DisplayName, benchSkater.Species, incomingRow);
            rinkSkater.SetInjured(benchInjured);
            benchSkater.SetCharacter(rinkName, rinkSpecies, rinkRow);
            benchSkater.SetInjured(rinkInjured);
            rinkSkater.ResetAfterSub();
            rinkSkater.SetOnRink(true);
            if (team == PlayerTeam && rinkSlot == _controlledSlot) rinkSkater.SetSelected(true);

            AddBanner("SUB: " + rinkSkater.DisplayName.ToUpper() + " IN FOR " + rinkName.ToUpper(), DerbyConstants.TeamColor(team));
            DerbySfx.PlayPump(rinkSkater.GroundPosition);
        }

        private void UpdateAiSubs(float dt)
        {
            _aiSubTimer -= dt;
            if (_aiSubTimer > 0f) return;
            _aiSubTimer = DerbyConstants.AiSubCheckSeconds;

            TeamId team = TeamId.Cryptids;
            DerbySub sub = _subs[(int)team];
            if (sub.InProgress) return;
            Skater aiBench = _teamSkaters[(int)team][DerbyConstants.BenchSlot];
            if (aiBench == null || aiBench.IsInjured) return;

            // AI subs a gassed or hurt skater (pivot or blocker) for the bench skater.
            for (int slot = 1; slot < DerbyConstants.RinkSkaterCount; slot++)
            {
                Skater skater = _teamSkaters[(int)team][slot];
                if (!skater.IsOnRink) continue;
                if (_penaltyBox.IsInBox(team, slot)) continue;
                if (!skater.IsGassed && !skater.IsStumbled && !skater.IsStunned && !skater.IsKnockedDown) continue;
                if (sub.Request(slot, DerbyConstants.BenchSlot))
                {
                    AddBanner(DerbyConstants.TeamName(team).ToUpper() + " SUB: " + _teamSkaters[(int)team][DerbyConstants.BenchSlot].DisplayName.ToUpper() + " IN", DerbyConstants.TeamColor(team));
                    return;
                }
            }
        }

        // ---------- Pass 4: referee ----------
        private void UpdateReferee(float dt)
        {
            if (_referee == null) return;
            _referee.Tick(dt, PackCenterUnwrapped);

            // Who is in the ref's cone right now? Nearest skater in the cone.
            _refWatched = null;
            float bestDistanceSq = float.MaxValue;
            for (int t = 0; t < 2; t++)
            {
                for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
                {
                    Skater skater = _teamSkaters[t][slot];
                    if (!skater.IsOnRink) continue;
                    if (!DerbyFouls.RefSees(skater.GroundPosition, _referee.Position, _referee.Forward)) continue;
                    float distanceSq = (skater.GroundPosition - _referee.Position).sqrMagnitude;
                    if (distanceSq < bestDistanceSq)
                    {
                        bestDistanceSq = distanceSq;
                        _refWatched = skater;
                    }
                }
            }
        }

        // ---------- Pass 4: dirty moves, fouls and the penalty box ----------
        private void HandleDirtyKeys()
        {
            // Pass 7: right click / E elbow, mouse 4 / X trip, pad B / Y.
            if (ActionDown(GameAction.Elbow)) TryPlayerDirty(DirtyMove.Elbow);
            if (ActionDown(GameAction.Trip)) TryPlayerDirty(DirtyMove.Trip);
        }

        public bool TryPlayerDirty(DirtyMove move)
        {
            Skater skater = ControlledSkater;
            _dirtyLastMove = move;
            _dirtyFeedbackTimer = 0.8f;
            bool onCooldown = skater != null &&
                (move == DirtyMove.Elbow ? skater.ElbowCooldown > 0f : skater.TripCooldown > 0f);
            bool hit = TryDirtyMove(skater, move);
            _dirtyLastHit = hit;
            if (!hit)
            {
                string name = DerbyDirty.PopupName(move).TrimEnd('!');
                AddBanner(onCooldown ? name + " COOLDOWN" : "MISS - " + name, new Color(0.75f, 0.78f, 0.84f));
                DerbySfx.PlayPump(skater != null ? skater.GroundPosition : Vector3.zero);
            }
            return hit;
        }

        public bool TryDirtyMove(Skater attacker, DirtyMove move)
        {
            if (_state != JamState.Jam) return false;
            if (move == DirtyMove.None || move == DirtyMove.BruteCharge) return false;
            if (attacker == null || !attacker.IsOnRink || attacker.IsInjured) return false;
            if (attacker.IsIncapacitated || attacker.IsStumbled || attacker.IsHeld) return false;
            if (attacker.OutOfBounds) return false;
            if (move == DirtyMove.Elbow && attacker.ElbowCooldown > 0f) return false;
            if (move == DirtyMove.Trip && attacker.TripCooldown > 0f) return false;

            float range = move == DirtyMove.Elbow ? DerbyConstants.ElbowRange : DerbyConstants.TripRange;
            TeamId opposing = Other(attacker.Team);
            Skater target = null;
            float bestDistance = range;

            for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
            {
                Skater candidate = _teamSkaters[(int)opposing][slot];
                if (candidate == null || !candidate.IsOnRink) continue;
                Vector3 to = candidate.GroundPosition - attacker.GroundPosition;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance > bestDistance) continue;
                // Pass 6: longer reach and a wider hit arc so dirty moves clearly land.
                if (!DerbyDirty.CanReach(attacker.Forward, to, range)) continue;
                bestDistance = distance;
                target = candidate;
            }

            if (target == null) return false;

            attacker.StartDirtyCooldown(move);
            attacker.StartActionAnim(move == DirtyMove.Elbow ? DerbyMove.Elbow : DerbyMove.Trip, DerbyAnim.DirtyAnimSeconds);
            Vector3 push = target.GroundPosition - attacker.GroundPosition;
            push.y = 0f;
            if (push.sqrMagnitude < 0.0001f)
            {
                push = attacker.Forward;
            }
            push.Normalize();

            // The ref calls a foul ONLY if the target is in his vision cone at this moment.
            bool refSees = RefSees(target.GroundPosition);
            bool fromBehind = DerbyArmBreak.IsFromBehind(attacker.Forward, target.Forward, target.GroundPosition - attacker.GroundPosition);
            float roll = Random.value;

            AddBanner(DerbyDirty.PopupName(move), new Color(1f, 0.78f, 0.4f));
            target.Flash(DerbyConstants.DirtyHitFlashSeconds);
            DustPuff.Spawn(target.GroundPosition, 1.0f);

            if (move == DirtyMove.Elbow)
            {
                target.ApplyDirtyStumble(push * DerbyConstants.ElbowImpulse);
                DerbySfx.PlayThud(target.GroundPosition);

                // Pass 5: a dirty elbow from behind can go further and break the arm (rare).
                if (fromBehind && roll < DerbyArmBreak.Chance(DirtyMove.Elbow))
                {
                    if (refSees) CallFoul(attacker, "ARM BREAK", true);
                    else BreakArm(target);
                    return true;
                }
                if (refSees) CallFoul(attacker, "ELBOW", false);
            }
            else
            {
                target.ApplyKnockdown(push * DerbyConstants.TripImpulse);
                DerbySfx.PlayThud(target.GroundPosition);
                if (refSees) CallFoul(attacker, "TRIP", false);
            }
            return true;
        }

        private void CallFoul(Skater fouler, DirtyMove move)
        {
            CallFoul(fouler, move == DirtyMove.Elbow ? "ELBOW" : "TRIP", false);
        }

        private void CallFoul(Skater fouler, string moveName, bool major)
        {
            bool wasControlled = fouler == ControlledSkater;

            _penaltyBox.Send(fouler.Team, fouler.TeamSlot);
            if (major) _penaltyBox.Send(fouler.Team, fouler.TeamSlot);
            _savedS[(int)fouler.Team, fouler.TeamSlot] = fouler.UnwrappedS;
            _savedLateral[(int)fouler.Team, fouler.TeamSlot] = fouler.Lateral;
            fouler.SetSelected(false);
            fouler.SetOnRink(false);

            DerbySfx.PlayWhistle(fouler.GroundPosition);
            AddBanner(
                (major ? "MAJOR FOUL! " : "FOUL! ") + moveName + " - " + fouler.DisplayName.ToUpper() + " IN THE BOX 15s",
                new Color(1f, 0.36f, 0.3f));

            if (wasControlled) EnsureControlledSkaterActive();
        }

        // ---------- Pass 5: out of bounds ----------
        public void NotifyOutOfBounds(Skater skater)
        {
            if (skater == null) return;
            AddBanner("OUT OF BOUNDS - " + skater.DisplayName.ToUpper(), new Color(1f, 0.62f, 0.2f));
            DerbySfx.PlayPump(skater.GroundPosition);
        }

        public void NotifyReEntry(Skater skater, bool legal)
        {
            if (skater == null) return;
            if (legal)
            {
                AddBanner(skater.DisplayName.ToUpper() + " BACK IN PLAY", new Color(0.8f, 0.85f, 0.9f));
                return;
            }

            // Cutting the track: illegal re-entry ahead of the exit point.
            // It is a foul only when the ref sees it.
            if (RefSees(skater.GroundPosition)) CallFoul(skater, "CUTTING", false);
        }

        // ---------- Pass 5: monster powers ----------
        public bool TryPlayerPower()
        {
            return TryUsePower(ControlledSkater);
        }

        public bool TryUsePower(Skater user)
        {
            if (_state != JamState.Jam) return false;
            if (user == null || !user.IsOnRink || user.IsInjured) return false;
            if (user.IsIncapacitated || user.IsStumbled || user.IsHeld || user.OutOfBounds) return false;
            MonsterPower power = user.PowerKind;
            if (power == MonsterPower.None || !user.PowerReady) return false;

            if (power == MonsterPower.Leap)
            {
                Vector3 lane = _track.TangentAt(user.TrackS);
                if (!user.ConsumePower()) return false;
                user.Leap(lane, DerbyConstants.PowerLeapSpeedBoost, DerbyConstants.PowerLeapImpulse,
                    DerbyConstants.PowerLeapMaxMultiplier, DerbyConstants.PowerLeapSeconds);
                DerbySfx.PlaySprint(user.GroundPosition);
                return true;
            }

            if (power == MonsterPower.MistDash)
            {
                Vector3 lane = _track.TangentAt(user.TrackS);
                if (!user.ConsumePower()) return false;
                user.Leap(lane, DerbyConstants.PowerMistSpeedBoost, DerbyConstants.PowerMistImpulse,
                    DerbyConstants.PowerMistMaxMultiplier, DerbyConstants.PowerMistSeconds);
                DerbySfx.PlayPump(user.GroundPosition);
                return true;
            }

            if (power == MonsterPower.SlimeTrail)
            {
                if (!user.ConsumePower()) return false;
                SlimePatch patch = new SlimePatch();
                patch.Owner = user;
                patch.Position = user.GroundPosition;
                patch.TimeLeft = DerbyConstants.PowerSlimeSeconds;
                patch.Radius = DerbyConstants.PowerSlimeRadius;
                patch.SlipCooldown = 0.2f;
                _slimePatches.Add(patch);
                SlimeBlob.Spawn(patch.Position, patch.Radius, patch.TimeLeft);
                DerbySfx.PlayPump(user.GroundPosition);
                return true;
            }

            if (power == MonsterPower.Dust)
            {
                if (!user.ConsumePower()) return false;
                Vector3 center = user.GroundPosition + user.Forward * 2.2f;
                DustPuff.Spawn(center, DerbyConstants.PowerDustRange * 0.55f);
                DerbySfx.PlayPump(center);
                Skater seenTarget = null;
                TeamId dustOpposing = Other(user.Team);
                for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
                {
                    Skater target = _teamSkaters[(int)dustOpposing][slot];
                    if (target == null || !target.IsOnRink) continue;
                    Vector3 delta = target.GroundPosition - center;
                    delta.y = 0f;
                    if (delta.sqrMagnitude > DerbyConstants.PowerDustRange * DerbyConstants.PowerDustRange) continue;
                    Vector3 away = delta.sqrMagnitude > 0.0001f ? delta.normalized : user.Forward;
                    target.ApplySlip(away * 2.5f, DerbyConstants.PowerDustStumbleSeconds);
                    if (seenTarget == null && RefSees(target.GroundPosition)) seenTarget = target;
                }
                if (seenTarget != null) CallFoul(user, DerbyPower.FoulName(power), false);
                return true;
            }

            // Targeted powers need a victim in front.
            float range = PowerRange(power);
            Skater victim = FindPowerTarget(user, range);
            if (victim == null) return false;

            if (!user.ConsumePower()) return false;
            Vector3 push = victim.GroundPosition - user.GroundPosition;
            push.y = 0f;
            if (push.sqrMagnitude < 0.0001f) push = user.Forward;
            push.Normalize();

            bool refSees = RefSees(victim.GroundPosition);

            if (power == MonsterPower.Shove)
            {
                victim.ApplyPowerPush(push * DerbyConstants.PowerShoveImpulse, DerbyConstants.PowerShoveSlowFactor);
                user.StartActionAnim(DerbyMove.Punch, DerbyAnim.PunchAnimSeconds);
                DerbySfx.PlayThud(victim.GroundPosition);
                if (refSees) CallFoul(user, DerbyPower.FoulName(power), false);
            }
            else if (power == MonsterPower.StickyWrap)
            {
                victim.ApplyHeld(DerbyConstants.PowerStickyHoldSeconds);
                DustPuff.Spawn(victim.GroundPosition, 1.0f);
                DerbySfx.PlayPump(victim.GroundPosition);
                if (refSees) CallFoul(user, DerbyPower.FoulName(power), false);
            }
            else if (power == MonsterPower.WingFlick)
            {
                TeamId wingOpposing = Other(user.Team);
                Skater seenTarget = null;
                for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
                {
                    Skater target = _teamSkaters[(int)wingOpposing][slot];
                    if (target == null || !target.IsOnRink) continue;
                    Vector3 to = target.GroundPosition - user.GroundPosition;
                    to.y = 0f;
                    if (to.sqrMagnitude > DerbyConstants.PowerWingRange * DerbyConstants.PowerWingRange) continue;
                    Vector3 away = to.sqrMagnitude > 0.0001f ? to.normalized : push;
                    target.ApplyPowerPush(away * DerbyConstants.PowerWingImpulse, 0.6f);
                    if (seenTarget == null && RefSees(target.GroundPosition)) seenTarget = target;
                }
                DustPuff.Spawn(user.GroundPosition, 1.4f);
                DerbySfx.PlayPump(user.GroundPosition);
                if (seenTarget != null) CallFoul(user, DerbyPower.FoulName(power), false);
            }
            else if (power == MonsterPower.ShoulderCharge)
            {
                bool fromBehind = DerbyArmBreak.IsFromBehind(user.Forward, victim.Forward, victim.GroundPosition - user.GroundPosition);
                float roll = Random.value;
                victim.ApplyKnockdown(push * DerbyConstants.PowerChargeImpulse);
                DustPuff.Spawn(victim.GroundPosition, 1.3f);
                DerbySfx.PlayThud(victim.GroundPosition);
                if (fromBehind && roll < DerbyArmBreak.Chance(DirtyMove.BruteCharge))
                {
                    if (refSees) CallFoul(user, "ARM BREAK", true);
                    else BreakArm(victim);
                    return true;
                }
                if (refSees) CallFoul(user, DerbyPower.FoulName(power), false);
            }
            return true;
        }

        private static float PowerRange(MonsterPower power)
        {
            if (power == MonsterPower.Shove) return DerbyConstants.PowerShoveRange;
            if (power == MonsterPower.StickyWrap) return DerbyConstants.PowerStickyRange;
            if (power == MonsterPower.ShoulderCharge) return DerbyConstants.PowerChargeRange;
            return DerbyConstants.PowerWingRange;
        }

        private Skater FindPowerTarget(Skater user, float range)
        {
            TeamId opposing = Other(user.Team);
            Skater best = null;
            float bestDistance = range;
            for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
            {
                Skater candidate = _teamSkaters[(int)opposing][slot];
                if (candidate == null || !candidate.IsOnRink) continue;
                Vector3 to = candidate.GroundPosition - user.GroundPosition;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance > bestDistance) continue;
                if (distance > 0.001f && Vector3.Dot(user.Forward, to / distance) < 0.1f) continue;
                bestDistance = distance;
                best = candidate;
            }
            return best;
        }

        private void BreakArm(Skater victim)
        {
            if (victim == null) return;
            bool wasControlled = victim == ControlledSkater;
            string victimName = victim.DisplayName;
            TeamId team = victim.Team;
            int slot = victim.TeamSlot;

            victim.BreakArm();
            victim.SetSelected(false);
            victim.SetOnRink(false);
            DerbySfx.PlayThud(victim.GroundPosition);
            DustPuff.Spawn(victim.GroundPosition, 1.3f);
            AddBanner("ARM BREAK! " + victimName.ToUpper() + " OUT", new Color(1f, 0.5f, 0.2f));

            Skater bench = _teamSkaters[(int)team][DerbyConstants.BenchSlot];
            bool benchInjured = bench == null || bench.IsInjured;
            if (DerbyArmBreak.ChooseAction(benchInjured) == InjuryAction.SubBench)
            {
                _subs[(int)team].Force(slot, DerbyConstants.BenchSlot);
                AddBanner(DerbyConstants.TeamName(team).ToUpper() + " FORCED SUB", DerbyConstants.TeamColor(team));
            }
            else
            {
                AddBanner(DerbyConstants.TeamName(team).ToUpper() + " PLAYS DOWN", DerbyConstants.TeamColor(team));
            }

            if (wasControlled) EnsureControlledSkaterActive();
        }

        private void UpdateSlimePatches(float dt)
        {
            for (int i = _slimePatches.Count - 1; i >= 0; i--)
            {
                SlimePatch patch = _slimePatches[i];
                patch.TimeLeft -= dt;
                patch.SlipCooldown -= dt;
                if (patch.TimeLeft <= 0f)
                {
                    _slimePatches.RemoveAt(i);
                    continue;
                }
                if (patch.SlipCooldown > 0f) continue;

                bool slipped = false;
                for (int t = 0; t < 2 && !slipped; t++)
                {
                    if (patch.Owner != null && (TeamId)t == patch.Owner.Team) continue;
                    for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
                    {
                        Skater skater = _teamSkaters[t][slot];
                        if (skater == null || !skater.IsOnRink || skater.OutOfBounds) continue;
                        Vector3 delta = skater.GroundPosition - patch.Position;
                        delta.y = 0f;
                        if (delta.sqrMagnitude > patch.Radius * patch.Radius) continue;
                        Vector3 away = delta.sqrMagnitude > 0.0001f ? delta.normalized : skater.Forward;
                        skater.ApplySlip(away * 3.0f, DerbyConstants.ElbowStumbleSeconds);
                        patch.SlipCooldown = 0.8f;
                        if (patch.Owner != null && RefSees(skater.GroundPosition))
                        {
                            CallFoul(patch.Owner, DerbyPower.FoulName(MonsterPower.SlimeTrail), false);
                        }
                        slipped = true;
                        break;
                    }
                }
            }
        }

        private void UpdatePenaltyBox(float dt)
        {
            for (int t = 0; t < 2; t++)
            {
                TeamId team = (TeamId)t;
                for (int slot = 0; slot < DerbyConstants.RinkSkaterCount; slot++)
                {
                    if (!_penaltyBox.IsInBox(team, slot)) continue;
                    if (_penaltyBox.TickOne(team, slot, dt))
                    {
                        ReleaseFromPenaltyBox(team, slot);
                    }
                }
            }
        }

        private void ReleaseFromPenaltyBox(TeamId team, int slot)
        {
            Skater skater = _teamSkaters[(int)team][slot];
            float s = _savedS[(int)team, slot];
            float lateral = DerbyWall.ClampLateral(_savedLateral[(int)team, slot]);
            skater.ResetToStart(s, lateral);
            skater.SetOnRink(true);
            skater.SetSelected(team == PlayerTeam && slot == _controlledSlot);
            AddBanner(skater.DisplayName.ToUpper() + " BACK ON THE TRACK", DerbyConstants.TeamColor(team));
        }

        // ---------- Pass 4: wall slam feedback ----------
        public void NotifyWallSlam(Skater skater, float impactSpeed, Vector3 position, Vector3 outward)
        {
            DerbySfx.PlayThud(position);
            AddScreenShake(DerbyWall.ShakeAmount(impactSpeed));
            DustPuff.Spawn(position, 1.1f + impactSpeed * 0.07f);
            if (DerbyWall.IsCrunch(impactSpeed))
            {
                AddBanner("CRUNCH!", new Color(1f, 0.72f, 0.3f));
            }
        }

        private void AddScreenShake(float strength)
        {
            if (strength <= 0f) return;
            _shakeStrength = Mathf.Max(_shakeStrength, strength);
            _shakeDuration = 0.3f;
            _shakeTimer = Mathf.Max(_shakeTimer, 0.3f);
        }

        private void UpdateScreenShake()
        {
            if (_camera == null) return;
            if (_shakeTimer <= 0f)
            {
                _camera.transform.position = _cameraBasePosition;
                _shakeStrength = 0f;
                return;
            }

            _shakeTimer = Mathf.Max(0f, _shakeTimer - Time.deltaTime);
            float k = _shakeDuration > 0f ? Mathf.Clamp01(_shakeTimer / _shakeDuration) : 0f;
            Vector3 offset = new Vector3(
                Mathf.Sin(Time.time * 87f),
                Mathf.Cos(Time.time * 113f),
                Mathf.Sin(Time.time * 71f)) * (_shakeStrength * k);
            _camera.transform.position = _cameraBasePosition + offset;
        }
    }
}
