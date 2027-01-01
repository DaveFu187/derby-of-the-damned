using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>
    /// The referee. Skates in the officials lane outside the boundary, follows the pack,
    /// and watches a flat vision cone on the ground: 30 degrees wide and 30 ft ahead.
    /// </summary>
    public sealed class Referee : MonoBehaviour
    {
        private DerbyTrack _track;
        private float _s;
        private Vector3 _flatForward = Vector3.forward;

        public Vector3 Position
        {
            get
            {
                Vector3 p = transform.position;
                p.y = 0f;
                return p;
            }
        }

        public Vector3 Forward { get { return _flatForward; } }
        public float TrackS { get { return _s; } }

        public void Initialize(DerbyTrack track)
        {
            _track = track;
            BuildVisuals();
            _s = 0f;
            UpdatePose(0f);
        }

        /// <summary>Follow the pack around the oval. Always inside the officials lane.</summary>
        public void Tick(float dt, float packCenterS)
        {
            if (_track == null) return;
            float ds = DerbyTrack.WrapDelta(packCenterS - _s, _track.Length);
            float step = Mathf.Clamp(ds, -DerbyConstants.RefSpeed * dt, DerbyConstants.RefSpeed * dt);
            _s += step;
            UpdatePose(packCenterS);
        }

        private void UpdatePose(float packCenterS)
        {
            Vector3 pos = _track.PositionAt(_s, DerbyConstants.RefLateral);
            transform.position = new Vector3(pos.x, DerbyConstants.GroundY, pos.z);

            // Look ahead and inward at the track, where the pack skates through.
            Vector3 look = _track.PositionAt(packCenterS + DerbyConstants.RefLookAheadS, 0f);
            Vector3 forward = look - pos;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = _track.TangentAt(_s);
            }
            forward.Normalize();
            _flatForward = forward;
            transform.rotation = Quaternion.Euler(0f, DerbyTrack.HeadingDegrees(forward), 0f);
        }

        private void BuildVisuals()
        {
            Material shirt = DerbyVisuals.CreateMaterial("RefShirt", new Color(0.94f, 0.94f, 0.97f), false);
            Material stripe = DerbyVisuals.CreateMaterial("RefStripe", new Color(0.07f, 0.07f, 0.09f), false);
            Material skin = DerbyVisuals.CreateMaterial("RefSkin", new Color(0.86f, 0.68f, 0.55f), false);

            // Legs.
            DerbyVisuals.CreatePrimitive(
                PrimitiveType.Cylinder, "RefLegs", transform,
                new Vector3(0f, 0.7f, 0f), new Vector3(0.85f, 0.7f, 0.85f), stripe);

            // Striped shirt: white capsule body with dark bands.
            DerbyVisuals.CreatePrimitive(
                PrimitiveType.Capsule, "RefBody", transform,
                new Vector3(0f, 1.7f, 0f), new Vector3(1.45f, 1.15f, 1.45f), shirt);
            for (int i = 0; i < 3; i++)
            {
                DerbyVisuals.CreatePrimitive(
                    PrimitiveType.Cylinder, "RefBand" + i, transform,
                    new Vector3(0f, 1.3f + i * 0.42f, 0f), new Vector3(1.56f, 0.1f, 1.56f), stripe);
            }

            // Head.
            DerbyVisuals.CreatePrimitive(
                PrimitiveType.Sphere, "RefHead", transform,
                new Vector3(0f, 3.0f, 0f), new Vector3(0.8f, 0.8f, 0.8f), skin);

            // Vision cone on the ground, pointing along local +Z.
            GameObject cone = new GameObject("RefVisionCone");
            cone.transform.SetParent(transform, false);
            cone.transform.localPosition = Vector3.zero;
            cone.transform.localRotation = Quaternion.identity;
            MeshFilter filter = cone.AddComponent<MeshFilter>();
            filter.sharedMesh = BuildConeMesh();
            MeshRenderer renderer = cone.AddComponent<MeshRenderer>();
            Material coneMaterial = DerbyVisuals.CreateSpriteMaterial("RefCone", new Color(1f, 0.88f, 0.25f, 0.24f));
            renderer.sharedMaterial = coneMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            cone.transform.localScale = Vector3.one;
        }

        private static Mesh BuildConeMesh()
        {
            const int segments = 14;
            float half = DerbyConstants.RefHalfAngleDegrees * Mathf.Deg2Rad;
            float range = DerbyConstants.RefVisionRange;
            float y = 0.07f;

            Vector3[] vertices = new Vector3[segments + 2];
            vertices[0] = new Vector3(0f, y, 0f);
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(-half, half, (float)i / segments);
                vertices[i + 1] = new Vector3(Mathf.Sin(angle) * range, y, Mathf.Cos(angle) * range);
            }

            int[] triangles = new int[segments * 3];
            for (int i = 0; i < segments; i++)
            {
                int t = i * 3;
                triangles[t] = 0;
                triangles[t + 1] = i + 2;
                triangles[t + 2] = i + 1;
            }

            Mesh mesh = new Mesh();
            mesh.name = "RefVisionCone";
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
