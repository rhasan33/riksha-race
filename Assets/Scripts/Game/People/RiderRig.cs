using System.Text.RegularExpressions;
using UnityEngine;

namespace RikshaRace.Game
{
    /// <summary>
    /// Seats a rigged character on the rickshaw saddle and poses him every frame: leaning into
    /// the work, hands on the handlebar and feet following the pedals round the crank, solved
    /// with two-bone IK from the character's own skeleton.
    /// </summary>
    public sealed class RiderRig : MonoBehaviour
    {
        // Points on the fitted rickshaw model, in the rickshaw body's local space (metres).
        public static readonly Vector3 Saddle = new Vector3(0f, 1.14f, 1.2f);
        public static readonly Vector3 Crank = new Vector3(0f, 0.385f, 1.445f);
        public static readonly Vector3 Grip = new Vector3(0.21f, 1.09f, 1.76f);
        public const float CrankRadius = 0.2f;
        private const float PedalX = 0.14f;

        private Transform body;
        private Transform hips, spine, chest, neck, head;
        private readonly Limb[] legs = new Limb[2];
        private readonly Limb[] arms = new Limb[2];
        private Transform[] posed;
        private Quaternion[] rest;
        private float effort;
        private readonly Transform[] crankArms = new Transform[2];
        private readonly Transform[] pedals = new Transform[2];

        /// <summary>The crank angle in radians; set by the rickshaw each frame.</summary>
        public float CrankAngle { get; set; }

        /// <summary>0 when coasting, 1 when pedalling hard; sets how far he leans in.</summary>
        public float Effort { get; set; }

        /// <summary>1 while the player holds the pedal: he stands up off the saddle to sprint.</summary>
        public float Stand { get; set; }

        /// <summary>1 while braking: he sits back and braces his arms against the handlebar.</summary>
        public float Brace { get; set; }

        private float stand, brace;
        private Vector3 hipsRest;

        private struct Limb
        {
            public Transform upper, lower, end, tip;
        }

        /// <summary>Puts <paramref name="entry"/> on the saddle of the rickshaw <paramref name="rickshawBody"/>.</summary>
        public static RiderRig Seat(ModelEntry entry, Transform rickshawBody, float height, MaterialLibrary lib)
        {
            var steel = lib.chrome;
            var rubber = lib.rubber;
            if (entry == null || !entry.IsSet) return null;
            // the model's own pedals are frozen in place; swap them for a crank that turns
            foreach (var r in rickshawBody.GetComponentsInChildren<Renderer>())
                if (r.name.ToLowerInvariant().Contains("paddle")) r.gameObject.SetActive(false);
            var holder = ModelFitting.Instantiate(entry, rickshawBody, height, "Rider", fitHeight: true);
            foreach (var animator in holder.GetComponentsInChildren<Animator>()) animator.enabled = false;
            Dress(holder, lib);
            var rig = holder.AddComponent<RiderRig>();
            if (!rig.Bind(rickshawBody))
            {
                Destroy(holder);
                return null;
            }

            rig.TieGamchha(lib.riderHair, lib.gamchha);
            Parts.Add(rickshawBody, PrimitiveType.Cylinder, steel, Crank, new Vector3(0.16f, 0.02f, 0.16f), new Vector3(0, 0, 90));
            for (var i = 0; i < 2; i++)
            {
                rig.crankArms[i] = Parts.Box(rickshawBody, steel, Crank, new Vector3(0.025f, 0.025f, CrankRadius)).transform;
                rig.pedals[i] = Parts.Box(rickshawBody, rubber, Crank, new Vector3(0.1f, 0.025f, 0.06f)).transform;
            }

            return rig;
        }

        /// <summary>
        /// Turns the model into a young Dhaka rickshaw puller: a short black beard, sun-browned skin,
        /// a cream shirt and a checked lungi. Parts are found by the model's material names.
        /// </summary>
        private static void Dress(GameObject holder, MaterialLibrary lib)
        {
            foreach (var r in holder.GetComponentsInChildren<Renderer>())
            {
                var name = r.sharedMaterial != null ? r.sharedMaterial.name : "";
                Material swap = null;
                // the teeth poke through the closed mouth. Switched off as an object, since the
                // rickshaw re-enables every renderer when it shows itself.
                if (name.Contains("Teeth")) r.gameObject.SetActive(false);
                // the moustache, in black, over the beard painted on the face
                else if (name.Contains("Beard")) swap = lib.riderHair;
                else if (name.Contains("Hair")) swap = lib.riderHair;
                else if (name.Contains("Outfit_Bottom")) swap = lib.riderLungi;
                else if (name.Contains("Outfit_Top")) swap = lib.riderShirt;
                else if (name.Contains("Skin")) swap = lib.riderFace;
                else if (name.Contains("Body")) swap = lib.riderSkin;
                if (swap != null) r.sharedMaterial = swap;
            }
        }

        /// <summary>
        /// A red checked gamchha tied round the head over short black hair, knotted at the back
        /// with the two ends hanging down.
        /// </summary>
        private void TieGamchha(Material hair, Material cloth)
        {
            Transform top = null;
            foreach (var t in head.GetComponentsInChildren<Transform>())
                if (t.name.StartsWith("HeadTop_End")) top = t;
            var crown = top != null ? top.position : head.position + body.up * 0.2f;
            var cap = Parts.Add(body, PrimitiveType.Sphere, hair, Vector3.zero, Vector3.one);
            cap.name = "Hair";
            cap.transform.SetParent(null, false);
            // measured against the head's own up axis, so the forward lean doesn't shift it
            var up = (crown - head.position).normalized;
            var forward = Vector3.ProjectOnPlane(body.forward, up).normalized;
            cap.transform.SetPositionAndRotation(
                Vector3.Lerp(head.position, crown, 0.6f) - up * 0.07f - forward * 0.012f,
                Quaternion.LookRotation(forward, up));
            cap.transform.localScale = new Vector3(0.2f, 0.12f, 0.225f);
            cap.transform.SetParent(head, true);

            // the gamchha: a wrap a little larger than the hair, sitting low on the forehead
            var wrap = Parts.Add(body, PrimitiveType.Sphere, cloth, Vector3.zero, Vector3.one);
            wrap.name = "Gamchha";
            wrap.transform.SetParent(null, false);
            var wrapRotation = Quaternion.LookRotation(forward, up);
            wrap.transform.SetPositionAndRotation(cap.transform.position + up * 0.012f - forward * 0.004f, wrapRotation);
            wrap.transform.localScale = new Vector3(0.212f, 0.115f, 0.235f);
            wrap.transform.SetParent(head, true);
            // knot and tails at the back of the head
            var back = cap.transform.position - forward * 0.11f - up * 0.01f;
            for (var i = 0; i < 3; i++)
            {
                var piece = Parts.Add(body, PrimitiveType.Cube, cloth, Vector3.zero, Vector3.one);
                piece.name = i == 0 ? "Knot" : "Tail";
                piece.transform.SetParent(null, false);
                if (i == 0)
                {
                    piece.transform.SetPositionAndRotation(back, wrapRotation);
                    piece.transform.localScale = new Vector3(0.06f, 0.05f, 0.04f);
                }
                else
                {
                    var tilt = Quaternion.AngleAxis(i == 1 ? 18f : -12f, forward) * Quaternion.AngleAxis(-20f, Vector3.Cross(up, forward));
                    piece.transform.SetPositionAndRotation(back - up * 0.07f + Vector3.Cross(up, forward) * (i == 1 ? 0.02f : -0.02f) - forward * 0.015f,
                        tilt * wrapRotation);
                    piece.transform.localScale = new Vector3(0.05f, 0.13f, 0.012f);
                }

                piece.transform.SetParent(head, true);
            }
        }

        private bool Bind(Transform rickshawBody)
        {
            body = rickshawBody;
            var all = GetComponentsInChildren<Transform>();
            Transform Find(string key)
            {
                var pattern = new Regex($"^(mixamorig:)?{key}(_\\d+)?$");
                foreach (var t in all)
                    if (pattern.IsMatch(t.name)) return t;
                return null;
            }

            hips = Find("Hips");
            spine = Find("Spine");
            chest = Find("Spine2") ?? Find("Spine1");
            neck = Find("Neck");
            head = Find("Head");
            for (var i = 0; i < 2; i++)
            {
                var s = i == 0 ? "Left" : "Right";
                legs[i] = new Limb { upper = Find($"{s}UpLeg"), lower = Find($"{s}Leg"), end = Find($"{s}Foot"), tip = Find($"{s}ToeBase") };
                arms[i] = new Limb { upper = Find($"{s}Arm"), lower = Find($"{s}ForeArm"), end = Find($"{s}Hand"), tip = Find($"{s}HandMiddle1") };
            }

            if (hips == null || spine == null || legs[0].upper == null || legs[1].upper == null || arms[0].upper == null || arms[1].upper == null)
                return false;

            // sit the pelvis on the saddle
            transform.position += body.TransformPoint(Saddle) - hips.position;
            hipsRest = hips.localPosition;

            posed = new[]
            {
                spine, chest, neck, head,
                legs[0].upper, legs[0].lower, legs[0].end, legs[1].upper, legs[1].lower, legs[1].end,
                arms[0].upper, arms[0].lower, arms[0].end, arms[1].upper, arms[1].lower, arms[1].end,
            };
            rest = new Quaternion[posed.Length];
            for (var i = 0; i < posed.Length; i++)
                if (posed[i] != null) rest[i] = posed[i].localRotation;
            return true;
        }

        private void LateUpdate()
        {
            if (posed == null) return;
            for (var i = 0; i < posed.Length; i++)
                if (posed[i] != null) posed[i].localRotation = rest[i];

            effort = Mathf.Lerp(effort, Effort, 1f - Mathf.Exp(-3f * Time.deltaTime));
            stand = Mathf.Lerp(stand, Stand, 1f - Mathf.Exp(-6f * Time.deltaTime));
            brace = Mathf.Lerp(brace, Brace, 1f - Mathf.Exp(-8f * Time.deltaTime));
            var right = body.right;
            var up = body.up;
            var forward = body.forward;

            // sprinting: up off the saddle and over the bars, swaying from pedal to pedal;
            // braking: weight back
            hips.localPosition = hipsRest;
            var sway = Mathf.Sin(CrankAngle) * 0.05f * stand;
            hips.position += up * (0.13f * stand) + forward * (0.1f * stand - 0.06f * brace) + right * sway;
            Bend(spine, right, 14f * stand - 16f * brace);
            Bend(spine, forward, -sway * 120f);

            // lean into the pedals, rocking a little with each stroke, and look up the road
            var rock = Mathf.Sin(CrankAngle * 2f) * 2.5f * effort;
            Bend(spine, right, 22f + 10f * effort + rock);
            Bend(chest, right, 8f);
            Bend(spine, forward, Mathf.Sin(CrankAngle) * 4f * effort);
            Bend(neck, right, -18f - 6f * effort);
            Bend(head, right, -10f);

            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1f : 1f;
                var angle = CrankAngle + (i == 0 ? 0f : Mathf.PI);
                var spoke = new Vector3(0f, -Mathf.Cos(angle), Mathf.Sin(angle)) * CrankRadius;
                var pedal = Crank + new Vector3(side * PedalX, 0f, 0f) + spoke;
                if (crankArms[i] != null)
                {
                    crankArms[i].localPosition = Crank + new Vector3(side * (PedalX - 0.04f), 0f, 0f) + spoke * 0.5f;
                    crankArms[i].localRotation = Quaternion.LookRotation(spoke, Vector3.right);
                    pedals[i].localPosition = pedal;
                }

                // the ankle sits a little above and behind the pedal spindle
                var ankle = body.TransformPoint(pedal + new Vector3(0f, 0.08f, -0.05f));
                Solve(legs[i], ankle, forward + up * 0.3f + right * side * 0.15f);
                Point(legs[i].end, legs[i].tip, forward * 0.95f - up * (0.25f + 0.2f * Mathf.Cos(angle)));

                var grip = body.TransformPoint(new Vector3(side * Grip.x, Grip.y, Grip.z));
                var wrist = grip - forward * 0.06f;
                Solve(arms[i], wrist, -up + right * side * 0.6f - forward * 0.2f);
                Point(arms[i].end, arms[i].tip, forward + right * side * 0.15f);
            }
        }

        private static void Bend(Transform bone, Vector3 axis, float degrees)
        {
            if (bone != null) bone.rotation = Quaternion.AngleAxis(degrees, axis) * bone.rotation;
        }

        /// <summary>Turns <paramref name="bone"/> so the direction to <paramref name="child"/> becomes <paramref name="direction"/>.</summary>
        private static void Point(Transform bone, Transform child, Vector3 direction)
        {
            if (bone == null || child == null) return;
            var current = child.position - bone.position;
            if (current.sqrMagnitude < 1e-8f) return;
            bone.rotation = Quaternion.FromToRotation(current, direction) * bone.rotation;
        }

        /// <summary>Two-bone IK: bends upper and lower so the end bone reaches <paramref name="target"/>.</summary>
        private static void Solve(Limb limb, Vector3 target, Vector3 pole)
        {
            if (limb.upper == null || limb.lower == null || limb.end == null) return;
            var a = limb.upper.position;
            var lengthA = Vector3.Distance(a, limb.lower.position);
            var lengthB = Vector3.Distance(limb.lower.position, limb.end.position);
            var toTarget = target - a;
            var distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(lengthA - lengthB) + 1e-3f, (lengthA + lengthB) * 0.999f);
            var direction = toTarget.normalized;
            var cos = (lengthA * lengthA + distance * distance - lengthB * lengthB) / (2f * lengthA * distance);
            var angle = Mathf.Acos(Mathf.Clamp(cos, -1f, 1f));
            var bend = Vector3.ProjectOnPlane(pole, direction).normalized;
            var joint = a + (direction * Mathf.Cos(angle) + bend * Mathf.Sin(angle)) * lengthA;

            Point(limb.upper, limb.lower, joint - a);
            Point(limb.lower, limb.end, a + direction * distance - limb.lower.position);
        }
    }
}
