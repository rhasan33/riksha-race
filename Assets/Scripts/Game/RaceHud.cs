using System;
using System.Collections.Generic;
using RikshaRace.Logic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// The racing game's screens, drawn with IMGUI on a reference where the short side is 1080
    /// units and inset to the device's safe area: the stage menu, the countdown, the in-race HUD
    /// (position, progress track with rivals, health, points, speed), pause and the results.
    ///
    /// Wiring: set <see cref="Session"/>, call <see cref="OnFrame"/> with every frame the session
    /// returns, and call <see cref="TapAt"/> when a touch is released; if it returns true the HUD
    /// used the tap (a button), otherwise treat it as a swipe or tap for the game.
    /// </summary>
    public enum Pedal
    {
        None,
        Accelerate,
        Brake,
    }

    public sealed class RaceHud : MonoBehaviour
    {
        private const float PedalSize = 230f;

        public RaceSession Session;

        private static readonly Color Gold = new Color(1f, 0.80f, 0.22f);
        private static readonly Color Teal = new Color(0.22f, 0.86f, 0.74f);
        private static readonly Color Danger = new Color(1f, 0.28f, 0.22f);
        private static readonly Color Green = new Color(0.35f, 0.88f, 0.42f);
        private static readonly Color Panel = new Color(0.04f, 0.05f, 0.08f, 0.62f);
        private static readonly Color PanelEdge = new Color(1f, 1f, 1f, 0.10f);
        private static readonly Color Dark = new Color(0.1f, 0.08f, 0.02f);

        private const float PopupLife = 1.2f;

        private struct Popup
        {
            public string Title;
            public string Extra;
            public Color Color;
            public float Born;
        }

        private struct Button
        {
            public Rect Rect;
            public Action OnTap;
        }

        private readonly List<Popup> popups = new List<Popup>();
        private readonly List<Button> buttons = new List<Button>();
        private RunStats stats = new RunStats();
        private Race trackedRace;
        private float shownScore;
        private float hitFlash;
        private float scorePunch;
        private float goTime = -10f;

        private GUIStyle label;
        private Texture2D pixel;
        private Texture2D vignette;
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
        public void OnFrame(RaceSession.RaceFrame frame)
        {
            if (Session == null) return;
            SyncRace();
            var multiplier = Session.Race != null ? Session.Race.World.Scoring.Multiplier : 1;
            foreach (var e in frame.WorldEvents)
            {
                stats.Record(e, multiplier);
                switch (e.Type)
                {
                    case GameEventType.NearMiss:
                        Pop("NEAR MISS", $"+{e.Points:N0}", Teal);
                        break;
                    case GameEventType.JumpedOver:
                        Pop(e.Kind == ObstacleKind.Cow ? "COW HOP" : "AIRTIME", $"+{e.Points:N0}", Teal);
                        break;
                    case GameEventType.CleanRide:
                        Pop("CLEAN RIDE", $"+{e.Points:N0}", Gold);
                        break;
                    case GameEventType.Repaired:
                        Pop("REPAIRED", "", Green);
                        break;
                    case GameEventType.Hit:
                        hitFlash = 1f;
                        Pop("CRASH", "", Danger);
                        break;
                }
            }

            foreach (var e in frame.RaceEvents)
            {
                switch (e.Type)
                {
                    case RaceEventType.Go:
                        goTime = Time.unscaledTime;
                        break;
                    case RaceEventType.Overtook:
                        Pop("OVERTAKE", Ordinal(e.Value), Gold);
                        break;
                    case RaceEventType.Overtaken:
                        Pop("LOST A PLACE", Ordinal(e.Value), Danger);
                        break;
                    case RaceEventType.RivalFinished:
                        Pop("RIVAL FINISHED", "", Danger);
                        break;
                    case RaceEventType.PlayerFinished:
                        Pop("FINISH!", Ordinal(e.Value), Gold);
                        break;
                }
            }
        }

        /// <summary>Handles a touch released at <paramref name="screenPos"/> (pixels, origin bottom-left).</summary>
        /// <returns>True if a button took it.</returns>
        public bool TapAt(Vector2 screenPos)
        {
            if (Session == null) return false;
            var p = new Vector2(screenPos.x, Screen.height - screenPos.y) / scale;
            for (var i = buttons.Count - 1; i >= 0; i--)
            {
                var r = buttons[i].Rect;
                r.xMin -= 14; r.xMax += 14; r.yMin -= 14; r.yMax += 14; // a forgiving touch target
                if (!r.Contains(p)) continue;
                buttons[i].OnTap();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Which pedal a touch at <paramref name="screenPos"/> (pixels, origin bottom-left) is on.
        /// Call it for every finger held down, every frame, while racing, and pass the result to
        /// <see cref="RaceSession.SetPedals"/>. A finger that started on a pedal is not a swipe.
        /// </summary>
        public Pedal PedalAt(Vector2 screenPos)
        {
            UpdateLayout();
            var p = new Vector2(screenPos.x, Screen.height - screenPos.y) / scale;
            const float grow = 24f;
            var brake = BrakeRect();
            var gas = GasRect();
            brake.xMin -= grow; brake.yMin -= grow; brake.xMax += grow; brake.yMax += grow;
            gas.xMin -= grow; gas.yMin -= grow; gas.xMax += grow; gas.yMax += grow;
            if (gas.Contains(p)) return Pedal.Accelerate;
            return brake.Contains(p) ? Pedal.Brake : Pedal.None;
        }

        private Rect BrakeRect() => new Rect(safe.x, safe.yMax - PedalSize, PedalSize, PedalSize);

        private Rect GasRect() => new Rect(safe.xMax - PedalSize, safe.yMax - PedalSize, PedalSize, PedalSize);

        private void UpdateLayout()
        {
            scale = Mathf.Min(Screen.width, Screen.height) / 1080f;
            var s = Screen.safeArea;
            safe = new Rect(s.x / scale + 28, (Screen.height - s.yMax) / scale + 24, s.width / scale - 56, s.height / scale - 48);
        }

        private void SyncRace()
        {
            if (Session.Race == trackedRace) return;
            trackedRace = Session.Race;
            stats = new RunStats();
            popups.Clear();
            shownScore = 0f;
            hitFlash = 0f;
            goTime = -10f;
        }

        private void Pop(string title, string extra, Color color)
        {
            popups.Add(new Popup { Title = title, Extra = extra, Color = color, Born = Time.unscaledTime });
            if (popups.Count > 4) popups.RemoveAt(0);
            if (extra.StartsWith("+")) scorePunch = 1f;
        }

        private void Update()
        {
            if (Session == null) return;
            SyncRace();
            var dt = Time.unscaledDeltaTime;
            var target = Session.Race != null ? Session.Race.World.Score : 0;
            shownScore = Mathf.Min(target, Mathf.Lerp(shownScore, target, 1f - Mathf.Exp(-12f * dt)) + 1f);
            hitFlash = Mathf.Max(0f, hitFlash - dt * 3f);
            scorePunch = Mathf.Max(0f, scorePunch - dt * 4f);
            popups.RemoveAll(p => Time.unscaledTime - p.Born > PopupLife);
        }

        private void OnGUI()
        {
            if (Session == null) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false, clipping = TextClipping.Overflow };

            UpdateLayout();
            var w = Screen.width / scale;
            var h = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            buttons.Clear();

            var race = Session.Race;
            if (race != null && Session.Flow != RaceFlow.StageSelect) DrawWarnings(race, w, h);

            switch (Session.Flow)
            {
                case RaceFlow.StageSelect:
                    DrawStageSelect(w, h);
                    break;
                case RaceFlow.Countdown:
                    DrawRaceHud(race);
                    DrawCountdown(race, w, h);
                    break;
                case RaceFlow.Racing:
                    DrawRaceHud(race);
                    DrawGo(w, h);
                    DrawPopups();
                    break;
                case RaceFlow.Paused:
                    DrawRaceHud(race);
                    DrawPause(w, h);
                    break;
                case RaceFlow.Results:
                    DrawRaceHud(race);
                    DrawResults(race, w, h);
                    break;
            }
        }

        // ---------- In-race HUD ----------

        private void DrawRaceHud(Race race)
        {
            var world = race.World;

            // Position, top left.
            var pos = new Rect(safe.x, safe.y, 240, 130);
            Card(pos);
            Text(new Rect(pos.x + 24, pos.y + 10, 200, 34), "POSITION", 26, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.6f));
            Text(new Rect(pos.x + 24, pos.y + 34, 110, 100), race.Position.ToString(), 92, TextAnchor.MiddleLeft, Color.white);
            Text(new Rect(pos.x + 120, pos.y + 62, 110, 60), $"/{race.RivalCountTotal + 1}", 44, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.65f));

            // Health, next to it.
            var health = new Rect(pos.xMax + 16, safe.y, 360, 84);
            Card(health);
            var f = 1f - world.Rickshaw.DamageFraction;
            Text(new Rect(health.x + 22, health.y + 6, 200, 34), "RICKSHAW", 24, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.65f));
            Text(new Rect(health.x + 22, health.y + 4, health.width - 44, 34), $"{Mathf.CeilToInt(f * 100)}%", 28, TextAnchor.UpperRight, f < 0.3f ? Danger : Color.white);
            SegmentBar(new Rect(health.x + 22, health.y + 46, health.width - 44, 24), f, f > 0.6f ? Green : f > 0.3f ? Gold : Danger, 10);

            // Pause button.
            var pause = new Rect(health.xMax + 16, safe.y, 84, 84);
            Card(pause);
            Fill(new Rect(pause.x + 28, pause.y + 22, 10, 40), Color.white);
            Fill(new Rect(pause.x + 46, pause.y + 22, 10, 40), Color.white);
            if (Session.Flow == RaceFlow.Racing || Session.Flow == RaceFlow.Paused)
                buttons.Add(new Button { Rect = pause, OnTap = Session.TogglePause });

            DrawPedals(world);
            if (Session.Flow == RaceFlow.Racing)
            {
                var pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 8f);
                var banner = new Rect(safe.x + safe.width / 2f - 300, safe.y + 170, 600, 60);
                if (race.Drafting) Text(banner, "SLIPSTREAM  +SPEED", 44, TextAnchor.MiddleCenter, Teal, true, pulse);
                else if (race.RivalCloseBehind) Text(banner, "RIVAL RIGHT BEHIND!", 44, TextAnchor.MiddleCenter, Danger, true, pulse);
            }

            // Progress track with every racer on it.
            var track = new Rect(pos.xMax + 16, safe.y + 98, health.width + 16 + 84, 54);
            DrawTrack(track, race);

            // Points and multiplier, top right.
            var points = new Rect(safe.xMax - 520, safe.y, 520, 150);
            Card(points);
            var punch = 1f + 0.12f * EaseOutBack(scorePunch);
            Text(new Rect(points.x + 24, points.y + 2, points.width - 150, 100), $"{Mathf.FloorToInt(shownScore):N0}", Mathf.RoundToInt(76 * punch),
                TextAnchor.MiddleRight, Color.white);
            Text(new Rect(points.x + 24, points.y + 92, points.width - 150, 40), "POINTS", 26, TextAnchor.UpperRight, new Color(1, 1, 1, 0.6f));
            var scoring = world.Scoring;
            var badge = new Rect(points.xMax - 116, points.y + 22, 92, 92);
            var hot = scoring.Multiplier > 1;
            Fill(badge, hot ? Gold : new Color(1, 1, 1, 0.12f));
            Text(badge, $"x{scoring.Multiplier}", 46, TextAnchor.MiddleCenter, hot ? Dark : Color.white, false);
            if (scoring.Combo > 0)
                Fill(new Rect(badge.x, badge.yMax + 8, badge.width * scoring.ComboTimeLeft / ScoreKeeper.ComboWindow, 8), Gold);

            // Speedometer, bottom right.
            var kmh = Mathf.RoundToInt(world.Speed * 3.6f);
            var gauge = new Rect(safe.xMax - PedalSize - 24 - 300, safe.yMax - 150, 300, 150);
            Card(gauge);
            Text(new Rect(gauge.x, gauge.y + 6, gauge.width - 100, 100), kmh.ToString(), 86, TextAnchor.MiddleRight, Color.white);
            Text(new Rect(gauge.xMax - 92, gauge.y + 50, 80, 40), "KM/H", 26, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.6f));
            var speedFraction = Mathf.InverseLerp(Tuning.StartSpeed * 0.5f, Tuning.MaxSpeed, world.Speed);
            SegmentBar(new Rect(gauge.x + 24, gauge.yMax - 38, gauge.width - 48, 16), speedFraction, Color.Lerp(Teal, Gold, speedFraction), 12);

            // Stage and distance to go, bottom left.
            var stage = new Rect(safe.x + PedalSize + 24, safe.yMax - 150, 420, 150);
            Card(stage);
            Text(new Rect(stage.x + 24, stage.y + 14, 380, 36), race.Stage.Name.ToUpperInvariant(), 28, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.65f));
            var toGo = Mathf.Max(0, Mathf.CeilToInt(race.Stage.Length - race.PlayerDistance));
            Text(new Rect(stage.x + 24, stage.y + 48, 380, 70), $"{toGo} m", 56, TextAnchor.UpperLeft, Color.white);
            Text(new Rect(stage.x + 24, stage.y + 104, 380, 36), "TO THE FINISH", 24, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.6f));
        }

        private void DrawPedals(GameWorld world)
        {
            DrawPedal(BrakeRect(), "BRAKE", world.Braking, Danger);
            DrawPedal(GasRect(), "PEDAL", world.Accelerating, Green);
        }

        private void DrawPedal(Rect r, string text, bool held, Color color)
        {
            Card(r);
            var inner = new Rect(r.x + 14, r.y + 14, r.width - 28, r.height - 28);
            Fill(inner, new Color(color.r, color.g, color.b, held ? 0.95f : 0.38f));
            Text(inner, text, 44, TextAnchor.MiddleCenter, held ? Dark : Color.white, false);
        }

        private void DrawTrack(Rect r, Race race)
        {
            Card(r);
            var left = r.x + 26;
            var width = r.width - 66;
            var midY = r.center.y;
            Fill(new Rect(left, midY - 3, width, 6), new Color(1, 1, 1, 0.2f));
            Fill(new Rect(left, midY - 3, width * race.Progress, 6), new Color(Gold.r, Gold.g, Gold.b, 0.8f));

            // Finish flag: a small chequered block.
            for (var i = 0; i < 3; i++)
            for (var j = 0; j < 2; j++)
                Fill(new Rect(r.xMax - 30 + i * 8, r.y + 12 + j * 14, 8, 14), (i + j) % 2 == 0 ? Color.white : new Color(0, 0, 0, 0.7f));

            foreach (var rival in race.Rivals)
            {
                var f = Mathf.Clamp01(rival.Distance / race.Stage.Length);
                var c = Color.HSVToRGB((rival.Index * 0.17f + 0.55f) % 1f, 0.55f, 0.95f);
                Fill(new Rect(left + width * f - 6, midY - 6, 12, 12), c);
            }

            var pf = race.Progress;
            DrawStar(new Vector2(left + width * pf, midY), 14f, true);
        }

        private void DrawCountdown(Race race, float w, float h)
        {
            var left = race.CountdownLeft;
            var n = Mathf.Max(1, Mathf.CeilToInt(left));
            var frac = 1f - (left - Mathf.Floor(left)); // 0 just after the number changes
            var pop = EaseOutBack(Mathf.Clamp01(frac * 4f));
            var size = Mathf.RoundToInt(280 * Mathf.Max(0.2f, pop));
            Text(new Rect(0, h * 0.5f - 200, w, 400), n.ToString(), size, TextAnchor.MiddleCenter, Gold);
            Text(new Rect(0, h * 0.5f + 150, w, 60), "GET READY", 40, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.8f));
        }

        private void DrawGo(float w, float h)
        {
            var age = Time.unscaledTime - goTime;
            if (age < 0f || age > 0.9f) return;
            var alpha = 1f - Mathf.Clamp01((age - 0.5f) / 0.4f);
            var size = Mathf.RoundToInt(260 * Mathf.Max(0.2f, EaseOutBack(Mathf.Clamp01(age * 5f))));
            Text(new Rect(0, h * 0.5f - 200, w, 400), "GO!", size, TextAnchor.MiddleCenter, Green, true, alpha);
        }

        private void DrawPopups()
        {
            var cx = safe.center.x;
            for (var i = 0; i < popups.Count; i++)
            {
                var p = popups[i];
                var age = (Time.unscaledTime - p.Born) / PopupLife;
                var pop = EaseOutBack(Mathf.Clamp01(age * 5f));
                var alpha = 1f - Mathf.Clamp01((age - 0.6f) / 0.4f);
                var y = safe.y + 190 + (popups.Count - 1 - i) * 90 - age * 40f;
                var size = Mathf.RoundToInt(56 * pop);
                if (size < 4) continue;
                var line = p.Extra.Length > 0 ? $"{p.Title}  {p.Extra}" : p.Title;
                Text(new Rect(cx - 500, y, 1000, 90), line, size, TextAnchor.MiddleCenter, p.Color, true, alpha);
            }
        }

        private void DrawWarnings(Race race, float w, float h)
        {
            var damage = race.World.Rickshaw.DamageFraction;
            var racing = Session.Flow == RaceFlow.Racing;
            var pulse = damage > 0.65f && racing
                ? (0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f)) * Mathf.InverseLerp(0.65f, 1f, damage) + 0.15f
                : 0f;
            var a = Mathf.Max(pulse, hitFlash * 0.7f);
            if (a <= 0.01f) return;
            var old = GUI.color;
            GUI.color = new Color(Danger.r, 0.05f, 0.03f, a);
            GUI.DrawTexture(new Rect(0, 0, w, h), vignette, ScaleMode.StretchToFill);
            GUI.color = old;
        }

        // ---------- Screens ----------

        private void DrawStageSelect(float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.45f));
            Text(new Rect(0, safe.y + 10, w, 130), "RIKSHA RACE", 110, TextAnchor.MiddleCenter, Gold);
            Text(new Rect(0, safe.y + 130, w, 50), "CHOOSE YOUR RACE", 34, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.7f));

            var stages = Session.Stages;
            var gap = 28f;
            var cardW = Mathf.Min(420f, (safe.width - gap * (stages.Count - 1)) / stages.Count);
            var totalW = cardW * stages.Count + gap * (stages.Count - 1);
            var x0 = (w - totalW) / 2f;
            var cardH = Mathf.Min(430f, safe.height - 380f);
            var y = safe.y + 215;
            for (var i = 0; i < stages.Count; i++)
            {
                var index = i;
                var card = new Rect(x0 + i * (cardW + gap), y, cardW, cardH);
                DrawStageCard(card, stages[i], i, Session.IsUnlocked(i), Session.SelectedStage == i);
                if (Session.IsUnlocked(i)) buttons.Add(new Button { Rect = card, OnTap = () => Session.SelectStage(index) });
            }

            var start = new Rect(w / 2f - 230, y + cardH + 30, 460, 92);
            DrawButton(start, "START RACE", true, () => Session.Start());
            if (Session.BestStars(Session.SelectedStage) > 0)
                Text(new Rect(0, start.yMax + 6, w, 40), $"Best: {Session.BestStars(Session.SelectedStage)} of 3 stars", 28, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.65f));
        }

        private void DrawStageCard(Rect card, StageDef stage, int index, bool unlocked, bool selected)
        {
            Fill(card, unlocked ? Panel : new Color(0.04f, 0.05f, 0.08f, 0.8f));
            if (selected)
            {
                var edge = Gold;
                Fill(new Rect(card.x, card.y, card.width, 5), edge);
                Fill(new Rect(card.x, card.yMax - 5, card.width, 5), edge);
                Fill(new Rect(card.x, card.y, 5, card.height), edge);
                Fill(new Rect(card.xMax - 5, card.y, 5, card.height), edge);
            }

            var dim = unlocked ? 1f : 0.35f;
            Text(new Rect(card.x, card.y + 24, card.width, 44), $"STAGE {index + 1}", 30, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f * dim));
            Text(new Rect(card.x + 10, card.y + 66, card.width - 20, 70), stage.Name.ToUpperInvariant(), 44, TextAnchor.MiddleCenter, new Color(1, 1, 1, dim));
            Text(new Rect(card.x + 10, card.y + 140, card.width - 20, 40), ThemeText(stage.Theme), 28, TextAnchor.MiddleCenter, new Color(Teal.r, Teal.g, Teal.b, dim));
            Text(new Rect(card.x + 10, card.y + 186, card.width - 20, 40), $"{stage.Length / 1000f:0.0} km  ·  {stage.RivalCount} rivals", 28, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.8f * dim));

            var stars = unlocked ? Session.BestStars(index) : 0;
            for (var s = 0; s < 3; s++)
                DrawStar(new Vector2(card.center.x + (s - 1) * 70f, card.y + 270), 20f, s < stars);
            if (!unlocked)
                Text(new Rect(card.x, card.y + 320, card.width, 50), "LOCKED", 36, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.7f));
        }

        private void DrawPause(float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.5f));
            var panel = CentrePanel(w, h, 760, 480);
            Card(panel);
            Text(new Rect(panel.x, panel.y + 40, panel.width, 120), "PAUSED", 104, TextAnchor.MiddleCenter, Color.white);
            Text(new Rect(panel.x, panel.y + 190, panel.width, 70), "Tap to keep riding", 46, TextAnchor.MiddleCenter, Gold);
            DrawButton(new Rect(panel.center.x - 190, panel.y + 300, 380, 88), "QUIT TO MENU", false, Session.BackToMenu);
        }

        private void DrawResults(Race race, float w, float h)
        {
            var t = Mathf.Clamp01(Session.TimeOver / 0.5f);
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.5f * t));
            var panel = CentrePanel(w, h, 1120, 860);
            panel.y += (1f - EaseOutBack(t)) * 120f;
            Card(panel);

            var won = Session.Won;
            Text(new Rect(panel.x, panel.y + 24, panel.width, 120), won ? "FINISHED" : "WRECKED", 104, TextAnchor.MiddleCenter, won ? Green : Danger);
            if (won)
            {
                Text(new Rect(panel.x, panel.y + 140, panel.width, 90), Ordinal(race.FinishPosition) + $" of {race.RivalCountTotal + 1}", 70, TextAnchor.MiddleCenter, Color.white);
                for (var s = 0; s < 3; s++)
                    DrawStar(new Vector2(panel.center.x + (s - 1) * 90f, panel.y + 290), 28f, s < race.Stars);
                if (Session.UnlockedNextStage)
                    Text(new Rect(panel.x, panel.y + 340, panel.width, 50), "NEXT STAGE UNLOCKED", 34, TextAnchor.MiddleCenter, Teal);
            }
            else
            {
                Text(new Rect(panel.x, panel.y + 150, panel.width, 70), $"Position {Ordinal(race.Position)} when you crashed", 40, TextAnchor.MiddleCenter, Color.white);
                Text(new Rect(panel.x, panel.y + 230, panel.width, 60), $"{Mathf.RoundToInt(race.Progress * 100)}% of the course", 36, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.7f));
            }

            Text(new Rect(panel.x, panel.y + 400, panel.width, 40), "POINTS", 26, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
            Text(new Rect(panel.x, panel.y + 430, panel.width, 80), $"{race.World.Score:N0}", 64, TextAnchor.MiddleCenter, Color.white);
            Fill(new Rect(panel.x + 100, panel.y + 530, panel.width - 200, 3), PanelEdge);
            var col = (panel.width - 160) / 3f;
            Stat(new Rect(panel.x + 80, panel.y + 550, col, 120), stats.NearMisses.ToString(), "NEAR MISSES");
            Stat(new Rect(panel.x + 80 + col, panel.y + 550, col, 120), stats.Jumps.ToString(), "JUMPS");
            Stat(new Rect(panel.x + 80 + col * 2, panel.y + 550, col, 120), $"x{stats.BestMultiplier}", "BEST COMBO");

            if (Session.TimeOver >= RaceSession.ResultsDelay)
            {
                var y = panel.y + 710;
                var bw = 300f;
                var nextOpen = won && Session.HasNextStage;
                var count = nextOpen ? 3 : 2;
                var x = panel.center.x - (bw * count + 24f * (count - 1)) / 2f;
                if (nextOpen)
                {
                    DrawButton(new Rect(x, y, bw, 90), "NEXT STAGE", true, () => Session.NextStage());
                    x += bw + 24f;
                }

                DrawButton(new Rect(x, y, bw, 90), "RACE AGAIN", !nextOpen, () => Session.Start());
                DrawButton(new Rect(x + bw + 24f, y, bw, 90), "MENU", false, Session.BackToMenu);
            }
        }

        private void Stat(Rect r, string value, string caption)
        {
            Text(new Rect(r.x, r.y, r.width, 70), value, 54, TextAnchor.MiddleCenter, Color.white);
            Text(new Rect(r.x, r.y + 74, r.width, 36), caption, 24, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
        }

        // ---------- Drawing helpers ----------

        private static string ThemeText(RoadTheme theme)
        {
            switch (theme)
            {
                case RoadTheme.Khilgaon: return "Divided road · fruit stalls";
                case RoadTheme.Lakeside: return "Lakeside · flyovers";
                default: return "Old bazaar · packed shops";
            }
        }

        private static string Ordinal(int n) => n == 1 ? "1st" : n == 2 ? "2nd" : n == 3 ? "3rd" : n + "th";

        private Rect CentrePanel(float w, float h, float pw, float ph)
        {
            pw = Mathf.Min(pw, safe.width);
            ph = Mathf.Min(ph, h - 40);
            return new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
        }

        /// <summary>Overshoots then settles: 0 to 1 with a pop.</summary>
        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            var x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        private void DrawButton(Rect r, string text, bool primary, Action onTap)
        {
            Fill(r, primary ? Gold : new Color(1, 1, 1, 0.14f));
            Text(r, text, 38, TextAnchor.MiddleCenter, primary ? Dark : Color.white, !primary);
            buttons.Add(new Button { Rect = r, OnTap = onTap });
        }

        private void DrawStar(Vector2 center, float size, bool filled)
        {
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, center);
            Fill(new Rect(center.x - size / 2f, center.y - size / 2f, size, size), filled ? Gold : new Color(1, 1, 1, 0.18f));
            GUI.matrix = old;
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
