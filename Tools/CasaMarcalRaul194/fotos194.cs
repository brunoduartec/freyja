// Spec 194: fotos com a câmera do jogo (ScreenCapture em Play Mode), jogador posto em pontos da casa.
var h = GameObject.Find("Ilha v3 — teste/Lotes/Marçal (Raul)/Construção — Casa_Marcal_Raul_194").transform;
var pl = GameObject.Find("PlayerPrototype"); var cc = pl.GetComponent<CharacterController>();
var clock = UnityEngine.Object.FindAnyObjectByType<Freyja.Environment.CoastalDayNight>();
string D = "/private/tmp/claude-501/s/984719372494/scratchpad/fotos194/";
var shots = new System.Collections.Generic.Dictionary<string,(float x,float y,float h,float yaw,float hora, Vector3 cam, Vector3 look)> {
 ["fachada"]=(-3f,7f,0f,0f,10.5f, new Vector3(-2.6f,3.2f,-7.6f), new Vector3(2.7f,2.6f,0.2f)),
 ["varanda"]=(-3f,7f,0f,0f,10.5f, new Vector3(4.3f,4.3f,-0.2f), new Vector3(0.8f,2.9f,-0.8f)),
 ["sala-cozinha"]=(-3f,7f,0f,0f,10.5f, new Vector3(0.5f,2.1f,3.9f), new Vector3(4.6f,0.7f,1.4f)),
 ["motor-na-mesa"]=(-3f,7f,0f,0f,10.5f, new Vector3(2.3f,1.75f,1.15f), new Vector3(2.3f,0.85f,2.4f)),
 ["quarto-raul"]=(-3f,7f,0f,0f,10.5f, new Vector3(2.4f,4.6f,4.1f), new Vector3(0.6f,3.0f,1.2f)),
 ["quarto-nina"]=(-3f,7f,0f,0f,10.5f, new Vector3(3.0f,4.6f,0.45f), new Vector3(4.3f,3.0f,3.2f)),
 ["caixa-com-cadeado"]=(-3f,7f,0f,0f,10.5f, new Vector3(3.9f,3.9f,1.9f), new Vector3(3.19f,2.8f,3.3f)),
 ["noite"]=(-3f,7f,0f,0f,20.8f, new Vector3(-2.6f,3.2f,-7.6f), new Vector3(2.7f,2.6f,0.2f)) };
var panel = UnityEngine.Object.FindAnyObjectByType<Freyja.Prototype.IslandInterfacePanels>(); if (panel) { try { panel.GetType().GetMethod("Close", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public).Invoke(panel, new object[]{true}); } catch {} await System.Threading.Tasks.Task.Delay(1500); }
var rig = UnityEngine.Object.FindAnyObjectByType<Freyja.Prototype.CaisCameraRig>(); if (rig) rig.enabled = false;
var cam = Camera.main; float fov = cam.fieldOfView;
var sb = new System.Text.StringBuilder();
foreach (var name in (System.IO.File.Exists(D + "lista.txt") ? System.IO.File.ReadAllText(D + "lista.txt").Trim() : string.Join(",", shots.Keys)).Split(',')) {
  var s = shots[name]; clock.SetHour(s.hora);
  var w = h.TransformPoint(new Vector3(s.x, s.h + 0.3f, s.y));
  if (Physics.Raycast(w + Vector3.up * 1.2f, Vector3.down, out var g, 20f, ~0, QueryTriggerInteraction.Ignore)) w = g.point + Vector3.up * 0.05f;
  cc.enabled = false; pl.transform.SetPositionAndRotation(w, h.rotation * Quaternion.Euler(0, s.yaw, 0)); cc.enabled = true;
  cam.fieldOfView = name.StartsWith("fachada") || name.StartsWith("porta") || name == "noite" ? fov : 62f;
  cam.transform.position = h.TransformPoint(s.cam); cam.transform.LookAt(h.TransformPoint(s.look));
  await System.Threading.Tasks.Task.Delay(2500);
  ScreenCapture.CaptureScreenshot(D + name + ".png"); await System.Threading.Tasks.Task.Delay(800);
  sb.Append(name + " ");
}
cam.fieldOfView = fov; clock.SetHour(10.5f); if (rig) rig.enabled = true;
return sb.ToString();
