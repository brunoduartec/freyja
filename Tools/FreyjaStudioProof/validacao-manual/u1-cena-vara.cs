using System;
using System.Linq;
using System.Reflection;
using Freyja.Studio.ToolUse;
using UnityEditor;
using UnityEngine;
// U1 (temporário, em Play Mode, nada salvo): template × ação lado a lado com o Ivo.
// Placeholders: Assets/_Project/Studio/Templates/Pescar_com_vara.tooluse (caminho do .tooluse), Assets/_Project/Studio/Actions/Definitions/18e600b5-fa58-4c95-93d6-50ba1007fd4b.asset (caminho do .asset da ação importada), vara (vara|balde).
static Type Find(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).First(t => t != null);
static void SetF(object o, string n, object v) => o.GetType().GetField(n, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(o, v);
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista/IvoBatista.prefab");
var template = AssetDatabase.LoadMainAssetAtPath("Assets/_Project/Studio/Templates/Pescar_com_vara.tooluse") as ToolUseTemplate;
var actionAsset = AssetDatabase.LoadMainAssetAtPath("Assets/_Project/Studio/Actions/Definitions/18e600b5-fa58-4c95-93d6-50ba1007fd4b.asset") as ScriptableObject;
if (prefab == null || template == null || actionAsset == null) return "ERRO: asset ausente (prefab/template/ação)";
var rootGo = new GameObject("U1 Teste vara");
var actorT = UnityEngine.Object.Instantiate(prefab, new Vector3(2000f, 0f, 0f), Quaternion.identity, rootGo.transform);
var actorA = UnityEngine.Object.Instantiate(prefab, new Vector3(2001.6f, 0f, 0f), Quaternion.identity, rootGo.transform);
actorT.name = "Ivo_Template"; actorA.name = "Ivo_Acao";
// A: template pelo Player real
var animT = actorT.GetComponentInChildren<Animator>(true);
var player = animT.gameObject.AddComponent<ToolUseTemplatePlayer>();
SetF(player, "template", template); SetF(player, "playOnStart", false);
player.Play();
var tHand = animT.GetBoneTransform(template.Hand);
var tModel = player.PropInstance.transform.GetChild(0);
// B: ação importada pelos portos reais
var animA = actorA.GetComponentInChildren<Animator>(true);
var bindings = actorA.AddComponent(Find("Freyja.NpcScheduling.Unity.NpcAnimatorBindings"));
SetF(bindings, "animator", animA);
var ports = actorA.AddComponent(Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts"));
SetF(ports, "animations", bindings);
var attach = Activator.CreateInstance(Find("Freyja.Studio.Actions.StudioActionEvent"));
SetF(attach, "eventType", "attach");
var aHand = animA.GetBoneTransform(template.Hand);
var err = (string)Find("Freyja.NpcScheduling.Unity.NpcUnityActivityPorts").GetMethod("ApplyActionEvent", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ports, new object[] { "token-u1-vara", "exec-u1-vara", actionAsset, attach });
var aRoot = aHand.Find("FreyjaActionProp");
var aModel = aRoot != null && aRoot.childCount > 0 ? aRoot.GetChild(0) : null;
// câmeras temporárias
var mid = new Vector3(2000.8f, 1.0f, 0f);
var camW = new GameObject("U1 Camera Par"); var cw = camW.AddComponent<Camera>(); cw.fieldOfView = 40f;
camW.transform.position = mid + new Vector3(0f, 0.3f, 3.2f); camW.transform.LookAt(mid);
var hand = tHand.position;
var camD = new GameObject("U1 Camera Detalhe"); var cd = camD.AddComponent<Camera>(); cd.fieldOfView = 30f;
camD.transform.position = hand + new Vector3(0.0f, 0.15f, 0.9f); camD.transform.LookAt(hand);
string Rel(Transform h, Transform m) => m == null ? "(sem modelo)" : $"pos_mao={h.InverseTransformPoint(m.position)} rot_local={m.localRotation.eulerAngles} escala_mundo={m.lossyScale} pos_mundo={m.position}";
return $"ok · erro_encaixe={(err ?? "null")} · TEMPLATE: {Rel(tHand, tModel)} · ACAO: {Rel(aHand, aModel)} · maoT={tHand.position} maoA={aHand.position} · camera par e detalhe criadas";
