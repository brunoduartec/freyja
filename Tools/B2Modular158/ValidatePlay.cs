using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.Editor;
using Freyja.Prototype;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

if (!EditorApplication.isPlaying)
    throw new InvalidOperationException("Entre em Play Mode na cena Ilha_Principal.");

var lot = B2ModularPilot.FindLot();
var modular = lot.Find(B2ModularPilot.ModularName);
var player = UnityEngine.Object.FindFirstObjectByType<CaisPlayerController>();
var session = UnityEngine.Object.FindFirstObjectByType<CaisSessionController>();
var rig = session.CameraRig;
var camera = rig.ViewCamera;
var output = Path.GetFullPath("../specs/158-piloto-substituir-casa/evidencias");
Directory.CreateDirectory(output);

const float entryX = -.90f;
const float doorZ = -1.55f;
const float pathZ = -3.8f;
const float insideZ = .25f;
const string bedroomProbe = "modular-quarto-bia";
const float bedroomCrossing = -.365f;
const float bedroomDoorX = 2.69f;
const float bedroomInteriorZ = .525f;
var bedroomRoute = new[]
{
    new Vector2(entryX, bedroomCrossing),
    new Vector2(.85f, bedroomCrossing),
    new Vector2(bedroomDoorX, bedroomCrossing),
    new Vector2(bedroomDoorX, bedroomInteriorZ),
    new Vector2(bedroomDoorX, bedroomCrossing),
    new Vector2(entryX, bedroomCrossing),
    new Vector2(entryX, pathZ)
};
const int bedroomWaypoint = 3;
bool initiallyModular = modular && modular.gameObject.activeSelf;
var tests = new List<Probe>();
if (modular)
{
    tests.Add(new Probe("modular-caminhada", true, true, false, false, entryX));
    tests.Add(new Probe("modular-corrida", true, true, true, false, entryX));
    tests.Add(new Probe(bedroomProbe, true, true, false, false, entryX));
    tests.Add(new Probe("modular-porta-fechada", true, false, false, true, entryX, "Porta"));
    tests.Add(new Probe("modular-parede-frontal", true, true, false, true, entryX + 3.6f, "parede_lisa"));
    tests.Add(new Probe("modular-janela", true, true, false, true, entryX + 1.80f, "caixilho"));
}
tests.Add(new Probe("anterior-restaurada", false, true, false, false, entryX));
var results = new List<object>();

var initialTarget = camera.targetTexture;
if (!initialTarget)
    throw new InvalidOperationException("A câmera do jogo está sem a textura de renderização.");
session.SetModalOpen(true);
player.ControlEnabled = true;
rig.ControlEnabled = true;

int testIndex = 0;
int phase = 0;
int previousFrame = -1;
int reachedWaypoints = 0;
var waypointPositions = new List<object>();
int thresholdFrames = 0;
int unsupportedFrames = 0;
int currentUnsupportedFrames = 0;
int consecutiveUnsupportedFrames = 0;
float peakSpeed = 0f;
float furthestZ = pathZ;
bool jumped = false;
bool movedAtRunSpeed = false;
bool capturedInterior = false;
string[] probeHits = Array.Empty<string>();
double phaseStart = 0;
double testStart = 0;
EditorApplication.CallbackFunction nextFrame = null;

void StartProbe()
{
    Probe test = tests[testIndex];
    if (modular)
    {
        B2ModularPilot.SetModular(test.Modular);
        if (test.Modular)
            B2ModularPilot.SetDoorOpen(test.Open);
    }
    Physics.SyncTransforms();
    var start = lot.TransformPoint(new Vector3(test.X, 0, pathZ));
    var floor = Physics.RaycastAll(start + Vector3.up, Vector3.down, 3f, 1 << LayerMask.NameToLayer("CaisSolid"))
        .OrderBy(h => h.distance).First();
    player.ResetTo(floor.point + Vector3.up * .03f, lot.rotation);
    rig.ResetView(lot.eulerAngles.y);
    phaseStart = testStart = EditorApplication.timeSinceStartup;
    phase = 0;
    reachedWaypoints = 0;
    waypointPositions.Clear();
    thresholdFrames = unsupportedFrames = currentUnsupportedFrames = consecutiveUnsupportedFrames = 0;
    peakSpeed = 0f;
    furthestZ = pathZ;
    jumped = movedAtRunSpeed = capturedInterior = false;
    probeHits = Array.Empty<string>();
    if (test.ExpectBlocked)
    {
        var origin = lot.TransformPoint(new Vector3(test.X, 1.38f, doorZ - 1f));
        probeHits = Physics.RaycastAll(origin, lot.forward, 1.6f, 1 << LayerMask.NameToLayer("CaisSolid"))
            .OrderBy(hit => hit.distance).Select(hit => hit.collider.name).Distinct().ToArray();
    }
    if (test.Name == "modular-caminhada" || test.Name == "anterior-restaurada")
        CaptureExterior(test.Modular ? "b2-modular-fachada" : "b2-anterior-fachada");
}

void CaptureExterior(string name)
{
    var oldPosition = camera.transform.position;
    var oldRotation = camera.transform.rotation;
    var position = lot.TransformPoint(new Vector3(-3.9f, 2.1f, -8.5f));
    var target = lot.TransformPoint(new Vector3(.45f, 1.7f, -.15f));
    camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));
    try { CaptureCamera(name); }
    finally { camera.transform.SetPositionAndRotation(oldPosition, oldRotation); }
}

void CaptureCamera(string name)
{
    var render = camera.targetTexture;
    var previous = RenderTexture.active;
    var pixels = new Texture2D(render.width, render.height, TextureFormat.RGB24, false);
    try
    {
        camera.Render();
        RenderTexture.active = render;
        pixels.ReadPixels(new Rect(0, 0, render.width, render.height), 0, 0);
        pixels.Apply();
        File.WriteAllBytes(Path.Combine(output, name + ".png"), pixels.EncodeToPNG());
    }
    finally
    {
        RenderTexture.active = previous;
        UnityEngine.Object.Destroy(pixels);
    }
}

void FinishProbe(bool passed)
{
    var test = tests[testIndex];
    var current = lot.InverseTransformPoint(player.transform.position);
    var original = lot.Find(B2ModularPilot.OriginalName);
    var legacy = lot.Find("Tripo03");
    bool exclusive = !legacy.gameObject.activeInHierarchy && original.gameObject.activeInHierarchy != (modular && modular.gameObject.activeInHierarchy);
    bool bedroom = test.Name == bedroomProbe;
    var result = new {
        test.Name, test.Modular, exclusive, doorOpen = test.Open, sprint = test.Sprint, passed = passed && exclusive,
        reachedInterior = phase >= 2, returnedToPath = phase >= 2 && current.z < pathZ + .2f,
        reachedBedroom = bedroom ? reachedWaypoints > bedroomWaypoint : (bool?)null,
        waypoints = bedroom ? waypointPositions.ToArray() : null,
        peakSpeed, furthestZ, grounded = player.Body.isGrounded, jumped, movedAtRunSpeed,
        thresholdFrames, unsupportedFrames, consecutiveUnsupportedFrames, probeHits,
        end = new { current.x, current.y, current.z },
        seconds = EditorApplication.timeSinceStartup - testStart
    };
    results.Add(result);
    testIndex++;
    if (testIndex < tests.Count)
    {
        StartProbe();
        return;
    }

    EditorApplication.update -= nextFrame;
    player.SetMoveInput(Vector2.zero);
    player.SetTraversalInput(false, false);
    session.SetModalOpen(false, false);
    if (modular)
    {
        B2ModularPilot.SetModular(initiallyModular);
        B2ModularPilot.SetDoorOpen(true);
    }
    var report = new {
        scene = B2ModularPilot.ScenePath,
        method = "Play Mode, CaisPlayerController com SetMoveInput e SetTraversalInput, salto desabilitado no ensaio",
        doorZ, pathZ, insideZ, playerRadius = player.Body.radius, stepOffset = player.Body.stepOffset,
        camera = new { name = camera.name, initialTarget.width, initialTarget.height },
        results
    };
    var reportName = modular ? "b2-play-mode.json" : "b2-anterior-baseline.json";
    File.WriteAllText(Path.Combine(output, reportName), JsonConvert.SerializeObject(report, Formatting.Indented));
}

void UpdateProbe()
{
    if (!EditorApplication.isPlaying)
    {
        EditorApplication.update -= nextFrame;
        return;
    }
    if (Time.frameCount == previousFrame) return;
    previousFrame = Time.frameCount;
    var test = tests[testIndex];
    var current = lot.InverseTransformPoint(player.transform.position);
    var now = EditorApplication.timeSinceStartup;
    if (phase == 0)
    {
        if (now - phaseStart < .3) return;
        phase = 1;
        phaseStart = now;
    }

    peakSpeed = Mathf.Max(peakSpeed, player.GroundSpeed);
    furthestZ = Mathf.Max(furthestZ, current.z);
    jumped |= player.IsJumping;
    movedAtRunSpeed |= player.IsRunning;
    if (Mathf.Abs(current.z - doorZ) < .45f)
    {
        thresholdFrames++;
        if (!player.Body.isGrounded)
        {
            unsupportedFrames++;
            currentUnsupportedFrames++;
            consecutiveUnsupportedFrames = Mathf.Max(consecutiveUnsupportedFrames, currentUnsupportedFrames);
        }
        else currentUnsupportedFrames = 0;
    }

    if (test.ExpectBlocked && now - phaseStart > 2.6)
    {
        FinishProbe(current.z < doorZ - .13f && current.z > doorZ - .55f && probeHits.Any(hit => hit.StartsWith(test.ExpectedCollider)) && player.Body.isGrounded);
        return;
    }
    if (test.Name == bedroomProbe)
    {
        Vector2 target = bedroomRoute[reachedWaypoints];
        if (Vector2.Distance(new Vector2(current.x, current.z), target) < .055f)
        {
            waypointPositions.Add(new { current.x, current.y, current.z, grounded = player.Body.isGrounded });
            if (reachedWaypoints == 1)
            {
                var position = lot.TransformPoint(new Vector3(-1.47f, 1.77f, bedroomCrossing + .16f));
                var focus = lot.TransformPoint(new Vector3(2.52f, .92f, bedroomCrossing - .21f));
                var oldPosition = camera.transform.position;
                var oldRotation = camera.transform.rotation;
                camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position, Vector3.up));
                try { CaptureCamera("b2-modular-rota-quarto"); }
                finally { camera.transform.SetPositionAndRotation(oldPosition, oldRotation); }
            }
            reachedWaypoints++;
            phaseStart = now;
            if (reachedWaypoints > bedroomWaypoint) phase = 2;
            if (reachedWaypoints == bedroomRoute.Length)
            {
                FinishProbe(!jumped && player.Body.isGrounded && consecutiveUnsupportedFrames == 0);
                return;
            }
            target = bedroomRoute[reachedWaypoints];
        }
        if (now - phaseStart > 6)
        {
            FinishProbe(false);
            return;
        }
        DriveTo(target, test.Sprint);
        return;
    }

    if (test.Name == "modular-caminhada" && !capturedInterior && current.z > -.64f)
    {
        capturedInterior = true;
        var oldPosition = camera.transform.position;
        var oldRotation = camera.transform.rotation;
        var position = lot.TransformPoint(new Vector3(-1.49f, 1.64f, -1.22f));
        var target = lot.TransformPoint(new Vector3(.78f, 1.13f, -.63f));
        camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));
        try { CaptureCamera("b2-modular-interior"); }
        finally { camera.transform.SetPositionAndRotation(oldPosition, oldRotation); }
    }
    if (!test.ExpectBlocked && phase == 1 && current.z >= insideZ - .10f)
    {
        phase = 2;
        phaseStart = now;
    }
    if (phase == 2 && current.z < pathZ + .14f)
    {
        FinishProbe(!jumped && player.Body.isGrounded && thresholdFrames > 0 && (!test.Modular || consecutiveUnsupportedFrames == 0) && (test.Sprint ? movedAtRunSpeed : !movedAtRunSpeed));
        return;
    }
    if (now - phaseStart > 6)
    {
        FinishProbe(false);
        return;
    }

    DriveTo(new Vector2(test.X, phase == 1 ? insideZ : pathZ), test.Sprint);
}

void DriveTo(Vector2 target, bool sprint)
{
    // Editor focus changes may release gameplay input during this automated drive.
    player.ControlEnabled = true;
    Vector3 desired = Vector3.ProjectOnPlane(lot.TransformPoint(new Vector3(target.x, 0, target.y)) - player.transform.position, Vector3.up).normalized;
    Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
    Vector3 right = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
    player.SetMoveInput(new Vector2(Vector3.Dot(desired, right), Vector3.Dot(desired, forward)));
    player.SetTraversalInput(sprint, false);
}

nextFrame = UpdateProbe;
StartProbe();
EditorApplication.update += nextFrame;
return new { testCount = tests.Count, output };

class Probe
{
    public readonly string Name;
    public readonly bool Modular;
    public readonly bool Open;
    public readonly bool Sprint;
    public readonly bool ExpectBlocked;
    public readonly float X;
    public readonly string ExpectedCollider;

    public Probe(string name, bool modular, bool open, bool sprint, bool expectBlocked, float x, string expectedCollider = "")
    {
        Name = name;
        Modular = modular;
        Open = open;
        Sprint = sprint;
        ExpectBlocked = expectBlocked;
        X = x;
        ExpectedCollider = expectedCollider;
    }
}
