using System.Collections.Generic;
using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>Runtime graybox helpers: materials, primitives, meshes and lines.</summary>
    public static class DerbyVisuals
    {
        public static Material CreateMaterial(string name, Color color, bool unlit)
        {
            Shader shader = null;

            if (unlit)
            {
                shader = Shader.Find("Unlit/Color");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            else
            {
                shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Sprites/Default");
            }

            if (shader == null) shader = Shader.Find("Unlit/Color");

            Material material = new Material(shader);
            material.name = name;
            material.color = color;
            return material;
        }

        public static Material CreateSpriteMaterial(string name)
        {
            return CreateSpriteMaterial(name, Color.white);
        }

        /// <summary>Unlit sprite material for billboards and trails. Alpha from the texture.</summary>
        public static Material CreateSpriteMaterial(string name, Color color)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Transparent Cutout");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            Material material = new Material(shader);
            material.name = name;
            material.color = color;
            return material;
        }

        public static GameObject CreatePrimitive(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            bool removeCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;

            if (removeCollider)
            {
                Collider collider = go.GetComponent<Collider>();
                if (collider != null) Object.Destroy(collider);
            }

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && material != null) renderer.sharedMaterial = material;
            return go;
        }

        public static LineRenderer CreateLine(
            string name,
            Transform parent,
            Material material,
            float width,
            bool loop,
            int positionCount)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = loop;
            line.startWidth = width;
            line.endWidth = width;
            line.positionCount = positionCount;
            line.sharedMaterial = material;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        public static Mesh CreateTrackRingMesh(DerbyTrack track, float y, int segments)
        {
            return CreateTrackBandMesh(track, -DerbyConstants.TrackHalfWidth, DerbyConstants.TrackHalfWidth, y, segments, "TrackRing");
        }

        /// <summary>Flat band between two lateral offsets on the track, at height y.</summary>
        public static Mesh CreateTrackBandMesh(DerbyTrack track, float innerLateral, float outerLateral, float y, int segments, string name)
        {
            Vector3[] vertices = new Vector3[(segments + 1) * 2];
            int[] triangles = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float s = track.Length * i / segments;
                Vector3 inner = track.PositionAt(s, innerLateral);
                Vector3 outer = track.PositionAt(s, outerLateral);
                vertices[i * 2] = new Vector3(inner.x, y, inner.z);
                vertices[i * 2 + 1] = new Vector3(outer.x, y, outer.z);
            }

            for (int i = 0; i < segments; i++)
            {
                int t = i * 6;
                int a = i * 2;       // inner i
                int b = a + 2;       // inner i+1
                int c = a + 3;       // outer i+1
                int d = a + 1;       // outer i
                triangles[t] = a;
                triangles[t + 1] = b;
                triangles[t + 2] = c;
                triangles[t + 3] = a;
                triangles[t + 4] = c;
                triangles[t + 5] = d;
            }

            return FinishMesh(name, vertices, triangles);
        }

        /// <summary>Vertical outer wall (rink lip) from topY down to bottomY at a lateral offset. Faces outward.</summary>
        public static Mesh CreateTrackWallMesh(DerbyTrack track, float lateral, float topY, float bottomY, int segments, string name)
        {
            Vector3[] vertices = new Vector3[(segments + 1) * 2];
            int[] triangles = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float s = track.Length * i / segments;
                Vector3 p = track.PositionAt(s, lateral);
                vertices[i * 2] = new Vector3(p.x, topY, p.z);
                vertices[i * 2 + 1] = new Vector3(p.x, bottomY, p.z);
            }

            for (int i = 0; i < segments; i++)
            {
                int t = i * 6;
                int a = i * 2;       // top i
                int b = a + 2;       // top i+1
                int c = a + 3;       // bottom i+1
                int d = a + 1;       // bottom i
                triangles[t] = a;
                triangles[t + 1] = b;
                triangles[t + 2] = c;
                triangles[t + 3] = a;
                triangles[t + 4] = c;
                triangles[t + 5] = d;
            }

            return FinishMesh(name, vertices, triangles);
        }

        public static Mesh CreateInfieldMesh(DerbyTrack track, float y, int segments)
        {
            Vector3[] vertices = new Vector3[segments + 1];
            int[] triangles = new int[segments * 3];
            vertices[0] = new Vector3(0f, y, 0f);

            for (int i = 0; i < segments; i++)
            {
                float s = track.Length * i / segments;
                Vector3 edge = track.PositionAt(s, -DerbyConstants.TrackHalfWidth);
                vertices[i + 1] = new Vector3(edge.x, y, edge.z);
            }

            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int t = i * 3;
                triangles[t] = 0;
                triangles[t + 1] = next + 1;
                triangles[t + 2] = i + 1;
            }

            return FinishMesh("Infield", vertices, triangles);
        }

        private static Mesh FinishMesh(string name, Vector3[] vertices, int[] triangles)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Flat five-point star in the XY plane. Double sided for the camera-facing marker.</summary>
        public static Mesh CreateStarMesh()
        {
            const int points = 5;
            float outerRadius = 0.42f;
            float innerRadius = 0.19f;
            Vector3[] vertices = new Vector3[points * 2 + 1];
            vertices[0] = Vector3.zero;

            for (int i = 0; i < points * 2; i++)
            {
                float radius = (i % 2 == 0) ? outerRadius : innerRadius;
                float angle = Mathf.PI * 0.5f + i * Mathf.PI / points;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            }

            List<int> triangles = new List<int>();
            for (int i = 0; i < points * 2; i++)
            {
                int current = i + 1;
                int next = ((i + 1) % (points * 2)) + 1;

                // Front
                triangles.Add(0);
                triangles.Add(current);
                triangles.Add(next);

                // Back
                triangles.Add(0);
                triangles.Add(next);
                triangles.Add(current);
            }

            return FinishMesh("StarMarker", vertices, triangles.ToArray());
        }
    }
}
