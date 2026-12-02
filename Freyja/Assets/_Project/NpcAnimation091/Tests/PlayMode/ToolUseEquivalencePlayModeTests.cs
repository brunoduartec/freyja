#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using Freyja.Studio.ToolUse;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Freyja.NpcAnimation.Tests
{
    // Spec 129 (T008): o prop do template (ToolUseTemplatePlayer) e o prop da ação com o mesmo ajuste
    // (NpcUnityActivityPorts.ApplyActionEvent, o código real de encaixe da ação) devem ficar no mesmo lugar da mão.
    // Mede a posição na mão, a rotação na mão e o tamanho em metros. A pose não entra: a comparação é na mão.
    public sealed class ToolUseEquivalencePlayModeTests
    {
        private const float MaxMeters = 0.005f;
        private const float MaxDegrees = 1f;
        private static readonly BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static void SetField(object target, string name, object value) =>
            target.GetType().GetField(name, PrivateInstance).SetValue(target, value);

        // Posição do modelo na mão em metros (a escala mundial da mão converte o espaço local em metros), rotação e tamanho.
        private static (Vector3 meters, Quaternion rotation, float size) Measure(Transform hand, Transform model) =>
            (Vector3.Scale(hand.InverseTransformPoint(model.position), hand.lossyScale),
             Quaternion.Inverse(hand.rotation) * model.rotation,
             ToolUseTemplate.PropDiagonalMeters(model));

        [TestCase("Assets/_Project/Studio/Templates/Pescar_com_vara.tooluse")]
        [TestCase("Assets/_Project/Studio/Templates/Pegar_balde.tooluse")]
        public void ToolUseTemplateAndImportedActionPlaceTheSameProp(string templatePath)
        {
            var template = AssetDatabase.LoadMainAssetAtPath(templatePath) as ToolUseTemplate;
            Assert.That(template, Is.Not.Null, "template importado como ToolUseTemplate");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista/IvoBatista.prefab");
            Assert.That(prefab, Is.Not.Null, "Ivo");
            var templateActor = UnityEngine.Object.Instantiate(prefab);
            var actionActor = UnityEngine.Object.Instantiate(prefab);
            try
            {
                // A: template pelo Player (código real do ToolUseTemplatePlayer).
                // O Player exige Animator no mesmo GameObject: fica no objeto que já tem o Animator humanoide do Ivo.
                var templateAnimator = templateActor.GetComponentInChildren<Animator>(true);
                var player = templateAnimator.gameObject.AddComponent<ToolUseTemplatePlayer>();
                SetField(player, "template", template);
                SetField(player, "playOnStart", false);
                player.Play();
                var templateHand = templateAnimator.GetBoneTransform(template.Hand);
                var templateModel = player.PropInstance.transform.GetChild(0);

                // B: a ação com o mesmo ajuste. O ajuste é o que o Studio grava: templateToBoneLocal (posição e escala ÷ escala da mão).
                var animatorA = actionActor.GetComponentInChildren<Animator>(true);
                var actionHand = animatorA.GetBoneTransform(template.Hand);
                var handScale = ToolUseTemplate.HandScale(animatorA.transform, actionHand);
                ToolUseTemplate.ToBoneLocal(template.LocalPosition, template.EffectiveLocalScale, handScale, out var fitPosition, out var fitScale);
                var actionType = Find("Freyja.Studio.Actions.StudioAction");
                var action = ScriptableObject.CreateInstance(actionType);
                SetField(action, "propInstanceId", "teste-129");
                SetField(action, "propPrefab", template.Prop);
                SetField(action, "propAnchorSemanticId", template.Hand == HumanBodyBones.LeftHand ? "LeftHand" : "RightHand");
                SetField(action, "propAnchorNodePath", "");
                SetField(action, "propLocalPosition", fitPosition);
                SetField(action, "propLocalRotation", template.LocalRotation);
                SetField(action, "propLocalScale", fitScale);
                SetField(action, "propLocalPivot", template.LocalPivot);
                var bindingsType = Find("Freyja.NpcScheduling.Unity.NpcAnimatorBindings");
                var bindings = actionActor.AddComponent(bindingsType);
                SetField(bindings, "animator", animatorA);
                var portsType = Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts");
                var ports = actionActor.AddComponent(portsType);
                SetField(ports, "animations", bindings);
                var attach = Activator.CreateInstance(Find("Freyja.Studio.Actions.StudioActionEvent"));
                SetField(attach, "eventType", "attach");
                // spec 119 (v7): cada evento referencia a instância de prop que ele move.
                SetField(attach, "propInstanceId", "teste-129");
                var error = (string)portsType.GetMethod("ApplyActionEvent", PrivateInstance)
                    .Invoke(ports, new object[] { "token-teste-129", "execucao-teste-129", action, attach });
                Assert.That(error, Is.Null, "o encaixe da ação aconteceu: " + error);
                var actionRoot = actionHand.Find("FreyjaActionProp");
                Assert.That(actionRoot, Is.Not.Null, "prop da ação na mão");
                var actionModel = actionRoot.GetChild(0);

                var (templateMeters, templateRotation, templateSize) = Measure(templateHand, templateModel);
                var (actionMeters, actionRotation, actionSize) = Measure(actionHand, actionModel);
                var distance = Vector3.Distance(templateMeters, actionMeters);
                var angle = Quaternion.Angle(templateRotation, actionRotation);
                var sizeRelative = Mathf.Abs(templateSize - actionSize) / Mathf.Max(templateSize, 1e-6f);
                var report = $"{templatePath}: mão {template.Hand}, pivô {template.LocalPivot}, escala efetiva {template.EffectiveLocalScale.x:0.###}, " +
                    $"rot. template {templateRotation.eulerAngles} · rot. ação {actionRotation.eulerAngles} · pais template {templateModel.parent.parent.name}/{templateModel.parent.parent.parent.name} ação {actionRoot.parent.name}/{actionRoot.parent.parent.name} · mão template {templateHand.rotation.eulerAngles} ação {actionHand.rotation.eulerAngles} · modelo local template {templateModel.localPosition} ação {actionModel.localPosition}, " +
                    $"escala da mão {handScale:0.######} · posição {distance * 1000f:0.00} mm · rotação {angle:0.000}° · tamanho {templateSize:0.0000} vs {actionSize:0.0000} m";
                Debug.Log("EQUIVALÊNCIA 129 " + report);
                TestContext.WriteLine("EQUIVALÊNCIA 129 " + report);
                Assert.That(distance, Is.LessThanOrEqualTo(MaxMeters), "posição do prop em metros na mão · " + report);
                Assert.That(angle, Is.LessThanOrEqualTo(MaxDegrees), "rotação do prop na mão · " + report);
                Assert.That(sizeRelative, Is.LessThanOrEqualTo(1e-3f), "tamanho mundial do prop · " + report);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(templateActor);
                UnityEngine.Object.DestroyImmediate(actionActor);
            }
        }
    }
}
#endif
