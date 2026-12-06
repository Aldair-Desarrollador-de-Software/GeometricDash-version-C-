using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace PulseDash
{
    public enum GameState { AgeGate, Menu, Playing, Paused, Dead, Won }

    class Particle
    {
        public float X, Y, VX, VY, Life, MaxLife, Size;
        public Color Color;
        public bool Falls;
    }

    public class GameForm : Form
    {
        // ---------- Constantes del juego ----------
        const int W = 800;
        const int H = 450;
        const int Tile = LevelBuilder.Tile;
        const int GroundY = LevelBuilder.GroundY;
        const float PlayerScreenX = 150f;
        const float PlayerSize = 40f;
        const float Speed = 360f;      // velocidad de avance (px/s)
        const float Grav = 2600f;      // gravedad (px/s^2)
        const float JumpVel = -820f;   // impulso del salto (px/s)
        const float Step = 1f / 60f;   // paso fijo de simulacion

        // ---------- Estado ----------
        GameState state = GameState.AgeGate;
        Timer timer;
        Stopwatch clock;
        double lastTime;
        double acc;

        List<Obstacle> level;
        float endX;
        float dist;
        float py, vy, angle;
        bool grounded;
        bool jumpHeld;
        bool inputLatched;
        int attempt;
        int bestPercent;
        float deadTimer;
        float levelTime;
        float menuTime;
        float bgScroll;
        float trailTimer;
        List<Particle> particles = new List<Particle>();
        Random rnd = new Random();

        // ---------- Audio ----------
        SoundPlayer music;
        SoundPlayer deathSnd;
        bool musicOn = true;

        // ---------- Aspecto (paletas minimalistas) ----------
        readonly Color[] bgs = new Color[]
        {
            Color.FromArgb(14, 17, 34),
            Color.FromArgb(28, 14, 38),
            Color.FromArgb(10, 32, 30),
            Color.FromArgb(36, 24, 12)
        };
        readonly Color[] accents = new Color[]
        {
            Color.FromArgb(0, 229, 255),
            Color.FromArgb(255, 77, 157),
            Color.FromArgb(124, 255, 178),
            Color.FromArgb(255, 179, 71)
        };
        Color curBg = Color.FromArgb(14, 17, 34);
        Color curAccent = Color.FromArgb(0, 229, 255);

        Font fontTitle = new Font("Segoe UI", 44f, FontStyle.Bold);
        Font fontBig = new Font("Segoe UI", 24f, FontStyle.Bold);
        Font fontMid = new Font("Segoe UI", 15f, FontStyle.Regular);
        Font fontSmall = new Font("Segoe UI", 11f, FontStyle.Regular);

        // ---------- Botones de la pantalla de edad ----------
        Rectangle yesBtn = new Rectangle(140, 260, 250, 54);
        Rectangle noBtn = new Rectangle(410, 260, 250, 54);
        bool hoverYes, hoverNo;

        public GameForm()
        {
            Text = "PULSE DASH";
            ClientSize = new Size(W, H);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.Black;
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

            level = LevelBuilder.Build(out endX);
            LoadBest();

            try
            {
                music = new SoundPlayer(AudioSynth.BuildMusic());
                music.Load();
                deathSnd = new SoundPlayer(AudioSynth.BuildDeathSound());
                deathSnd.Load();
            }
            catch (Exception)
            {
                music = null;
                deathSnd = null;
            }

            ResetPlayer();

            clock = Stopwatch.StartNew();
            timer = new Timer();
            timer.Interval = 10;
            timer.Tick += OnTick;
            timer.Start();
        }

        // =====================================================
        //  Bucle principal (paso fijo a 60 Hz)
        // =====================================================
        void OnTick(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            double frame = now - lastTime;
            lastTime = now;
            if (frame > 0.1)
            {
                frame = 0.1;
            }
            acc += frame;
            while (acc >= Step)
            {
                GameUpdate(Step);
                acc -= Step;
            }
            Invalidate();
        }

        void GameUpdate(float dt)
        {
            if (state == GameState.Paused)
            {
                return;
            }

            menuTime += dt;
            if (state == GameState.Menu || state == GameState.AgeGate)
            {
                bgScroll += Speed * 0.6f * dt;
            }
            else
            {
                bgScroll = dist;
            }

            UpdateTheme();
            UpdateParticles(dt);

            if (state == GameState.Playing)
            {
                PlayStep(dt);
            }
            else if (state == GameState.Dead)
            {
                deadTimer += dt;
                if (deadTimer >= 1.0f)
                {
                    StartAttempt();
                }
            }
        }

        float Progress()
        {
            float p = dist / endX;
            if (p < 0f) p = 0f;
            if (p > 1f) p = 1f;
            return p;
        }

        void UpdateTheme()
        {
            int idx;
            if (state == GameState.Menu || state == GameState.AgeGate)
            {
                idx = (int)(menuTime / 4f) % 4;
            }
            else
            {
                idx = Math.Min(3, (int)(Progress() * 4f));
            }
            curBg = Lerp(curBg, bgs[idx], 0.08f);
            curAccent = Lerp(curAccent, accents[idx], 0.08f);
        }

        // =====================================================
        //  Logica del jugador
        // =====================================================
        void ResetPlayer()
        {
            dist = 0f;
            py = GroundY - PlayerSize;
            vy = 0f;
            angle = 0f;
            grounded = true;
            levelTime = 0f;
            trailTimer = 0f;
        }

        void StartAttempt()
        {
            ResetPlayer();
            particles.Clear();
            attempt++;
            deadTimer = 0f;
            state = GameState.Playing;
            PlayMusic();
        }

        void NewGame()
        {
            attempt = 0;
            jumpHeld = false;
            inputLatched = true;
            StartAttempt();
        }

        void ShowMenu()
        {
            state = GameState.Menu;
            menuTime = 0f;
            particles.Clear();
            ResetPlayer();
            PlayMusic();
        }

        void PlayStep(float dt)
        {
            levelTime += dt;
            dist += Speed * dt;

            if (jumpHeld && grounded)
            {
                vy = JumpVel;
                grounded = false;
            }

            float prevBottom = py + PlayerSize;
            vy += Grav * dt;
            py += vy * dt;
            grounded = false;

            float worldX = dist + PlayerScreenX;

            // Aterrizar sobre bloques
            for (int i = 0; i < level.Count; i++)
            {
                Obstacle o = level[i];
                if (o.X > worldX + 80f) break;
                if (o.X + o.Width < worldX - 10f) continue;
                if (o.Kind != ObstacleKind.Block) continue;

                bool overH = worldX + 4f < o.X + o.Width && worldX + PlayerSize - 4f > o.X;
                if (overH && vy >= 0f && prevBottom <= o.Y + 12f && py + PlayerSize > o.Y)
                {
                    py = o.Y - PlayerSize;
                    vy = 0f;
                    grounded = true;
                }
            }

            // Suelo
            if (py + PlayerSize >= GroundY)
            {
                py = GroundY - PlayerSize;
                vy = 0f;
                grounded = true;
            }

            // Colisiones mortales (hitbox del jugador un poco mas pequena: mas justo)
            float pl = worldX + 5f;
            float pr = worldX + PlayerSize - 5f;
            float pt = py + 5f;
            float pb = py + PlayerSize - 5f;

            for (int i = 0; i < level.Count; i++)
            {
                Obstacle o = level[i];
                if (o.X > worldX + 80f) break;
                if (o.X + o.Width < worldX - 10f) continue;

                float sl, sr, st, sb;
                if (o.Kind == ObstacleKind.Spike)
                {
                    sl = o.X + 12f;
                    sr = o.X + o.Width - 12f;
                    st = o.Y + 14f;
                    sb = o.Y + o.Height;
                }
                else
                {
                    sl = o.X;
                    sr = o.X + o.Width;
                    st = o.Y;
                    sb = o.Y + o.Height;
                }

                if (pr > sl && pl < sr && pb > st && pt < sb)
                {
                    Die();
                    return;
                }
            }

            // Rotacion del cubo
            if (grounded)
            {
                float snapped = (float)(Math.Round(angle / 90.0) * 90.0);
                angle += (snapped - angle) * 0.45f;
            }
            else
            {
                angle += 300f * dt;
            }

            // Estela
            trailTimer += dt;
            if (trailTimer >= 0.035f)
            {
                trailTimer = 0f;
                Particle t = new Particle();
                t.X = PlayerScreenX + 4f;
                t.Y = grounded ? py + PlayerSize - 3f - (float)rnd.NextDouble() * 8f : py + PlayerSize / 2f;
                t.VX = -Speed * 0.8f;
                t.VY = 0f;
                t.Size = 5f;
                t.MaxLife = 0.35f;
                t.Life = 0.35f;
                t.Color = curAccent;
                particles.Add(t);
            }

            if (dist >= endX)
            {
                Win();
            }
        }

        void Die()
        {
            state = GameState.Dead;
            deadTimer = 0f;

            int pct = (int)(Progress() * 100f);
            if (pct > 99) pct = 99;
            if (pct > bestPercent)
            {
                bestPercent = pct;
                SaveBest();
            }

            float cx = PlayerScreenX + PlayerSize / 2f;
            float cy = py + PlayerSize / 2f;
            for (int i = 0; i < 26; i++)
            {
                double ang = rnd.NextDouble() * Math.PI * 2.0;
                float sp = 120f + (float)rnd.NextDouble() * 420f;
                Particle p = new Particle();
                p.X = cx;
                p.Y = cy;
                p.VX = (float)Math.Cos(ang) * sp;
                p.VY = (float)Math.Sin(ang) * sp - 120f;
                p.MaxLife = 0.6f + (float)rnd.NextDouble() * 0.5f;
                p.Life = p.MaxLife;
                p.Size = 5f + (float)rnd.NextDouble() * 8f;
                p.Color = (i % 2 == 0) ? Color.White : curAccent;
                p.Falls = true;
                particles.Add(p);
            }

            if (musicOn && deathSnd != null)
            {
                try { deathSnd.Play(); }
                catch (Exception) { }
            }
        }

        void Win()
        {
            state = GameState.Won;
            if (bestPercent < 100)
            {
                bestPercent = 100;
                SaveBest();
            }

            for (int i = 0; i < 90; i++)
            {
                Particle p = new Particle();
                p.X = (float)rnd.NextDouble() * W;
                p.Y = 120f + (float)rnd.NextDouble() * 200f;
                p.VX = ((float)rnd.NextDouble() - 0.5f) * 160f;
                p.VY = -80f - (float)rnd.NextDouble() * 260f;
                p.MaxLife = 1.5f + (float)rnd.NextDouble() * 1.5f;
                p.Life = p.MaxLife;
                p.Size = 5f + (float)rnd.NextDouble() * 8f;
                p.Color = (i % 2 == 0) ? Color.White : curAccent;
                p.Falls = true;
                particles.Add(p);
            }
        }

        void UpdateParticles(float dt)
        {
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                Particle p = particles[i];
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    particles.RemoveAt(i);
                    continue;
                }
                if (p.Falls)
                {
                    p.VY += 1400f * dt;
                }
                p.X += p.VX * dt;
                p.Y += p.VY * dt;
            }
        }

        // =====================================================
        //  Entrada (teclado y mouse)
        // =====================================================
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            Keys k = e.KeyCode;
            bool jumpKey = (k == Keys.Space || k == Keys.Up || k == Keys.W);

            if (k == Keys.M)
            {
                ToggleMusic();
                return;
            }

            switch (state)
            {
                case GameState.AgeGate:
                    if (k == Keys.S)
                    {
                        ShowMenu();
                    }
                    else if (k == Keys.N || k == Keys.Escape)
                    {
                        Close();
                    }
                    break;

                case GameState.Menu:
                    if (jumpKey || k == Keys.Enter)
                    {
                        NewGame();
                    }
                    else if (k == Keys.Escape)
                    {
                        Close();
                    }
                    break;

                case GameState.Playing:
                    if (jumpKey)
                    {
                        if (!inputLatched) jumpHeld = true;
                    }
                    else if (k == Keys.P)
                    {
                        state = GameState.Paused;
                    }
                    else if (k == Keys.Escape)
                    {
                        ShowMenu();
                    }
                    break;

                case GameState.Paused:
                    if (k == Keys.P || k == Keys.Enter || jumpKey)
                    {
                        jumpHeld = false;
                        inputLatched = true;
                        state = GameState.Playing;
                    }
                    else if (k == Keys.Escape)
                    {
                        ShowMenu();
                    }
                    break;

                case GameState.Dead:
                    if (jumpKey && deadTimer > 0.3f)
                    {
                        jumpHeld = false;
                        inputLatched = true;
                        StartAttempt();
                    }
                    else if (k == Keys.Escape)
                    {
                        ShowMenu();
                    }
                    break;

                case GameState.Won:
                    if (jumpKey || k == Keys.Enter)
                    {
                        NewGame();
                    }
                    else if (k == Keys.Escape)
                    {
                        ShowMenu();
                    }
                    break;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            Keys k = e.KeyCode;
            if (k == Keys.Space || k == Keys.Up || k == Keys.W)
            {
                jumpHeld = false;
                inputLatched = false;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            switch (state)
            {
                case GameState.AgeGate:
                    if (yesBtn.Contains(e.Location))
                    {
                        ShowMenu();
                    }
                    else if (noBtn.Contains(e.Location))
                    {
                        Close();
                    }
                    break;

                case GameState.Menu:
                    NewGame();
                    break;

                case GameState.Playing:
                    if (!inputLatched) jumpHeld = true;
                    break;

                case GameState.Paused:
                    jumpHeld = false;
                    inputLatched = true;
                    state = GameState.Playing;
                    break;

                case GameState.Dead:
                    if (deadTimer > 0.3f)
                    {
                        jumpHeld = false;
                        inputLatched = true;
                        StartAttempt();
                    }
                    break;

                case GameState.Won:
                    NewGame();
                    break;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                jumpHeld = false;
                inputLatched = false;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            hoverYes = yesBtn.Contains(e.Location);
            hoverNo = noBtn.Contains(e.Location);
            if (state == GameState.AgeGate && (hoverYes || hoverNo))
            {
                Cursor = Cursors.Hand;
            }
            else
            {
                Cursor = Cursors.Default;
            }
        }

        // Si la ventana pierde el foco durante la partida, se pausa sola
        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (state == GameState.Playing)
            {
                state = GameState.Paused;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            timer.Stop();
            if (music != null)
            {
                try { music.Stop(); }
                catch (Exception) { }
            }
        }

        // =====================================================
        //  Audio y datos guardados
        // =====================================================
        void PlayMusic()
        {
            if (music == null || !musicOn)
            {
                return;
            }
            try
            {
                music.Stop();
                music.PlayLooping();
            }
            catch (Exception) { }
        }

        void ToggleMusic()
        {
            musicOn = !musicOn;
            if (music == null)
            {
                return;
            }
            try
            {
                music.Stop();
                if (musicOn && state != GameState.Dead)
                {
                    music.PlayLooping();
                }
            }
            catch (Exception) { }
        }

        string BestPath()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PulseDash");
            return Path.Combine(dir, "best.txt");
        }

        void LoadBest()
        {
            try
            {
                string p = BestPath();
                if (File.Exists(p))
                {
                    int.TryParse(File.ReadAllText(p).Trim(), out bestPercent);
                }
            }
            catch (Exception)
            {
                bestPercent = 0;
            }
        }

        void SaveBest()
        {
            try
            {
                string p = BestPath();
                Directory.CreateDirectory(Path.GetDirectoryName(p));
                File.WriteAllText(p, bestPercent.ToString());
            }
            catch (Exception) { }
        }

        // =====================================================
        //  Dibujo
        // =====================================================
        static Color Lerp(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        static Color WithAlpha(Color c, int a)
        {
            if (a < 0) a = 0;
            if (a > 255) a = 255;
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        void DrawText(Graphics g, string text, Font f, Color c, float x, float y)
        {
            using (SolidBrush b = new SolidBrush(c))
            {
                g.DrawString(text, f, b, x, y);
            }
        }

        void DrawTextRight(Graphics g, string text, Font f, Color c, float xRight, float y)
        {
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Far;
                g.DrawString(text, f, b, new RectangleF(xRight - 400f, y, 400f, 40f), sf);
            }
        }

        void DrawCentered(Graphics g, string text, Font f, Color c, float y)
        {
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                g.DrawString(text, f, b, new RectangleF(0f, y, W, 100f), sf);
            }
        }

        void DrawButton(Graphics g, Rectangle r, string text, bool hover)
        {
            using (SolidBrush b = new SolidBrush(WithAlpha(curAccent, hover ? 110 : 45)))
            {
                g.FillRectangle(b, r);
            }
            using (Pen p = new Pen(curAccent, 2f))
            {
                g.DrawRectangle(p, r);
            }
            using (SolidBrush tb = new SolidBrush(Color.White))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(text, fontMid, tb, r, sf);
            }
        }

        void DrawOverlay(Graphics g, int alpha)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, 0, 0, 0)))
            {
                g.FillRectangle(b, 0, 0, W, H);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(curBg);

            DrawBackground(g);
            DrawGround(g);

            bool inLevel = (state == GameState.Playing || state == GameState.Paused ||
                            state == GameState.Dead || state == GameState.Won);

            if (inLevel)
            {
                DrawObstacles(g);
            }

            DrawParticles(g);

            if (inLevel && state != GameState.Dead)
            {
                DrawCube(g, PlayerScreenX, py, angle);
            }

            if (inLevel)
            {
                DrawHud(g);
            }

            switch (state)
            {
                case GameState.AgeGate:
                    DrawAgeGate(g);
                    break;
                case GameState.Menu:
                    DrawMenu(g);
                    break;
                case GameState.Paused:
                    DrawOverlay(g, 150);
                    DrawCentered(g, "PAUSA", fontTitle, Color.White, 140f);
                    DrawCentered(g, "Presiona P para continuar", fontMid, WithAlpha(Color.White, 210), 225f);
                    DrawCentered(g, "ESC: volver al men\u00FA", fontSmall, WithAlpha(Color.White, 150), 265f);
                    break;
                case GameState.Won:
                    DrawOverlay(g, 140);
                    DrawCentered(g, "\u00A1NIVEL COMPLETADO!", fontBig, Color.White, 120f);
                    DrawCentered(g, "Lo lograste en " + attempt + (attempt == 1 ? " intento" : " intentos"), fontMid, curAccent, 175f);
                    DrawCentered(g, "Presiona ESPACIO para jugar de nuevo", fontMid, WithAlpha(Color.White, 220), 225f);
                    break;
            }
        }

        void DrawBackground(Graphics g)
        {
            using (Pen lp = new Pen(WithAlpha(curAccent, 16), 1f))
            {
                float o = (bgScroll * 0.3f) % 100f;
                for (float x = -o; x < W; x += 100f)
                {
                    g.DrawLine(lp, x, 0f, x, GroundY);
                }
            }

            using (Pen sp = new Pen(WithAlpha(curAccent, 26), 2f))
            {
                float span = 1320f;
                for (int k = 0; k < 6; k++)
                {
                    float x = ((k * 220f - bgScroll * 0.15f) % span + span) % span - 140f;
                    float s = 60f + (k * 37) % 70;
                    float y = 50f + (k * 61) % 200;
                    g.DrawRectangle(sp, x, y, s, s);
                }
            }

            // Pulso al ritmo de la musica (120 BPM = un golpe cada 0.5 s)
            float t = (state == GameState.Menu || state == GameState.AgeGate) ? menuTime : levelTime;
            float phase = (t % 0.5f) / 0.5f;
            int a = (int)(26f * (1f - phase) * (1f - phase));
            using (SolidBrush pb = new SolidBrush(WithAlpha(curAccent, a)))
            {
                g.FillRectangle(pb, 0, 0, W, H);
            }
        }

        void DrawGround(Graphics g)
        {
            Color gc = Lerp(curBg, Color.Black, 0.35f);
            using (SolidBrush b = new SolidBrush(gc))
            {
                g.FillRectangle(b, 0, GroundY, W, H - GroundY);
            }
            using (Pen p = new Pen(curAccent, 3f))
            {
                g.DrawLine(p, 0, GroundY, W, GroundY);
            }
            using (Pen tp = new Pen(WithAlpha(curAccent, 50), 1f))
            {
                float off = bgScroll % Tile;
                for (float x = -off; x < W; x += Tile)
                {
                    g.DrawLine(tp, x, GroundY + 10f, x, GroundY + 18f);
                }
            }
        }

        void DrawObstacles(Graphics g)
        {
            using (SolidBrush spikeBrush = new SolidBrush(curAccent))
            using (SolidBrush blockBrush = new SolidBrush(WithAlpha(curAccent, 55)))
            using (Pen blockPen = new Pen(curAccent, 2.5f))
            using (Pen cellPen = new Pen(WithAlpha(curAccent, 70), 1f))
            {
                for (int i = 0; i < level.Count; i++)
                {
                    Obstacle o = level[i];
                    float sx = o.X - dist;
                    if (sx > W + 20f) break;
                    if (sx + o.Width < -20f) continue;

                    if (o.Kind == ObstacleKind.Spike)
                    {
                        PointF[] pts = new PointF[]
                        {
                            new PointF(sx, o.Y + o.Height),
                            new PointF(sx + o.Width / 2f, o.Y),
                            new PointF(sx + o.Width, o.Y + o.Height)
                        };
                        g.FillPolygon(spikeBrush, pts);
                    }
                    else
                    {
                        g.FillRectangle(blockBrush, sx, o.Y, o.Width, o.Height);
                        for (float cx = 0f; cx < o.Width; cx += Tile)
                        {
                            for (float cy = 0f; cy < o.Height; cy += Tile)
                            {
                                g.DrawRectangle(cellPen, sx + cx + 5f, o.Y + cy + 5f, Tile - 10f, Tile - 10f);
                            }
                        }
                        g.DrawRectangle(blockPen, sx, o.Y, o.Width, o.Height);
                    }
                }
            }
        }

        void DrawParticles(Graphics g)
        {
            for (int i = 0; i < particles.Count; i++)
            {
                Particle p = particles[i];
                int a = (int)(255f * p.Life / p.MaxLife);
                using (SolidBrush b = new SolidBrush(WithAlpha(p.Color, a)))
                {
                    g.FillRectangle(b, p.X - p.Size / 2f, p.Y - p.Size / 2f, p.Size, p.Size);
                }
            }
        }

        void DrawCube(Graphics g, float x, float y, float ang)
        {
            GraphicsState gs = g.Save();
            g.TranslateTransform(x + PlayerSize / 2f, y + PlayerSize / 2f);
            g.RotateTransform(ang);
            using (SolidBrush glow = new SolidBrush(WithAlpha(curAccent, 60)))
            {
                g.FillRectangle(glow, -26f, -26f, 52f, 52f);
            }
            g.FillRectangle(Brushes.White, -20f, -20f, 40f, 40f);
            using (SolidBrush inner = new SolidBrush(curAccent))
            {
                g.FillRectangle(inner, -10f, -10f, 20f, 20f);
            }
            g.Restore(gs);
        }

        void DrawHud(Graphics g)
        {
            float p = Progress();
            using (SolidBrush back = new SolidBrush(WithAlpha(Color.White, 40)))
            {
                g.FillRectangle(back, 120f, 20f, 560f, 8f);
            }
            using (SolidBrush fill = new SolidBrush(curAccent))
            {
                g.FillRectangle(fill, 120f, 20f, 560f * p, 8f);
            }
            DrawText(g, ((int)(p * 100f)) + "%", fontSmall, Color.White, 688f, 13f);
            DrawText(g, "Intento " + attempt, fontSmall, Color.White, 14f, 13f);
            DrawTextRight(g, "M\u00FAsica: " + (musicOn ? "ON" : "OFF") + "   (M)", fontSmall, WithAlpha(Color.White, 150), W - 14f, H - 28f);
        }

        void DrawAgeGate(Graphics g)
        {
            DrawOverlay(g, 110);
            DrawCentered(g, "PULSE DASH", fontTitle, Color.White, 50f);
            DrawCentered(g, "Contenido para mayores de 18 a\u00F1os", fontMid, curAccent, 140f);
            DrawCentered(g, "\u00BFConfirmas que tienes 18 a\u00F1os o m\u00E1s?", fontMid, Color.White, 190f);
            DrawButton(g, yesBtn, "[S]   S\u00ED, tengo 18+", hoverYes);
            DrawButton(g, noBtn, "[N]   No, salir", hoverNo);
            DrawCentered(g, "Al continuar aceptas jugar de forma responsable.", fontSmall, WithAlpha(Color.White, 140), 340f);
        }

        void DrawMenu(Graphics g)
        {
            DrawCentered(g, "PULSE DASH", fontTitle, Color.White, 34f);
            DrawCentered(g, "Salta, esquiva y llega al 100%", fontMid, WithAlpha(Color.White, 200), 104f);

            int a = (int)(170 + 85 * Math.Sin(menuTime * 4.0));
            DrawCentered(g, "Presiona ESPACIO para jugar", fontMid, WithAlpha(curAccent, a), 146f);

            // Cubo de demostracion saltando al ritmo
            float t = menuTime % 1.3f;
            float h = 0f;
            float ang = 0f;
            if (t < 0.63f)
            {
                h = 820f * t - 1300f * t * t;
                ang = 180f * t / 0.63f;
            }
            DrawCube(g, W / 2f - PlayerSize / 2f, GroundY - PlayerSize - h, ang);

            Color soft = WithAlpha(Color.White, 190);
            DrawCentered(g, "ESPACIO, FLECHA ARRIBA o CLIC: saltar (mant\u00E9n para repetir)", fontSmall, soft, 374f);
            DrawCentered(g, "P: pausa      M: m\u00FAsica      ESC: salir", fontSmall, soft, 396f);
            DrawCentered(g, "Mejor progreso: " + bestPercent + "%", fontSmall, curAccent, 418f);
        }
    }
}
