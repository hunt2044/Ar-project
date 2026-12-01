using System;
using UnityEngine;

namespace ARGlobe
{
    // Kept for compatibility. GlobeView.LatLonToLocal below uses the actual mesh UVs.
    public static class GeoUtils
    {
        public static Vector3 LatLonToPosition(float latDeg, float lonDeg,
            float radius, float lonOffsetDeg = 0f)
        {
            float lat = latDeg * Mathf.Deg2Rad;
            float lon = (lonDeg + lonOffsetDeg) * Mathf.Deg2Rad;
            return new Vector3(
                radius * Mathf.Cos(lat) * Mathf.Sin(lon),
                radius * Mathf.Sin(lat),
                -radius * Mathf.Cos(lat) * Mathf.Cos(lon));
        }
    }

    public class GlobeView : MonoBehaviour
    {
        public Renderer globe;
        [Tooltip("Sphere radius in mesh-local coordinates. Unity Sphere = 0.5")]
        public float radius = 0.5f;
        [Tooltip("Extra longitude adjustment. Keep 0 when using an unshifted equirectangular map.")]
        public float lonOffsetDeg = 0f;

        static readonly int PaletteId = Shader.PropertyToID("_Palette");
        static readonly int HighlightId = Shader.PropertyToID("_Highlight");
        static readonly int ParallelsId = Shader.PropertyToID("_ParallelsOn");

        Texture2D _palette;
        readonly Color32[] _colors = new Color32[256];
        Material _mat;

        Mesh _cachedMesh;
        Vector3[] _vertices;
        Vector2[] _uvs;
        int[] _triangles;

        void Awake()
        {
            if (globe == null) globe = GetComponent<Renderer>();
            if (globe == null)
                throw new InvalidOperationException("GlobeView: assign the Sphere Renderer.");

            _mat = globe.material;
            _palette = new Texture2D(256, 1, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _mat.SetTexture(PaletteId, _palette);
            ClearPalette();
            Apply();
            SetHighlight(-1);
        }

        public void ClearPalette()
        {
            for (int i = 0; i < _colors.Length; i++)
                _colors[i] = new Color32(0, 0, 0, 0);
        }

        public void SetCountry(int id, Color color)
        {
            if (id <= 0 || id >= _colors.Length) return;
            color.a = 1f;
            _colors[id] = color;
        }

        public void Apply()
        {
            _palette.SetPixels32(_colors);
            _palette.Apply(false);
        }

        public void SetHighlight(int countryId)
        {
            _mat.SetFloat(HighlightId, countryId);
        }

        public void ShowParallels(bool on)
        {
            _mat.SetFloat(ParallelsId, on ? 1f : 0f);
        }
        /// <summary>Dat 5 vi do vĩ tuyến dac biet (tu regions.json) len shader.</summary>
        public void SetParallelLats(float[] lats)
        {
            if (_mat == null) return;
            for (int i = 0; i < 5; i++)
                _mat.SetFloat("_Parallel" + i, i < lats.Length ? lats[i] : 0f);
        }

        void CacheMesh()
        {
            if (globe == null) globe = GetComponent<Renderer>();
            if (globe == null)
                throw new InvalidOperationException("GlobeView: missing Renderer.");

            MeshFilter mf = globe.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null)
                throw new InvalidOperationException("GlobeView: Renderer needs a MeshFilter and Sphere mesh.");

            Mesh mesh = mf.sharedMesh;
            if (_cachedMesh == mesh && _vertices != null) return;
            if (!mesh.isReadable)
                throw new InvalidOperationException("GlobeView: mesh is not readable. Enable mesh Read/Write in model import settings.");

            _vertices = mesh.vertices;
            _uvs = mesh.uv;
            _triangles = mesh.triangles;
            if (_uvs.Length != _vertices.Length || _triangles.Length == 0)
                throw new InvalidOperationException("GlobeView: mesh needs UV0 and triangles.");
            _cachedMesh = mesh;
        }

        // Returns coordinates LOCAL TO THE RENDERER'S MESH.
        // CitiesLayer already parents its dots to globe.transform, so the spaces match.
        // This assumes an origin-centered Sphere and the existing shader's direct UV sampling.
        public Vector3 LatLonToLocal(float lat, float lon)
        {
            CacheMesh();

            float u = Mathf.Repeat((lon + lonOffsetDeg + 180f) / 360f, 1f);
            float v = (Mathf.Clamp(lat, -89.999f, 89.999f) + 90f) / 180f;
            Vector2 p = new Vector2(u, v);
            const float eps = 0.00001f;

            for (int i = 0; i < _triangles.Length; i += 3)
            {
                int ia = _triangles[i];
                int ib = _triangles[i + 1];
                int ic = _triangles[i + 2];
                Vector2 a = _uvs[ia];
                Vector2 b = _uvs[ib];
                Vector2 c = _uvs[ic];

                if (p.x < Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - eps ||
                    p.x > Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + eps ||
                    p.y < Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - eps ||
                    p.y > Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + eps)
                    continue;

                Vector2 ab = b - a;
                Vector2 ac = c - a;
                Vector2 ap = p - a;
                float det = ab.x * ac.y - ab.y * ac.x;
                if (Mathf.Abs(det) < 1e-12f) continue;

                float wb = (ap.x * ac.y - ap.y * ac.x) / det;
                float wc = (ab.x * ap.y - ab.y * ap.x) / det;
                float wa = 1f - wb - wc;
                if (wa < -eps || wb < -eps || wc < -eps) continue;

                Vector3 local = wa * _vertices[ia]
                              + wb * _vertices[ib]
                              + wc * _vertices[ic];
                return local.normalized * radius;
            }

            throw new InvalidOperationException(
                "GlobeView: target UV not covered by mesh. Use a Sphere with full equirectangular UV0.");
        }

        void OnDestroy()
        {
            if (_palette != null) Destroy(_palette);
            if (_mat != null) Destroy(_mat);
        }
    }
}
