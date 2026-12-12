using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Freyja.Prototype;

// Executar via script run no Play Mode; resultado em /tmp/freyja198-instrumentado.txt.
public static class Freyja198Instrumentado
{
    static Gamepad pad;
    static CaisPlayerController player;
    static CaisSessionController session;
    static int index, stalls, reverseEvents, dropEvents;
    static float start, lastStall, lastSample, worstReverse, worstDrop;
    static Vector3 stallPosition, samplePosition, sampleDirection;
    static readonly Vector2[] Points = {
        new(-27,-45), new(-12,-48), new(-4.5f,-46.5f), new(-6,-36), new(-5,-9),
        new(2,2), new(5.5f,5), new(5.5f,16), new(5.5f,24), new(13,29),
        new(7,33), new(11,36.5f), new(12.5f,42.5f), new(14.5f,45.5f),
        new(10.5f,47.5f), new(10,50)
    };
    const string Path = "/tmp/freyja198-instrumentado.txt";

    public static string Main()
    {
        player = Object.FindFirstObjectByType<CaisPlayerController>();
        session = Object.FindFirstObjectByType<CaisSessionController>();
        var panels = Object.FindFirstObjectByType<IslandInterfacePanels>();
        typeof(IslandInterfacePanels).GetMethod("Close", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(panels, new object[] { true });
        session.CaptureControl();
        pad = InputSystem.AddDevice<Gamepad>();
        start = lastStall = lastSample = Time.time;
        samplePosition = stallPosition = player.transform.position;
        sampleDirection = Vector3.zero;
        index = stalls = reverseEvents = dropEvents = 0;
        worstReverse = worstDrop = 0;
        File.WriteAllText(Path, "started\n");
        EditorApplication.update += Step;
        return "started";
    }

    static void Step()
    {
        if (!EditorApplication.isPlaying) { Finish("play stopped"); return; }
        Vector3 position = player.transform.position;
        if (Time.time - lastSample >= .25f)
        {
            Vector3 delta = position - samplePosition;
            float backwards = Mathf.Max(0, -Vector3.Dot(Vector3.ProjectOnPlane(delta, Vector3.up), sampleDirection));
            float drop = Mathf.Max(0, -delta.y);
            worstReverse = Mathf.Max(worstReverse, backwards);
            worstDrop = Mathf.Max(worstDrop, drop);
            if (backwards > .08f) reverseEvents++;
            if (drop > .35f) dropEvents++;
            samplePosition = position;
            lastSample = Time.time;
        }
        Vector2 deltaToPoint = Points[index] - new Vector2(position.x - 400, position.z);
        if (deltaToPoint.magnitude < 1f)
        {
            index++;
            if (index == Points.Length) { Finish("arrived"); return; }
            deltaToPoint = Points[index] - new Vector2(position.x - 400, position.z);
        }
        if (Time.time - lastStall >= 3f)
        {
            if (Vector2.Distance(new Vector2(position.x, position.z), new Vector2(stallPosition.x, stallPosition.z)) < .3f)
            { stalls++; Finish("stalled"); return; }
            stallPosition = position;
            lastStall = Time.time;
        }
        sampleDirection = new Vector3(deltaToPoint.x, 0, deltaToPoint.y).normalized;
        var camera = player.CameraTransform;
        Vector3 forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(camera.right, Vector3.up).normalized;
        InputSystem.QueueStateEvent(pad, new GamepadState {
            leftStick = new Vector2(Vector3.Dot(sampleDirection, right), Vector3.Dot(sampleDirection, forward))
        });
        if (Time.time - start > 120f) Finish("timeout");
    }

    static void Finish(string result)
    {
        EditorApplication.update -= Step;
        if (pad != null) InputSystem.RemoveDevice(pad);
        File.WriteAllText(Path, $"{result}; seconds={Time.time-start:F1}; waypoint={index}/{Points.Length}; " +
            $"pos={player.transform.position}; stalls={stalls}; recoveries={session.RecoveryCount}; " +
            $"reverse_events_gt_0.08m={reverseEvents}; max_reverse={worstReverse:F3}m; " +
            $"drop_events_gt_0.35m={dropEvents}; max_drop={worstDrop:F3}m; sample_interval=0.25s; " +
            $"captured={session.IsCaptured}; modal={session.IsModalOpen}");
    }
}
