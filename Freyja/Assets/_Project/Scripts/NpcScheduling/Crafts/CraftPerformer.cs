using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>Toca o gesto de ofício de um morador: corpo, peças e efeitos no mesmo relógio.</summary>
    internal sealed class CraftPerformer
    {
        // Quem ajoelha ou senta termina o movimento antes de levar as mãos ao trabalho.
        private const float HandsSeconds = .5f, SittingSeconds = 1f;
        private const float GrowSeconds = .22f;
        // Cada volta sai um pouco mais lenta ou mais rápida, para dois moradores não andarem no mesmo compasso.
        private const float Uneven = .07f;

        private readonly CraftPose pose;
        private readonly float[] place = new float[6];
        private CraftMotion motion;
        private Vector3 work;
        private Transform actor;
        private GameObject[] pieces = Array.Empty<GameObject>();
        private float time, rate, weight, age;
        private string cleared;

        internal CraftPerformer(Animator animator) => pose = new CraftPose(animator);

        internal bool IsActive => motion != null;
        internal bool HidesClip => motion != null && !motion.keepsClip;
        internal CraftMotion Motion => motion;

        /// <summary>Quanto a mão está livre do gesto, de 0 a 1.</summary>
        internal float FreeHand(bool left) =>
            motion == null || (left ? motion.LeftHand : motion.RightHand) == null ? 1f : 1f - Mathf.SmoothStep(0f, 1f, weight);

        internal void Rewind()
        {
            if (motion != null) pose.Rewind();
        }

        internal void Begin(CraftMotion chosen, CraftPost post, Transform body)
        {
            End();
            motion = chosen;
            work = post.Work + Vector3.up * WorkplaceCatalog.RiseOf(post.post);
            cleared = post.post;
            WorkplaceCatalog.Clear(cleared, true);
            pose.Seat = new Vector2(post.seatZ, post.seat);
            actor = body;
            time = age = 0f;
            rate = 1f;
            weight = chosen.keepsClip || chosen.sits || chosen.kneels ? 0f : 1f;
            CraftPiece[] parts = chosen.pieces ?? Array.Empty<CraftPiece>();
            pieces = new GameObject[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                Transform parent = body;
                if (parts[i].on != "work") pose.HandFrame(parts[i].on == "left", out parent, out _, out _);
                pieces[i] = CraftKit.Create(parts[i].name, parent);
            }
        }

        internal void End()
        {
            foreach (GameObject piece in pieces)
                if (piece) UnityEngine.Object.Destroy(piece);
            pieces = Array.Empty<GameObject>();
            motion = null;
            WorkplaceCatalog.Clear(cleared, false);
            cleared = null;
        }

        /// <param name="working">Falso enquanto a ação ainda senta, ajoelha ou levanta.</param>
        internal void Apply(float deltaSeconds, bool working)
        {
            if (motion == null || !actor) return;
            age += deltaSeconds;
            weight = Mathf.MoveTowards(weight, working ? 1f : 0f, deltaSeconds / (motion.sits || motion.kneels ? SittingSeconds : HandsSeconds));
            float previous = time;
            if (weight > 0f) Advance(deltaSeconds);
            pose.Apply(motion, actor, work, time, Mathf.SmoothStep(0f, 1f, weight));
            PlacePieces();
            if (weight >= 1f && age > HandsSeconds) Cue(previous);
        }

        private void Advance(float deltaSeconds)
        {
            time += deltaSeconds * rate;
            if (time < motion.seconds) return;
            time = Mathf.Repeat(time, motion.seconds);
            rate = 1f + Random.Range(-Uneven, Uneven);
        }

        private void PlacePieces()
        {
            float grown = Mathf.SmoothStep(0f, 1f, age / GrowSeconds) * Mathf.Clamp01(weight * 3f);
            for (int i = 0; i < pieces.Length; i++)
            {
                GameObject piece = pieces[i];
                if (!piece) continue;
                CraftPiece part = motion.pieces[i];
                bool visible = grown > .01f && part.IsVisible(time);
                if (piece.activeSelf != visible) piece.SetActive(visible);
                if (!visible) continue;
                part.Path.Sample(time, place);
                var offset = new Vector3(place[0], place[1], place[2]);
                Quaternion turn = Quaternion.Euler(place[3], place[4], place[5]);
                Anchor(part.on, out Vector3 origin, out Quaternion frame);
                CraftKit.Place(piece.transform, origin + frame * offset, frame * turn, part.scale * grown);
            }
        }

        private void Cue(float previous)
        {
            if (motion.cues == null) return;
            foreach (CraftCue cue in motion.cues)
            {
                bool passed = time >= previous ? cue.at > previous && cue.at <= time : cue.at > previous || cue.at <= time;
                if (!passed) continue;
                Anchor(cue.on, out Vector3 origin, out Quaternion frame);
                CraftEffects.Emit(cue.effect, origin + frame * new Vector3(cue.x, cue.y, cue.z), actor.rotation, cue.count);
            }
        }

        private void Anchor(string on, out Vector3 origin, out Quaternion frame)
        {
            if (on == "left" || on == "right")
            {
                pose.HandFrame(on == "left", out _, out origin, out frame);
                return;
            }
            frame = actor.rotation;
            origin = actor.position + frame * work;
        }
    }
}
