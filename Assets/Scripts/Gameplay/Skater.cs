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
        private GameObject _selectionRing;

        private float _speedBoostTimer;
        private float _speedBoostMultiplier = 1f;
        private float _dashCooldown;
        private float _blockCooldown;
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
        public float Speed { get; private set; }
        public Vector3 ImpulseVelocity;

        public float UnwrappedS { get { return _unwrappedS; } }
        public float TrackS { get { return _trackS; } }
        public float Lateral { get { return _lateral; } }
        public float HeadingDeg { get { return _headingDeg; } }
        public float DashCooldown { get { return _dashCooldown; } }
        public float BlockCooldown { get { return _blockCooldown; } }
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

            BuildVisuals();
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

            // Reserved sprite billboard quad: a flat quad that always faces the camera.
            // Disabled in the graybox slice; set UseSpriteBillboard = true to use it.
            GameObject billboard = DerbyVisuals.CreatePrimitive(
                PrimitiveType.Quad,
                "SpriteBillboard",
                transform,
                new Vector3(0f, 2.9f, 0f),
                new Vector3(3.6f, 5.6f, 1f),
                bodyMaterial);
            _spriteBillboard = billboard.transform;
            _spriteBillboard.gameObject.SetActive(false);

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

            // Selection disc under the controlled skater.
            GameObject ring = DerbyVisuals.CreatePrimitive(
                PrimitiveType.Cylinder,
                "SelectionRing",
                transform,
                new Vector3(0f, 0.12f, 0f),
                new Vector3(3.4f, 0.03f, 3.4f),
                ringMaterial);
            _selectionRing = ring;
            _selectionRing.SetActive(false);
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
        }

        public void ResetToStart(float startUnwrappedS, float startLateral)
        {
            _speedBoostTimer = 0f;
            _speedBoostMultiplier = 1f;
            _dashCooldown = 0f;
            _blockCooldown = 0f;
            Speed = 0f;
            ImpulseVelocity = Vector3.zero;

            _unwrappedS = startUnwrappedS;
            _trackS = Mathf.Repeat(startUnwrappedS, _track.Length);
            _lateral = Mathf.Clamp(startLateral, -DerbyConstants.TrackHalfWidth + DerbyConstants.TrackEdgeMargin, DerbyConstants.TrackHalfWidth - DerbyConstants.TrackEdgeMargin);
            _headingDeg = _track.TangentHeadingAt(_trackS);

            Vector3 p = _track.PositionAt(_trackS, _lateral);
            transform.position = new Vector3(p.x, DerbyConstants.GroundY, p.z);
            transform.rotation = Quaternion.Euler(0f, _headingDeg, 0f);
        }

        /// <summary>Called once per frame by DerbyGame. Frozen skaters ignore input before the whistle.</summary>
        public void Tick(float dt, SkaterInput input, bool frozen)
        {
            _dashCooldown = Mathf.Max(0f, _dashCooldown - dt);
            _blockCooldown = Mathf.Max(0f, _blockCooldown - dt);

            if (frozen)
            {
                Speed = 0f;
                ImpulseVelocity = Vector3.zero;
                return;
            }

            float boostMultiplier = _speedBoostTimer > 0f ? _speedBoostMultiplier : 1f;
            if (_speedBoostTimer > 0f) _speedBoostTimer = Mathf.Max(0f, _speedBoostTimer - dt);

            float maxSpeed = BaseMaxSpeed * boostMultiplier;

            if (input.DirectMove)
            {
                TickDirect(dt, input, maxSpeed, boostMultiplier);
            }
            else
            {
                TickSteer(dt, input, maxSpeed, boostMultiplier);
            }

            if (input.BlockPressed) _game.TryBlock(this);

            Vector3 velocity = Forward * Speed + ImpulseVelocity;
            MoveToRawPosition(transform.position + velocity * dt);
            ImpulseVelocity *= Mathf.Exp(-DerbyConstants.ImpulseDecay * dt);
            if (ImpulseVelocity.sqrMagnitude < 0.0004f) ImpulseVelocity = Vector3.zero;

            transform.rotation = Quaternion.Euler(0f, _headingDeg, 0f);
        }

        /// <summary>Player control: face and move along the camera-relative world direction.</summary>
        private void TickDirect(float dt, SkaterInput input, float maxSpeed, float boostMultiplier)
        {
            Vector3 direction = input.MoveDirection;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.0001f)
            {
                direction.Normalize();
                _headingDeg = DerbyTrack.HeadingDegrees(direction);
                Speed = Mathf.MoveTowards(Speed, maxSpeed, DerbyConstants.Acceleration * dt);
            }
            else
            {
                Speed = Mathf.MoveTowards(Speed, 0f, DerbyConstants.CoastDeceleration * dt);
            }

            // Ease back down after a boost ends.
            if (Speed > maxSpeed)
            {
                Speed = Mathf.MoveTowards(Speed, maxSpeed, DerbyConstants.BrakeDeceleration * 0.55f * dt);
            }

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

        /// <summary>AI control: throttle along the facing direction and steer the heading.</summary>
        private void TickSteer(float dt, SkaterInput input, float maxSpeed, float boostMultiplier)
        {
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

            // Screen-aligned markers and the sprite-billboard quad always face the camera.
            if (_markerRoot != null)
            {
                _markerRoot.rotation = _billboardCamera.transform.rotation;
            }
            if (_spriteBillboard != null && _spriteBillboard.gameObject.activeSelf)
            {
                _spriteBillboard.rotation = _billboardCamera.transform.rotation;
            }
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

            float limit = DerbyConstants.TrackHalfWidth - DerbyConstants.TrackEdgeMargin;
            float clampedLateral = Mathf.Clamp(projectedLateral, -limit, limit);
            float ds = DerbyTrack.WrapDelta(wrappedS - _trackS, _track.Length);

            _unwrappedS += ds;
            _trackS = wrappedS;
            _lateral = clampedLateral;

            Vector3 clamped = _track.PositionAt(_trackS, _lateral);
            transform.position = new Vector3(clamped.x, DerbyConstants.GroundY, clamped.z);
        }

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

        public void ScaleSpeed(float factor)
        {
            Speed *= factor;
        }
    }
}
