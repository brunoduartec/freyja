// Spec 194: plantas vistas de cima (câmera do jogo ortográfica), cortando o que fica acima de cada piso.
var h = GameObject.Find("Ilha v3 — teste/Lotes/Marçal (Raul)/Construção — Casa_Marcal_Raul_194").transform;
string D = "/private/tmp/claude-501/s/984719372494/scratchpad/fotos194/";
var panel = UnityEngine.Object.FindAnyObjectByType<Freyja.Prototype.IslandInterfacePanels>(); if (panel) { try { panel.GetType().GetMethod("Close", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public).Invoke(panel, new object[]{true}); } catch {} await System.Threading.Tasks.Task.Delay(1500); }
var rig = UnityEngine.Object.FindAnyObjectByType<Freyja.Prototype.CaisCameraRig>(); if (rig) rig.enabled = false;
var clock = UnityEngine.Object.FindAnyObjectByType<Freyja.Environment.CoastalDayNight>(); clock.SetHour(12f);
var pl = GameObject.Find("PlayerPrototype"); var cc = pl.GetComponent<CharacterController>();
cc.enabled = false; pl.transform.position = h.TransformPoint(new Vector3(-3f, 0.3f, -3f)); cc.enabled = true;
var cam = Camera.main; bool ortho = cam.orthographic; float size = cam.orthographicSize;
var rs = h.GetComponentsInChildren<Renderer>();
foreach (var (name, cut) in new[] { ("descartar", 2.2f), ("planta-terreo", 2.2f), ("planta-superior", 4.7f) }) {
  foreach (var r in rs) r.enabled = h.InverseTransformPoint(r.bounds.center).y < cut && !r.transform.IsChildOf(h.Find("Telhado"));
  cam.orthographic = true; cam.orthographicSize = 3.9f;
  cam.transform.position = h.TransformPoint(new Vector3(2.7f, 30f, 2.15f));
  cam.transform.rotation = h.rotation * Quaternion.Euler(90f, 0f, 0f);
  await System.Threading.Tasks.Task.Delay(1500);
  ScreenCapture.CaptureScreenshot(D + name + ".png"); await System.Threading.Tasks.Task.Delay(800);
}
foreach (var r in rs) r.enabled = true;
cam.orthographic = ortho; cam.orthographicSize = size; clock.SetHour(10.5f); if (rig) rig.enabled = true;
return "ok";
