using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BulletSpark
{
    // Compact editable shape lists are combined ONCE, not rendered as hundreds of objects.
    // Only the blocking architecture gets colliders. Shared model meshes power every enemy.
    internal sealed class Forms
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();
        Color32 paint;
        Vector3 at;
        Quaternion rotation;

        public static Mesh Read(TextAsset asset, GameObject collision = null)
        {
            var batch = new Forms();
            foreach (string line in asset.text.Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("//")) continue;
                string[] t = line.Split(new[] { ' ', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                if (t.Length != 12) throw new FormatException(asset.name + ": " + line);
                Vector3 size = Triple(t, 5);
                batch.at = Triple(t, 2);
                batch.rotation = Quaternion.Euler(Triple(t, 8));
                batch.paint = Paint(t[1]);
                switch (t[0])
                {
                    case "box": batch.Box(size); break;
                    case "disc": batch.Disc(size); break;
                    case "orb": batch.Orb(size); break;
                    case "ring": batch.Ring(size); break;
                    default: throw new FormatException("Unknown shape " + t[0]);
                }
                if (collision && t[11] == "1")
                {
                    var block = collision.AddComponent<BoxCollider>();
                    block.center = batch.at;
                    block.size = size;
                }
            }
            return batch.Finish(asset.name);
        }

        public static Mesh Effect(string color, bool sphere)
        {
            var model = new Forms { rotation = Quaternion.identity, paint = Paint(color) };
            if (sphere) model.Orb(Vector3.one); else model.Box(Vector3.one);
            return model.Finish(color);
        }

        static Vector3 Triple(string[] t, int i)
        {
            var culture = CultureInfo.InvariantCulture;
            return new Vector3(float.Parse(t[i], culture), float.Parse(t[i+1], culture), float.Parse(t[i+2], culture));
        }

        static Color32 Paint(string token)
        {
            int rgb = Convert.ToInt32(token.TrimStart('+'), 16);
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(token[0] == '+' ? 255 : 0));
        }

        Mesh Finish(string label)
        {
            var mesh = new Mesh { name = label };
            if (vertices.Count >= 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Quad normal is inferred, then winding corrected using a known outside vector.
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outside)
        {
            Vector3 n = Vector3.Cross(b-a, c-a);
            if (n.sqrMagnitude < 1e-14f) n = Vector3.Cross(c-a, d-a);
            if (Vector3.Dot(n, outside) < 0)
            {
                var old = b; b = d; d = old; n = -n;
            }
            int i = vertices.Count;
            n = rotation * n.normalized;
            vertices.Add(at + rotation * a);
            vertices.Add(at + rotation * b);
            vertices.Add(at + rotation * c);
            vertices.Add(at + rotation * d);
            for (int j = 0; j < 4; ++j) { colors.Add(paint); normals.Add(n); }
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i); indices.Add(i+2); indices.Add(i+3);
        }

        void Box(Vector3 size)
        {
            Vector3 x = Vector3.right * size.x * .5f;
            Vector3 y = Vector3.up * size.y * .5f;
            Vector3 z = Vector3.forward * size.z * .5f;
            for (int s = -1; s <= 1; s += 2)
            {
                Side(x*s, y, z);
                Side(y*s, z, x);
                Side(z*s, x, y);
            }
        }

        void Side(Vector3 center, Vector3 u, Vector3 v) =>
            Face(center-u-v, center+u-v, center+u+v, center-u+v, center);

        static Vector3 Radial(int i, int count)
        {
            float a = 2f * Mathf.PI * i / count;
            return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        }

        void Disc(Vector3 size)
        {
            Vector3 cap = Vector3.up * size.y * .5f;
            for (int i=0; i<20; ++i)
            {
                Vector3 a = Vector3.Scale(size, Radial(i, 20)) * .5f;
                Vector3 b = Vector3.Scale(size, Radial(i+1, 20)) * .5f;
                Face(a-cap, b-cap, b+cap, a+cap, a+b);
                Face(cap, a+cap, b+cap, cap, cap);
                Face(-cap, a-cap, b-cap, -cap, -cap);
            }
        }

        void Orb(Vector3 size)
        {
            Vector3 Point(int i, int j)
            {
                float phi = Mathf.PI * (j/8f - .5f);
                return Vector3.Scale(size, Radial(i, 12)*Mathf.Cos(phi) + Vector3.up*Mathf.Sin(phi)) * .5f;
            }
            for (int i=0; i<12; ++i)
            for (int j=0; j<8; ++j)
            {
                Vector3 a = Point(i,j), b = Point(i+1,j+1);
                Face(a, Point(i+1,j), b, Point(i,j+1), a+b);
            }
        }

        void Ring(Vector3 size)
        {
            Vector3 Center(int i)
            {
                Vector3 radius = Radial(i, 32);
                return new Vector3(radius.x*(size.x-size.z), radius.z*(size.y-size.z), 0) * .5f;
            }
            Vector3 Point(int i, int j)
            {
                var n = Radial(j, 6);
                var c = Center(i);
                return c + (c.normalized*n.x + Vector3.forward*n.z)*size.z*.5f;
            }
            for (int i=0; i<32; ++i)
            for (int j=0; j<6; ++j)
            {
                Vector3 a = Point(i,j), b = Point(i+1,j+1);
                Face(a, Point(i+1,j), b, Point(i,j+1), a+b-Center(i)-Center(i+1));
            }
        }
    }
}
