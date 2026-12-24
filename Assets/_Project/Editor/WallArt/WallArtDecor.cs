using System;

// Wall-mounted decoration sprites (32x32, transparent background) drawn in
// the same dark industrial palette as the themed wall tiles. They are placed
// upright on wall cells at sorting order 3 (below the fog overlay at 8) so
// FogOfWar reveals them together with the wall tile cell they sit on.
public static partial class WallArtCatalog
{
    private static Raster RenderDecorRaster(string kind)
    {
        Palette p = PaletteFor("Corridor_Hub");
        Raster r = new Raster(Size, Size);

        switch (kind)
        {
            case "lamp_cage":
                DrawDecorLampCage(r, p);
                break;
            case "vent_louver":
                DrawDecorVent(r, p);
                break;
            case "pipe_h":
                DrawDecorPipeH(r, p, false);
                break;
            case "pipe_v":
                DrawDecorPipeH(r, p, true);
                break;
            case "valve":
                DrawDecorValve(r, p);
                break;
            case "sign_radiation":
                DrawRadiationSign(r, p, 5, 4, 22, 24, 301);
                break;
            case "sign_biohazard":
                DrawBiohazardSign(r, p, 5, 4, 22, 24, 302);
                break;
            case "sign_medical":
                DrawMedicalSign(r, p, 5, 4, 22, 24, 303);
                break;
            case "sign_warning":
                DrawWarningSign(r, p, 5, 4, 22, 24, 304);
                break;
            case "sign_alert":
                DrawDecorSignAlert(r, p);
                break;
            case "sign_notice":
                DrawDecorSignNotice(r, p);
                break;
            case "panel_gauges":
                DrawDecorPanelGauges(r, p);
                break;
            case "panel_crt":
                DrawDecorPanelCrt(r, p);
                break;
            case "panel_breaker":
                DrawDecorPanelBreaker(r, p);
                break;
            case "panel_radio":
                DrawDecorPanelRadio(r, p);
                break;
            case "noticeboard":
                DrawDecorNoticeboard(r, p);
                break;
            case "cabinet_medical":
                DrawDecorCabinetMedical(r, p);
                break;
            case "clock":
                DrawDecorClock(r, p);
                break;
            case "speaker":
                DrawDecorSpeaker(r, p);
                break;
            default:
                DrawDecorSignNotice(r, p);
                break;
        }

        return r;
    }

    // ------------------------------------------------------------------
    // Decor helpers
    // ------------------------------------------------------------------

    private static void DecorPanel(Raster r, int x, int y, int w, int h, Col fill, Col edge, Col high)
    {
        r.Fill(x, y, w, h, fill);
        r.Outline(x, y, w, h, edge);
        r.HLineBlend(x + 1, y + h - 2, w - 2, high, 0.55f);
        r.VLineBlend(x + 1, y + 1, h - 2, high, 0.30f);
        r.HLineBlend(x + 1, y + 1, w - 2, edge, 0.55f);
        r.VLineBlend(x + w - 2, y + 1, h - 2, edge, 0.45f);
    }

    private static void DecorBolts(Raster r, Palette p, int x, int y, int w, int h)
    {
        r.Set(x, y, p.MetalLight);
        r.Set(x, y - 1, p.EdgeDark);
        r.Set(x + w - 1, y, p.MetalLight);
        r.Set(x + w - 1, y - 1, p.EdgeDark);
        r.Set(x, y + h - 1, p.MetalLight);
        r.Set(x + w - 1, y + h - 1, p.MetalLight);
    }

    private static void DecorGlow(Raster r, float cx, float cy, float radius, Col color, float alpha)
    {
        r.DiscBlend(cx, cy, radius, color, alpha * 0.45f);
        r.DiscBlend(cx, cy, radius * 0.68f, color, alpha * 0.75f);
        r.DiscBlend(cx, cy, radius * 0.38f, color, alpha);
    }

    private static void DecorGrime(Raster r, Palette p, int x, int y, int w, int seed)
    {
        for (int i = 0; i < Math.Max(2, w / 5); i++)
        {
            int rx = x + Hash(i, seed, 71) % Math.Max(1, w);
            int len = 1 + Hash(i, seed, 72) % 4;
            for (int t = 0; t < len; t++)
                r.Blend(rx, y - t, t == 0 ? p.Rust : p.RustDark, 0.38f - t * 0.06f);
        }
    }

    // ------------------------------------------------------------------
    // Fixtures
    // ------------------------------------------------------------------

    private static void DrawDecorLampCage(Raster r, Palette p)
    {
        DecorGlow(r, 16f, 16f, 11f, p.Amber, 0.20f);

        // Wall backplate and mounting caps.
        DecorPanel(r, 10, 4, 12, 25, p.MetalDark, p.EdgeDark, p.Metal);
        r.Fill(9, 24, 14, 4, p.MetalDark);
        r.Outline(9, 24, 14, 4, p.EdgeDark);
        r.HLine(10, 26, 12, p.MetalLight);
        r.Fill(9, 4, 14, 3, p.MetalDark);
        r.Outline(9, 4, 14, 3, p.EdgeDark);
        r.HLine(10, 5, 12, p.Metal);

        // Warm dome bulb.
        for (int y = 7; y <= 24; y++)
        for (int x = 11; x <= 21; x++)
        {
            float dx = (x + 0.5f - 16f) / 4.8f;
            float dy = (y + 0.5f - 15.5f) / 8f;
            float d = dx * dx + dy * dy;
            if (d > 1f) continue;
            Col c = p.Amber;
            if (d < 0.18f) c = p.AmberBright;
            else if (d < 0.48f) c = Col.Mix(p.Amber, p.AmberBright, 0.55f);
            else if (d < 0.78f) c = p.Amber;
            else c = Col.Mix(p.Amber, p.Rust, 0.42f);
            r.Set(x, y, c);
        }
        r.Disc(16f, 16f, 2.6f, Col.Hex("#fff3c4"));
        r.DiscBlend(16f, 16f, 4.2f, p.AmberBright, 0.45f);

        // Cage bars.
        for (int y = 8; y <= 23; y++)
        {
            r.Blend(12, y, p.EdgeDark, 0.80f);
            r.Blend(16, y, p.EdgeDark, 0.68f);
            r.Blend(20, y, p.EdgeDark, 0.80f);
        }
        for (int x = 11; x <= 21; x++)
        {
            r.Blend(x, 10, p.EdgeDark, 0.78f);
            r.Blend(x, 14, p.EdgeDark, 0.72f);
            r.Blend(x, 18, p.EdgeDark, 0.72f);
            r.Blend(x, 22, p.EdgeDark, 0.78f);
        }
        r.Blend(12, 15, p.AmberBright, 0.65f);
        r.Blend(20, 15, p.AmberBright, 0.65f);

        // Mounting bolt and rust drip.
        r.Set(16, 27, p.MetalLight);
        r.Set(15, 6, p.Rust);
        r.Blend(16, 6, p.RustDark, 0.5f);
    }

    private static void DrawDecorVent(Raster r, Palette p)
    {
        DecorPanel(r, 4, 7, 24, 18, p.MetalDark, p.EdgeDark, p.Metal);
        r.Fill(6, 9, 20, 14, p.Dark);
        r.Outline(6, 9, 20, 14, p.Seam);

        for (int y = 10; y <= 21; y += 2)
        {
            r.HLine(7, y, 18, p.Metal);
            r.HLineBlend(7, y + 1, 18, p.EdgeDark, 0.75f);
            r.HLineBlend(8, y, 6, p.MetalLight, 0.45f);
            if (y == 14 || y == 18)
                r.VLine(15, y, 2, p.MetalDark);
        }

        // Center mullion.
        r.VLine(15, 9, 14, p.MetalDark);
        r.VLine(16, 9, 14, p.EdgeDark);
        DecorBolts(r, p, 5, 8, 22, 16);
        r.Set(5, 8, p.MetalLight);
        r.Set(26, 8, p.MetalLight);
        DecorGrime(r, p, 7, 6, 18, 41);
        r.Blend(24, 23, p.MetalLight, 0.35f);
    }

    private static void DrawDecorPipeH(Raster r, Palette p, bool vertical)
    {
        if (vertical)
        {
            Raster h = new Raster(Size, Size);
            DrawDecorPipeH(h, p, false);
            Raster rotated = h.RotateCW();
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                r.Set(x, y, rotated.Get(x, y));
            return;
        }

        // Thin upper conduit.
        r.HLineBlend(0, 25, Size, p.Dark, 0.55f);
        r.HLine(1, 26, 30, p.MetalDark);
        r.HLine(1, 27, 30, p.Metal);
        r.HLineBlend(2, 27, 14, p.MetalLight, 0.62f);
        r.Fill(9, 25, 2, 3, p.MetalDark);
        r.Set(9, 27, p.MetalLight);

        // Main pipe with rounded light gradient.
        r.HLineBlend(0, 11, Size, p.Dark, 0.45f);
        r.HLine(0, 12, Size, p.EdgeDark);
        r.HLine(1, 13, 30, p.PipeDark);
        r.HLine(1, 14, 30, Col.Mix(p.Pipe, p.PipeDark, 0.35f));
        r.HLine(1, 15, 30, p.Pipe);
        r.HLine(1, 16, 30, p.Pipe);
        r.HLine(1, 17, 30, Col.Mix(p.Pipe, p.PipeLight, 0.45f));
        r.HLine(1, 18, 30, p.PipeLight);
        r.HLine(1, 19, 30, p.Pipe);
        r.HLine(1, 20, 30, p.PipeDark);
        r.HLine(0, 21, Size, p.EdgeDark);

        // Wear along the pipe.
        for (int x = 2; x < 30; x++)
        {
            if (Hash(x, 3, 81) % 13 == 0) r.Blend(x, 15, p.PipeDark, 0.40f);
            if (Hash(x, 5, 82) % 19 == 0) r.Blend(x, 18, p.Rust, 0.35f);
        }

        // Clamp brackets.
        for (int b = 0; b < 2; b++)
        {
            int bx = b == 0 ? 4 : 24;
            r.Fill(bx, 10, 4, 14, p.MetalDark);
            r.Outline(bx, 10, 4, 14, p.EdgeDark);
            r.VLine(bx + 1, 11, 12, p.Metal);
            r.VLineBlend(bx + 1, 11, 6, p.MetalLight, 0.55f);
            r.Set(bx + 2, 22, p.MetalLight);
            r.Set(bx + 2, 11, p.EdgeDark);
            // Rust drips under the clamp.
            r.Blend(bx + 1, 8, p.Rust, 0.40f);
            r.Blend(bx + 1, 7, p.RustDark, 0.32f);
            r.Blend(bx + 2, 6, p.RustDark, 0.22f);
        }
    }

    private static void DrawDecorValve(Raster r, Palette p)
    {
        // Pipe segment behind the wheel.
        r.HLine(0, 13, Size, p.EdgeDark);
        r.HLine(1, 14, 30, p.PipeDark);
        r.HLine(1, 15, 30, p.Pipe);
        r.HLine(1, 16, 30, p.Pipe);
        r.HLine(1, 17, 30, p.PipeLight);
        r.HLine(1, 18, 30, p.Pipe);
        r.HLine(1, 19, 30, p.PipeDark);
        r.HLine(0, 20, Size, p.EdgeDark);

        // Central flange.
        r.Disc(16f, 16f, 8.6f, p.EdgeDark);
        r.Disc(16f, 16f, 7.4f, p.MetalDark);
        r.DiscBlend(16f, 16.8f, 6.2f, p.Metal, 0.55f);
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90f * (float)Math.PI / 180f;
            r.Set((int)Math.Round(16 + Math.Cos(a) * 6.2f), (int)Math.Round(16 + Math.Sin(a) * 6.2f), p.MetalLight);
        }

        // Red handwheel.
        Col red = Col.Mix(p.Red, p.Rust, 0.30f);
        DrawRasterRing(r, 16f, 16f, 5.4f, 1.5f, p.EdgeDark);
        DrawRasterRing(r, 16f, 16f, 4.4f, 1.0f, red);
        r.Line(11f, 16f, 21f, 16f, p.EdgeDark, 2);
        r.Line(16f, 11f, 16f, 21f, p.EdgeDark, 2);
        r.Line(12f, 12f, 20f, 20f, red, 2);
        r.Line(12f, 20f, 20f, 12f, red, 2);
        r.Disc(16f, 16f, 2.2f, p.MetalDark);
        r.Disc(16f, 16f, 1.4f, p.MetalLight);
        r.Set(16, 16, p.EdgeDark);

        // Small pressure tap and rust.
        DecorPanel(r, 4, 4, 7, 6, p.MetalDark, p.EdgeDark, p.Metal);
        r.Set(6, 7, p.Red);
        r.Blend(7, 6, p.Amber, 0.45f);
        DecorGrime(r, p, 5, 12, 22, 51);
    }

    // ------------------------------------------------------------------
    // Warning / information signs
    // ------------------------------------------------------------------

    private static void DrawDecorSignAlert(Raster r, Palette p)
    {
        DecorGlow(r, 16f, 21f, 8f, p.Red, 0.28f);
        DecorPanel(r, 6, 4, 20, 24, p.MetalDark, p.EdgeDark, p.Metal);

        // Top red light bar.
        r.Fill(9, 17, 14, 7, p.Dark);
        r.Outline(9, 17, 14, 7, p.Seam);
        r.Fill(10, 19, 12, 4, p.RedDark);
        r.HLine(10, 21, 12, p.Red);
        r.HLine(11, 20, 6, Col.Mix(p.Red, p.AmberBright, 0.45f));
        r.Set(13, 21, Col.Hex("#ffd2a0"));
        r.Set(19, 21, p.RedDark);

        // Hazard stripes.
        for (int y = 11; y <= 15; y++)
        for (int x = 20; x <= 23; x++)
            r.Set(x, y, ((x + y) / 2) % 2 == 0 ? p.Hazard : p.HazardDark);
        r.Outline(9, 11, 11, 5, p.EdgeDark);
        r.HLine(10, 13, 9, p.Paper);
        r.HLine(10, 12, 6, p.PaperDark);

        // Status LEDs and bolts.
        r.Fill(9, 7, 3, 2, p.Green);
        r.Set(9, 8, p.GreenBright);
        r.Fill(13, 7, 3, 2, p.Amber);
        r.Fill(17, 7, 3, 2, p.Red);
        DecorBolts(r, p, 7, 5, 18, 22);
        DecorGrime(r, p, 9, 4, 14, 61);
    }

    private static void DrawDecorSignNotice(Raster r, Palette p)
    {
        DecorPanel(r, 6, 5, 20, 22, p.MetalDark, p.EdgeDark, p.Metal);
        DecorPanel(r, 8, 7, 16, 17, p.Paper, p.Seam, p.PaperDark);

        r.HLineBlend(9, 22, 14, p.PaperDark, 0.65f);
        r.HLine(10, 20, 8, p.PaperInk);
        r.HLine(10, 18, 11, p.PaperDark);
        r.HLine(10, 16, 9, p.PaperDark);
        r.HLine(10, 14, 12, p.PaperDark);
        r.HLine(10, 12, 6, p.PaperDark);
        r.Fill(19, 9, 3, 3, p.RedDark);
        r.Set(20, 10, p.Red);

        // Pinned sticky note.
        r.Fill(21, 5, 7, 6, Col.Mix(p.HazardLight, p.Paper, 0.42f));
        r.Outline(21, 5, 7, 6, p.Seam);
        r.HLine(22, 8, 4, p.PaperInk);
        r.HLine(22, 6, 5, p.PaperDark);
        r.Set(23, 10, p.Red);
        r.Set(23, 11, p.MetalLight);
        DecorGrime(r, p, 8, 5, 15, 71);
    }

    // ------------------------------------------------------------------
    // Control panels / monitors
    // ------------------------------------------------------------------

    private static void DrawGauge(Raster r, Palette p, float cx, float cy, float radius, float needleAngleDeg)
    {
        r.Disc(cx, cy, radius + 1.2f, p.EdgeDark);
        r.Disc(cx, cy, radius + 0.4f, p.Metal);
        r.Disc(cx, cy, radius - 0.6f, p.Paper);
        r.DiscBlend(cx - 0.6f, cy + 0.6f, radius * 0.55f, p.PaperDark, 0.35f);

        for (int i = 0; i < 8; i++)
        {
            float a = (i * 45f + 20f) * (float)Math.PI / 180f;
            int tx = (int)Math.Floor(cx + Math.Cos(a) * (radius - 1.2f));
            int ty = (int)Math.Floor(cy + Math.Sin(a) * (radius - 1.2f));
            r.Set(tx, ty, p.PaperInk);
        }

        float ang = needleAngleDeg * (float)Math.PI / 180f;
        r.Line(cx, cy, cx + (float)Math.Cos(ang) * (radius - 0.3f),
            cy + (float)Math.Sin(ang) * (radius - 0.3f), p.Red, 2);
        r.Disc(cx, cy, 1.2f, p.EdgeDark);
    }

    private static void DrawDecorPanelGauges(Raster r, Palette p)
    {
        DecorPanel(r, 3, 6, 26, 21, p.MetalDark, p.EdgeDark, p.Metal);
        r.Fill(5, 8, 22, 17, Col.Mix(p.Body, p.MetalDark, 0.35f));
        r.Outline(5, 8, 22, 17, p.Seam);

        DrawGauge(r, p, 10.5f, 17.5f, 4.6f, 55f);
        DrawGauge(r, p, 21.5f, 17.5f, 4.6f, 140f);

        // Small indicator lamps and toggles along the bottom.
        r.HLine(7, 11, 18, p.Seam);
        r.Fill(7, 9, 2, 2, p.Green);
        r.Set(7, 10, p.GreenBright);
        r.Fill(11, 9, 2, 2, p.Amber);
        r.Fill(15, 9, 2, 2, p.Red);
        r.Fill(19, 9, 2, 2, p.Green);
        r.Fill(23, 9, 2, 2, p.MetalLight);
        r.Set(23, 9, p.EdgeDark);

        // Tiny pipe link across the top.
        r.HLine(7, 23, 18, p.Pipe);
        r.HLineBlend(7, 24, 18, p.PipeLight, 0.45f);
        r.Set(10, 23, p.MetalLight);
        r.Set(22, 23, p.MetalLight);

        DecorBolts(r, p, 4, 7, 24, 19);
        DecorGrime(r, p, 6, 6, 18, 81);
    }

    private static void DrawDecorPanelCrt(Raster r, Palette p)
    {
        DecorGlow(r, 16f, 17f, 11f, p.Green, 0.14f);
        DecorPanel(r, 4, 4, 24, 23, p.MetalDark, p.EdgeDark, p.Metal);
        r.Fill(6, 7, 20, 17, p.BodyDark);
        r.Outline(6, 7, 20, 17, p.Seam);

        // CRT screen.
        r.Fill(8, 12, 16, 11, p.Dark);
        r.Outline(8, 12, 16, 11, p.EdgeDark);
        r.Fill(9, 13, 14, 9, p.Glass);
        for (int y = 14; y <= 21; y += 2)
            r.HLineBlend(9, y, 14, p.Green, 0.14f);

        // Green terminal lines.
        r.HLine(10, 20, 8, p.GreenBright);
        r.HLine(10, 18, 11, p.Green);
        r.HLine(10, 16, 6, p.Green);
        r.HLine(10, 14, 9, p.Green);
        r.Fill(18, 14, 2, 2, p.GreenBright);
        r.Set(10, 21, p.Glass);
        r.Set(12, 20, p.Glass);

        // Scan highlight and wear.
        r.HLineBlend(10, 22, 10, p.GreenBright, 0.35f);
        r.Blend(20, 17, p.Dark, 0.65f);

        // Buttons, LED, vents and base.
        r.Set(8, 9, p.Green);
        r.Set(10, 9, p.GreenBright);
        r.Set(12, 9, p.Red);
        for (int x = 17; x <= 25; x += 2)
            r.VLine(x, 9, 3, p.Seam);
        r.HLine(5, 5, 22, p.MetalDark);
        r.HLine(6, 4, 20, p.EdgeDark);

        DecorBolts(r, p, 5, 5, 22, 21);
        DecorGrime(r, p, 8, 4, 16, 91);
    }

    private static void DrawDecorPanelBreaker(Raster r, Palette p)
    {
        DecorPanel(r, 7, 4, 18, 24, p.Metal, p.EdgeDark, p.MetalLight);
        r.Fill(9, 6, 14, 20, p.MetalDark);
        r.Outline(9, 6, 14, 20, p.Seam);

        // Status lamps.
        r.Fill(11, 22, 3, 2, p.Red);
        r.Set(11, 23, p.Amber);
        r.Fill(18, 22, 3, 2, p.Green);
        r.Set(18, 23, p.GreenBright);

        // Breaker rows.
        for (int row = 0; row < 3; row++)
        {
            int y = 17 - row * 5;
            r.Fill(10, y, 12, 4, p.Dark);
            r.Outline(10, y, 12, 4, p.Seam);
            for (int col = 0; col < 3; col++)
            {
                int x = 11 + col * 4;
                r.Fill(x, y + 1, 3, 2, p.BodyLight);
                bool on = Hash(row, col, 133) % 2 == 0;
                if (on)
                {
                    r.Fill(x, y + 2, 3, 1, p.MetalLight);
                    r.Set(x + 1, y + 3, p.EdgeDark);
                }
                else
                {
                    r.Fill(x, y + 1, 3, 1, p.EdgeDark);
                }
            }
        }

        // Label strip.
        r.Fill(10, 9, 12, 2, p.Paper);
        r.HLineBlend(10, 9, 12, p.PaperDark, 0.65f);
        DecorBolts(r, p, 8, 5, 16, 22);
        DecorGrime(r, p, 9, 4, 14, 101);
    }

    private static void DrawDecorPanelRadio(Raster r, Palette p)
    {
        DecorPanel(r, 3, 8, 26, 18, p.MetalDark, p.EdgeDark, p.Metal);

        // Speaker grille on the left.
        r.Fill(5, 10, 10, 14, p.Dark);
        r.Outline(5, 10, 10, 14, p.Seam);
        for (int y = 11; y <= 22; y += 2)
        for (int x = 6; x <= 13; x += 2)
            r.Blend(x, y, p.Metal, 0.65f);
        r.HLineBlend(6, 22, 8, p.MetalLight, 0.35f);

        // Tuning screen.
        r.Fill(17, 17, 10, 6, p.Dark);
        r.Outline(17, 17, 10, 6, p.Seam);
        r.Fill(18, 18, 8, 4, p.Glass);
        r.HLineBlend(18, 20, 8, p.Green, 0.45f);
        r.VLine(21, 18, 4, p.GreenBright);
        r.VLine(23, 18, 4, p.Green);
        r.Set(24, 20, p.GreenBright);

        // Knobs and switches.
        for (int i = 0; i < 3; i++)
        {
            float cx = 18.5f + i * 4.2f;
            r.Disc(cx, 12.5f, 2.2f, p.EdgeDark);
            r.Disc(cx, 12.5f, 1.6f, p.Metal);
            r.Set((int)Math.Floor(cx), 13, p.MetalLight);
            r.Set((int)Math.Floor(cx), 12, p.EdgeDark);
        }
        r.Set(6, 23, p.Amber);
        r.Set(8, 23, p.Green);
        r.Set(10, 23, p.Red);

        // Handle / top rail and feet.
        r.HLine(5, 25, 22, p.Metal);
        r.HLineBlend(5, 26, 22, p.MetalLight, 0.35f);
        r.Fill(6, 7, 3, 2, p.EdgeDark);
        r.Fill(23, 7, 3, 2, p.EdgeDark);
        DecorGrime(r, p, 6, 8, 20, 111);
    }

    private static void DrawDecorNoticeboard(Raster r, Palette p)
    {
        Col wood = Col.Hex("#5a4029");
        Col woodDark = Col.Hex("#35261a");
        Col cork = Col.Hex("#70593c");
        DecorPanel(r, 3, 5, 26, 22, wood, p.EdgeDark, wood);
        r.Fill(5, 7, 22, 18, cork);
        r.Outline(5, 7, 22, 18, woodDark);
        for (int i = 0; i < 20; i++)
        {
            int sx = 6 + Hash(i, 4, 151) % 20;
            int sy = 8 + Hash(i, 4, 152) % 16;
            r.Blend(sx, sy, woodDark, 0.35f);
        }

        // Paper pins.
        DrawPinnedPaper(r, p, 7, 12, 8, 10, 7, p.Paper);
        DrawPinnedPaper(r, p, 16, 9, 8, 12, 13, Col.Mix(p.Paper, p.HazardLight, 0.28f));
        r.Fill(18, 20, 4, 3, p.RedDark);
        r.Set(19, 21, p.Red);
        r.HLine(8, 18, 6, p.PaperInk);
        r.HLine(8, 16, 5, p.PaperDark);
        r.HLine(8, 14, 6, p.PaperDark);
        r.HLine(17, 18, 6, p.PaperInk);
        r.HLine(17, 16, 4, p.PaperDark);
        r.HLine(17, 13, 6, p.PaperDark);
        r.HLine(17, 11, 5, p.PaperDark);
        r.Set(10, 21, p.Red);
        r.Set(20, 20, p.Green);
        r.Set(19, 21, p.Red);
        r.Set(20, 22, p.PaperDark);

        DecorBolts(r, p, 4, 6, 24, 20);
    }

    private static void DrawPinnedPaper(Raster r, Palette p, int x, int y, int w, int h, int seed, Col paper)
    {
        r.Fill(x, y, w, h, paper);
        r.Outline(x, y, w, h, p.Seam);
        r.HLineBlend(x + 1, y + h - 2, w - 2, Col.Hex("#f0ead8"), 0.42f);
        // Dog-ear corner.
        r.Set(x + w - 1, y + h - 1, p.PaperDark);
        r.Set(x + w - 2, y + h - 1, p.PaperDark);
        r.Set(x + w - 1, y + h - 2, p.PaperDark);
    }

    private static void DrawDecorCabinetMedical(Raster r, Palette p)
    {
        Col enamel = Col.Mix(p.Paper, p.BodyLight, 0.30f);
        Col enamelDark = Col.Mix(p.Metal, p.BodyDark, 0.35f);
        DecorPanel(r, 7, 4, 18, 24, enamel, p.EdgeDark, Col.Hex("#e2ece9"));
        r.Fill(9, 7, 14, 18, p.Glass);
        r.Outline(9, 7, 14, 18, p.Seam);

        // Glass reflections and interior shelves.
        r.Line(10f, 22f, 13f, 25f, p.MetalLight, 1);
        r.Line(11f, 20f, 14f, 23f, p.MetalLight, 1);
        r.HLineBlend(10, 16, 12, p.Metal, 0.55f);
        r.HLineBlend(10, 11, 12, p.Metal, 0.55f);
        r.VLine(9, 7, 18, p.Metal);
        r.VLine(22, 7, 18, p.Seam);

        // Medical supplies inside.
        r.Fill(11, 17, 3, 5, p.RedDark);
        r.Fill(11, 19, 3, 2, p.Red);
        r.Fill(15, 18, 2, 4, p.Green);
        r.Fill(18, 17, 3, 5, p.Paper);
        r.Fill(11, 12, 4, 3, p.Amber);
        r.Fill(16, 12, 4, 4, p.Paper);
        r.Fill(16, 13, 4, 1, p.Red);

        // Red cross plate on top and handle on the right.
        r.Fill(13, 25, 6, 2, p.Red);
        r.Fill(15, 24, 2, 4, p.Red);
        r.Fill(13, 25, 6, 1, p.RedDark);
        r.VLine(24, 13, 6, p.MetalDark);
        r.VLine(25, 14, 5, p.MetalLight);

        // Status LED and wear.
        r.Set(8, 26, p.Green);
        r.Set(8, 25, p.GreenBright);
        DecorGrime(r, p, 8, 4, 16, 161);
    }

    private static void DrawDecorClock(Raster r, Palette p)
    {
        r.Disc(16f, 16f, 11.5f, p.EdgeDark);
        r.Disc(16f, 16f, 10f, p.MetalDark);
        r.DiscBlend(16f, 16.8f, 9.2f, p.Metal, 0.70f);
        r.Disc(16f, 16f, 8.2f, p.Paper);
        r.DiscBlend(16f, 16f, 7.2f, p.PaperDark, 0.22f);
        r.DiscBlend(15f, 17f, 5f, p.Paper, 0.35f);

        // 12 hour ticks.
        for (int i = 0; i < 12; i++)
        {
            float a = i * 30f * (float)Math.PI / 180f;
            int tx = (int)Math.Floor(16f + Math.Cos(a) * 6.5f);
            int ty = (int)Math.Floor(16f + Math.Sin(a) * 6.5f);
            bool major = i % 3 == 0;
            r.Set(tx, ty, major ? p.EdgeDark : p.PaperInk);
            if (major)
            {
                r.Set((int)Math.Floor(16f + Math.Cos(a) * 5.6f),
                    (int)Math.Floor(16f + Math.Sin(a) * 5.6f), p.EdgeDark);
            }
        }

        // Hands at roughly 10:10.
        r.Line(16f, 16f, 11.5f, 20.5f, p.EdgeDark, 2);
        r.Line(16f, 16f, 21.5f, 20.5f, p.Red, 2);
        r.Disc(16f, 16f, 1.5f, p.EdgeDark);
        r.Set(16, 16, p.MetalLight);

        // Rim bolts and scuff.
        r.Set(6, 16, p.MetalLight);
        r.Set(26, 16, p.MetalLight);
        r.Set(16, 6, p.Metal);
        r.Set(16, 26, p.Metal);
        r.Blend(22, 25, p.EdgeDark, 0.42f);
        DecorGrime(r, p, 10, 5, 12, 171);
    }

    private static void DrawDecorSpeaker(Raster r, Palette p)
    {
        // Wall bracket.
        r.Fill(10, 3, 12, 5, p.MetalDark);
        r.Outline(10, 3, 12, 5, p.EdgeDark);
        r.Set(12, 5, p.MetalLight);
        r.Set(19, 5, p.MetalLight);

        // Enclosure.
        DecorPanel(r, 7, 7, 18, 21, p.MetalDark, p.EdgeDark, p.Metal);
        r.Fill(9, 9, 14, 16, p.BodyDark);
        r.Outline(9, 9, 14, 16, p.Seam);

        // Speaker cone.
        r.Disc(16f, 17.5f, 6.5f, p.EdgeDark);
        r.Disc(16f, 17.5f, 5.6f, p.MetalDark);
        r.Disc(16f, 17.5f, 4.2f, p.Dark);
        r.Disc(16f, 17.5f, 2.7f, p.MetalDark);
        r.Disc(16f, 17.5f, 1.4f, p.Metal);
        r.Set(16, 21, p.MetalLight);
        r.HLineBlend(12, 22, 8, p.Metal, 0.35f);

        // Grille bars.
        for (int x = 11; x <= 21; x += 2)
            r.VLineBlend(x, 13, 9, p.EdgeDark, 0.36f);
        r.HLineBlend(11, 17, 10, p.EdgeDark, 0.42f);

        // Status LED and sound arcs.
        r.Set(9, 10, p.Green);
        r.Set(10, 10, p.GreenBright);
        r.Set(24, 23, p.Amber);
        r.Set(26, 25, p.Amber);
        r.Set(27, 22, p.Amber);
        r.Set(29, 26, p.Amber);
        r.Blend(26, 19, p.Amber, 0.45f);
        DecorGrime(r, p, 9, 7, 14, 181);
    }
}
