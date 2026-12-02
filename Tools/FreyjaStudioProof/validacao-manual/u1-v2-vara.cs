using System;
using System.Linq;
using System.Reflection;
using Freyja.Studio.ToolUse;
using UnityEditor;
using UnityEngine;
// U1 v2 (temporário, Play Mode, nada salvo). Placeholders: Assets/_Project/Studio/Templates/Pescar_com_vara.tooluse, Assets/_Project/Studio/Actions/Definitions/add480db-539d-4df6-92ec-57262dd0b3ec.asset, vara.
// Pose do corpo: o template é avaliado uma vez e a pose humana é copiada para o Ivo da ação; os dois Animators ficam desligados.
static Type Find(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).First(t => t != null);
static void SetF(object o, string n, object v) => o.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(o, v);
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista/IvoBatista.prefab");
var template = AssetDatabase.LoadMainAssetAtPath("Assets/_Project/Studio/Templates/Pescar_com_vara.tooluse") as ToolUseTemplate;
var actionAsset = AssetDatabase.LoadMainAssetAtPath("Assets/_Project/Studio/Actions/Definitions/add480db-539d-4df6-92ec-57262dd0b3ec.asset") as ScriptableObject;
if (prefab == null || template == null || actionAsset == null) return "ERRO: asset ausente";
var rootGo = new GameObject("U1 v2 vara");
var actorT = UnityEngine.Object.Instantiate(prefab, new Vector3(2000f, 0f, 0f), Quaternion.identity, rootGo.transform);
var actorA = UnityEngine.Object.Instantiate(prefab, new Vector3(2001.6f, 0f, 0f), Quaternion.identity, rootGo.transform);
actorT.name = "Ivo_Template"; actorA.name = "Ivo_Acao";
var animT = actorT.GetComponentInChildren<Animator>(true);
var player = animT.gameObject.AddComponent<ToolUseTemplatePlayer>();
SetF(player, "template", template); SetF(player, "playOnStart", false);
player.Play();
var animA = actorA.GetComponentInChildren<Animator>(true);
var bindings = actorA.AddComponent(Find("Freyja.NpcScheduling.Unity.NpcAnimatorBindings"));
SetF(bindings, "animator", animA);
var ports = actorA.AddComponent(Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts"));
SetF(ports, "animations", bindings);
var attach = Activator.CreateInstance(Find("Freyja.Studio.Actions.StudioActionEvent"));
SetF(attach, "eventType", "attach");
var err = (string)Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts").GetMethod("ApplyActionEvent", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ports, new object[] { "token-u1v2-vara", "exec-u1v2-vara", actionAsset, attach });
// Congela a pose: avalia o template uma vez, copia para o corpo da ação e desliga os dois Animators.
animT.Update(0f);
var poseHandlerT = new HumanPoseHandler(animT.avatar, animT.transform);
var pose = new HumanPose();
poseHandlerT.GetHumanPose(ref pose);
animT.enabled = false; animA.enabled = false;
var poseHandlerA = new HumanPoseHandler(animA.avatar, animA.transform);
poseHandlerA.SetHumanPose(ref pose);
var tHand = animT.GetBoneTransform(template.Hand);
var aHand = animA.GetBoneTransform(template.Hand);
var propT = player.PropInstance.transform;
var aRoot = aHand.Find("FreyjaActionProp");
if (aRoot == null || aRoot.childCount == 0) return "ERRO: prop da ação não encaixou · erro=" + (err ?? "null");
var propA = aRoot.GetChild(0);
Bounds Bnd(Transform t) { var rs = t.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
var bT = Bnd(propT); var bA = Bnd(propA);
// Câmera par (os dois corpos, mesma pose)
var mid = new Vector3(2000.8f, 1.0f, 0f);
var camW = new GameObject("U1 Camera Par"); var cw = camW.AddComponent<Camera>(); cw.fieldOfView = 40f;
camW.transform.position = mid + new Vector3(0f, 0.3f, 3.2f); camW.transform.LookAt(mid);
// Câmeras de detalhe: cada uma a ~0,6 m do centro do próprio prop, mesmo enquadramento relativo
var camDT = new GameObject("U1 Camera Detalhe T"); var cdt = camDT.AddComponent<Camera>(); cdt.fieldOfView = 30f;
camDT.transform.position = bT.center + new Vector3(0f, 0f, 0.6f); camDT.transform.LookAt(bT.center);
var camDA = new GameObject("U1 Camera Detalhe A"); var cda = camDA.AddComponent<Camera>(); cda.fieldOfView = 30f;
camDA.transform.position = bA.center + new Vector3(0f, 0f, 0.6f); camDA.transform.LookAt(bA.center);
// Medidas comparáveis: posição do prop relativa à mão (mundo), rotação relativa à mão, tamanho do bounds
var relT = tHand.InverseTransformPoint(propT.position); var relA = aHand.InverseTransformPoint(propA.position);
var rotT = Quaternion.Inverse(tHand.rotation) * propT.rotation; var rotA = Quaternion.Inverse(aHand.rotation) * propA.rotation;
return $"ok · erro={(err ?? "null")} · mao T={tHand.position} A={aHand.position} · prop rel-mao T={relT} A={relA} · rot rel-mao T={rotT.eulerAngles} A={rotA.eulerAngles} · escala T={propT.lossyScale} A={propA.lossyScale} · bounds T={bT.size} A={bA.size} · centro T={bT.center} A={bA.center} · angulo={Quaternion.Angle(rotT, rotA):0.000} · dist_rel={Vector3.Distance(relT, relA) * 1000f:0.00} mm";
