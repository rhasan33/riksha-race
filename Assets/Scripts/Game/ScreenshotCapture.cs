using System;
using System.Collections;
using System.IO;
using System.Reflection;
using RikshaRace.Logic;
using UnityEngine;

namespace RikshaRace.Game
{
    // Temporary: only active when the player is started with -capture <dir>.
    public sealed class ScreenshotCapture : MonoBehaviour
    {
        private string dir;
        private GameSession autopilot;
        private float cooldown;

        // Dodges hazards so the capture run reaches the lakeside and the flyover.
        private void Update()
        {
            cooldown -= Time.deltaTime;
            if (autopilot == null || autopilot.Phase != Phase.Playing || cooldown > 0f) return;
            var w = autopilot.World;
            var lane = w.Rickshaw.Lane;
            bool Blocked(int l, float from, float to)
            {
                foreach (var o in w.Obstacles)
                    if (!o.Consumed && !o.Spec.IsPickup && o.Lane == l && o.Front > from && o.X < to) return true;
                return false;
            }
            if (!Blocked(lane, 0f, 16f)) return;
            foreach (var d in new[] { -1, 1 })
            {
                var l = lane + d;
                if (l < 0 || l >= w.LaneCount || Blocked(l, -4f, 18f)) continue;
                autopilot.Input(d < 0 ? PlayerAction.SteerLeft : PlayerAction.SteerRight);
                cooldown = 0.35f;
                return;
            }
            autopilot.Input(PlayerAction.Jump);
            cooldown = 0.5f;
        }
        private int superSize = 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            var args = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(args, "-capture");
            if (i < 0 || i + 1 >= args.Length) return;
            Application.runInBackground = true;
            var c = new GameObject("ScreenshotCapture").AddComponent<ScreenshotCapture>();
            c.dir = args[i + 1];
            var s = Array.IndexOf(args, "-supersize");
            if (s >= 0 && s + 1 < args.Length) c.superSize = int.Parse(args[s + 1]);
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            var boot = FindAnyObjectByType<GameBootstrap>();
            yield return null;
            var session = (GameSession)typeof(GameBootstrap).GetField("session", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(boot);
            Screen.SetResolution(2340, 1080, FullScreenMode.Windowed);
            yield return new WaitForSeconds(0.5f);
            Debug.Log($"[capture] screen {Screen.width}x{Screen.height}");

            yield return new WaitForSeconds(3f);
            yield return Shot("1_title");

            session.Input(PlayerAction.Jump);
            autopilot = session;
            yield return new WaitForSeconds(2.5f);
            yield return Closeup(session, true, "6_walker");
            yield return new WaitForSeconds(0.4f);
            yield return Closeup(session, true, "6_walker_b");
            yield return Closeup(session, false, "7_shopper");
            var rick = GameObject.Find("Rickshaw").transform;
            yield return View(rick.position + new Vector3(0, 1.0f, 1.4f), new Vector3(-2.8f, 0.4f, 0.3f), "8_rider_side");
            yield return View(rick.position + new Vector3(0, 1.0f, 1.4f), new Vector3(-1.6f, 0.9f, 2.6f), "8_rider_front");
            var rz = rick.position.z;
            yield return new WaitForEndOfFrame();
            Render(new Vector3(-1.5f, 1.7f, rz + 4f), new Vector3(-9.5f, 2.6f, rz + 14f), 50f, "9_shops_left");
            Render(new Vector3(2.0f, 1.7f, rz + 4f), new Vector3(9.5f, 3.5f, rz + 16f), 50f, "9_shops_right");
            Render(new Vector3(-2f, 1.6f, rz + 2f), new Vector3(-8f, 9f, rz + 16f), 60f, "9_facade_up");
            yield return new WaitForSeconds(0.13f);
            yield return View(rick.position + new Vector3(0, 1.0f, 1.4f), new Vector3(-2.8f, 0.4f, 0.3f), "8_rider_side_b");
            yield return WaitDistance(session, 108f, "2_lakeside");
            yield return WaitDistance(session, 176f, "3_flyover");
            yield return WaitDistance(session, 260f, "4_city");
            autopilot = null;

            var t = 0f;
            while (session.Phase != Phase.Over && t < 180f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(1.5f);
            yield return Shot("5_wrecked");
            Debug.Log($"[capture] done, phase {session.Phase}, score {session.World.Score}");
            Application.Quit();
        }

        private IEnumerator WaitDistance(GameSession session, float d, string name)
        {
            while (session.Phase != Phase.Over && session.World.Distance < d) yield return null;
            if (session.Phase == Phase.Over) { Debug.Log($"[capture] wrecked before {name} at {session.World.Distance}"); yield break; }
            yield return Shot(name);
        }

        private IEnumerator View(Vector3 target, Vector3 offset, string name)
        {
            yield return new WaitForEndOfFrame();
            Render(target + offset, target, 40f, name);
        }

        private void Render(Vector3 pos, Vector3 target, float fov, string name)
        {
            var cam = Camera.main;
            var rt = new RenderTexture(Screen.width, Screen.height, 24);
            var oldPos = cam.transform.position; var oldRot = cam.transform.rotation; var oldFov = cam.fieldOfView;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos));
            cam.fieldOfView = fov;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            cam.transform.SetPositionAndRotation(oldPos, oldRot); cam.fieldOfView = oldFov;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex); rt.Release();
            Debug.Log($"[capture] saved {name}");
        }

        // Renders a close view of the nearest walker (or shopper) ahead, from the footpath.
        private IEnumerator Closeup(GameSession session, bool walker, string name)
        {
            yield return new WaitForEndOfFrame();
            var z = session.World.Distance;
            PersonAnimator best = null;
            foreach (var p in FindObjectsByType<PersonAnimator>(FindObjectsSortMode.None))
            {
                var pz = p.transform.position.z;
                if (p.CanWalk != walker || pz < z + 8f || pz > z + 60f) continue;
                if (best == null || pz < best.transform.position.z) best = p;
            }
            if (best == null) { Debug.Log($"[capture] no person for {name}"); yield break; }
            var cam = Camera.main;
            var target = best.transform.position + Vector3.up * 1.0f;
            var side = Mathf.Sign(target.x);
            var pos = target + new Vector3(-side * 2.6f, 0.5f, -3.2f);
            var rt = new RenderTexture(Screen.width, Screen.height, 24);
            var oldPos = cam.transform.position; var oldRot = cam.transform.rotation; var oldFov = cam.fieldOfView;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(target - pos));
            cam.fieldOfView = 40f;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            cam.transform.SetPositionAndRotation(oldPos, oldRot); cam.fieldOfView = oldFov;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex); rt.Release();
            Debug.Log($"[capture] saved {name} ({best.name} at {best.transform.position})");
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var path = Path.Combine(dir, name + ".png");
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            yield return null;
            Debug.Log($"[capture] saved {path}");
        }
    }
}
