using System.Collections.Generic;
using RikshaRace.Logic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// The in-race HUD (rickshaw health, points with combo multiplier, speedometer, distance,
    /// pause button, score popups and damage warning) and the title, pause and results
    /// screens. Drawn with IMGUI on a reference where the short side is 1080 units, inset
    /// to the device's safe area so the camera cut-out never covers anything.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        public GameSession Session;

        private static readonly Color Gold = new Color(1f, 0.80f, 0.22f);
        private static readonly Color Teal = new Color(0.22f, 0.86f, 0.74f);
        private static readonly Color Danger = new Color(1f, 0.28f, 0.22f);
        private static readonly Color Panel = new Color(0.04f, 0.05f, 0.08f, 0.62f);
        private static readonly Color PanelEdge = new Color(1f, 1f, 1f, 0.10f);

        private const float PopupLife = 1.1f;
        private const float PauseButtonSize = 104f;

        private struct Popup
        {
            public string Title;
            public string Points;
            public Color Color;
            public float Born;
        }

        private readonly List<Popup> popups = new List<Popup>();
        private RunStats stats = new RunStats();
        private GameWorld trackedWorld;
        private float shownScore;
        private float hitFlash;
        private float scorePunch;

        private GUIStyle label;
        private Texture2D pixel;
        private Texture2D vignette;

        // Layout of the current frame, in reference units.
        private float scale = 1f;
        private Rect safe;

        public RunStats Stats => stats;

        private void Awake()
        {
            pixel = new Texture2D(1, 1);
            pixel.SetPixel(0, 0, Color.white);
            pixel.Apply();
            vignette = MakeVignette(128);
        }

        /// <summary>Feeds the HUD what happened this frame, for popups, flashes and run stats.</summary>
        public void OnFrame(GameSession.Frame frame)
        {
            SyncWorld();
            var multiplier = Session.World.Scoring.Multiplier;
            foreach (var e in frame.Events)
            {
                stats.Record(e, multiplier);
                switch (e.Type)
                {
                    case GameEventType.NearMiss:
                        Pop("NEAR MISS", e.Points, Teal);
                        break;
                    case GameEventType.JumpedOver:
                        Pop(e.Kind == ObstacleKind.Cow ? "COW HOP" : "AIRTIME", e.Points, Teal);
                        break;
                    case GameEventType.CleanRide:
                        Pop("CLEAN RIDE", e.Points, Gold);
                        break;
                    case GameEventType.Repaired:
                        Pop("REPAIRED", 0, new Color(0.45f, 0.9f, 0.35f));
                        break;
                    case GameEventType.Hit:
                        hitFlash = 1f;
                        Pop("CRASH", 0, Danger);
                        break;
                }
            }
        }

        /// <summary>Whether a touch at <paramref name="screenPos"/> (pixels, origin bottom-left) is on the pause button.</summary>
        public bool PauseButtonContains(Vector2 screenPos)
        {
            if (Session == null || (Session.Phase != Phase.Playing && Session.Phase != Phase.Paused)) return false;
            var guiPoint = new Vector2(screenPos.x, Screen.height - screenPos.y) / scale;
            var r = PauseButtonRect();
            r.xMin -= 24; r.xMax += 24; r.yMin -= 24; r.yMax += 24; // a forgiving touch target
            return r.Contains(guiPoint);
        }

        private void SyncWorld()
        {
            if (Session.World == trackedWorld) return;
            trackedWorld = Session.World;
            stats = new RunStats();
            popups.Clear();
            shownScore = 0f;
            hitFlash = 0f;
        }

        private void Pop(string title, int points, Color color)
        {
            popups.Add(new Popup { Title = title, Points = points > 0 ? $"+{points:N0}" : "", Color = color, Born = Time.unscaledTime });
            if (popups.Count > 4) popups.RemoveAt(0);
            if (points > 0) scorePunch = 1f;
        }

        private void Update()
        {
            if (Session == null) return;
            SyncWorld();
            var dt = Time.unscaledDeltaTime;
            // Roll the counter up to the real score so bonuses tick in rather than jump.
            var target = Session.World.Score;
            shownScore = Mathf.Min(target, Mathf.Lerp(shownScore, target, 1f - Mathf.Exp(-12f * dt)) + 1f);
            hitFlash = Mathf.Max(0f, hitFlash - dt * 3f);
            scorePunch = Mathf.Max(0f, scorePunch - dt * 4f);
            popups.RemoveAll(p => Time.unscaledTime - p.Born > PopupLife);
        }

        private void OnGUI()
        {
            if (Session == null) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false, clipping = TextClipping.Overflow };

            scale = Mathf.Min(Screen.width, Screen.height) / 1080f;
            var w = Screen.width / scale;
            var h = Screen.height / scale;
            var s = Screen.safeArea;
            safe = new Rect(s.x / scale, (Screen.height - s.yMax) / scale, s.width / scale, s.height / scale);
            safe = new Rect(safe.x + 28, safe.y + 24, safe.width - 56, safe.height - 48);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));

            var world = Session.World;
            DrawWarnings(world, w, h);

            switch (Session.Phase)
            {
                case Phase.Ready:
                    DrawTitle(w, h);
                    break;
                case Phase.Playing:
                    DrawRaceHud(world);
                    DrawPopups();
                    break;
                case Phase.Paused:
                    DrawRaceHud(world);
                    DrawPause(w, h);
                    break;
                case Phase.Over:
                    DrawResults(world, w, h);
                    break;
            }
        }

        // ---------- In-race HUD ----------

        private void DrawRaceHud(GameWorld world)
        {
            // Health, top left.
            var health = new Rect(safe.x, safe.y, 470, 112);
            Card(health);
            var f = 1f - world.Rickshaw.DamageFraction;
            Text(new Rect(health.x + 24, health.y + 14, 300, 40), "RICKSHAW", 28, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.7f));
            Text(new Rect(health.x + 24, health.y + 10, health.width - 48, 40), $"{Mathf.CeilToInt(f * 100)}%", 34, TextAnchor.UpperRight,
                f < 0.3f ? Danger : Color.white);
            SegmentBar(new Rect(health.x + 24, health.y + 60, health.width - 48, 30), f, HealthColor(f), 10);

            // Pause button, next to the health card.
            var pr = PauseButtonRect();
            Card(pr);
            Fill(new Rect(pr.x + 34, pr.y + 28, 12, 48), Color.white);
            Fill(new Rect(pr.x + 58, pr.y + 28, 12, 48), Color.white);

            // Points, top right.
            var points = new Rect(safe.xMax - 520, safe.y, 520, 150);
            Card(points);
            var punch = 1f + 0.12f * EaseOutBack(scorePunch);
            var size = Mathf.RoundToInt(76 * punch);
            Text(new Rect(points.x + 24, points.y + 2, points.width - 150, 100), $"{Mathf.FloorToInt(shownScore):N0}", size,
                TextAnchor.MiddleRight, Color.white);
            Text(new Rect(points.x + 24, points.y + 92, points.width - 150, 40), $"BEST {Mathf.Max(Session.Best, world.Score):N0}", 26,
                TextAnchor.UpperRight, new Color(1, 1, 1, 0.6f));

            // Multiplier badge with the combo timer draining underneath.
            var scoring = world.Scoring;
            var badge = new Rect(points.xMax - 116, points.y + 22, 92, 92);
            var hot = scoring.Multiplier > 1;
            Fill(badge, hot ? Gold : new Color(1, 1, 1, 0.12f));
            Text(badge, $"x{scoring.Multiplier}", 46, TextAnchor.MiddleCenter, hot ? new Color(0.1f, 0.08f, 0.02f) : Color.white, false);
            if (scoring.Combo > 0)
                Fill(new Rect(badge.x, badge.yMax + 8, badge.width * scoring.ComboTimeLeft / ScoreKeeper.ComboWindow, 8), Gold);

            // Speedometer, bottom right.
            var kmh = Mathf.RoundToInt(world.Speed * 3.6f);
            var gauge = new Rect(safe.xMax - 300, safe.yMax - 150, 300, 150);
            Card(gauge);
            Text(new Rect(gauge.x, gauge.y + 6, gauge.width - 100, 100), kmh.ToString(), 86, TextAnchor.MiddleRight, Color.white);
            Text(new Rect(gauge.xMax - 92, gauge.y + 50, 80, 40), "KM/H", 26, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.6f));
            var speedFraction = Mathf.InverseLerp(Tuning.StartSpeed * 0.5f, Tuning.MaxSpeed, world.Speed);
            SegmentBar(new Rect(gauge.x + 24, gauge.yMax - 38, gauge.width - 48, 16), speedFraction,
                Color.Lerp(Teal, Gold, speedFraction), 12);

            // Distance and clean-ride progress, bottom left.
            var dist = new Rect(safe.x, safe.yMax - 150, 330, 150);
            Card(dist);
            Text(new Rect(dist.x + 24, dist.y + 16, 300, 40), "DISTANCE", 26, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.6f));
            Text(new Rect(dist.x + 24, dist.y + 46, 300, 70), FormatDistance(world.Metres), 54, TextAnchor.UpperLeft, Color.white);
            Fill(new Rect(dist.x + 24, dist.yMax - 30, (dist.width - 48) * scoring.CleanDistance / ScoreKeeper.CleanRideDistance, 8),
                new Color(Gold.r, Gold.g, Gold.b, 0.85f));
        }

        private Rect PauseButtonRect() => new Rect(safe.x + 470 + 20, safe.y + 4, PauseButtonSize, PauseButtonSize);

        private void DrawPopups()
        {
            var cx = safe.center.x;
            for (var i = 0; i < popups.Count; i++)
            {
                var p = popups[i];
                var age = (Time.unscaledTime - p.Born) / PopupLife;
                var pop = EaseOutBack(Mathf.Clamp01(age * 5f));
                var alpha = 1f - Mathf.Clamp01((age - 0.6f) / 0.4f);
                var y = safe.y + 150 + (popups.Count - 1 - i) * 92 - age * 40f;
                var size = Mathf.RoundToInt(58 * pop);
                if (size < 4) continue;
                var line = p.Points.Length > 0 ? $"{p.Title}  {p.Points}" : p.Title;
                Text(new Rect(cx - 500, y, 1000, 90), line, size, TextAnchor.MiddleCenter, p.Color, true, alpha);
            }
        }

        private void DrawWarnings(GameWorld world, float w, float h)
        {
            var full = new Rect(0, 0, w, h);
            var damage = world.Rickshaw.DamageFraction;
            var pulse = damage > 0.65f && Session.Phase == Phase.Playing
                ? (0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f)) * Mathf.InverseLerp(0.65f, 1f, damage) + 0.15f
                : 0f;
            var a = Mathf.Max(pulse, hitFlash * 0.7f);
            if (a <= 0.01f) return;
            var old = GUI.color;
            GUI.color = new Color(Danger.r, 0.05f, 0.03f, a);
            GUI.DrawTexture(full, vignette, ScaleMode.StretchToFill);
            GUI.color = old;
        }

        // ---------- Screens ----------

        private void DrawTitle(float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.35f));
            var panel = CentrePanel(w, h, 1120, 760);
            Card(panel);
            Text(new Rect(panel.x, panel.y + 40, panel.width, 140), "RIKSHA RACE", 120, TextAnchor.MiddleCenter, Gold);
            Text(new Rect(panel.x, panel.y + 170, panel.width, 50), "DHAKA  ·  HATIRJHEEL", 32, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.65f));
            Fill(new Rect(panel.x + 120, panel.y + 240, panel.width - 240, 3), PanelEdge);

            var col = (panel.width - 160) / 3f;
            Tip(new Rect(panel.x + 80, panel.y + 270, col, 220), "SWIPE", "Left or right\nto change lanes");
            Tip(new Rect(panel.x + 80 + col, panel.y + 270, col, 220), "TAP", "Jump potholes,\npuddles and cows");
            Tip(new Rect(panel.x + 80 + col * 2, panel.y + 270, col, 220), "SCORE", "Near misses and jumps\nbuild your multiplier");

            var blink = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f);
            Text(new Rect(panel.x, panel.y + 530, panel.width, 90), "TAP TO RIDE", 66, TextAnchor.MiddleCenter, Gold, true, blink);
            if (Session.Best > 0)
                Text(new Rect(panel.x, panel.y + 640, panel.width, 60), $"BEST  {Session.Best:N0}", 38, TextAnchor.MiddleCenter, Color.white);
        }

        private void Tip(Rect r, string head, string body)
        {
            Text(new Rect(r.x, r.y, r.width, 60), head, 44, TextAnchor.UpperCenter, Teal);
            Text(new Rect(r.x, r.y + 70, r.width, 140), body, 32, TextAnchor.UpperCenter, Color.white);
        }

        private void DrawPause(float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.5f));
            var panel = CentrePanel(w, h, 760, 400);
            Card(panel);
            Text(new Rect(panel.x, panel.y + 60, panel.width, 120), "PAUSED", 104, TextAnchor.MiddleCenter, Color.white);
            Text(new Rect(panel.x, panel.y + 240, panel.width, 80), "Tap to keep riding", 48, TextAnchor.MiddleCenter, Gold);
        }

        private void DrawResults(GameWorld world, float w, float h)
        {
            var t = Mathf.Clamp01(Session.TimeOver / 0.5f);
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.5f * t));
            var panel = CentrePanel(w, h, 1120, 800);
            panel.y += (1f - EaseOutBack(t)) * 120f;
            Card(panel);

            Text(new Rect(panel.x, panel.y + 34, panel.width, 120), "WRECKED", 108, TextAnchor.MiddleCenter, Danger);
            Text(new Rect(panel.x, panel.y + 170, panel.width, 50), "FINAL SCORE", 32, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
            Text(new Rect(panel.x, panel.y + 214, panel.width, 120), $"{world.Score:N0}", 112, TextAnchor.MiddleCenter, Color.white);
            if (Session.IsNewRecord)
            {
                var badge = new Rect(panel.center.x - 190, panel.y + 340, 380, 64);
                Fill(badge, Gold);
                Text(badge, "NEW BEST!", 40, TextAnchor.MiddleCenter, new Color(0.1f, 0.08f, 0.02f), false);
            }
            else
            {
                Text(new Rect(panel.x, panel.y + 340, panel.width, 64), $"BEST  {Session.Best:N0}", 40, TextAnchor.MiddleCenter, Gold);
            }

            Fill(new Rect(panel.x + 100, panel.y + 432, panel.width - 200, 3), PanelEdge);
            var col = (panel.width - 160) / 4f;
            Stat(new Rect(panel.x + 80, panel.y + 456, col, 140), FormatDistance(world.Metres), "DISTANCE");
            Stat(new Rect(panel.x + 80 + col, panel.y + 456, col, 140), stats.NearMisses.ToString(), "NEAR MISSES");
            Stat(new Rect(panel.x + 80 + col * 2, panel.y + 456, col, 140), stats.Jumps.ToString(), "JUMPS");
            Stat(new Rect(panel.x + 80 + col * 3, panel.y + 456, col, 140), $"x{stats.BestMultiplier}", "BEST COMBO");

            if (Session.TimeOver >= GameSession.RestartDelay)
            {
                var blink = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f);
                Text(new Rect(panel.x, panel.y + 650, panel.width, 90), "TAP TO RIDE AGAIN", 60, TextAnchor.MiddleCenter, Gold, true, blink);
            }
        }

        private void Stat(Rect r, string value, string caption)
        {
            Text(new Rect(r.x, r.y, r.width, 80), value, 60, TextAnchor.MiddleCenter, Color.white);
            Text(new Rect(r.x, r.y + 84, r.width, 40), caption, 26, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
        }

        // ---------- Drawing helpers ----------

        private Rect CentrePanel(float w, float h, float pw, float ph)
        {
            pw = Mathf.Min(pw, safe.width);
            ph = Mathf.Min(ph, h - 40);
            return new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
        }

        private static string FormatDistance(int metres) =>
            metres >= 1000 ? $"{metres / 1000f:0.00} km" : $"{metres} m";

        private static Color HealthColor(float f) =>
            f > 0.6f ? new Color(0.35f, 0.88f, 0.42f) : f > 0.3f ? Gold : Danger;

        /// <summary>Overshoots then settles: 0 to 1 with a pop.</summary>
        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            var x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        private void Card(Rect r)
        {
            Fill(r, Panel);
            Fill(new Rect(r.x, r.y, r.width, 2), PanelEdge);
            Fill(new Rect(r.x, r.y, 4, r.height), new Color(Gold.r, Gold.g, Gold.b, 0.9f));
        }

        private void SegmentBar(Rect r, float fraction, Color color, int segments)
        {
            const float gap = 5f;
            var seg = (r.width - gap * (segments - 1)) / segments;
            for (var i = 0; i < segments; i++)
            {
                var cell = new Rect(r.x + i * (seg + gap), r.y, seg, r.height);
                Fill(cell, new Color(1, 1, 1, 0.12f));
                var fill = Mathf.Clamp01(fraction * segments - i);
                if (fill > 0f) Fill(new Rect(cell.x, cell.y, seg * fill, cell.height), color);
            }
        }

        private void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, pixel);
            GUI.color = old;
        }

        private void Text(Rect r, string text, int size, TextAnchor anchor, Color color, bool shadow = true, float alpha = 1f)
        {
            label.fontSize = size;
            label.alignment = anchor;
            label.fontStyle = FontStyle.Bold;
            if (shadow)
            {
                label.normal.textColor = new Color(0, 0, 0, 0.75f * alpha * color.a);
                GUI.Label(new Rect(r.x + 3, r.y + 4, r.width, r.height), text, label);
            }

            label.normal.textColor = new Color(color.r, color.g, color.b, color.a * alpha);
            GUI.Label(r, text, label);
        }

        private static Texture2D MakeVignette(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var dx = (x + 0.5f) / size * 2f - 1f;
                var dy = (y + 0.5f) / size * 2f - 1f;
                var d = Mathf.Sqrt(dx * dx + dy * dy) / 1.4142f;
                var a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, d));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
