using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>Small timed dust puff for wall slams. Expands and fades, then destroys itself.</summary>
    public sealed class DustPuff : MonoBehaviour
    {
        private float _age;
        private const float Life = 0.38f;
        private float _startScale;
        private float _endScale;
        private Material _material;
        private Color _baseColor;

        public static void Spawn(Vector3 position, float size)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "DustPuff";
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);

            float scale = Mathf.Max(0.5f, size);
            go.transform.position = new Vector3(position.x, 0.22f, position.z);
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = new Vector3(scale, 0.06f, scale);

            Material material = DerbyVisuals.CreateSpriteMaterial("DustPuff", new Color(0.78f, 0.74f, 0.66f, 0.65f));
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = material;

            DustPuff puff = go.AddComponent<DustPuff>();
            puff._startScale = scale;
            puff._endScale = scale * 2.6f;
            puff._material = material;
            puff._baseColor = material.color;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / Life);
            float scale = Mathf.Lerp(_startScale, _endScale, t);
            transform.localScale = new Vector3(scale, 0.06f, scale);
            if (_material != null)
            {
                Color color = _baseColor;
                color.a = _baseColor.a * (1f - t);
                _material.color = color;
            }
            if (t >= 1f)
            {
                if (_material != null) Destroy(_material);
                Destroy(gameObject);
            }
        }
    }

    /// <summary>Small flat slime patch left by the ghoul. Fades and destroys itself.</summary>
    public sealed class SlimeBlob : MonoBehaviour
    {
        private float _age;
        private float _life = 1f;
        private Material _material;
        private Color _baseColor;

        public static void Spawn(Vector3 position, float radius, float seconds)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "SlimeBlob";
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
            go.transform.position = new Vector3(position.x, 0.06f, position.z);
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);

            Material material = DerbyVisuals.CreateSpriteMaterial("SlimeBlob", new Color(0.35f, 0.85f, 0.25f, 0.7f));
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = material;

            SlimeBlob blob = go.AddComponent<SlimeBlob>();
            blob._life = Mathf.Max(0.1f, seconds);
            blob._material = material;
            blob._baseColor = material.color;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _life);
            if (_material != null)
            {
                Color color = _baseColor;
                color.a = _baseColor.a * (1f - t * 0.7f);
                _material.color = color;
            }
            if (t >= 1f)
            {
                if (_material != null) Destroy(_material);
                Destroy(gameObject);
            }
        }
    }
}
