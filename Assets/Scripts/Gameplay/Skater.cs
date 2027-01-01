using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>
    /// One skater on the track. Movement is a simple planar model with a scalar speed,
    /// a heading and a short-lived impulse velocity for bumps and pushes.
    /// The AI drives with throttle + steer. The player drives with DirectMove, which
    /// uses a camera-relative world direction so the skater goes where the keys point.
    /// </summary>
    public sealed class Skater : MonoBehaviour
    {
        private DerbyGame _game;
        private DerbyTrack _track;
        private Camera _billboardCamera;
        private Transform _markerRoot;
        private Transform _bodyRoot;
        private Transform _spriteBillboard;
        private SpriteRenderer _spriteRenderer;
        private Material _spriteMaterial;
        private TrailRenderer _trail;
        private GameObject _selectionRing;
        private GameObject _selectionArrow;
        private int _artRow = -1;
        private int _spriteDirection = -1;

        // Pass 8: strip animations from Resources/DerbyArt/anim. A missing strip falls back to the sheet.
        private DerbyMove _animMove = DerbyMove.None;
        private float _animClock;
        private int _animFrame = -1;
        private DerbyMove _actionAnim = DerbyMove.None;
        private float _actionAnimTimer;
        private float _waterfallAnimTimer;
        private const float RunAnimSpeed = 0.8f;

        private float _speedBoostTimer;
        private float _speedBoostMultiplier = 1f;
        private float _laneBurstTimer;
        private Vector3 _laneBurstDirection;
        private float _flashTimer;
        private float _flashDuration;
        private float _dashCooldown;
        private float _blockCooldown;
        private float _blockGraceTimer;
        private float _turnTurboCooldown;
        private bool _wasInTurn;
        private float _wallStunTimer;
        private float _wallHitCooldown;
        private float _knockdownTimer;
        private float _stumbleTimer;
        private float _gassedTimer;
        private float _elbowCooldown;
        private float _tripCooldown;
        private float _heldTimer;
        private bool _backSkating;
        private float _softEdgeCooldown;
        private bool _injured;
        private bool _outOfBounds;
        private float _outExitS;
        private MonsterPower _powerKind = MonsterPower.None;
        private DerbyPowerState _powerState;
        private bool _onRink = true;
        private float _unwrappedS;
        private float _trackS;
        private float _lateral;
        private float _headingDeg;

        /// <summary>Render switch for the art pass: false = graybox capsule, true = flat sprite quad that always faces the camera.</summary>
        public bool UseSpriteBillboard;

        public TeamId Team { get; private set; }
        public SkaterRole Role { get; private set; }
        public string DisplayName { get; private set; }
        public string Species { get; private set; }
        public int TeamSlot { get; private set; }
        public int FormationSlot { get; private set; } // 0..3 for pivot and blockers
        public int ArtRow { get { return _artRow; } }
        public DerbyMove ActiveAnimMove { get { return _animMove; } }
        public string ActiveAnimClip { get { return _animMove == DerbyMove.None ? "" : DerbyAnim.MoveName(_animMove); } }
        public bool HasActiveStrip { get { return _animMove != DerbyMove.None && DerbyAnim.GetClip(_artRow, _animMove) != null; } }
        public float Speed { get; private set; }
        public Vector3 ImpulseVelocity;

        public float UnwrappedS { get { return _unwrappedS; } }
        public float TrackS { get { return _trackS; } }
        public float Lateral { get { return _lateral; } }
        public float HeadingDeg { get { return _headingDeg; } }
        public float DashCooldown { get { return _dashCooldown; } }
        public float BlockCooldown { get { return _blockCooldown; } }
        public bool HasBlockGrace { get { return _blockGraceTimer > 0f; } }
        public float TurnTurboCooldown { get { return _turnTurboCooldown; } }
        public float BaseMaxSpeed
        {
            get
            {
                return Role == SkaterRole.Jammer
                    ? DerbyConstants.MaxSpeedJammer
                    : DerbyConstants.MaxSpeedBlocker;
            }
        }
        public bool IsBoosted { get { return _speedBoostTimer > 0f; } }
        public bool IsLaneBurstActive { get { return _laneBurstTimer > 0f; } }
        public bool IsOnRink { get { return _onRink; } }
        public bool IsStunned { get { return _wallStunTimer > 0f; } }
        public bool IsKnockedDown { get { return _knockdownTimer > 0f; } }
        public bool IsStumbled { get { return _stumbleTimer > 0f; } }
        public bool IsIncapacitated { get { return _wallStunTimer > 0f || _knockdownTimer > 0f; } }
        public bool IsGassed { get { return _gassedTimer > 0f; } }
        public float WallStunLeft { get { return _wallStunTimer; } }
        public float KnockdownLeft { get { return _knockdownTimer; } }
        public float ElbowCooldown { get { return _elbowCooldown; } }
        public float TripCooldown { get { return _tripCooldown; } }
        public bool IsHeld { get { return _heldTimer > 0f; } }
        public bool IsBackSkating { get { return _backSkating; } }
        public bool IsInjured { get { return _injured; } }
        public bool OutOfBounds { get { return _outOfBounds; } }
        public float OutExitS { get { return _outExitS; } }
        public MonsterPower PowerKind { get { return _powerKind; } }
        public float PowerCooldownLeft { get { return _powerState != null ? _powerState.CooldownLeft : 0f; } }
        public float PowerReadyFraction { get { return _powerState != null ? _powerState.ReadyFraction : 1f; } }
        public bool PowerReady { get { return _powerState != null && _powerState.Ready; } }
        public bool ConsumePower()
        {
            return _powerState != null && _powerState.TryUse();
        }

        public Vector3 Forward
        {
            get
            {
                float radians = _headingDeg * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
            }
        }

        public Vector3 Velocity
        {
            get { return Forward * Speed + ImpulseVelocity; }
        }

        public Vector3 GroundPosition
        {
            get
            {
                Vector3 p = transform.position;
                p.y = 0f;
                return p;
            }
        }

        public void Initialize(
            DerbyGame game,
            DerbyTrack track,
            Camera billboardCamera,
            TeamId team,
            SkaterRole role,
            string displayName,
            string species,
            int teamSlot,
            int formationSlot)
        {
            _game = game;
            _track = track;
            _billboardCamera = billboardCamera;
            Team = team;
            Role = role;
            DisplayName = displayName;
            Species = species;
            TeamSlot = teamSlot;
            FormationSlot = formationSlot;
            _powerKind = DerbyPower.ForSpecies(Species);
            _powerState = new DerbyPowerState(_powerKind);

            _artRow = DerbyArt.RowFor(Team, TeamSlot);
            BuildVisuals();
            if (DerbyArt.SheetAvailable && _spriteRenderer != null)
            {
                UseSpriteBillboard = true;
            }
            ApplyRenderMode();
        }

        private void BuildVisuals()
        {
            Color teamColor = DerbyConstants.TeamColor(Team);
            Color darkColor = teamColor * 0.42f;
            darkColor.a = 1f;

            Material bodyMaterial = DerbyVisuals.CreateMaterial("Body_" + DisplayName, teamColor, false);
            Material accentMaterial = DerbyVisuals.CreateMaterial("Accent_" + DisplayName, darkColor, false);
            Material markerMaterial = DerbyVisuals.CreateMaterial(
                "Marker_" + DisplayName,
                Role == SkaterRole.Jammer ? DerbyConstants.JammerMarkerColor : DerbyConstants.PivotMarkerColor,
                true);
            Material ringMaterial = DerbyVisuals.CreateMaterial("SelectionRing", DerbyConstants.SelectionColor, true);

            // Graybox body. All capsule parts live under BodyRoot so the art pass can
            // swap the whole body for a billboard sprite quad with one switch.
            GameObject body = new GameObject("BodyRoot");
            body.transform.SetParent(transform, false);
            _bodyRoot = body.transform;

            float bodyWidth = Role == SkaterRole.Jammer ? 1.5f : 1.7f;
            float bodyHeight = Role == SkaterRole.Jammer ? 2.7f : 2.5f; // capsule is 2 units tall, so this is half height

            // Capsule body, standing on the ground at local Y = 0 (about 5 ft tall).
            DerbyVisuals.CreatePrimitive(
                PrimitiveType.Capsule,
                "Body",
                _bodyRoot,
                new Vector3(0f, bodyHeight, 0f),
                new Vector3(bodyWidth, bodyHeight, bodyWidth),
                bodyMaterial);

            // Dark base band gives the capsule some shape.
            DerbyVisuals.CreatePrimitive(
                PrimitiveType.Cylinder,
                "BaseBand",
                _bodyRoot,
                new Vector3(0f, 0.35f, 0f),
                new Vector3(bodyWidth * 0.92f, 0.35f, bodyWidth * 0.92f),
                accentMaterial);

            // Small face block shows which way the skater is facing (+Z local).
            DerbyVisuals.CreatePrimitive(
                PrimitiveType.Cube,
                "Face",
                _bodyRoot,
                new Vector3(0f, bodyHeight * 1.42f, 0.72f),
                new Vector3(0.62f, 0.28f, 0.34f),
                accentMaterial);

            // Sprite billboard from the roster sheet: a flat sprite that always faces the
            // camera. Sized by pixelsPerUnit so a 64 px cell is 4.8 ft tall on the rink.
            GameObject billboard = new GameObject("SpriteBillboard");
            billboard.transform.SetParent(transform, false);
            billboard.transform.localPosition = new Vector3(0f, DerbyConstants.SpriteCellFeet * 0.5f, 0f);
            _spriteBillboard = billboard.transform;
            _spriteRenderer = billboard.AddComponent<SpriteRenderer>();
            _spriteMaterial = DerbyVisuals.CreateSpriteMaterial("Sprite_" + DisplayName);
            _spriteRenderer.sharedMaterial = _spriteMaterial;
            _spriteRenderer.sortingOrder = 10;
            billboard.SetActive(false);

            // Speed trail for Whip and sprint bursts.
            GameObject trailObject = new GameObject("Trail");
            trailObject.transform.SetParent(transform, false);
            trailObject.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            _trail = trailObject.AddComponent<TrailRenderer>();
            _trail.time = 0.32f;
            _trail.startWidth = 2.2f;
            _trail.endWidth = 0.05f;
            _trail.minVertexDistance = 0.35f;
            _trail.numCapVertices = 2;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.sharedMaterial = DerbyVisuals.CreateSpriteMaterial("Trail_" + DisplayName, DerbyConstants.JammerMarkerColor);
            _trail.emitting = false;

            // Overhead role marker, billboarded to the camera.
            GameObject marker = new GameObject("Marker_" + Role);
            marker.transform.SetParent(transform, false);
            marker.transform.localPosition = new Vector3(0f, 7.0f, 0f);
            _markerRoot = marker.transform;

            if (Role == SkaterRole.Jammer)
            {
                GameObject star = new GameObject("Star");
                star.transform.SetParent(marker.transform, false);
                MeshFilter filter = star.AddComponent<MeshFilter>();
                filter.sharedMesh = DerbyVisuals.CreateStarMesh();
                MeshRenderer renderer = star.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = markerMaterial;
                star.transform.localScale = new Vector3(2.2f, 2.2f, 2.2f);
            }
            else if (Role == SkaterRole.Pivot)
            {
                DerbyVisuals.CreatePrimitive(
                    PrimitiveType.Cube,
                    "StripeLeft",
                    marker.transform,
                    new Vector3(-0.38f, 0f, 0f),
                    new Vector3(0.34f, 1.4f, 0.16f),
                    markerMaterial);
                DerbyVisuals.CreatePrimitive(
                    PrimitiveType.Cube,
                    "StripeRight",
                    marker.transform,
                    new Vector3(0.38f, 0f, 0f),
                    new Vector3(0.34f, 1.4f, 0.16f),
                    markerMaterial);
            }

            // Pass 7: small role tag over the jammer and pivot.
            if (Role == SkaterRole.Jammer || Role == SkaterRole.Pivot)
            {
                CreateRoleTag(
                    marker.transform,
                    Role == SkaterRole.Jammer ? "JAMMER" : "PIVOT",
                    Role == SkaterRole.Jammer ? DerbyConstants.JammerMarkerColor : DerbyConstants.PivotMarkerColor);
            }

            // Pass 7: team readability. A bright team-colour ring and accent disc sit under
            // every skater, always on. A coloured team band crosses the torso over the sprite.
            Material teamRingMaterial = DerbyVisuals.CreateMaterial("TeamRing_" + DisplayName, DerbyConstants.TeamColor(Team), true);
            DerbyVisuals.CreatePrimitive(
                PrimitiveType.Cylinder,
                "TeamRing",
                transform,
                new Vector3(0f, 0.13f, 0f),
                new Vector3(4.6f, 0.03f, 4.6f),
                teamRingMaterial);
            Material teamAccentMaterial = DerbyVisuals.CreateMaterial("TeamAccent_" + DisplayName, DerbyConstants.TeamAccentColor(Team), true);
            DerbyVisuals.CreatePrimitive(
                PrimitiveType.Cylinder,
                "TeamRingAccent",
                transform,
                new Vector3(0f, 0.16f, 0f),
                new Vector3(2.6f, 0.02f, 2.6f),
                teamAccentMaterial);
            DerbyVisuals.CreatePrimitive(
                PrimitiveType.Cube,
                "TeamBand",
                transform,
                new Vector3(0f, 1.6f, 0f),
                new Vector3(2.5f, 0.55f, 0.5f),
                teamRingMaterial);

            // Selection disc under the controlled skater.
            GameObject ring = DerbyVisuals.CreatePrimitive(
                PrimitiveType.Cylinder,
                "SelectionRing",
                transform,
                new Vector3(0f, 0.19f, 0f),
                new Vector3(3.6f, 0.03f, 3.6f),
                ringMaterial);
            _selectionRing = ring;
            _selectionRing.SetActive(false);

            // Facing pointer on the ground, in front of the controlled skater, so it is
            // always clear which way the skater is heading. The root rotates with heading.
            Material arrowMaterial = DerbyVisuals.CreateMaterial("SelectionArrow", DerbyConstants.SelectionColor, true);
            GameObject arrow = DerbyVisuals.CreatePrimitive(
                PrimitiveType.Cube,
                "SelectionArrow",
                transform,
                new Vector3(0f, 0.21f, 2.25f),
                new Vector3(0.85f, 0.06f, 1.05f),
                arrowMaterial);
            _selectionArrow = arrow;
            _selectionArrow.SetActive(false);
        }

        private static void CreateRoleTag(Transform parent, string text, Color color)
        {
            try
            {
                GameObject tag = new GameObject("RoleTag");
                tag.transform.SetParent(parent, false);
                tag.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                TextMesh textMesh = tag.AddComponent<TextMesh>();
                textMesh.text = text;
                textMesh.color = color;
                textMesh.fontSize = 64;
                textMesh.characterSize = 0.07f;
                textMesh.anchor = TextAnchor.MiddleCenter;
                textMesh.alignment = TextAlignment.Center;
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font != null)
                {
                    textMesh.font = font;
                    MeshRenderer renderer = tag.GetComponent<MeshRenderer>();
                    if (renderer != null) renderer.sharedMaterial = font.material;
                }
            }
            catch (System.Exception)
            {
                // The marker shapes still show the role if no built-in font is available.
            }
        }

        /// <summary>Switches between the graybox capsule body and the sprite billboard quad.</summary>
        public void SetSpriteBillboard(bool useBillboard)
        {
            UseSpriteBillboard = useBillboard;
            ApplyRenderMode();
        }

        private void ApplyRenderMode()
        {
            if (_bodyRoot != null) _bodyRoot.gameObject.SetActive(!UseSpriteBillboard);
            if (_spriteBillboard != null) _spriteBillboard.gameObject.SetActive(UseSpriteBillboard);
        }

        public bool IsSpriteBillboardActive
        {
            get { return _spriteBillboard != null && _spriteBillboard.gameObject.activeSelf; }
        }

        public void SetSelected(bool selected)
        {
            if (_selectionRing != null) _selectionRing.SetActive(selected);
            if (_selectionArrow != null) _selectionArrow.SetActive(selected);
        }

        /// <summary>Shows or hides a skater on the rink (bench and penalty box hide the skater).</summary>
        public void SetOnRink(bool onRink)
        {
            _onRink = onRink;
            if (gameObject.activeSelf != onRink) gameObject.SetActive(onRink);
            if (!onRink)
            {
                Speed = 0f;
                ImpulseVelocity = Vector3.zero;
                _laneBurstTimer = 0f;
                _wallStunTimer = 0f;
                _knockdownTimer = 0f;
                _stumbleTimer = 0f;
                _heldTimer = 0f;
                _actionAnimTimer = 0f;
                _waterfallAnimTimer = 0f;
                _blockGraceTimer = 0f;
                _turnTurboCooldown = 0f;
                _wasInTurn = false;
                _animMove = DerbyMove.None;
                _animClock = 0f;
                _animFrame = -1;
                if (_trail != null)
                {
                    _trail.Clear();
                    _trail.emitting = false;
                }
            }
        }

        /// <summary>Swap the character shown on this rink slot (bench substitution).</summary>
        public void SetCharacter(string displayName, string species, int artRow)
        {
            DisplayName = displayName;
            Species = species;
            _artRow = artRow;
            _powerKind = DerbyPower.ForSpecies(species);
            _powerState = new DerbyPowerState(_powerKind);
            _spriteDirection = -1;
            _actionAnim = DerbyMove.None;
            _actionAnimTimer = 0f;
            _waterfallAnimTimer = 0f;
            _animMove = DerbyMove.None;
            _animClock = 0f;
            _animFrame = -1;
            RefreshSpriteFrame(true);
        }

        public void ResetAfterSub()
        {
            ImpulseVelocity = Vector3.zero;
            Speed *= 0.4f;
            _wallStunTimer = 0f;
            _knockdownTimer = 0f;
            _stumbleTimer = 0f;
            _laneBurstTimer = 0f;
            _wallHitCooldown = 0f;
            _elbowCooldown = 0f;
            _tripCooldown = 0f;
            _gassedTimer = 0f;
            _heldTimer = 0f;
            _backSkating = false;
            _softEdgeCooldown = 0f;
            _blockGraceTimer = 0f;
            _turnTurboCooldown = 0f;
            _wasInTurn = false;
            _injured = false;
            _outOfBounds = false;
            _outExitS = 0f;
            if (_powerState != null) _powerState.Reset();
        }

        public void ResetToStart(float startUnwrappedS, float startLateral)
        {
            _speedBoostTimer = 0f;
            _speedBoostMultiplier = 1f;
            _laneBurstTimer = 0f;
            _laneBurstDirection = Vector3.zero;
            _flashTimer = 0f;
            _flashDuration = 0f;
            _spriteDirection = -1;
            _actionAnim = DerbyMove.None;
            _actionAnimTimer = 0f;
            _waterfallAnimTimer = 0f;
            _animMove = DerbyMove.None;
            _animClock = 0f;
            _animFrame = -1;
            if (_trail != null)
            {
                _trail.Clear();
                _trail.emitting = false;
            }
            _dashCooldown = 0f;
            _blockCooldown = 0f;
            _blockGraceTimer = 0f;
            _turnTurboCooldown = 0f;
            _wasInTurn = false;
            _wallStunTimer = 0f;
            _wallHitCooldown = 0f;
            _knockdownTimer = 0f;
            _stumbleTimer = 0f;
            _gassedTimer = 0f;
            _elbowCooldown = 0f;
            _tripCooldown = 0f;
            _heldTimer = 0f;
            _injured = false;
            _outOfBounds = false;
            _outExitS = 0f;
            _backSkating = false;
            _softEdgeCooldown = 0f;
            if (_powerState != null) _powerState.Reset();
            Speed = 0f;
            ImpulseVelocity = Vector3.zero;

            _unwrappedS = startUnwrappedS;
            _trackS = Mathf.Repeat(startUnwrappedS, _track.Length);
            _lateral = Mathf.Clamp(startLateral, -DerbyConstants.TrackHalfWidth + DerbyConstants.TrackEdgeMargin, DerbyConstants.TrackHalfWidth - DerbyConstants.TrackEdgeMargin);
            _headingDeg = _track.TangentHeadingAt(_trackS);

            Vector3 p = _track.PositionAt(_trackS, _lateral);
            transform.position = new Vector3(p.x, DerbyConstants.GroundY, p.z);
            transform.rotation = Quaternion.Euler(0f, _headingDeg, 0f);
            RefreshSpriteFrame(true);
            UpdateFlashVisual();
        }

        /// <summary>Called once per frame by DerbyGame. Frozen skaters ignore input before the whistle.</summary>
        public void Tick(float dt, SkaterInput input, bool frozen)
        {
            _dashCooldown = Mathf.Max(0f, _dashCooldown - dt);
            _blockCooldown = Mathf.Max(0f, _blockCooldown - dt);
            _blockGraceTimer = Mathf.Max(0f, _blockGraceTimer - dt);
            _turnTurboCooldown = Mathf.Max(0f, _turnTurboCooldown - dt);
            _flashTimer = Mathf.Max(0f, _flashTimer - dt);
            _wallHitCooldown = Mathf.Max(0f, _wallHitCooldown - dt);
            _elbowCooldown = Mathf.Max(0f, _elbowCooldown - dt);
            _tripCooldown = Mathf.Max(0f, _tripCooldown - dt);
            if (_gassedTimer > 0f) _gassedTimer = Mathf.Max(0f, _gassedTimer - dt);
            if (_powerState != null) _powerState.Tick(dt);
            _softEdgeCooldown = Mathf.Max(0f, _softEdgeCooldown - dt);
            _actionAnimTimer = Mathf.Max(0f, _actionAnimTimer - dt);
            _waterfallAnimTimer = Mathf.Max(0f, _waterfallAnimTimer - dt);

            if (frozen)
            {
                Speed = 0f;
                ImpulseVelocity = Vector3.zero;
                _laneBurstTimer = 0f;
                if (_trail != null) _trail.emitting = false;
                return;
            }

            // Trip: down on the floor. No movement at all for the knockdown time.
            if (_knockdownTimer > 0f)
            {
                _knockdownTimer = Mathf.Max(0f, _knockdownTimer - dt);
                Speed = 0f;
                ImpulseVelocity = Vector3.zero;
                _laneBurstTimer = 0f;
                if (_trail != null) _trail.emitting = false;
                return;
            }

            // Sticky wrap: held in place for a moment. No movement.
            if (_heldTimer > 0f)
            {
                _heldTimer = Mathf.Max(0f, _heldTimer - dt);
                Speed = 0f;
                ImpulseVelocity = Vector3.zero;
                _laneBurstTimer = 0f;
                if (_trail != null) _trail.emitting = false;
                return;
            }

            // Wall stun: no control, slides on the knockback, then stops.
            if (_wallStunTimer > 0f)
            {
                _wallStunTimer = Mathf.Max(0f, _wallStunTimer - dt);
                Speed = Mathf.MoveTowards(Speed, 0f, DerbyConstants.BrakeDeceleration * dt);
                _laneBurstTimer = 0f;
                Vector3 stunnedVelocity = Forward * Speed + ImpulseVelocity;
                MoveToRawPosition(transform.position + stunnedVelocity * dt);
                ImpulseVelocity *= Mathf.Exp(-DerbyConstants.ImpulseDecay * dt);
                if (ImpulseVelocity.sqrMagnitude < 0.0004f) ImpulseVelocity = Vector3.zero;
                transform.rotation = Quaternion.Euler(0f, _headingDeg, 0f);
                if (_trail != null) _trail.emitting = false;
                return;
            }

            if (_laneBurstTimer > 0f) _laneBurstTimer = Mathf.Max(0f, _laneBurstTimer - dt);

            if (_stumbleTimer > 0f) _stumbleTimer = Mathf.Max(0f, _stumbleTimer - dt);
            bool stumbled = _stumbleTimer > 0f;

            float boostMultiplier = _speedBoostTimer > 0f ? _speedBoostMultiplier : 1f;
            if (_speedBoostTimer > 0f) _speedBoostTimer = Mathf.Max(0f, _speedBoostTimer - dt);

            float maxSpeed = BaseMaxSpeed * boostMultiplier;
            if (stumbled) maxSpeed *= DerbyConstants.ElbowSlowFactor;
            if (_outOfBounds) maxSpeed *= DerbyConstants.InfieldSpeedFactor;

            if (input.DirectMove)
            {
                TickDirect(dt, input, maxSpeed, boostMultiplier);
            }
            else
            {
                TickSteer(dt, input, maxSpeed, boostMultiplier);
            }

            if (input.BlockPressed && !stumbled) _game.TryBlock(this);
            if (input.Dirty != DirtyMove.None && !stumbled && _game != null) _game.TryDirtyMove(this, input.Dirty);
            if (input.PowerPressed && !stumbled && _game != null) _game.TryUsePower(this);

            Vector3 velocity = Forward * Speed + ImpulseVelocity;
            MoveToRawPosition(transform.position + velocity * dt);
            ImpulseVelocity *= Mathf.Exp(-DerbyConstants.ImpulseDecay * dt);
            if (ImpulseVelocity.sqrMagnitude < 0.0004f) ImpulseVelocity = Vector3.zero;

            transform.rotation = Quaternion.Euler(0f, _headingDeg, 0f);

            if (_trail != null)
            {
                _trail.emitting = _laneBurstTimer > 0f || (_speedBoostTimer > 0f && _speedBoostMultiplier >= 1.35f);
            }

            UpdateTurnTurbo();
        }

        /// <summary>Pass 9: a jammer at pace leaving a turn earns a short turbo off the turn.</summary>
        private void UpdateTurnTurbo()
        {
            bool inTurn = _track.IsInTurn(_unwrappedS);
            if (_wasInTurn && !inTurn && _turnTurboCooldown <= 0f && Role == SkaterRole.Jammer &&
                DerbyFlow.TurnTurboEarned(Speed) && !_outOfBounds)
            {
                _turnTurboCooldown = DerbyConstants.TurnTurboCooldown;
                float cap = BaseMaxSpeed * DerbyConstants.TurnTurboMultiplier;
                Speed = Mathf.Min(cap, Mathf.Max(Speed, 0f) + DerbyConstants.TurnTurboKick);
                ApplySpeedBoost(DerbyConstants.TurnTurboMultiplier, DerbyConstants.TurnTurboSeconds);
                Flash(DerbyConstants.TurnTurboSeconds);
            }
            _wasInTurn = inTurn;
        }

        /// <summary>Elbow hit: stumble and slow down for a moment.</summary>
        public void ApplyDirtyStumble(Vector3 impulse)
        {
            AddImpulse(impulse);
            Speed *= DerbyConstants.ElbowSlowFactor;
            _stumbleTimer = Mathf.Max(_stumbleTimer, DerbyConstants.ElbowStumbleSeconds);
            _gassedTimer = Mathf.Max(_gassedTimer, DerbyConstants.GassedSeconds);
            _laneBurstTimer = 0f;
        }

        /// <summary>Trip: down on the floor for about 1.5 seconds.</summary>
        public void ApplyKnockdown(Vector3 impulse)
        {
            AddImpulse(impulse);
            Speed = 0f;
            _knockdownTimer = Mathf.Max(_knockdownTimer, DerbyConstants.TripKnockdownSeconds);
            _gassedTimer = Mathf.Max(_gassedTimer, DerbyConstants.GassedSeconds);
            _laneBurstTimer = 0f;
        }

        public void StartDirtyCooldown(DirtyMove move)
        {
            if (move == DirtyMove.Elbow) _elbowCooldown = DerbyConstants.ElbowCooldown;
            else if (move == DirtyMove.Trip) _tripCooldown = DerbyConstants.TripCooldown;
        }

        /// <summary>Player control: face and move along the camera-relative world direction.</summary>
        private void TickDirect(float dt, SkaterInput input, float maxSpeed, float boostMultiplier)
        {
            Vector3 direction = input.MoveDirection;
            direction.y = 0f;
            _backSkating = input.BackSkating && direction.sqrMagnitude > 0.0001f && _laneBurstTimer <= 0f;
            float steerMax = maxSpeed * (_backSkating ? DerbyConstants.BackSkateSpeedFactor : 1f);

            if (_laneBurstTimer > 0f)
            {
                // Whip: carry the jammer forward along the lane for the whole burst.
                float target = DerbyBoost.WhipTargetSpeed(BaseMaxSpeed);
                Speed = DerbyBoost.AdvanceBurstSpeed(Speed, target, dt);
                Vector3 lane = _laneBurstDirection;
                Vector3 sideways = direction - lane * Vector3.Dot(direction, lane);
                Vector3 blend = lane * 1.15f + sideways * 0.35f;
                blend.y = 0f;
                direction = blend.sqrMagnitude > 0.0001f ? blend.normalized : lane;
                _headingDeg = DerbyTrack.HeadingDegrees(direction);
            }
            else if (direction.sqrMagnitude > 0.0001f)
            {
                direction.Normalize();
                direction = ApplyLaneAssist(direction);
                float desiredHeading = DerbyTrack.HeadingDegrees(direction);
                if (_backSkating)
                {
                    // Back skate: keep facing up the track while moving back.
                    desiredHeading = _track.TangentHeadingAt(_trackS);
                }
                // Pass 9: faster steering at low speed and a quicker turn overall, so direction
                // changes feel snappy without raising the top speed.
                float speedRatio = Mathf.Clamp01(Mathf.Abs(Speed) / Mathf.Max(0.01f, BaseMaxSpeed));
                float turnRate = Mathf.Lerp(
                    DerbyConstants.PlayerLowSpeedTurnRateDegrees,
                    DerbyConstants.PlayerTurnRateDegrees,
                    speedRatio);
                _headingDeg = DerbyControls.TurnHeading(
                    _headingDeg,
                    desiredHeading,
                    turnRate,
                    dt);
                Speed = Mathf.MoveTowards(Speed, steerMax, DerbyConstants.PlayerAcceleration * dt);
            }
            else
            {
                Speed = Mathf.MoveTowards(Speed, 0f, DerbyConstants.PlayerCoastDeceleration * dt);
            }

            // Ease back down after a boost ends.
            Speed = DerbyBoost.EaseAfterBurst(Speed, steerMax, dt);

            if (input.DashPressed && _dashCooldown <= 0f)
            {
                float dashCapMultiplier = Mathf.Max(DerbyConstants.DashMaxMultiplier, boostMultiplier);
                float dashMax = BaseMaxSpeed * dashCapMultiplier;
                ApplySpeedBoost(DerbyConstants.DashMaxMultiplier, DerbyConstants.DashDuration);
                Speed = Mathf.Min(dashMax, Mathf.Max(Speed, 0f) + DerbyConstants.DashSpeedBoost);
                ImpulseVelocity += Forward * DerbyConstants.DashImpulse;
                _dashCooldown = DerbyConstants.DashCooldown;
            }
        }

        /// <summary>
        /// At the lane edge, if the desired direction pushes outward, glide along the lane
        /// line with a small inward nudge instead of stalling against the edge.
        /// </summary>
        private Vector3 ApplyLaneAssist(Vector3 desired)
        {
            float limit = DerbyConstants.TrackHalfWidth - DerbyConstants.TrackEdgeMargin;
            float band = DerbyConstants.LaneAssistBand;
            bool nearOutside = _lateral > limit - band;
            bool nearInside = _lateral < -limit + band;
            if (!nearOutside && !nearInside) return desired;

            Vector3 probe = transform.position + desired * 2f;
            float probeS;
            float probeLat;
            _track.Project(probe, out probeS, out probeLat);
            bool pushingOut = (nearOutside && probeLat > _lateral + 0.05f) ||
                              (nearInside && probeLat < _lateral - 0.05f);
            if (!pushingOut) return desired;

            Vector3 tangent = _track.TangentAt(_trackS);
            Vector3 outward = _track.PositionAt(_trackS, _lateral + 1f) - _track.PositionAt(_trackS, _lateral);
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.0001f) return desired;
            outward.Normalize();

            return DerbyControls.LaneAssistDirection(desired, tangent, outward, true);
        }

        /// <summary>AI control: throttle along the facing direction and steer the heading.</summary>
        private void TickSteer(float dt, SkaterInput input, float maxSpeed, float boostMultiplier)
        {
            _backSkating = input.AllowReverse && input.Throttle < 0f && Speed < 0.5f;
            if (_laneBurstTimer > 0f)
            {
                // AI jammer whip: hold the lane line and ride the boosted speed.
                float target = DerbyBoost.WhipTargetSpeed(BaseMaxSpeed);
                Speed = DerbyBoost.AdvanceBurstSpeed(Speed, target, dt);
                _headingDeg = DerbyControls.TurnHeading(
                    _headingDeg,
                    DerbyTrack.HeadingDegrees(_laneBurstDirection),
                    DerbyConstants.PlayerTurnRateDegrees,
                    dt);
                return;
            }

            float throttle = Mathf.Clamp(input.Throttle, -1f, 1f);
            float speedRatio = Mathf.Clamp01(Mathf.Abs(Speed) / BaseMaxSpeed);

            if (input.AllowReverse && throttle < 0f)
            {
                if (Speed > 0f)
                {
                    Speed = Mathf.MoveTowards(Speed, 0f, DerbyConstants.BrakeDeceleration * dt);
                }
                else
                {
                    Speed = Mathf.MoveTowards(
                        Speed,
                        -DerbyConstants.WaterfallBackSpeed,
                        DerbyConstants.Acceleration * 0.85f * dt);
                }
            }
            else if (throttle > 0f)
            {
                // Accelerate only up to the current ceiling. The block below eases Speed
                // back down when a boost ends, so this must not keep adding past the cap.
                if (Speed < maxSpeed)
                {
                    Speed = Mathf.Min(maxSpeed, Speed + DerbyConstants.Acceleration * throttle * dt);
                }
            }
            else if (throttle < 0f)
            {
                Speed = Mathf.MoveTowards(Speed, 0f, DerbyConstants.BrakeDeceleration * -throttle * dt);
            }
            else
            {
                Speed = Mathf.MoveTowards(Speed, 0f, DerbyConstants.CoastDeceleration * dt);
            }

            // Above the current speed limit (for example after a boost ends): ease back down.
            if (Speed > maxSpeed)
            {
                Speed = Mathf.MoveTowards(Speed, maxSpeed, DerbyConstants.BrakeDeceleration * 0.55f * dt);
            }
            if (Speed < -DerbyConstants.WaterfallBackSpeed)
            {
                Speed = -DerbyConstants.WaterfallBackSpeed;
            }

            // Pass 9: minimum cruising pace. A blocker never parks: when the pack moves she
            // keeps at least the cruise speed, and when she angles in she still keeps moving.
            if (input.CruiseSpeed > 0f && Speed >= 0f && Speed < input.CruiseSpeed)
            {
                Speed = Mathf.MoveTowards(Speed, input.CruiseSpeed, DerbyConstants.Acceleration * dt);
            }

            // Steering needs some motion, but stays usable at low speed.
            float steerFactor = 0.35f + 0.65f * speedRatio;
            if (Mathf.Abs(Speed) > 0.2f)
            {
                _headingDeg += Mathf.Clamp(input.Steer, -1f, 1f) * DerbyConstants.SteerRateDegrees * steerFactor * dt;
                _headingDeg = Mathf.Repeat(_headingDeg + 180f, 360f) - 180f;
            }

            if (input.DashPressed && _dashCooldown <= 0f)
            {
                // Do not let a dash lower an already stronger Whip boost.
                float dashCapMultiplier = Mathf.Max(DerbyConstants.DashMaxMultiplier, boostMultiplier);
                float dashMax = BaseMaxSpeed * dashCapMultiplier;
                ApplySpeedBoost(DerbyConstants.DashMaxMultiplier, DerbyConstants.DashDuration);
                Speed = Mathf.Min(dashMax, Mathf.Max(Speed, 0f) + DerbyConstants.DashSpeedBoost);
                ImpulseVelocity += Forward * DerbyConstants.DashImpulse;
                _dashCooldown = DerbyConstants.DashCooldown;
            }
        }

        private void LateUpdate()
        {
            if (_billboardCamera == null) return;

            // Screen-aligned markers and the sprite-billboard always face the camera.
            if (_markerRoot != null)
            {
                _markerRoot.rotation = _billboardCamera.transform.rotation;
            }
            if (_spriteBillboard != null && _spriteBillboard.gameObject.activeSelf)
            {
                _spriteBillboard.rotation = _billboardCamera.transform.rotation;
                RefreshSpriteFrame(false);
                UpdateFlashVisual();
            }
        }

        /// <summary>Pass 8: short one-shot strip for the attacker (block, elbow, trip, punch).</summary>
        public void StartActionAnim(DerbyMove move, float seconds)
        {
            if (move == DerbyMove.None || seconds <= 0f) return;
            _actionAnim = move;
            _actionAnimTimer = Mathf.Max(_actionAnimTimer, seconds);
        }

        /// <summary>Pass 8: waterfall reaction strip when this skater is caught by the Waterfall play.</summary>
        public void StartWaterfallAnim(float seconds)
        {
            if (seconds <= 0f) return;
            _waterfallAnimTimer = Mathf.Max(_waterfallAnimTimer, seconds);
        }

        /// <summary>Pass 8: which strip the skater should show right now. None = roster sheet.</summary>
        private DerbyMove ResolveAnimMove()
        {
            if (_knockdownTimer > 0f || _stumbleTimer > 0f) return DerbyMove.Knockdown;
            if (_wallStunTimer > 0f) return DerbyMove.WallSlam;
            if (_waterfallAnimTimer > 0f) return DerbyMove.Waterfall;
            if (_actionAnimTimer > 0f) return _actionAnim;
            if (Mathf.Abs(Speed) > RunAnimSpeed) return DerbyMove.Run;
            return DerbyMove.None;
        }

        /// <summary>
        /// Pick the current strip frame, or the roster sheet sprite for the nearest of the
        /// 8 directions to the skater's facing when the strip is missing.
        /// </summary>
        private void RefreshSpriteFrame(bool force)
        {
            if (_spriteRenderer == null || _billboardCamera == null || _artRow < 0) return;

            DerbyMove move = ResolveAnimMove();
            if (move != _animMove)
            {
                _animMove = move;
                _animClock = 0f;
                _animFrame = -1;
            }
            else if (move != DerbyMove.None && !force)
            {
                _animClock += Time.deltaTime;
            }

            if (move != DerbyMove.None)
            {
                DerbyClip clip = DerbyAnim.GetClip(_artRow, move);
                if (clip != null)
                {
                    int frame = DerbyAnim.FrameAt(move, clip.Count, _animClock, clip.Fps);
                    _spriteRenderer.flipX = _backSkating;
                    if (force || frame != _animFrame || _spriteRenderer.sprite != clip.Frames[frame])
                    {
                        _animFrame = frame;
                        _spriteRenderer.sprite = clip.Frames[frame];
                    }
                    // The sheet direction is stale while a strip shows; pick it again when the strip ends.
                    _spriteDirection = -1;
                    return;
                }
            }

            _animFrame = -1;
            int direction = DerbyArt.DirectionIndex(Forward, _billboardCamera.transform.rotation);
            _spriteRenderer.flipX = _backSkating;
            if (!force && direction == _spriteDirection) return;
            _spriteDirection = direction;
            Sprite sprite = DerbyArt.GetSprite(_artRow, direction);
            if (sprite != null) _spriteRenderer.sprite = sprite;
        }

        private void UpdateFlashVisual()
        {
            if (_spriteRenderer == null) return;
            if (_flashTimer > 0f && _flashDuration > 0f)
            {
                float k = Mathf.Clamp01(_flashTimer / _flashDuration);
                _spriteRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.93f, 0.55f, 1f), k);
            }
            else
            {
                _spriteRenderer.color = Color.white;
            }
        }

        /// <summary>Brighten the sprite briefly after a burst.</summary>
        public void Flash(float seconds)
        {
            _flashTimer = Mathf.Max(_flashTimer, seconds);
            _flashDuration = Mathf.Max(0.01f, _flashTimer);
        }

        /// <summary>
        /// Whip: a clear forward burst along the lane for about one second. The jammer
        /// gets an immediate speed jump and keeps accelerating to the boosted top speed,
        /// so the speed really rises even when the player holds no key.
        /// </summary>
        public void StartWhipBurst(Vector3 laneForward)
        {
            laneForward.y = 0f;
            if (laneForward.sqrMagnitude < 0.0001f) laneForward = Forward;
            laneForward.Normalize();

            _laneBurstDirection = laneForward;
            _laneBurstTimer = DerbyConstants.WhipBoostSeconds;
            Speed = DerbyBoost.BurstSpeed(
                Speed,
                BaseMaxSpeed,
                DerbyConstants.WhipSpeedBoost,
                DerbyConstants.WhipMaxMultiplier);
            ApplySpeedBoost(DerbyConstants.WhipMaxMultiplier, DerbyConstants.WhipBoostSeconds);
            AddImpulse(laneForward * DerbyConstants.WhipImpulse);
            Flash(DerbyConstants.WhipFlashSeconds);
        }

        /// <summary>Sprint from a full stamina bar: a short burst forward along the current heading.</summary>
        public void AddSprintBurst()
        {
            Speed = DerbyBoost.BurstSpeed(
                Speed,
                BaseMaxSpeed,
                DerbyConstants.SprintBurst,
                DerbyConstants.SprintMaxMultiplier);
            ApplySpeedBoost(DerbyConstants.SprintMaxMultiplier, DerbyConstants.SprintDuration);
            AddImpulse(Forward * (DerbyConstants.SprintBurst * 0.4f));
            Flash(DerbyConstants.SprintDuration * 0.6f);
        }

        /// <summary>Move by a world-space delta, clamp to the track and update progress.</summary>
        public void ShiftOnTrack(Vector3 delta)
        {
            MoveToRawPosition(transform.position + delta);
        }

        private void MoveToRawPosition(Vector3 rawPosition)
        {
            float wrappedS;
            float projectedLateral;
            _track.Project(rawPosition, out wrappedS, out projectedLateral);

            float outerLimit = DerbyWall.Limit;
            bool outsideOuter = projectedLateral > outerLimit + 0.0005f;

            // Pass 6: soft inside edge. Skating into the last 2 ft before the inside line
            // slows and nudges the skater back; only a shove or hard hit pushes him out.
            bool hardPush = IsHardInwardPush(projectedLateral, wrappedS);
            bool softEdge = !_outOfBounds && !hardPush && projectedLateral < DerbyWall.SoftEdgeLimit;
            float effectiveLateral = softEdge ? DerbyWall.ClampSoftEdge(projectedLateral, false) : projectedLateral;
            float clampedLateral = DerbyWall.ClampLateralIncludingInfield(effectiveLateral);
            float ds = DerbyTrack.WrapDelta(wrappedS - _trackS, _track.Length);

            _unwrappedS += ds;
            _trackS = wrappedS;
            _lateral = clampedLateral;

            Vector3 clamped = _track.PositionAt(_trackS, _lateral);
            transform.position = new Vector3(clamped.x, DerbyConstants.GroundY, clamped.z);

            if (softEdge && _softEdgeCooldown <= 0f)
            {
                _softEdgeCooldown = DerbyConstants.SoftEdgeNudgeCooldown;
                Speed *= DerbyConstants.SoftEdgeSpeedFactor;
                Vector3 outwardSoft = _track.PositionAt(_trackS, _lateral + 1f) - _track.PositionAt(_trackS, _lateral);
                outwardSoft.y = 0f;
                if (outwardSoft.sqrMagnitude > 0.0001f) AddImpulse(outwardSoft.normalized * DerbyConstants.SoftEdgeNudge);
            }

            // Pass 5: crossing the inside boundary line shoves the skater into the infield.
            if (!_outOfBounds && DerbyOutOfBounds.CrossedInnerLine(_lateral))
            {
                _outOfBounds = true;
                _outExitS = _unwrappedS;
                _laneBurstTimer = 0f;
                if (_game != null) _game.NotifyOutOfBounds(this);
            }
            else if (_outOfBounds && !DerbyOutOfBounds.CrossedInnerLine(_lateral))
            {
                bool legal = DerbyOutOfBounds.IsLegalReEntry(_outExitS, _unwrappedS, _track.Length);
                _outOfBounds = false;
                if (_game != null) _game.NotifyReEntry(this, legal);
            }

            // Solid outer rail: a skater pushed hard into the rail stops, takes a knockback
            // and a stun that grows with the impact speed. The rail always clamps movement.
            if (outsideOuter && _wallHitCooldown <= 0f && _wallStunTimer <= 0f && _knockdownTimer <= 0f)
            {
                Vector3 point = _track.PositionAt(_trackS, DerbyConstants.TrackHalfWidth + 1f);
                Vector3 center = _track.PositionAt(_trackS, 0f);
                Vector3 outward = point - center;
                outward.y = 0f;
                if (outward.sqrMagnitude > 0.0001f)
                {
                    outward.Normalize();
                    float impactSpeed = Mathf.Max(0f, Vector3.Dot(Velocity, outward));
                    float stun = DerbyWall.WallStun(impactSpeed);
                    if (stun > 0f)
                    {
                        TriggerWallSlam(outward, impactSpeed, stun);
                    }
                }
            }
        }

        /// <summary>Pass 6: a shove or hard hit carries enough inward impulse to cross the soft edge.</summary>
        private bool IsHardInwardPush(float projectedLateral, float wrappedS)
        {
            if (_knockdownTimer > 0f || _wallStunTimer > 0f || _heldTimer > 0f) return true;
            Vector3 inbound = _track.PositionAt(wrappedS, projectedLateral - 1f) - _track.PositionAt(wrappedS, projectedLateral);
            inbound.y = 0f;
            if (inbound.sqrMagnitude < 0.0001f) return false;
            inbound.Normalize();
            float inwardSpeed = Vector3.Dot(ImpulseVelocity, inbound);
            return DerbyWall.IsHardPush(inwardSpeed);
        }

        private void TriggerWallSlam(Vector3 outward, float impactSpeed, float stun)
        {
            _wallHitCooldown = DerbyConstants.WallHitCooldown;
            _wallStunTimer = Mathf.Max(_wallStunTimer, stun);
            _gassedTimer = Mathf.Max(_gassedTimer, DerbyConstants.GassedSeconds);
            _laneBurstTimer = 0f;
            Speed = 0f;
            ImpulseVelocity = -outward * DerbyWall.WallKnockback(impactSpeed);
            if (_trail != null) _trail.emitting = false;
            if (_game != null) _game.NotifyWallSlam(this, impactSpeed, transform.position, outward);
        }

        /// <summary>Slime or dust: stumble and lose most of the speed.</summary>
        public void ApplySlip(Vector3 impulse, float stumbleSeconds)
        {
            AddImpulse(impulse);
            Speed *= 0.35f;
            _stumbleTimer = Mathf.Max(_stumbleTimer, stumbleSeconds);
            _gassedTimer = Mathf.Max(_gassedTimer, DerbyConstants.GassedSeconds);
            _laneBurstTimer = 0f;
        }

        /// <summary>Sticky wrap: held in place for a moment.</summary>
        public void ApplyHeld(float seconds)
        {
            Speed = 0f;
            ImpulseVelocity = Vector3.zero;
            _heldTimer = Mathf.Max(_heldTimer, seconds);
            _laneBurstTimer = 0f;
            _gassedTimer = Mathf.Max(_gassedTimer, DerbyConstants.GassedSeconds);
        }

        /// <summary>Heavy shove or wing flick: big push and a slow.</summary>
        public void ApplyPowerPush(Vector3 impulse, float slowFactor)
        {
            AddImpulse(impulse);
            Speed *= slowFactor;
            _gassedTimer = Mathf.Max(_gassedTimer, DerbyConstants.GassedSeconds);
            _laneBurstTimer = 0f;
        }

        /// <summary>Long leap or mist dash: forward burst along a direction.</summary>
        public void Leap(Vector3 direction, float speedBoost, float impulse, float maxMultiplier, float seconds)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = Forward;
            direction.Normalize();
            float boostedMax = BaseMaxSpeed * maxMultiplier;
            ApplySpeedBoost(maxMultiplier, seconds);
            Speed = Mathf.Min(boostedMax, Mathf.Max(Speed, 0f) + speedBoost);
            AddImpulse(direction * impulse);
            Flash(seconds);
        }

        /// <summary>Arm break: hurt, out for the rest of the jam.</summary>
        public void BreakArm()
        {
            _injured = true;
            Speed = 0f;
            ImpulseVelocity = Vector3.zero;
            _laneBurstTimer = 0f;
            _heldTimer = 0f;
            _stumbleTimer = 0f;
            _wallStunTimer = 0f;
            _knockdownTimer = 0f;
            if (_trail != null) _trail.emitting = false;
        }

        public void ClearInjury() { _injured = false; }
        public void SetInjured(bool injured) { _injured = injured; }

        public void AddImpulse(Vector3 impulse)
        {
            impulse.y = 0f;
            ImpulseVelocity += impulse;
            float max = DerbyConstants.MaxImpulseSpeed;
            if (ImpulseVelocity.sqrMagnitude > max * max)
            {
                ImpulseVelocity = ImpulseVelocity.normalized * max;
            }
        }

        /// <summary>Used by the Wall play to pull two linked blockers toward each other.</summary>
        public void AddTetherVelocity(Vector3 delta)
        {
            delta.y = 0f;
            ImpulseVelocity += delta;
            float max = DerbyConstants.MaxImpulseSpeed;
            if (ImpulseVelocity.sqrMagnitude > max * max)
            {
                ImpulseVelocity = ImpulseVelocity.normalized * max;
            }
        }

        public void ApplySpeedBoost(float multiplier, float seconds)
        {
            float activeMultiplier = _speedBoostTimer > 0f ? _speedBoostMultiplier : 1f;
            _speedBoostMultiplier = Mathf.Max(activeMultiplier, multiplier);
            _speedBoostTimer = Mathf.Max(_speedBoostTimer, seconds);
        }

        /// <summary>Whip: jump forward in speed, raise the temporary speed cap, and add a push.</summary>
        public void AddSpeedBurst(float immediateBoost, float maxMultiplier, float durationSeconds, Vector3 extraImpulse)
        {
            float boostedMax = BaseMaxSpeed * maxMultiplier;
            Speed = Mathf.Min(boostedMax, Mathf.Max(Speed, 0f) + immediateBoost);
            ApplySpeedBoost(maxMultiplier, durationSeconds);
            AddImpulse(extraImpulse);
        }

        public void ReceiveBlock(Vector3 impulse, float slowFactor)
        {
            AddImpulse(impulse);
            Speed *= slowFactor;
        }

        public void StartBlockCooldown()
        {
            _blockCooldown = DerbyConstants.BlockCooldown;
        }

        /// <summary>Pass 9: a hard block locks the blocker out for longer so clumps cannot stick.</summary>
        public void StartBlockContactCooldown()
        {
            _blockCooldown = Mathf.Max(_blockCooldown, DerbyConstants.BlockContactCooldown);
        }

        /// <summary>Pass 9: after a hard block the jammer is briefly safe from another hard block.</summary>
        public void StartBlockGrace()
        {
            _blockGraceTimer = Mathf.Max(_blockGraceTimer, DerbyConstants.BlockGraceSeconds);
        }

        public void ScaleSpeed(float factor)
        {
            Speed *= factor;
        }
    }
}
