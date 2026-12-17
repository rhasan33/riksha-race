using RikshaRace.Logic;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>Damage bar, score and the title and game-over screens, drawn with IMGUI.</summary>
    public sealed class Hud : MonoBehaviour
    {
        public GameSession Session;

        private GUIStyle label;
        private Texture2D pixel;

        private void Awake()
        {
            pixel = new Texture2D(1, 1);
            pixel.SetPixel(0, 0, Color.white);
            pixel.Apply();
        }

        private void OnGUI()
        {
            if (Session == null) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = true };

            // Lay out on a reference where the short side is 1080 units, so it scales with
            // the screen in either orientation.
            var scale = Mathf.Min(Screen.width, Screen.height) / 1080f;
            var w = Screen.width / scale;
            var h = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));

            var world = Session.World;
            if (Session.Phase != Phase.Ready)
            {
                Text(new Rect(40, 50, 400, 50), "DAMAGE", 34, TextAnchor.UpperLeft, Color.white);
                Fill(new Rect(36, 100, 408, 44), new Color(0, 0, 0, 0.55f));
                var f = world.Rickshaw.DamageFraction;
                Fill(new Rect(40, 104, 400 * f, 36), new Color(0.2f + 0.8f * f, 0.85f - 0.65f * f, 0.25f, 1));
                Text(new Rect(w - 440, 40, 400, 80), $"{world.Score} m", 64, TextAnchor.UpperRight, Color.white);
                Text(new Rect(w - 440, 120, 400, 50), $"BEST {Mathf.Max(Session.Best, world.Score)}", 34, TextAnchor.UpperRight, Color.white);
            }

            var panelWidth = Mathf.Min(w - 180, 1000f);
            var panel = new Rect((w - panelWidth) / 2, (h - 720) / 2, panelWidth, 720);
            switch (Session.Phase)
            {
                case Phase.Ready:
                    Fill(panel, new Color(0, 0, 0, 0.55f));
                    Text(new Rect(panel.x, panel.y + 50, panel.width, 140), "RIKSHA RACE", 110, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.2f));
                    Text(new Rect(panel.x + 40, panel.y + 220, panel.width - 80, 300),
                        "Swipe left or right to change lanes.\nTap to jump potholes, puddles and cows.\nGrab orange kits to repair.",
                        40, TextAnchor.UpperCenter, Color.white);
                    Text(new Rect(panel.x, panel.y + 520, panel.width, 80), "Tap to start", 60, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.2f));
                    if (Session.Best > 0)
                        Text(new Rect(panel.x, panel.y + 610, panel.width, 60), $"Best: {Session.Best} m", 38, TextAnchor.MiddleCenter, Color.white);
                    break;
                case Phase.Over:
                    Fill(panel, new Color(0, 0, 0, 0.55f));
                    Text(new Rect(panel.x, panel.y + 60, panel.width, 140), "WRECKED!", 110, TextAnchor.MiddleCenter, new Color(1f, 0.55f, 0.15f));
                    Text(new Rect(panel.x, panel.y + 240, panel.width, 80), $"You rode {world.Score} m", 56, TextAnchor.MiddleCenter, Color.white);
                    Text(new Rect(panel.x, panel.y + 330, panel.width, 70), Session.IsNewRecord ? "New best!" : $"Best: {Session.Best} m",
                        44, TextAnchor.MiddleCenter, Session.IsNewRecord ? new Color(1f, 0.82f, 0.2f) : Color.white);
                    if (Session.TimeOver >= GameSession.RestartDelay)
                        Text(new Rect(panel.x, panel.y + 520, panel.width, 80), "Tap to ride again", 56, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.2f));
                    break;
            }
        }

        private void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, pixel);
            GUI.color = old;
        }

        private void Text(Rect r, string text, int size, TextAnchor anchor, Color color)
        {
            label.fontSize = size;
            label.alignment = anchor;
            label.fontStyle = FontStyle.Bold;
            label.normal.textColor = new Color(0, 0, 0, 0.8f);
            GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), text, label);
            label.normal.textColor = color;
            GUI.Label(r, text, label);
        }
    }
}
