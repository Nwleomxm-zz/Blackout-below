using System;
using System.Collections.Generic;

// Pure (non-Unity) pixel-art generator for the themed wall tiles and
// wall-mounted decor used by MapGrayboxBuilder / WallArtBuilder.
//
// Raster index 0 is the bottom-left pixel; x grows right, y grows up (matching
// Unity Texture2D.SetPixels32). Wall tiles are drawn in a canonical orientation
// with the floor-facing edge along the bottom, then rotated per N/E/W role so
// trim, hazard bands, shadow and grime always face the adjacent floor.
public static partial class WallArtCatalog
{
    public const int Size = 32;

    public static readonly string[] Themes =
    {
        "Corridor_Hub",
        "Office_Control",
        "Locker_Decon",
        "Lab_Medical",
        "Industrial_Generator"
    };

    // Role strings list which orthogonal neighbours are floor, in N,E,S,W order.
    public static readonly string[] Roles =
    {
        "S", "N", "E", "W",
        "NE", "ES", "SW", "NW",
        "NS", "EW", "FILLER"
    };

    public static readonly string[] DecorKinds =
    {
        "lamp_cage",
        "vent_louver",
        "pipe_h",
        "pipe_v",
        "valve",
        "sign_radiation",
        "sign_biohazard",
        "sign_medical",
        "sign_warning",
        "sign_alert",
        "sign_notice",
        "panel_gauges",
        "panel_crt",
        "panel_breaker",
        "panel_radio",
        "noticeboard",
        "cabinet_medical",
        "clock",
        "speaker"
    };

    public static int VariantCount(string role)
    {
        switch (role)
        {
            case "S": return 4;
            case "N": return 3;
            case "E": return 3;
            case "W": return 3;
            case "NS": return 2;
            case "EW": return 2;
            default: return 1;
        }
    }

    public static byte[] RenderTile(string theme, string role, int variant)
    {
        Palette p = PaletteFor(theme);
        int seed = 1000 + ThemeIndex(theme) * 137 + RoleSeed(role) * 31 + variant * 7;
        Raster r = new Raster(Size, Size, p.Body);

        switch (role)
        {
            case "S":
                RenderStraight(r, p, theme, variant, seed);
                break;
            case "N":
                RenderStraight(r, p, theme, variant, seed);
                r = r.Rotate180();
                break;
            case "E":
                RenderStraight(r, p, theme, variant, seed);
                r = r.RotateCCW();
                break;
            case "W":
                RenderStraight(r, p, theme, variant, seed);
                r = r.RotateCW();
                break;
            case "NE":
            case "ES":
            case "SW":
            case "NW":
                RenderCorner(r, p, theme, role, seed);
                break;
            case "NS":
                RenderDivider(r, p, theme, variant, seed);
                break;
            case "EW":
                RenderDivider(r, p, theme, variant, seed);
                r = r.RotateCW();
                break;
            case "FILLER":
                RenderFiller(r, p, theme, seed);
                break;
            default:
                RenderStraight(r, p, theme, 0, seed);
                break;
        }

        return r.ToRgba();
    }

    public static byte[] RenderDecor(string kind)
    {
        return RenderDecorRaster(kind).ToRgba();
    }

    private static int ThemeIndex(string theme)
    {
        for (int i = 0; i < Themes.Length; i++)
            if (Themes[i] == theme) return i;
        return 0;
    }

    private static int RoleSeed(string role)
    {
        int h = 7;
        for (int i = 0; i < role.Length; i++) h = h * 31 + role[i];
        return h & 1023;
    }

    // ------------------------------------------------------------------
    // Colour helpers
    // ------------------------------------------------------------------

    private struct Col
    {
        public byte R, G, B, A;

        public Col(int r, int g, int b, int a = 255)
        {
            R = (byte)Clamp(r);
            G = (byte)Clamp(g);
            B = (byte)Clamp(b);
            A = (byte)Clamp(a);
        }

        private static int Clamp(int v) { return v < 0 ? 0 : (v > 255 ? 255 : v); }
        private static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }

        public static Col Hex(string hex)
        {
            if (hex.StartsWith("#")) hex = hex.Substring(1);
            int r = Convert.ToInt32(hex.Substring(0, 2), 16);
            int g = Convert.ToInt32(hex.Substring(2, 2), 16);
            int b = Convert.ToInt32(hex.Substring(4, 2), 16);
            int a = hex.Length >= 8 ? Convert.ToInt32(hex.Substring(6, 2), 16) : 255;
            return new Col(r, g, b, a);
        }

        public static Col Mix(Col a, Col b, float t)
        {
            t = Clamp01(t);
            return new Col(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t),
                (int)Math.Round(a.A + (b.A - a.A) * t));
        }

        public static Col Fade(Col c, float alpha)
        {
            return new Col(c.R, c.G, c.B, (int)Math.Round(c.A * Clamp01(alpha)));
        }

        public Col Scale(float f)
        {
            return new Col((int)Math.Round(R * f), (int)Math.Round(G * f), (int)Math.Round(B * f), A);
        }
    }

    private sealed class Raster
    {
        public readonly int W, H;
        public readonly Col[] P;

        public Raster(int w, int h, Col fill = default(Col))
        {
            W = w;
            H = h;
            P = new Col[w * h];
            for (int i = 0; i < P.Length; i++) P[i] = fill;
        }

        public bool InBounds(int x, int y)
        {
            return x >= 0 && y >= 0 && x < W && y < H;
        }

        public Col Get(int x, int y)
        {
            return InBounds(x, y) ? P[y * W + x] : default(Col);
        }

        public void Set(int x, int y, Col c)
        {
            if (InBounds(x, y)) P[y * W + x] = c;
        }

        // Standard source-over alpha blend. Existing pixels may be transparent.
        public void Blend(int x, int y, Col src, float alpha)
        {
            if (!InBounds(x, y)) return;
            float sa = (src.A / 255f) * (alpha < 0f ? 0f : (alpha > 1f ? 1f : alpha));
            if (sa <= 0f) return;
            Col dst = P[y * W + x];
            float da = dst.A / 255f;
            float outA = sa + da * (1f - sa);
            if (outA <= 0.0001f)
            {
                P[y * W + x] = new Col(0, 0, 0, 0);
                return;
            }
            float inv = 1f / outA;
            int r = (int)Math.Round((src.R * sa + dst.R * da * (1f - sa)) * inv);
            int g = (int)Math.Round((src.G * sa + dst.G * da * (1f - sa)) * inv);
            int b = (int)Math.Round((src.B * sa + dst.B * da * (1f - sa)) * inv);
            int a = (int)Math.Round(outA * 255f);
            P[y * W + x] = new Col(r, g, b, a);
        }

        public void Fill(int x, int y, int w, int h, Col c)
        {
            for (int py = y; py < y + h; py++)
            for (int px = x; px < x + w; px++)
                Set(px, py, c);
        }

        public void FillBlend(int x, int y, int w, int h, Col c, float alpha)
        {
            for (int py = y; py < y + h; py++)
            for (int px = x; px < x + w; px++)
                Blend(px, py, c, alpha);
        }

        public void HLine(int x, int y, int w, Col c)
        {
            for (int px = x; px < x + w; px++) Set(px, y, c);
        }

        public void VLine(int x, int y, int h, Col c)
        {
            for (int py = y; py < y + h; py++) Set(x, py, c);
        }

        public void HLineBlend(int x, int y, int w, Col c, float alpha)
        {
            for (int px = x; px < x + w; px++) Blend(px, y, c, alpha);
        }

        public void VLineBlend(int x, int y, int h, Col c, float alpha)
        {
            for (int py = y; py < y + h; py++) Blend(x, py, c, alpha);
        }

        public void Outline(int x, int y, int w, int h, Col c)
        {
            HLine(x, y, w, c);
            HLine(x, y + h - 1, w, c);
            VLine(x, y, h, c);
            VLine(x + w - 1, y, h, c);
        }

        public void Disc(float cx, float cy, float radius, Col c)
        {
            int x0 = (int)Math.Floor(cx - radius - 1f);
            int x1 = (int)Math.Ceiling(cx + radius + 1f);
            int y0 = (int)Math.Floor(cy - radius - 1f);
            int y1 = (int)Math.Ceiling(cy + radius + 1f);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - cx;
                float dy = y + 0.5f - cy;
                if (dx * dx + dy * dy <= radius * radius) Set(x, y, c);
            }
        }

        public void DiscBlend(float cx, float cy, float radius, Col c, float alpha)
        {
            int x0 = (int)Math.Floor(cx - radius - 1f);
            int x1 = (int)Math.Ceiling(cx + radius + 1f);
            int y0 = (int)Math.Floor(cy - radius - 1f);
            int y1 = (int)Math.Ceiling(cy + radius + 1f);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - cx;
                float dy = y + 0.5f - cy;
                if (dx * dx + dy * dy <= radius * radius) Blend(x, y, c, alpha);
            }
        }

        public void Ring(float cx, float cy, float radius, float thickness, Col c)
        {
            int x0 = (int)Math.Floor(cx - radius - 2f);
            int x1 = (int)Math.Ceiling(cx + radius + 2f);
            int y0 = (int)Math.Floor(cy - radius - 2f);
            int y1 = (int)Math.Ceiling(cy + radius + 2f);
            float inner = radius - thickness;
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - cx;
                float dy = y + 0.5f - cy;
                float d2 = dx * dx + dy * dy;
                if (d2 <= radius * radius && d2 >= inner * inner) Set(x, y, c);
            }
        }

        public void Line(float x0, float y0, float x1, float y1, Col c, int thickness = 1)
        {
            float dx = x1 - x0;
            float dy = y1 - y0;
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dy))));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float x = x0 + dx * t;
                float y = y0 + dy * t;
                if (thickness <= 1) Set((int)Math.Floor(x), (int)Math.Floor(y), c);
                else
                {
                    int half = thickness / 2;
                    int ix = (int)Math.Floor(x);
                    int iy = (int)Math.Floor(y);
                    for (int ty = -half; ty <= half; ty++)
                    for (int tx = -half; tx <= half; tx++)
                        if (Math.Abs(tx) + Math.Abs(ty) <= half + (thickness % 2)) Set(ix + tx, iy + ty, c);
                }
            }
        }

        public Raster RotateCW()
        {
            Raster o = new Raster(H, W);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                o.Set(y, H - 1 - x, Get(x, y));
            return o;
        }

        public Raster RotateCCW()
        {
            Raster o = new Raster(H, W);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                o.Set(W - 1 - y, x, Get(x, y));
            return o;
        }

        public Raster Rotate180()
        {
            Raster o = new Raster(W, H);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                o.Set(W - 1 - x, H - 1 - y, Get(x, y));
            return o;
        }

        public byte[] ToRgba()
        {
            byte[] data = new byte[W * H * 4];
            for (int i = 0; i < P.Length; i++)
            {
                data[i * 4 + 0] = P[i].R;
                data[i * 4 + 1] = P[i].G;
                data[i * 4 + 2] = P[i].B;
                data[i * 4 + 3] = P[i].A;
            }
            return data;
        }
    }

    private static int Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1274126177;
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) & 0x7fffffff;
        }
    }

    private static float Frac(int x, int y, int seed)
    {
        return (Hash(x, y, seed) % 10000) / 10000f;
    }

    // ------------------------------------------------------------------
    // Theme palettes
    // ------------------------------------------------------------------

    private sealed class Palette
    {
        public string Theme;
        public int SurfaceStyle; // 0 concrete blocks, 1 riveted plates, 2 sterile tiles
        public Col Body, BodyDark, BodyLight;
        public Col Seam, SeamLight;
        public Col Trim, TrimLight, TrimDark, EdgeDark;
        public Col Hazard, HazardLight, HazardDark;
        public Col Metal, MetalLight, MetalDark;
        public Col Pipe, PipeLight, PipeDark;
        public Col Rust, RustDark, RustLight;
        public Col Green, GreenBright, Red, RedDark, Amber, AmberBright;
        public Col Paper, PaperDark, PaperInk, Dark, Glass;
    }

    private static Palette PaletteFor(string theme)
    {
        switch (theme)
        {
            case "Office_Control":
                return new Palette
                {
                    Theme = theme, SurfaceStyle = 0,
                    Body = Col.Hex("#2b2a27"), BodyDark = Col.Hex("#201f1d"), BodyLight = Col.Hex("#363430"),
                    Seam = Col.Hex("#131211"), SeamLight = Col.Hex("#47443e"),
                    Trim = Col.Hex("#1d1b19"), TrimLight = Col.Hex("#514d46"), TrimDark = Col.Hex("#0d0c0b"), EdgeDark = Col.Hex("#050607"),
                    Hazard = Col.Hex("#bb8f2f"), HazardLight = Col.Hex("#dcb651"), HazardDark = Col.Hex("#1b1810"),
                    Metal = Col.Hex("#5f5c55"), MetalLight = Col.Hex("#938e82"), MetalDark = Col.Hex("#2e2c28"),
                    Pipe = Col.Hex("#6b665e"), PipeLight = Col.Hex("#9d978a"), PipeDark = Col.Hex("#35322d"),
                    Rust = Col.Hex("#7c4625"), RustDark = Col.Hex("#512b17"), RustLight = Col.Hex("#a25d30"),
                    Green = Col.Hex("#4fbf6b"), GreenBright = Col.Hex("#86f0a3"), Red = Col.Hex("#d04b3e"), RedDark = Col.Hex("#7a241e"),
                    Amber = Col.Hex("#e7a94b"), AmberBright = Col.Hex("#ffdf96"),
                    Paper = Col.Hex("#c7bfa8"), PaperDark = Col.Hex("#8d866f"), PaperInk = Col.Hex("#4b463c"),
                    Dark = Col.Hex("#080a0c"), Glass = Col.Hex("#0f1717")
                };

            case "Lab_Medical":
                return new Palette
                {
                    Theme = theme, SurfaceStyle = 2,
                    Body = Col.Hex("#222e32"), BodyDark = Col.Hex("#1a2428"), BodyLight = Col.Hex("#2c3c42"),
                    Seam = Col.Hex("#0f181b"), SeamLight = Col.Hex("#4b636b"),
                    Trim = Col.Hex("#182226"), TrimLight = Col.Hex("#536d76"), TrimDark = Col.Hex("#0a1012"), EdgeDark = Col.Hex("#050809"),
                    Hazard = Col.Hex("#b5973c"), HazardLight = Col.Hex("#d7ba5c"), HazardDark = Col.Hex("#17160f"),
                    Metal = Col.Hex("#54676e"), MetalLight = Col.Hex("#86a1a9"), MetalDark = Col.Hex("#2a3a40"),
                    Pipe = Col.Hex("#57727a"), PipeLight = Col.Hex("#8ab0b8"), PipeDark = Col.Hex("#2c4248"),
                    Rust = Col.Hex("#6e4832"), RustDark = Col.Hex("#452a1c"), RustLight = Col.Hex("#976346"),
                    Green = Col.Hex("#4bc88c"), GreenBright = Col.Hex("#8af0bf"), Red = Col.Hex("#c04a40"), RedDark = Col.Hex("#6f2620"),
                    Amber = Col.Hex("#e8b76b"), AmberBright = Col.Hex("#ffe3ae"),
                    Paper = Col.Hex("#c9d2cf"), PaperDark = Col.Hex("#8e9a98"), PaperInk = Col.Hex("#44504f"),
                    Dark = Col.Hex("#070b0d"), Glass = Col.Hex("#0d1719")
                };

            case "Industrial_Generator":
                return new Palette
                {
                    Theme = theme, SurfaceStyle = 1,
                    Body = Col.Hex("#26231f"), BodyDark = Col.Hex("#1b1916"), BodyLight = Col.Hex("#312d28"),
                    Seam = Col.Hex("#0f0e0d"), SeamLight = Col.Hex("#413c35"),
                    Trim = Col.Hex("#181613"), TrimLight = Col.Hex("#484137"), TrimDark = Col.Hex("#0a0908"), EdgeDark = Col.Hex("#040405"),
                    Hazard = Col.Hex("#c6962d"), HazardLight = Col.Hex("#e5ba4f"), HazardDark = Col.Hex("#1a160f"),
                    Metal = Col.Hex("#60594f"), MetalLight = Col.Hex("#938a7b"), MetalDark = Col.Hex("#2c2823"),
                    Pipe = Col.Hex("#6b5d4e"), PipeLight = Col.Hex("#9d8d78"), PipeDark = Col.Hex("#332c25"),
                    Rust = Col.Hex("#8a4b24"), RustDark = Col.Hex("#562b15"), RustLight = Col.Hex("#b16734"),
                    Green = Col.Hex("#4fbd5c"), GreenBright = Col.Hex("#87ee8f"), Red = Col.Hex("#cc4a34"), RedDark = Col.Hex("#792518"),
                    Amber = Col.Hex("#e6a646"), AmberBright = Col.Hex("#ffdc92"),
                    Paper = Col.Hex("#c4b89d"), PaperDark = Col.Hex("#8c816c"), PaperInk = Col.Hex("#484033"),
                    Dark = Col.Hex("#070707"), Glass = Col.Hex("#12100d")
                };

            case "Locker_Decon":
                return new Palette
                {
                    Theme = theme, SurfaceStyle = 0,
                    Body = Col.Hex("#252d34"), BodyDark = Col.Hex("#1b2228"), BodyLight = Col.Hex("#303b44"),
                    Seam = Col.Hex("#10161b"), SeamLight = Col.Hex("#485762"),
                    Trim = Col.Hex("#1a2026"), TrimLight = Col.Hex("#50616d"), TrimDark = Col.Hex("#0b0f12"), EdgeDark = Col.Hex("#050708"),
                    Hazard = Col.Hex("#c29a33"), HazardLight = Col.Hex("#e0ba55"), HazardDark = Col.Hex("#1a1710"),
                    Metal = Col.Hex("#5b6a77"), MetalLight = Col.Hex("#8d9ea9"), MetalDark = Col.Hex("#2b343d"),
                    Pipe = Col.Hex("#62707a"), PipeLight = Col.Hex("#95a5ae"), PipeDark = Col.Hex("#303b43"),
                    Rust = Col.Hex("#7d4a2a"), RustDark = Col.Hex("#4f2c18"), RustLight = Col.Hex("#a4653c"),
                    Green = Col.Hex("#4fc46c"), GreenBright = Col.Hex("#87efa2"), Red = Col.Hex("#c94a3d"), RedDark = Col.Hex("#76261e"),
                    Amber = Col.Hex("#e9b25c"), AmberBright = Col.Hex("#ffdd9c"),
                    Paper = Col.Hex("#c7c4b7"), PaperDark = Col.Hex("#8e8a7c"), PaperInk = Col.Hex("#4a463b"),
                    Dark = Col.Hex("#07090b"), Glass = Col.Hex("#0d1418")
                };

            default: // Corridor_Hub
                return new Palette
                {
                    Theme = "Corridor_Hub", SurfaceStyle = 1,
                    Body = Col.Hex("#27313a"), BodyDark = Col.Hex("#1d252d"), BodyLight = Col.Hex("#323e49"),
                    Seam = Col.Hex("#11171d"), SeamLight = Col.Hex("#3d4b58"),
                    Trim = Col.Hex("#1c2229"), TrimLight = Col.Hex("#4b5966"), TrimDark = Col.Hex("#0c1015"), EdgeDark = Col.Hex("#040609"),
                    Hazard = Col.Hex("#c49731"), HazardLight = Col.Hex("#e4ba51"), HazardDark = Col.Hex("#1b1811"),
                    Metal = Col.Hex("#5d6c7a"), MetalLight = Col.Hex("#8f9eab"), MetalDark = Col.Hex("#2c3741"),
                    Pipe = Col.Hex("#5f6f7c"), PipeLight = Col.Hex("#93a2ae"), PipeDark = Col.Hex("#2e3944"),
                    Rust = Col.Hex("#7b4727"), RustDark = Col.Hex("#4f2c18"), RustLight = Col.Hex("#a46038"),
                    Green = Col.Hex("#4fc86b"), GreenBright = Col.Hex("#8bf1a3"), Red = Col.Hex("#d04b3e"), RedDark = Col.Hex("#76251d"),
                    Amber = Col.Hex("#ecae54"), AmberBright = Col.Hex("#ffe098"),
                    Paper = Col.Hex("#c8c1ad"), PaperDark = Col.Hex("#8c8777"), PaperInk = Col.Hex("#49453b"),
                    Dark = Col.Hex("#070a0d"), Glass = Col.Hex("#0d1418")
                };
        }
    }
}
