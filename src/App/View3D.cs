using System;
using System.Collections.Generic;
using RbiSeason.Nes;

namespace RbiSeason.App
{
    /// <summary>
    /// The 3D view of a running cartridge: the same picture from the same camera, with every figure turned into a solid and the ballpark given relief.
    /// It only listens to the console; the game itself does not know about it.
    /// </summary>
    sealed class View3D
    {
        readonly App app; readonly Machine m; readonly SpriteTap tap; readonly BatView bat; readonly byte[] relief = new byte[256 * 240], blank = new byte[256 * 240]; readonly int[] camX = new int[3], camY = new int[3];
        readonly Dictionary<Picture, SpriteImage> images = new Dictionary<Picture, SpriteImage>(); readonly List<Solid> solids = new List<Solid>();

        public View3D(App a, Machine machine) { app = a; m = machine; tap = new SpriteTap(m); bat = new BatView(m); }
        /// <summary>The console's picture of the ballpark, when the game is not played in the cartridge's own.</summary>
        public ParkPicture Park;
        public SpriteTap Tap { get { return tap; } } public BatView Bat { get { return bat; } } public BatView.Scene Scene { get { return bat.Now; } }

        /// <summary>Call before a console frame: skip is true when nobody will see it.</summary>
        public void Before(bool skip) { tap.Enabled = !skip; }
        /// <summary>Call after every console frame.</summary>
        public void After() { for (int i = 2; i > 0; i--) { camX[i] = camX[i - 1]; camY[i] = camY[i - 1]; } camX[0] = FieldMap.CamX(m.Ram); camY[0] = FieldMap.CamY(m.Ram); }

        public void Draw(float[] box, int w, int h)
        {
            bat.Update(); bool depth = bat.Now == BatView.Scene.Batting || bat.Now == BatView.Scene.Field; byte[] r = blank; if (bat.Now == BatView.Scene.Batting) { Batting(); r = relief; } else if (bat.Now == BatView.Scene.Field) { if (Field()) r = relief; } else if (bat.Now == BatView.Scene.Board && Field()) r = relief;
            solids.Clear(); if (tap.Visible) for (int i = 0; i < tap.Shown.Length; i++) Add(tap.Shown[i], i, depth); app.Dio.Draw(m.Ppu.Under, r, m.Ppu.ShownPal, solids, box, w, h);
        }

        SpriteImage Image(Picture p)
        {
            SpriteImage s; if (images.TryGetValue(p, out s)) return s; if (images.Count > 3000) images.Clear(); s = new SpriteImage(); s.W = p.Width; s.H = p.Height; s.Px = p.Pix; images[p] = s; return s;
        }

        void Add(Figure f, int rank, bool depth)
        {
            Picture p = f.Pic; if (Diorama.Plain)
            {   // exactly what the console drew, clipped pieces left out
                List<Piece> l = new List<Piece>(); for (int i = 0; i < f.Raw.Pieces.Length; i++) if (SpriteTap.Drawn(f, i)) l.Add(f.Raw.Pieces[i]); if (l.Count == 0) return; p = l.Count == f.Raw.Pieces.Length ? f.Raw : SpriteTap.Compose(m.Cart.Chr, l.ToArray());
            }
            if (p.Width == 0 || p.Height == 0) return; Solid s = new Solid(); s.Im = Image(p); s.Key = p.Key; s.X = f.SX - p.AnchorX; s.Y = f.SY - p.AnchorY; double foot = f.SY; s.Order = 1900 - rank * 40;       // who covers whom is the cartridge's own order, in every view
            bool figure = f.Kind == SpriteKind.Batter || f.Kind == SpriteKind.Runner || f.Kind == SpriteKind.Pitcher || f.Kind == SpriteKind.Catcher || f.Kind == SpriteKind.Fielder || f.Kind == SpriteKind.Umpire;
            if (Diorama.Plain || !depth || f.Fixed || !figure && f.Kind != SpriteKind.Ball) { s.Flat = true; s.Shadow = false; solids.Add(s); return; }
            if (f.Kind == SpriteKind.Ball) { s.Deep = Math.Max(.8, p.Width * .32); s.Shadow = false; s.Tilt = f.Field ? .5 : .42; solids.Add(s); return; }
            if (f.Field) { s.Deep = 2.4; s.Tilt = .5; } else { s.Deep = p.Height > 30 ? 5 : f.Kind == SpriteKind.Catcher ? 5 : 3; s.Tilt = .42; }
            s.Lift = Math.Max(0, foot - (s.Y + p.Height)); if (s.Lift < 2) s.Lift = 0; solids.Add(s);
        }

        // ------------------------------------------------------------------ relief

        /// <summary>Batting screen: three windows in a black frame, boxes of lettering, bases and plate a little above the ground.</summary>
        void Batting()
        {
            Array.Clear(relief, 0, relief.Length); byte[] u = m.Ppu.Under; foreach (BatView.Layer l in bat.Batting)
            {
                if (!l.Shown) continue; if (l == bat.Mask) { for (int i = 0; i < relief.Length; i++) if (l.Px[i] != 255) relief[i] = Diorama.Text; continue; }
                if (l.Text) { for (int y = l.Y; y < l.Y + l.H; y++) for (int x = l.X; x < l.X + l.W; x++) relief[y * 256 + x] = Diorama.Text; }
            }
            Bags(u, 0, 70, 60, 110); Bags(u, 186, 256, 60, 110); Bags(u, 100, 156, 24, 76); Bags(u, 108, 148, 190, 210);
        }
        /// <summary>White areas wider than a chalk line: bases, pitcher's plate, home plate.</summary>
        void Bags(byte[] u, int x0, int x1, int y0, int y1)
        {
            byte[] c = m.Ppu.ShownPal; bool[] white = new bool[16]; for (int i = 0; i < 16; i++) { int v = c[(i & 3) == 0 ? 0 : i] & 63; white[i] = v == 0x20 || v == 0x30; }
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) if (white[u[y * 256 + x] & 15]) { int n = 1; while (x + n < x1 && white[u[y * 256 + x + n] & 15]) n++; if (n >= 5) for (int i = 0; i < n; i++) if (relief[y * 256 + x + i] == 0) relief[y * 256 + x + i] = 6; x += n; }
        }

        /// <summary>Field: finds where the camera stands by laying the decoded ballpark over the live picture. False when this is no picture of the ballpark.</summary>
        bool Field()
        {
            if (Park != null) { if (Park.Shown) Buffer.BlockCopy(Park.Raised, 0, relief, 0, relief.Length); return Park.Shown; }
            Park k = app.Park; if (bat.Now == BatView.Scene.Field) k.Map.Update(m); else k.Map.Update(m.Ram); byte[] u = m.Ppu.Under; int best = -1, bx = 0, by = 0; bool between = false;
            for (int i = 0; i < 4; i++)
            {
                int cx = i < 3 ? camX[i] : FieldMap.BetweenX, cy = i < 3 ? 480 - camY[i] : FieldMap.BetweenRow; if (i > 0 && i < 3 && camX[i] == camX[i - 1] && camY[i] == camY[i - 1]) continue; if (cx < 0 || cy < 0 || cx > FieldMap.W - 256 || cy > FieldMap.H - 240) continue;
                int n = 0; for (int y = 10; y < 230; y += 3) { int a = y * 256, b = (cy + y) * FieldMap.W + cx; for (int x = 10 + y % 5; x < 246; x += 5) if (Same(u[a + x], k.Map.Pix[b + x])) n++; } if (n > best) { best = n; bx = cx; by = cy; between = i == 3; }
            }
            if (best < 74 * 48 * .62) return false; int l = 999, t = 999, r = -1, d = -1; for (int y = 0; y < 240; y++)
            {
                int a = y * 256, b = (by + y) * FieldMap.W + bx; for (int x = 0; x < 256; x++)
                {
                    if (Same(u[a + x], k.Map.Pix[b + x])) { relief[a + x] = k.Relief[b + x]; continue; } relief[a + x] = k.Relief[b + x] == Diorama.Text ? Diorama.Text : (byte)0;
                    if (between && k.Map.Zones[b + x] == (byte)Zone.Ground) { l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); d = Math.Max(d, y); }
                }
            }
            if (r >= 0) for (int y = t; y <= d; y++) for (int x = l; x <= r; x++) relief[y * 256 + x] = Diorama.Text; return true;       // the table of totals between innings
        }
        static bool Same(byte a, byte b) { return a == b || ((a | b) & 3) == 0; }
    }

    /// <summary>The cartridge's ballpark with a height for every pixel, shared by all games. Also the moving picture behind the menus.</summary>
    sealed class Park
    {
        public readonly FieldMap Map; public readonly byte[] Relief = new byte[FieldMap.W * FieldMap.H]; readonly byte[] under = new byte[256 * 240], raised = new byte[256 * 240]; readonly List<Solid> none = new List<Solid>();
        public Park(byte[] rom)
        {
            Map = new FieldMap(new Cart(rom)); const int W = FieldMap.W, H = FieldMap.H; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    int i = y * W + x, v = 0; switch ((Zone)Map.Zones[i])
                    {
                        case Zone.Wall: v = 26; break; case Zone.WallTop: v = 30; break; case Zone.Crowd: v = 22; break; case Zone.Rail: v = 26; break; case Zone.Pole: v = 30; break; case Zone.SideWall: v = 24; break; case Zone.SideTop: v = 28; break; case Zone.Dugout: v = 6; break;
                        case Zone.Board: case Zone.Sky: case Zone.Eye: case Zone.Light: case Zone.Flag: v = Diorama.Text; break;       // far away or lettering: left alone
                    }
                    Relief[i] = (byte)v;
                }
            // the four bags and the pitcher's plate, field coordinates
            int[] bag = { 384, 96, 495, 153, 384, 209, 273, 153, 384, 154 }; for (int b = 0; b < bag.Length; b += 2) for (int y = -3; y <= 3; y++) { int row = H - bag[b + 1] + y, run = 0; for (int x = bag[b] - 9; x <= bag[b] + 9; x++) { if ((Map.Pix[row * W + x] & 3) == 1) { run++; continue; } if (run >= 3 && run < 9) for (int k = 1; k <= run; k++) Relief[row * W + x - k] = 7; run = 0; } }
        }

        /// <summary>A slow look around the outfield, dimmed so that menus stay readable.</summary>
        public void Backdrop(App app, int w, int h)
        {
            double t = app.Time * .035, x = 256 + Math.Sin(t) * 150, y = 196 + Math.Sin(t * .61 + 1) * 34; int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y); for (int r = 0; r < 240; r++) { Buffer.BlockCopy(Map.Pix, (cy + r) * FieldMap.W + cx, under, r * 256, 256); Buffer.BlockCopy(Relief, (cy + r) * FieldMap.W + cx, raised, r * 256, 256); }
            double k = Math.Max(w / 252.0, h / 220.0); app.Dio.Dim = .42f; app.Dio.Draw(under, raised, Map.Palette, none, new float[] { (float)(-(1 + x - cx) * k), (float)((h - 224 * k) / 2 - (y - cy) * k), (float)(256 * k), (float)(224 * k) }, w, h); app.Dio.Dim = 1;
        }
    }
}
