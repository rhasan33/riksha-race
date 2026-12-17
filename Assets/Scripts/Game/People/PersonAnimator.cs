using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace RikshaRace.Game
{
    /// <summary>
    /// Plays a downloaded character's own motion-captured clips, cross-fading between them.
    /// Walk clips are played in place: any forward drift baked into the hips is removed, so the
    /// character's transform alone decides where it goes.
    /// </summary>
    public sealed class PersonAnimator : MonoBehaviour
    {
        private const float FadeTime = 0.3f;

        private ModelEntry entry;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private AnimationClipPlayable[] playables;
        private float[] weights;
        private int active = -1;
        private Transform hips;
        private Vector3 hipsRest;
        private Transform holder;

        public bool CanWalk => entry.WalkClip >= 0;

        /// <summary>Metres per second the walk clip covers at normal playback speed.</summary>
        public float WalkSpeed => entry.WalkClip >= 0 ? entry.clipSpeeds[entry.WalkClip] : 0f;

        public static PersonAnimator Attach(GameObject holder, ModelEntry entry, System.Random random)
        {
            var animator = holder.GetComponentInChildren<Animator>();
            if (animator == null || entry.clips.Length == 0) return null;
            var person = holder.AddComponent<PersonAnimator>();
            person.Init(animator, entry, random);
            return person;
        }

        private void Init(Animator animator, ModelEntry modelEntry, System.Random random)
        {
            entry = modelEntry;
            holder = transform;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;

            foreach (var t in animator.GetComponentsInChildren<Transform>())
            {
                if (!t.name.ToLowerInvariant().Contains("hip")) continue;
                hips = t;
                hipsRest = holder.InverseTransformPoint(t.position);
                break;
            }

            graph = PlayableGraph.Create($"{name}Animation");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, entry.clips.Length);
            playables = new AnimationClipPlayable[entry.clips.Length];
            weights = new float[entry.clips.Length];
            for (var i = 0; i < entry.clips.Length; i++)
            {
                var clip = entry.clips[i];
                playables[i] = AnimationClipPlayable.Create(graph, clip);
                playables[i].SetApplyFootIK(false);
                playables[i].SetTime(random.NextDouble() * clip.length);
                graph.Connect(playables[i], 0, mixer, i);
                mixer.SetInputWeight(i, 0f);
            }

            AnimationPlayableOutput.Create(graph, "Output", animator).SetSourcePlayable(mixer);
            graph.Play();
        }

        /// <summary>Walks at <paramref name="speed"/> m/s, scaling the clip to match the stride.</summary>
        public void Walk(float speed)
        {
            if (entry.WalkClip < 0) return;
            FadeTo(entry.WalkClip);
            playables[entry.WalkClip].SetSpeed(WalkSpeed > 0f ? speed / WalkSpeed : 1f);
        }

        /// <summary>Stands and plays one of the idle clips, chosen with <paramref name="pick"/>.</summary>
        public void Idle(int pick)
        {
            var idles = entry.IdleClips;
            if (idles.Length == 0) return;
            FadeTo(idles[Mathf.Abs(pick) % idles.Length]);
        }

        private void FadeTo(int index)
        {
            if (index == active) return;
            active = index;
            playables[index].SetSpeed(1);
        }

        private void Update()
        {
            if (active < 0) return;
            var step = Time.deltaTime / FadeTime;
            for (var i = 0; i < weights.Length; i++)
            {
                weights[i] = Mathf.MoveTowards(weights[i], i == active ? 1f : 0f, step);
                mixer.SetInputWeight(i, weights[i]);
            }
        }

        private void LateUpdate()
        {
            if (hips == null || entry.WalkClip < 0 || weights[entry.WalkClip] <= 0f) return;
            // keep the walk on the spot: hold the hips over the character's own origin
            var p = holder.InverseTransformPoint(hips.position);
            var w = weights[entry.WalkClip];
            p.x = Mathf.Lerp(p.x, hipsRest.x, w);
            p.z = Mathf.Lerp(p.z, hipsRest.z, w);
            hips.position = holder.TransformPoint(p);
        }

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
