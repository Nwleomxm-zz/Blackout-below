using System;

public static partial class WallArtCatalog
{
    private enum Edge { Top, Bottom, Left, Right }

    // ------------------------------------------------------------------
    // Straight walls (canonical orientation: floor-facing edge at bottom)
    // ------------------------------------------------------------------

    private static void RenderStraight(Raster r, Palette p, string theme, int variant, int seed)
    {
        DrawBaseBody(r, p, seed, 1f);
        switch (variant)
        {
            case 1:
                DrawPipeFeature(r, p, seed);
                break;
            case 2:
                DrawVentFeature(r, p, seed);
                break;
            case 3:
                DrawThemeSign(r, p, theme, seed);
                break;
            default:
                DrawPanelFeature(r, p, seed);
                break;
        }

        DrawWeathering(r, p, seed, 1f);
        DrawFloorEdge(r, p, Edge.Bottom, StraightHazard(theme, variant));
    }

    private static bool StraightHazard(string theme, int variant)
    {
        switch (theme)
        {
            case "Corridor_Hub":
                return true;
            case "Industrial_Generator":
                return variant == 0 || variant == 2;
            case "Locker_Decon":
                return variant == 0 || variant == 2 || variant == 3;
            default: // Office_Control, Lab_Medical
                return variant == 0;
        }
    }

    private static void DrawBaseBody(Raster r, Palette p, int seed, float detail)
    {
        // Mottled wall mass: 2x2 tonal patches + sparse 1px pits/specks.
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            Col c = p.Body;
            int n = Hash(x / 2, y / 2, seed + 1);
            int m = Hash(x, y, seed + 2);
            int patch = n % 13;
            if (patch == 0) c = Col.Mix(c, p.BodyDark, 0.40f);
            else if (patch == 1) c = Col.Mix(c, p.BodyLight, 0.32f);
            else if (patch == 2) c = Col.Mix(c, p.BodyDark, 0.20f);
            if (m % 37 == 0) c = Col.Mix(c, p.BodyDark, 0.42f);
            else if (m % 53 == 0) c = Col.Mix(c, p.BodyLight, 0.30f);
            r.Set(x, y, c);
        }

        if (p.SurfaceStyle == 2)
        {
            // Cool sterile panels: larger, cleaner seams.
            DrawSeamRun(r, p, 0, 10, 32, true);
            DrawSeamRun(r, p, 0, 21, 32, true);
            DrawSeamRunV(r, p, 16, 0, 10, true);
            DrawSeamRunV(r, p, 8, 11, 10, true);
            DrawSeamRunV(r, p, 24, 11, 10, true);
            DrawSeamRunV(r, p, 16, 22, 10, true);
            // small clean panel fasteners
            DrawFastener(r, p, 3, 4, true);
            DrawFastener(r, p, 28, 4, true);
            DrawFastener(r, p, 2, 17, true);
            DrawFastener(r, p, 29, 17, true);
            DrawFastener(r, p, 3, 29, true);
            DrawFastener(r, p, 28, 29, true);
        }
        else if (p.SurfaceStyle == 1)
        {
            // Riveted metal plates: running-bond seams with bolts.
            DrawSeamRun(r, p, 0, 11, 32, false);
            DrawSeamRun(r, p, 0, 22, 32, false);
            DrawSeamRunV(r, p, 16, 0, 11, false);
            DrawSeamRunV(r, p, 8, 12, 10, false);
            DrawSeamRunV(r, p, 24, 12, 10, false);
            DrawSeamRunV(r, p, 16, 23, 9, false);
            DrawFastener(r, p, 2, 4, false);
            DrawFastener(r, p, 29, 4, false);
            DrawFastener(r, p, 2, 16, false);
            DrawFastener(r, p, 29, 16, false);
            DrawFastener(r, p, 2, 28, false);
            DrawFastener(r, p, 29, 28, false);
            // rivet rows beside plate joints
            DrawFastener(r, p, 12, 8, false);
            DrawFastener(r, p, 19, 8, false);
            DrawFastener(r, p, 12, 19, false);
            DrawFastener(r, p, 19, 19, false);
        }
        else
        {
            // Concrete / masonry blocks: offset mortar joints, stains.
            DrawSeamRun(r, p, 0, 10, 32, false);
            DrawSeamRun(r, p, 0, 21, 32, false);
            DrawSeamRunV(r, p, 16, 0, 10, false);
            DrawSeamRunV(r, p, 8, 11, 10, false);
            DrawSeamRunV(r, p, 24, 11, 10, false);
            DrawSeamRunV(r, p, 16, 22, 10, false);
            // chips along mortar joints
            for (int i = 0; i < 8; i++)
            {
                int x = Hash(i, seed, 21) % 32;
                int y = Hash(i, seed, 22) % 32;
                if (detail < 0.5f) continue;
                r.Blend(x, y, p.Seam, 0.45f);
                if (Hash(i, seed, 23) % 3 == 0)
                    r.Blend(x + 1, y, p.BodyLight, 0.30f);
            }
        }
    }

    private static void DrawSeamRun(Raster r, Palette p, int x, int y, int length, bool soft)
    {
        for (int px = x; px < x + length; px++)
        {
            r.Blend(px, y, p.Seam, soft ? 0.70f : 0.92f);
            if (y + 1 < Size)
                r.Blend(px, y + 1, p.SeamLight, soft ? 0.38f : 0.24f);
        }
    }

    private static void DrawSeamRunV(Raster r, Palette p, int x, int y, int length, bool soft)
    {
        for (int py = y; py < y + length; py++)
        {
            r.Blend(x, py, p.Seam, soft ? 0.70f : 0.92f);
            if (x + 1 < Size)
                r.Blend(x + 1, py, p.SeamLight, soft ? 0.38f : 0.24f);
        }
    }

    private static void DrawFastener(Raster r, Palette p, int x, int y, bool clean)
    {
        r.Blend(x, y, p.MetalLight, clean ? 0.75f : 0.90f);
        r.Blend(x, y - 1, p.EdgeDark, 0.55f);
        r.Blend(x + 1, y - 1, p.EdgeDark, 0.28f);
    }

    private static void DrawPanelFeature(Raster r, Palette p, int seed)
    {
        // Riveted access hatch / wall plate with latch slot.
        int px = 6, py = 8, pw = 20, ph = 16;
        Col plate = Col.Mix(p.Body, p.BodyLight, 0.52f);
        r.Fill(px, py, pw, ph, plate);
        r.Outline(px, py, pw, ph, p.Seam);
        r.HLineBlend(px + 1, py + ph - 2, pw - 2, p.SeamLight, 0.62f);
        r.VLineBlend(px + 1, py + 1, ph - 2, p.SeamLight, 0.34f);
        r.HLineBlend(px + 1, py + 1, pw - 2, p.Seam, 0.50f);
        r.VLineBlend(px + pw - 2, py + 1, ph - 2, p.Seam, 0.34f);

        // inner recessed groove
        r.HLineBlend(px + 3, py + 3, pw - 6, p.Seam, 0.62f);
        r.HLineBlend(px + 3, py + ph - 4, pw - 6, p.Seam, 0.62f);
        r.VLineBlend(px + 3, py + 3, ph - 6, p.Seam, 0.62f);
        r.VLineBlend(px + pw - 4, py + 3, ph - 6, p.Seam, 0.62f);
        r.HLineBlend(px + 4, py + ph - 3, pw - 8, p.SeamLight, 0.28f);

        DrawFastener(r, p, px + 2, py + 2, false);
        DrawFastener(r, p, px + pw - 3, py + 2, false);
        DrawFastener(r, p, px + 2, py + ph - 3, false);
        DrawFastener(r, p, px + pw - 3, py + ph - 3, false);

        // latch plate + vent slots in the middle
        r.Fill(12, 15, 8, 3, p.BodyDark);
        r.Outline(12, 15, 8, 3, p.Seam);
        r.Blend(13, 16, p.MetalLight, 0.75f);
        r.Blend(14, 16, p.MetalLight, 0.55f);
        r.Blend(18, 16, p.Metal, 0.65f);
        r.HLineBlend(12, 20, 8, p.MetalDark, 0.65f);

        // light scratch / stencil mark
        int sx = 9 + Hash(seed, 4, 61) % 12;
        r.Blend(sx, 11, p.SeamLight, 0.35f);
        r.Blend(sx + 1, 11, p.SeamLight, 0.22f);
        r.Blend(sx + 2, 10, p.SeamLight, 0.18f);
    }

    private static void DrawPipeFeature(Raster r, Palette p, int seed)
    {
        // Upper thin conduit.
        r.HLineBlend(0, 8, Size, p.Dark, 0.60f);
        r.HLine(1, 9, 30, p.MetalDark);
        r.HLineBlend(1, 10, 30, p.Metal, 0.55f);
        r.Fill(7, 8, 2, 3, p.MetalDark);
        r.Set(7, 10, p.MetalLight);
        r.Fill(22, 8, 2, 3, p.MetalDark);
        r.Set(22, 10, p.MetalLight);

        // Heavy main pipe.
        r.HLine(1, 12, 30, p.EdgeDark);
        r.HLine(1, 20, 30, p.EdgeDark);
        r.HLine(1, 13, 30, p.PipeDark);
        r.HLine(1, 14, 30, Col.Mix(p.Pipe, p.PipeDark, 0.35f));
        r.HLine(1, 15, 30, p.Pipe);
        r.HLine(1, 16, 30, p.Pipe);
        r.HLine(1, 17, 30, Col.Mix(p.Pipe, p.PipeLight, 0.55f));
        r.HLine(1, 18, 30, p.PipeLight);
        r.HLine(1, 19, 30, Col.Mix(p.Pipe, p.PipeDark, 0.55f));
        r.HLineBlend(2, 17, 28, p.PipeLight, 0.65f);
        // Pipe joints/wear.
        for (int x = 4; x < 28; x++)
        {
            if (Hash(x, 3, seed + 41) % 11 == 0)
                r.Blend(x, 15, p.PipeDark, 0.45f);
            if (Hash(x, 5, seed + 42) % 17 == 0)
                r.Blend(x, 16, p.PipeDark, 0.28f);
        }
        // End flanges.
        DrawPipeFlange(r, p, 1, 11, 3, 11);
        DrawPipeFlange(r, p, 28, 11, 3, 11);
        // Clamp bands.
        DrawPipeFlange(r, p, 8, 11, 3, 11);
        DrawPipeFlange(r, p, 21, 11, 3, 11);
        // Rust drips below clamps.
        for (int i = 0; i < 4; i++)
        {
            int x = 8 + (i % 2) + (i >= 2 ? 13 : 0);
            int len = 2 + Hash(i, seed, 44) % 3;
            for (int y = 8; y < 11 && len > 0; y++)
            {
                r.Blend(x, y, i % 2 == 0 ? p.Rust : p.RustDark, 0.40f);
                len--;
            }
        }
    }

    private static void DrawPipeFlange(Raster r, Palette p, int x, int y, int w, int h)
    {
        r.Fill(x, y, w, h, p.MetalDark);
        r.Outline(x, y, w, h, p.Seam);
        r.VLineBlend(x + 1, y + 1, h - 2, p.Metal, 0.65f);
        r.HLineBlend(x + 1, y + h - 2, w - 2, p.Metal, 0.35f);
        r.Set(x + w / 2, y + h / 2, p.MetalLight);
        r.Set(x + w / 2, y + h / 2 - 1, p.EdgeDark);
    }

    private static void DrawVentFeature(Raster r, Palette p, int seed)
    {
        int fx = 7, fy = 9, fw = 18, fh = 15;
        Col frame = Col.Mix(p.MetalDark, p.Body, 0.28f);
        r.Fill(fx, fy, fw, fh, frame);
        r.Outline(fx, fy, fw, fh, p.Seam);
        r.HLineBlend(fx + 1, fy + fh - 2, fw - 2, p.MetalLight, 0.58f);
        r.VLineBlend(fx + 1, fy + 1, fh - 2, p.MetalLight, 0.30f);

        int ix = fx + 2, iy = fy + 2, iw = fw - 4, ih = fh - 4;
        r.Fill(ix, iy, iw, ih, p.Dark);
        for (int row = 0; row < ih; row++)
        {
            for (int col = 0; col < iw; col++)
            {
                if (row % 2 == 0)
                {
                    float t = 0.55f + 0.25f * (col < iw / 2 ? 1f : 0f);
                    r.Blend(ix + col, iy + row, p.Metal, t);
                }
                else if (row == ih - 1)
                {
                    r.Blend(ix + col, iy + row, p.MetalDark, 0.8f);
                }
            }
        }
        // depth shadow at the top of the vent cavity
        r.HLineBlend(ix, iy + ih - 1, iw, p.Dark, 0.65f);
        // corner screws
        r.Blend(fx + 1, fy + 1, p.MetalLight, 0.85f);
        r.Blend(fx + fw - 2, fy + 1, p.MetalLight, 0.85f);
        r.Blend(fx + 1, fy + fh - 2, p.MetalLight, 0.85f);
        r.Blend(fx + fw - 2, fy + fh - 2, p.MetalLight, 0.85f);
        // small grime/rust weep below the frame
        int rx = fx + 3 + Hash(seed, 2, 71) % (fw - 6);
        r.Blend(rx, fy - 1, p.Rust, 0.42f);
        r.Blend(rx, fy - 2, p.RustDark, 0.32f);
        r.Blend(rx + 1, fy - 1, p.RustDark, 0.28f);
    }

    private static void DrawThemeSign(Raster r, Palette p, string theme, int seed)
    {
        int x0 = 7, y0 = 8, w = 18, h = 16;
        switch (theme)
        {
            case "Lab_Medical":
                DrawMedicalSign(r, p, x0, y0, w, h, seed);
                break;
            case "Industrial_Generator":
                DrawRadiationSign(r, p, x0, y0, w, h, seed);
                break;
            case "Locker_Decon":
                DrawBiohazardSign(r, p, x0, y0, w, h, seed);
                break;
            case "Corridor_Hub":
                DrawExitSign(r, p, x0, y0, w, h, seed);
                break;
            default:
                DrawWarningSign(r, p, x0, y0, w, h, seed);
                break;
        }
    }

    private static void DrawSignFrame(Raster r, Palette p, int x0, int y0, int w, int h, Col plate, Col bevel, Col edge)
    {
        r.Fill(x0, y0, w, h, plate);
        r.Outline(x0, y0, w, h, edge);
        r.HLineBlend(x0 + 1, y0 + h - 2, w - 2, bevel, 0.55f);
        r.VLineBlend(x0 + 1, y0 + 1, h - 2, bevel, 0.28f);
        r.HLineBlend(x0 + 1, y0 + 1, w - 2, edge, 0.40f);
        // mounting rivets
        DrawSignRivet(r, p, x0 + 1, y0 + 1);
        DrawSignRivet(r, p, x0 + w - 2, y0 + 1);
        DrawSignRivet(r, p, x0 + 1, y0 + h - 2);
        DrawSignRivet(r, p, x0 + w - 2, y0 + h - 2);
    }

    private static void DrawSignRivet(Raster r, Palette p, int x, int y)
    {
        r.Set(x, y, p.EdgeDark);
        r.Blend(x, y + 1, p.MetalLight, 0.35f);
    }

    private static void DrawWarningSign(Raster r, Palette p, int x0, int y0, int w, int h, int seed)
    {
        Col plate = Col.Mix(p.MetalDark, p.Body, 0.30f);
        DrawSignFrame(r, p, x0, y0, w, h, plate, p.Metal, p.Seam);

        float cx = x0 + w * 0.5f;
        float baseY = y0 + 2.5f;
        float topY = y0 + h - 2.5f;
        // Dark outline triangle, then ochre triangle inside.
        for (int y = (int)baseY; y <= (int)topY; y++)
        {
            float t = (y - baseY) / (topY - baseY);
            float halfOuter = (1f - t) * 6.3f + 0.4f;
            for (int x = (int)Math.Floor(cx - halfOuter); x <= (int)Math.Ceiling(cx + halfOuter); x++)
            {
                float dx = Math.Abs(x + 0.5f - cx);
                if (dx <= halfOuter) r.Set(x, y, p.EdgeDark);
            }
        }
        for (int y = (int)(baseY + 1f); y <= (int)(topY - 1f); y++)
        {
            float t = (y - (baseY + 1f)) / Math.Max(1f, (topY - 1f) - (baseY + 1f));
            float half = (1f - t) * 4.9f + 0.2f;
            for (int x = (int)Math.Floor(cx - half); x <= (int)Math.Ceiling(cx + half); x++)
            {
                float dx = Math.Abs(x + 0.5f - cx);
                if (dx <= half)
                {
                    Col c = p.Hazard;
                    if (y >= 17 && dx < half - 0.8f) c = Col.Mix(p.Hazard, p.HazardLight, 0.45f);
                    if (y <= 13) c = Col.Mix(p.Hazard, p.HazardDark, 0.25f);
                    r.Set(x, y, c);
                }
            }
        }
        // exclamation mark
        int cxI = (int)Math.Floor(cx);
        r.Fill(cxI - 1, 14, 2, 5, p.EdgeDark);
        r.Fill(cxI - 1, 11, 2, 2, p.EdgeDark);
        // tiny red status lamp
        r.Set(x0 + w - 3, y0 + 4, p.Red);
        r.Blend(x0 + w - 3, y0 + 3, p.RedDark, 0.55f);
    }

    private static void DrawMedicalSign(Raster r, Palette p, int x0, int y0, int w, int h, int seed)
    {
        Col plate = Col.Mix(p.Paper, p.BodyLight, 0.40f);
        DrawSignFrame(r, p, x0, y0, w, h, plate, Col.Hex("#e2ece9"), p.Seam);

        // grime stain gradient on the lower plate
        for (int x = x0 + 1; x < x0 + w - 1; x++)
        {
            r.Blend(x, y0 + 1, p.PaperDark, 0.55f);
            r.Blend(x, y0 + 2, p.PaperDark, 0.25f);
        }

        // Dull red medical cross.
        int cx = x0 + w / 2;
        int cy = y0 + h / 2;
        Col red = Col.Mix(p.Red, p.RedDark, 0.18f);
        Col redDark = p.RedDark;
        Col redHi = Col.Mix(p.Red, p.Paper, 0.24f);
        // Oversized plus: vertical bar 4 wide, horizontal bar 8 wide, 4 tall.
        r.Fill(cx - 2, y0 + 3, 4, h - 6, red);
        r.Fill(cx - 4, cy - 2, 8, 4, red);
        // outline / bevel
        r.VLineBlend(cx - 2, y0 + 3, h - 6, redHi, 0.55f);
        r.HLineBlend(cx - 4, cy + 1, 8, redHi, 0.40f);
        r.VLineBlend(cx + 1, y0 + 3, h - 6, redDark, 0.65f);
        r.HLineBlend(cx - 4, cy - 2, 8, redDark, 0.65f);
        // chipped paint
        r.Blend(cx + 1, cy + 1, p.PaperDark, 0.45f);
        r.Blend(cx - 1, y0 + 4, p.PaperDark, 0.35f);
        r.Blend(cx + 1, y0 + h - 5, p.PaperDark, 0.35f);
    }

    private static void DrawRadiationSign(Raster r, Palette p, int x0, int y0, int w, int h, int seed)
    {
        Col plate = Col.Mix(p.Hazard, p.HazardDark, 0.38f);
        DrawSignFrame(r, p, x0, y0, w, h, plate, p.HazardLight, p.Seam);

        // worn top & bottom edges
        for (int x = x0 + 1; x < x0 + w - 1; x++)
        {
            r.Blend(x, y0 + 1, p.HazardDark, 0.35f);
            r.Blend(x, y0 + h - 2, p.HazardLight, 0.25f);
        }

        float cx = x0 + w * 0.5f;
        float cy = y0 + h * 0.5f;
        for (int y = y0 + 2; y < y0 + h - 2; y++)
        for (int x = x0 + 2; x < x0 + w - 2; x++)
        {
            float dx = x + 0.5f - cx;
            float dy = y + 0.5f - cy;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            bool blade = false;
            if (dist >= 2.5f && dist <= 6.4f)
            {
                float angle = (float)(Math.Atan2(dy, dx) * 180.0 / Math.PI);
                for (int k = 0; k < 3; k++)
                {
                    float target = 90f + k * 120f;
                    float diff = Math.Abs(((angle - target + 540f) % 360f) - 180f);
                    if (diff <= 28f) { blade = true; break; }
                }
            }
            if (blade) r.Set(x, y, p.EdgeDark);
            else if (dist <= 1.8f) r.Set(x, y, p.EdgeDark);
        }
        // scuffs
        r.Blend(x0 + 4, y0 + 4, p.HazardDark, 0.45f);
        r.Blend(x0 + w - 5, y0 + 5, p.HazardDark, 0.35f);
    }

    private static void DrawBiohazardSign(Raster r, Palette p, int x0, int y0, int w, int h, int seed)
    {
        Col plate = Col.Mix(p.Hazard, p.HazardDark, 0.50f);
        DrawSignFrame(r, p, x0, y0, w, h, plate, p.HazardLight, p.Seam);

        float cx = x0 + w * 0.5f;
        float cy = y0 + h * 0.5f;
        // Three hooked rings around a broken center ring: biohazard silhouette.
        for (int k = 0; k < 3; k++)
        {
            float ang = (90f + k * 120f) * (float)Math.PI / 180f;
            float ox = cx + (float)Math.Cos(ang) * 3.0f;
            float oy = cy + (float)Math.Sin(ang) * 3.0f;
            DrawRasterRing(r, ox, oy, 2.4f, 1.25f, p.EdgeDark);
            // cut the inward-facing gap so it reads as an open hook
            float ix = cx + (float)Math.Cos(ang) * 1.6f;
            float iy = cy + (float)Math.Sin(ang) * 1.6f;
            r.Disc(ix, iy, 1.0f, plate);
        }
        DrawRasterRing(r, cx, cy, 2.3f, 1.0f, p.EdgeDark);
        r.Disc(cx, cy, 0.9f, p.EdgeDark);
        // wear
        r.Blend(x0 + 3, y0 + 3, p.HazardDark, 0.45f);
        r.Blend(x0 + w - 4, y0 + h - 4, p.HazardDark, 0.40f);
    }

    private static void DrawExitSign(Raster r, Palette p, int x0, int y0, int w, int h, int seed)
    {
        Col plate = Col.Mix(p.MetalDark, p.Body, 0.25f);
        DrawSignFrame(r, p, x0, y0, w, h, plate, p.MetalLight, p.Seam);
        r.Fill(x0 + 2, y0 + 3, w - 4, h - 6, p.Dark);
        // green luminous bar + chevron arrow
        int cy = y0 + 8;
        r.Fill(x0 + 3, cy - 1, 7, 3, p.Green);
        r.HLine(x0 + 3, cy + 1, 7, p.GreenBright);
        for (int i = 0; i < 4; i++)
        {
            int ax = x0 + 10 + i;
            int half = 3 - i;
            for (int yy = cy - half; yy <= cy + half; yy++)
            {
                r.Set(ax, yy, i == 0 ? p.GreenBright : p.Green);
            }
        }
        r.Set(x0 + 14, cy, p.GreenBright);
        // status LEDs
        r.Set(x0 + 4, y0 + 13, p.Red);
        r.Set(x0 + 7, y0 + 13, p.Amber);
        r.Set(x0 + 10, y0 + 13, p.Green);
        // faint screen scanlines
        r.HLineBlend(x0 + 2, cy + 3, w - 4, p.Green, 0.18f);
        r.HLineBlend(x0 + 2, cy - 3, w - 4, p.Green, 0.12f);
    }

    private static void DrawRasterRing(Raster r, float cx, float cy, float radius, float thickness, Col c)
    {
        int x0 = (int)Math.Floor(cx - radius - 1f);
        int x1 = (int)Math.Ceiling(cx + radius + 1f);
        int y0 = (int)Math.Floor(cy - radius - 1f);
        int y1 = (int)Math.Ceiling(cy + radius + 1f);
        float inner = radius - thickness;
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            float dx = x + 0.5f - cx;
            float dy = y + 0.5f - cy;
            float d2 = dx * dx + dy * dy;
            if (d2 <= radius * radius && d2 >= inner * inner) r.Set(x, y, c);
        }
    }

    private static void DrawWeathering(Raster r, Palette p, int seed, float amount)
    {
        // Drips / grime streaks running down toward the floor edge.
        int streaks = 4 + (int)Math.Round(amount * 3f);
        for (int i = 0; i < streaks; i++)
        {
            int x = Hash(i, seed, 11) % Size;
            int y0 = 9 + Hash(i, seed, 12) % 10;
            int len = 3 + Hash(i, seed, 13) % 8;
            bool rust = Hash(i, seed, 14) % 3 == 0;
            Col c = rust ? p.Rust : p.BodyDark;
            int width = Hash(i, seed, 15) % 4 == 0 ? 2 : 1;
            for (int t = 0; t < len; t++)
            {
                int y = y0 - t;
                if (y < 6) break;
                float a = (rust ? 0.32f : 0.36f) * (1f - t / (float)len) * amount;
                r.Blend(x, y, c, a);
                if (width == 2) r.Blend(x + 1, y, c, a * 0.55f);
            }
        }

        // Rust blooms and dark damp spots.
        for (int i = 0; i < 3; i++)
        {
            int x = 2 + Hash(i, seed, 31) % 28;
            int y = 7 + Hash(i, seed, 32) % 12;
            r.Blend(x, y, i == 0 ? p.Rust : p.RustDark, 0.34f * amount);
            r.Blend(x + 1, y, p.RustDark, 0.22f * amount);
            r.Blend(x, y - 1, p.RustDark, 0.20f * amount);
        }

        // Small scratches.
        for (int i = 0; i < 2; i++)
        {
            int x = 3 + Hash(i, seed, 51) % 22;
            int y = 9 + Hash(i, seed, 52) % 12;
            int len = 3 + Hash(i, seed, 53) % 3;
            bool light = Hash(i, seed, 54) % 2 == 0;
            Col c = light ? p.SeamLight : p.Seam;
            for (int t = 0; t < len; t++)
                r.Blend(x + t, y + (t / 2), c, 0.28f * amount);
        }

        // Soft shadow spilling onto the wall face just above the floor trim.
        for (int x = 0; x < Size; x++)
        {
            r.Blend(x, 6, p.Dark, 0.30f * amount);
            r.Blend(x, 7, p.Dark, 0.16f * amount);
            r.Blend(x, 8, p.Dark, 0.07f * amount);
        }
    }

    private static void DrawFloorEdge(Raster r, Palette p, Edge edge, bool hazard)
    {
        for (int along = 0; along < Size; along++)
        {
            for (int depth = 0; depth <= 5; depth++)
            {
                int x, y;
                switch (edge)
                {
                    case Edge.Top: x = along; y = Size - 1 - depth; break;
                    case Edge.Left: x = depth; y = along; break;
                    case Edge.Right: x = Size - 1 - depth; y = along; break;
                    default: x = along; y = depth; break;
                }

                Col c;
                if (depth == 0)
                {
                    c = p.EdgeDark;
                }
                else if (depth <= 4 && hazard)
                {
                    bool yellow = ((along + depth) / 3) % 2 == 0;
                    if (yellow)
                    {
                        c = depth == 4 ? Col.Mix(p.Hazard, p.HazardLight, 0.45f) : p.Hazard;
                        if (Hash(x, y, 91) % 23 == 0) c = p.HazardDark;
                        else if (Hash(x, y, 92) % 31 == 0) c = p.HazardLight;
                    }
                    else
                    {
                        c = p.HazardDark;
                        if (Hash(x, y, 93) % 19 == 0) c = Col.Mix(p.HazardDark, p.Hazard, 0.35f);
                    }
                }
                else if (depth <= 4 && !hazard)
                {
                    c = p.Trim;
                    if (depth == 1) c = Col.Mix(p.Trim, p.TrimDark, 0.50f);
                    else if (depth == 4) c = Col.Mix(p.Trim, p.TrimLight, 0.48f);
                    if (along % 8 == 0) c = Col.Mix(p.TrimDark, p.EdgeDark, 0.35f);
                    if (along % 8 == 4 && depth == 3) c = p.TrimLight;
                    if (Hash(x, y, 94) % 29 == 0) c = Col.Mix(c, p.BodyDark, 0.45f);
                }
                else
                {
                    c = hazard ? p.EdgeDark : Col.Mix(p.TrimLight, p.TrimDark, 0.35f);
                    if (hazard && Hash(x, y, 95) % 13 == 0) c = p.HazardDark;
                }
                r.Set(x, y, c);
            }
        }
    }

    // ------------------------------------------------------------------
    // Corners (two floor-facing edges)
    // ------------------------------------------------------------------

    private static void RenderCorner(Raster r, Palette p, string theme, string role, int seed)
    {
        bool edgeTop = role.IndexOf('N') >= 0;
        bool edgeBottom = role.IndexOf('S') >= 0;
        bool edgeLeft = role.IndexOf('W') >= 0;
        bool edgeRight = role.IndexOf('E') >= 0;

        DrawBaseBody(r, p, seed + 3, 1f);

        // Corner pilaster block tucked into the outer corner.
        bool outerLeft = !edgeLeft;
        bool outerBottom = !edgeTop;
        int bx = outerLeft ? 0 : 19;
        int by = outerBottom ? 0 : 19;
        DrawCornerBlock(r, p, bx, by, 13, 13);

        DrawWeathering(r, p, seed + 3, 0.85f);

        bool hazard = theme == "Corridor_Hub"
                      || theme == "Industrial_Generator"
                      || theme == "Locker_Decon";
        if (edgeBottom) DrawFloorEdge(r, p, Edge.Bottom, hazard);
        if (edgeTop) DrawFloorEdge(r, p, Edge.Top, hazard);
        if (edgeLeft) DrawFloorEdge(r, p, Edge.Left, hazard);
        if (edgeRight) DrawFloorEdge(r, p, Edge.Right, hazard);
    }

    private static void DrawCornerBlock(Raster r, Palette p, int x, int y, int w, int h)
    {
        Col block = Col.Mix(p.MetalDark, p.Body, 0.35f);
        r.Fill(x, y, w, h, block);
        r.Outline(x, y, w, h, p.Seam);
        r.HLineBlend(x + 1, y + h - 2, w - 2, p.Metal, 0.55f);
        r.VLineBlend(x + 1, y + 1, h - 2, p.Metal, 0.35f);
        r.HLineBlend(x + 1, y + 1, w - 2, p.EdgeDark, 0.55f);
        r.VLineBlend(x + w - 2, y + 1, h - 2, p.EdgeDark, 0.55f);

        // inset plate
        r.Fill(x + 3, y + 3, w - 6, h - 6, Col.Mix(p.Body, p.BodyLight, 0.35f));
        r.Outline(x + 3, y + 3, w - 6, h - 6, p.Seam);

        // bolts
        DrawFastener(r, p, x + 2, y + 2, false);
        DrawFastener(r, p, x + w - 3, y + 2, false);
        DrawFastener(r, p, x + 2, y + h - 3, false);
        DrawFastener(r, p, x + w - 3, y + h - 3, false);

        // central rib
        r.HLineBlend(x + 4, y + h / 2, w - 8, p.MetalDark, 0.65f);
        r.HLineBlend(x + 4, y + h / 2 - 1, w - 8, p.Metal, 0.28f);
    }

    // ------------------------------------------------------------------
    // Shared-wall dividers (floor on both opposite sides)
    // ------------------------------------------------------------------

    private static void RenderDivider(Raster r, Palette p, string theme, int variant, int seed)
    {
        DrawBaseBody(r, p, seed + 11, 1f);

        if (variant == 0)
        {
            // Central pipe run tucked between the two face trims.
            r.HLineBlend(0, 13, Size, p.Dark, 0.55f);
            r.HLine(1, 14, 30, p.PipeDark);
            r.HLine(1, 15, 30, p.Pipe);
            r.HLine(1, 16, 30, p.Pipe);
            r.HLine(1, 17, 30, p.PipeLight);
            r.HLine(1, 18, 30, p.PipeDark);
            r.HLineBlend(0, 19, Size, p.Dark, 0.55f);
            DrawPipeFlange(r, p, 5, 13, 3, 8);
            DrawPipeFlange(r, p, 24, 13, 3, 8);
        }
        else
        {
            DrawPanelFeature(r, p, seed + 17);
        }

        DrawWeathering(r, p, seed + 11, 0.85f);

        bool hazard = theme == "Corridor_Hub"
                      || ((theme == "Industrial_Generator" || theme == "Locker_Decon") && variant == 0);
        DrawFloorEdge(r, p, Edge.Bottom, hazard);
        DrawFloorEdge(r, p, Edge.Top, hazard);
    }

    // ------------------------------------------------------------------
    // Solid wall core (no adjacent floor)
    // ------------------------------------------------------------------

    private static void RenderFiller(Raster r, Palette p, string theme, int seed)
    {
        // Heavy, dark structural fill / rock mass: coarse mottling, no trim.
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            Col c = p.BodyDark;
            int n = Hash(x / 2, y / 2, seed + 23);
            int m = Hash(x / 3, y / 3, seed + 24);
            if (n % 7 == 0) c = Col.Mix(c, p.Body, 0.36f);
            else if (n % 11 == 0) c = Col.Mix(c, p.Dark, 0.42f);
            if (m % 9 == 0) c = Col.Mix(c, p.Body, 0.22f);
            if (Hash(x, y, seed + 25) % 31 == 0) c = Col.Mix(c, p.BodyLight, 0.18f);
            r.Set(x, y, c);
        }

        // coarse blocks / cracks
        DrawSeamRun(r, p, 0, 10, 32, false);
        DrawSeamRun(r, p, 0, 21, 32, false);
        DrawSeamRunV(r, p, 16, 0, 10, false);
        DrawSeamRunV(r, p, 8, 11, 10, false);
        DrawSeamRunV(r, p, 24, 11, 10, false);
        DrawSeamRunV(r, p, 16, 22, 10, false);

        for (int i = 0; i < 4; i++)
        {
            int x = Hash(i, seed, 61) % 26 + 2;
            int y = Hash(i, seed, 62) % 24 + 3;
            r.Blend(x, y, p.Seam, 0.55f);
            r.Blend(x + 1, y + 1, p.Seam, 0.40f);
            r.Blend(x + 2, y + 1, p.Seam, 0.28f);
        }

        // edge darkening so filler recedes behind detailed wall tiles
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int edge = Math.Min(Math.Min(x, Size - 1 - x), Math.Min(y, Size - 1 - y));
            if (edge == 0) r.Blend(x, y, p.Dark, 0.55f);
            else if (edge == 1) r.Blend(x, y, p.Dark, 0.28f);
        }
    }
}
