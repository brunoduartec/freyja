#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.TestTools;

namespace Freyja.NpcAnimation.Tests
{
    // Amostragem Unity do gate de equivalência da spec 118 (T010/T011): a mão direita em espaço do personagem
    // em instantes efetivos fixos, para os dois casos do caso real (velocidade em Interact e trecho em FishingThrow01).
    // Explícito: roda só com include-explicit. Escreve JSON fora do Git em /tmp/freyja-evidence.
    public sealed class StudioActionEquivalenceSampler
    {
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private const string RigGuid = "1c7454b1464f64940a8585f7c956067e";
        private const long RigLocal = 2265145618601765656L;
        private const string PickGuid = "78f3864d163274d24afc2cfa04bd9fe3", InteractGuid = "264a8d7bf87f14746a0ae4631e369ae6", ThrowGuid = "c0b5dc44defdb45769a32163b0f49e09";
        private const long CatalogLocal = 7400000L;
        private const string OutputDirectory = "/tmp/freyja-evidence";

        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static void SetPrivate(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
        private static object GetPrivate(object target, string name) => target.GetType().GetField(name, Private).GetValue(target);

        private static AnimationClip ClipOf(string guid) =>
            AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<AnimationClip>()
                .FirstOrDefault(c => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out string _, out long local) && local == CatalogLocal);

        private sealed class Seg { public string Guid, Phase; public AnimationClip Clip; public float Speed, ClipIn, ClipOut; }

        // Casos fixos, iguais aos do preview: entrada PickUp_Table; execução Interact; saída FishingThrow01.
        private static readonly (string name, Seg[] segments, float[] times)[] Cases =
        {
            ("speed", new[] {
                new Seg { Guid = PickGuid, Phase = "enter", Speed = 1f, ClipIn = 0f, ClipOut = 0.8333333730697632f },
                new Seg { Guid = InteractGuid, Phase = "execute", Speed = 2f, ClipIn = 0f, ClipOut = 2.0f },
                new Seg { Guid = ThrowGuid, Phase = "exit", Speed = 1f, ClipIn = 0f, ClipOut = 1.3000000715255737f } },
                new[] { 0.3f, 0.9f, 1.5f, 2.2f, 3.0f }),
            // Base do critério relativo (decisão do usuário, 01/12): velocidade 1, sem trecho, nos mesmos pontos do clip.
            // Instante efetivo = entrada 0,8333 + clip; saída começa em 2,8333 (entrada + execução 2,0 s).
            ("base", new[] {
                new Seg { Guid = PickGuid, Phase = "enter", Speed = 1f, ClipIn = 0f, ClipOut = 0.8333333730697632f },
                new Seg { Guid = InteractGuid, Phase = "execute", Speed = 1f, ClipIn = 0f, ClipOut = 2.0f },
                new Seg { Guid = ThrowGuid, Phase = "exit", Speed = 1f, ClipIn = 0f, ClipOut = 1.3000000715255737f } },
                new[] { 0.3f, 0.9f, 0.9667f, 2.0f, 2.1667f, 3.2f, 4.0f }),
            ("trim", new[] {
                new Seg { Guid = PickGuid, Phase = "enter", Speed = 1f, ClipIn = 0f, ClipOut = 0.8333333730697632f },
                new Seg { Guid = InteractGuid, Phase = "execute", Speed = 1f, ClipIn = 0f, ClipOut = 2.0f },
                new Seg { Guid = ThrowGuid, Phase = "exit", Speed = 1f, ClipIn = 0.2f, ClipOut = 1.3000000715255737f } },
                new[] { 0.3f, 0.9f, 2.0f, 3.0f, 3.8f }),
        };

        private static ScriptableObject BuildAction(Seg[] segments)
        {
            var actionType = Find("Freyja.Studio.Actions.StudioAction");
            var action = ScriptableObject.CreateInstance(actionType);
            SetPrivate(action, "actionId", "t1180000-0000-4000-8000-0000000001ee");
            SetPrivate(action, "rigSignature", "33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48");
            var segmentType = Find("Freyja.Studio.Actions.StudioActionSegment");
            var array = Array.CreateInstance(segmentType, segments.Length);
            for (var i = 0; i < segments.Length; i++)
            {
                var s = segments[i];
                var segment = Activator.CreateInstance(segmentType);
                SetPrivate(segment, "segmentId", "seg-" + i);
                SetPrivate(segment, "clipGuid", s.Guid);
                SetPrivate(segment, "clipLocalFileId", CatalogLocal.ToString(CultureInfo.InvariantCulture));
                SetPrivate(segment, "clip", s.Clip);
                SetPrivate(segment, "phase", s.Phase);
                SetPrivate(segment, "speed", s.Speed);
                SetPrivate(segment, "clipIn", s.ClipIn);
                SetPrivate(segment, "clipOut", s.ClipOut);
                SetPrivate(segment, "durationSeconds", (s.ClipOut - s.ClipIn) / s.Speed);
                array.SetValue(segment, i);
            }
            SetPrivate(action, "segments", array);
            SetPrivate(action, "schemaVersion", 5);
            SetPrivate(action, "repeatMode", "once");
            SetPrivate(action, "repeatCount", 0);
            SetPrivate(action, "events", Array.CreateInstance(Find("Freyja.Studio.Actions.StudioActionEvent"), 0));
            return action;
        }

        private static string F(float value) => value.ToString("R", CultureInfo.InvariantCulture);

        [UnityTest, Explicit("Amostragem para o gate de equivalência da spec 118 (preview × Unity).")]
        public IEnumerator SampleRightHandForEquivalenceGate()
        {
            Directory.CreateDirectory(OutputDirectory);
            var rig = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(RigGuid))
                .First(a => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out string _, out long local) && local == RigLocal);
            foreach (var (name, segments, times) in Cases)
            {
                foreach (var s in segments) s.Clip = ClipOf(s.Guid);
                Assert.That(segments.All(s => s.Clip != null), Is.True, "clips do catálogo ausentes no Unity: " + name);
                var action = BuildAction(segments);
                var go = UnityEngine.Object.Instantiate((GameObject)rig);
                var animator = go.GetComponentInChildren<Animator>(true);
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Art/Animations/NpcSystemDemo/SharedResident.controller");
                var bindings = go.AddComponent(Find("Freyja.NpcScheduling.Unity.NpcAnimatorBindings"));
                SetPrivate(bindings, "animator", animator);
                try
                {
                    var begin = bindings.GetType().GetMethod("TryBeginAction");
                    var args = new object[] { action, "sample-" + name, null };
                    Assert.That((bool)begin.Invoke(bindings, args), Is.True, "início recusado: " + args[2]);
                    var advance = bindings.GetType().GetMethod("AdvanceAction", Private);
                    var graph = (PlayableGraph)GetPrivate(bindings, "actionGraph");
                    var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                    Assert.That(hand, Is.Not.Null, "osso da mão direita ausente");
                    var root = animator.transform;
                    var json = new StringBuilder();
                    json.Append("{\"case\":\"" + name + "\",\"samples\":[");
                    for (var i = 0; i < times.Length; i++)
                    {
                        var elapsed = (double)GetPrivate(bindings, "lifecycleElapsed");
                        var delta = (float)(times[i] - elapsed);
                        // Avanço exato pela própria máquina de ação (sem frames), depois avalia o grafo para aplicar a pose.
                        advance.Invoke(bindings, new object[] { delta });
                        graph.Evaluate(0f);
                        var local = root.InverseTransformPoint(hand.position);
                        var rot = Quaternion.Inverse(root.rotation) * hand.rotation;
                        var clock = (double)GetPrivate(bindings, "lifecycleElapsed");
                        if (i > 0) json.Append(",");
                        json.Append("{\"t\":" + F(times[i]) + ",\"clock\":" + clock.ToString("R", CultureInfo.InvariantCulture) +
                            ",\"pos\":[" + F(local.x) + "," + F(local.y) + "," + F(local.z) + "],\"rot\":[" + F(rot.x) + "," + F(rot.y) + "," + F(rot.z) + "," + F(rot.w) + "]}");
                        TestContext.WriteLine($"{name} t={times[i]:F3} clock={clock:F4} hand={local}");
                    }
                    json.Append("],\"state\":\"" + (string)bindings.GetType().GetProperty("ActionState").GetValue(bindings) + "\"}");
                    File.WriteAllText(Path.Combine(OutputDirectory, "118-unity-" + name + ".json"), json.ToString());
                    bindings.GetType().GetMethod("CancelAction").Invoke(bindings, new object[] { "sample-" + name });
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(go);
                    UnityEngine.Object.DestroyImmediate(action);
                }
                yield return null;
            }
        }
    }
}
#endif
