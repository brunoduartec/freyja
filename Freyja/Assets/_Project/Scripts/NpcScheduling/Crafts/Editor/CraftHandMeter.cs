using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.NpcScheduling.Tests
{
    /// <summary>
    /// Põe cada morador nos gestos do ofício dele, fora da cena do jogo, e mede braços e punhos (spec 245). O menu grava
    /// as medidas com que Tools/Oficios245/punhos.py ajeita as mãos.
    /// </summary>
    internal static class CraftHandMeter
    {
        private const string Models = "Assets/_Project/Art/Characters/Residents", Agendas = "Assets/_Project/NpcScheduling/Data/npcs/world_integration";
        private const string Controller = "Assets/_Project/Art/Animations/NpcSystemDemo/SharedResident.controller", Output = "../Tools/Oficios245/";

        private const float WalkingPace = 1.3f;

        [Serializable] private sealed class Agenda { public string npcId; public Shift[] entries; }
        [Serializable] private sealed class Shift { public string activityId, targetId; }

        /// <summary>O braço e o punho de uma mão num instante do gesto.</summary>
        internal struct Reading
        {
            public string Npc, Craft;
            public bool Left;
            public float Time, UpperArm, Forearm, Palm;
            // A partir do ponto de trabalho.
            public Vector3 Shoulder;
            // Em graus. Positivos: dobrar para a palma, pender para o mindinho e virar a palma para baixo.
            public float Flexion, Deviation, Pronation, Elbow;
            // Da palma ao lugar que o gesto pede.
            public float Miss;

            /// <summary>Quantos graus o punho passa do que um braço de verdade faz.</summary>
            public float Excess
            {
                get
                {
                    // Com o braço esticado, o ombro ajuda a girar a mão.
                    float turn = Mathf.Max(Pronation - 80f, -85f - Pronation) * Mathf.InverseLerp(170f, 120f, Elbow);
                    return Mathf.Max(0f, Flexion - 60f, -55f - Flexion, Deviation - 30f, -18f - Deviation, turn);
                }
            }

            public override string ToString() => FormattableString.Invariant(
                $"{Npc}, {Craft}, {Side(Left)}, {Time:F2} s: dobra {Flexion:F0}, pende {Deviation:F0}, gira {Pronation:F0}, cotovelo {Elbow:F0}, a {Miss * 100f:F1} cm do lugar");
        }

        /// <summary>Todos os moradores, em todos os gestos da agenda deles, nos instantes pedidos de cada mão.</summary>
        internal static IEnumerable<Reading> Read(Func<CraftMotion, CraftTrack, IEnumerable<float>> instants)
        {
            CraftLibrary.Forget();
            foreach ((Agenda agenda, Animator body) in Residents())
                foreach ((string target, string activity) in Works(agenda))
                {
                    if (!CraftLibrary.TryFind(target, activity, agenda.npcId, out CraftPost post, out CraftMotion motion)) continue;
                    var pose = new CraftPose(body) { Seat = new Vector2(post.seatZ, post.seat) };
                    foreach (bool left in new[] { true, false })
                    {
                        CraftTrack track = left ? motion.LeftHand : motion.RightHand;
                        if (track == null) continue;
                        foreach (float time in instants(motion, track)) yield return Take(agenda, body, pose, motion, post.Work, time, left);
                    }
                }
        }

        /// <summary>Quem leva uma peça de um posto a outro, em cada trecho da passada.</summary>
        internal static IEnumerable<Reading> ReadCarrying(int steps)
        {
            CraftLibrary.Forget();
            foreach ((Agenda agenda, Animator body) in Residents())
            {
                Transform hips = body.GetBoneTransform(HumanBodyBones.Hips);
                float standing = hips.position.y;
                var pose = new CraftPose(body);
                foreach (CraftMotion load in Loads(agenda).Distinct())
                    for (int step = 0; step < steps; step++)
                    {
                        body.SetFloat("Speed", WalkingPace);
                        body.Play("Locomotion", 0, step / (float)steps);
                        body.Update(0f);
                        Vector3 grip = CraftCarry.Grip(standing, hips.position.y);
                        if (load.LeftHand != null) yield return Take(agenda, body, pose, load, grip, 0f, true);
                        if (load.RightHand != null) yield return Take(agenda, body, pose, load, grip, 0f, false);
                    }
            }
        }

        private static Reading Take(Agenda agenda, Animator body, CraftPose pose, CraftMotion motion, Vector3 work, float time, bool left)
        {
            pose.Apply(motion, body.transform, work, time, 1f);
            Reading reading = Measure(body, left);
            pose.HandFrame(left, out _, out Vector3 palm, out _);
            pose.Rewind();
            var asked = new float[CraftMotion.HandValues];
            (left ? motion.LeftHand : motion.RightHand).Sample(time, asked);
            reading.Miss = Vector3.Distance(palm, work + new Vector3(asked[0], asked[1], asked[2]));
            reading.Npc = Short(agenda.npcId);
            reading.Craft = motion.id;
            reading.Time = time;
            reading.Shoulder -= work;
            return reading;
        }

        [MenuItem("Freyja/Ofícios/Medir braços e mãos")]
        private static void Export()
        {
            AssetDatabase.Refresh();
            var arms = new StringBuilder("npc;gesto;lado;t;sx;sy;sz;a;b;palma\n");
            var busy = new HashSet<string>();
            foreach (Reading r in Read((_, track) => track.Times))
            {
                busy.Add(r.Npc);
                arms.Append(FormattableString.Invariant($"{r.Npc};{r.Craft};{Side(r.Left)};{r.Time:0.###};{r.Shoulder.x:F4};{r.Shoulder.y:F4};{r.Shoulder.z:F4};{r.UpperArm:F4};{r.Forearm:F4};{r.Palm:F4}\n"));
            }
            File.WriteAllText(Output + "bracos.csv", arms.ToString());

            // Onde ficam as pontas dos dedos e a base do indicador, vistas da palma, conforme a mão fecha. Na esquerda o x é espelhado.
            var tips = new StringBuilder("npc;lado;fecha;indx;indy;indz;medx;medy;medz;anex;aney;anez;minx;miny;minz;polx;poly;polz;basex;basey;basez\n");
            foreach ((Agenda agenda, Animator body) in Residents().Where(resident => busy.Contains(Short(resident.Item1.npcId))))
                foreach (bool left in new[] { true, false })
                {
                    Transform thumb = body.GetBoneTransform(left ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal);
                    Quaternion thumbAtRest = thumb.localRotation;
                    HumanBodyBones index = left ? HumanBodyBones.LeftIndexDistal : HumanBodyBones.RightIndexDistal;
                    for (int step = -2; step <= 3; step++)
                    {
                        thumb.localRotation = thumbAtRest;
                        CraftPose.Close(body, left, step * .2f);
                        new CraftPose(body).HandFrame(left, out _, out Vector3 palm, out Quaternion hand);
                        tips.Append(FormattableString.Invariant($"{Short(agenda.npcId)};{Side(left)};{step * .2f:F1}"));
                        void Add(Vector3 point)
                        {
                            point = Quaternion.Inverse(hand) * (point - palm);
                            tips.Append(FormattableString.Invariant($";{(left ? -point.x : point.x):F3};{point.y:F3};{point.z:F3}"));
                        }
                        for (int finger = 0; finger < 4; finger++) Add(Tip(body, index + finger * 3));
                        Add(Tip(body, left ? HumanBodyBones.LeftThumbDistal : HumanBodyBones.RightThumbDistal));
                        Add(body.GetBoneTransform(index - 2).position);
                        tips.Append('\n');
                    }
                    thumb.localRotation = thumbAtRest;
                }
            File.WriteAllText(Output + "dedos.csv", tips.ToString());
            Debug.Log("Braços e mãos medidos em Tools/Oficios245. Rode gestos.py e meça de novo: o corpo se inclina até a mão.");
        }

        // Quem tem ofício, em pé na pose de espera.
        private static IEnumerable<(Agenda, Animator)> Residents()
        {
            string[] models = AssetDatabase.FindAssets("t:Model", new[] { Models }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Controller);
            Scene stage = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (string file in Directory.GetFiles(Agendas, "world_*.json").OrderBy(file => file, StringComparer.Ordinal))
                {
                    var agenda = JsonUtility.FromJson<Agenda>(File.ReadAllText(file));
                    if (Works(agenda).Count == 0) continue;
                    string name = Short(agenda.npcId).Replace("_", "");
                    string model = models.First(path => Path.GetFileNameWithoutExtension(path).StartsWith(name, StringComparison.OrdinalIgnoreCase));
                    var body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model), stage);
                    var animator = body.GetComponent<Animator>();
                    animator.runtimeAnimatorController = controller;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    animator.Update(0f);
                    yield return (agenda, animator);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(stage);
            }
        }

        private static List<(string target, string activity)> Works(Agenda agenda) => agenda.entries
            .Where(shift => shift.activityId.StartsWith("studio_", StringComparison.Ordinal)).Select(shift => (shift.targetId, shift.activityId)).Distinct().ToList();

        private static Vector3 Tip(Animator body, HumanBodyBones last)
        {
            Vector3 joint = body.GetBoneTransform(last).position;
            return joint + (joint - body.GetBoneTransform(last - 1).position) * .8f;
        }

        // As peças que o morador leva de um posto a outro.
        private static IEnumerable<CraftMotion> Loads(Agenda agenda)
        {
            foreach ((string target, string activity) in Works(agenda))
                if (CraftLibrary.TryFind(target, activity, agenda.npcId, out _, out CraftMotion motion) && !string.IsNullOrEmpty(motion.carries) &&
                    CraftLibrary.TryGet(motion.carries, out CraftMotion load)) yield return load;
        }

        private static Reading Measure(Animator body, bool left)
        {
            Vector3 shoulder = body.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm).position;
            Vector3 elbow = body.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm).position;
            Vector3 wrist = body.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand).position;
            Vector3 fingers = HandPose.Fingers(body, left), back = HandPose.Back(body, left), arm = (wrist - elbow).normalized;
            Vector3 thumb = Vector3.Cross(fingers, back) * (left ? -1f : 1f);
            float ahead = Vector3.Dot(arm, fingers);
            return new Reading
            {
                Left = left, Shoulder = shoulder, UpperArm = Vector3.Distance(shoulder, elbow), Forearm = Vector3.Distance(elbow, wrist), Palm = HandPose.Palm(body, left),
                Flexion = Mathf.Atan2(Vector3.Dot(arm, back), ahead) * Mathf.Rad2Deg, Deviation = Mathf.Atan2(Vector3.Dot(arm, thumb), ahead) * Mathf.Rad2Deg,
                Pronation = Vector3.SignedAngle(Vector3.ProjectOnPlane(shoulder - elbow, arm), Vector3.ProjectOnPlane(thumb, arm), arm) * (left ? -1f : 1f),
                Elbow = Vector3.Angle(shoulder - elbow, wrist - elbow),
            };
        }

        private static string Short(string npcId) => npcId.Replace("world_", "");
        private static string Side(bool left) => left ? "left" : "right";
    }
}
