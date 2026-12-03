using UnityEngine;

namespace ARGlobe
{
    /// <summary>
    /// Sprite ve bang code (khong can file anh, khong dinh Git LFS):
    /// - Round: hinh bo goc 9-slice (border 64 px). Ban kinh hien thi = 64 / Image.pixelsPerUnitMultiplier.
    /// - Frame: khung vien vuong 9-slice (ruot trong suot). Do day hien thi = 8 / Image.pixelsPerUnitMultiplier.
    /// - Icon trang 64x64: Chevron (mui ten xuong), Close (X), Check, Pin (ghim vi tri). To mau bang Image.color.
    /// </summary>
    public static class UISprites
    {
        const int RoundSize = 132;
        const float RoundRadius = 64f;
        const int IconSize = 64;
        const int FrameSize = 24;
        const int FrameBorder = 8;

        static Sprite _round, _frame, _chevron, _close, _check, _pin;

        public static Sprite Frame { get { if (_frame == null) _frame = MakeFrame(); return _frame; } }

        /// <summary>Dat Image thanh khung vien vuong voi do day (don vi canvas).</summary>
        public static void SetFrame(UnityEngine.UI.Image img, float thickness)
        {
            if (img == null) return;
            img.sprite = Frame;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.fillCenter = false;
            img.pixelsPerUnitMultiplier = FrameBorder / Mathf.Max(0.5f, thickness);
        }

        static Sprite MakeFrame()
        {
            var tex = NewTex(FrameSize, FrameSize);
            tex.filterMode = FilterMode.Point;
            var px = new Color32[FrameSize * FrameSize];
            for (int y = 0; y < FrameSize; y++)
                for (int x = 0; x < FrameSize; x++)
                {
                    bool edge = x < FrameBorder || y < FrameBorder || x >= FrameSize - FrameBorder || y >= FrameSize - FrameBorder;
                    px[y * FrameSize + x] = new Color32(255, 255, 255, (byte)(edge ? 255 : 0));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            float b = FrameBorder;
            return Sprite.Create(tex, new Rect(0, 0, FrameSize, FrameSize), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        public static Sprite Round { get { if (_round == null) _round = MakeRound(); return _round; } }
        public static Sprite Chevron { get { if (_chevron == null) _chevron = MakeIcon(IconChevron); return _chevron; } }
        public static Sprite Close { get { if (_close == null) _close = MakeIcon(IconClose); return _close; } }
        public static Sprite Check { get { if (_check == null) _check = MakeIcon(IconCheck); return _check; } }
        public static Sprite Pin { get { if (_pin == null) _pin = MakeIcon(IconPin); return _pin; } }

        /// <summary>Dat ban kinh bo goc (don vi canvas) cho Image dung sprite Round.</summary>
        public static void SetRadius(UnityEngine.UI.Image img, float radius)
        {
            if (img == null) return;
            img.sprite = Round;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.fillCenter = true;
            img.pixelsPerUnitMultiplier = RoundRadius / Mathf.Max(0.5f, radius);
        }

        //--------------------------------------------------------------------
        static Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.hideFlags = HideFlags.DontSave;
            return t;
        }

        static Sprite MakeRound()
        {
            var tex = NewTex(RoundSize, RoundSize);
            var px = new Color32[RoundSize * RoundSize];
            float half = RoundSize * 0.5f;
            for (int y = 0; y < RoundSize; y++)
                for (int x = 0; x < RoundSize; x++)
                {
                    float qx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - (half - RoundRadius), 0f);
                    float qy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - (half - RoundRadius), 0f);
                    float d = Mathf.Sqrt(qx * qx + qy * qy) - RoundRadius;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f);
                    px[y * RoundSize + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var b = RoundRadius;
            return Sprite.Create(tex, new Rect(0, 0, RoundSize, RoundSize), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        delegate float Shape(Vector2 p);   // tra ve khoang cach co dau (am = ben trong)

        static Sprite MakeIcon(Shape shape)
        {
            var tex = NewTex(IconSize, IconSize);
            var px = new Color32[IconSize * IconSize];
            for (int y = 0; y < IconSize; y++)
                for (int x = 0; x < IconSize; x++)
                {
                    float d = shape(new Vector2(x + 0.5f, y + 0.5f));
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f);
                    px[y * IconSize + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, IconSize, IconSize), new Vector2(0.5f, 0.5f), 100f);
        }

        static float Seg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
            return (p - (a + ab * t)).magnitude;
        }

        // toa do texture: goc (0,0) duoi trai, y huong len
        static float IconChevron(Vector2 p)
        {
            const float hw = 2.6f;
            return Mathf.Min(Seg(p, new Vector2(18, 40), new Vector2(32, 26)),
                             Seg(p, new Vector2(32, 26), new Vector2(46, 40))) - hw;
        }

        static float IconClose(Vector2 p)
        {
            const float hw = 2.6f;
            return Mathf.Min(Seg(p, new Vector2(20, 20), new Vector2(44, 44)),
                             Seg(p, new Vector2(20, 44), new Vector2(44, 20))) - hw;
        }

        static float IconCheck(Vector2 p)
        {
            const float hw = 3.6f;
            return Mathf.Min(Seg(p, new Vector2(15, 33), new Vector2(27, 21)),
                             Seg(p, new Vector2(27, 21), new Vector2(49, 44))) - hw;
        }

        static float IconPin(Vector2 p)
        {
            const float hw = 3.2f;
            Vector2 c = new Vector2(32, 39);
            float ring = Mathf.Abs((p - c).magnitude - 14f) - hw;
            float left = Seg(p, new Vector2(19.6f, 32.5f), new Vector2(32, 9)) - hw;
            float right = Seg(p, new Vector2(44.4f, 32.5f), new Vector2(32, 9)) - hw;
            float dot = (p - c).magnitude - 4.8f;
            return Mathf.Min(Mathf.Min(ring, dot), Mathf.Min(left, right));
        }
    }
}
