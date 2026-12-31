using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using System.IO;
using System.Text;
#endif
using Freyja.Environment;
using Freyja.NpcScheduling.Execution;
using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    [DisallowMultipleComponent]
    public sealed class NpcWorldRuntimeDriver : MonoBehaviour
    {
        [SerializeField] private CoastalDayNight clock;
        [SerializeField] private NpcActivityController[] hosts = Array.Empty<NpcActivityController>();
        [SerializeField] private string weather = "clear";
        [SerializeField, TextArea] private string runtimeStatus;

        private readonly List<NpcActivityController> activeHosts = new List<NpcActivityController>();
        private readonly HashSet<NpcActivityController> resumeAfterCleanup = new HashSet<NpcActivityController>();
        private readonly HashSet<string> reportedDiagnostics = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> hostIdCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<NpcActivityController> candidates = new List<NpcActivityController>();

        private WorldClockProjection projection;
        private WorldContextSnapshot worldContext;
        private GameTimeSnapshot currentTime;
        // Sinais do dia (spec 232): ligam exceções de rotina e apagam na virada.
        private readonly Dictionary<string, bool> dayFlags = new Dictionary<string, bool>(StringComparer.Ordinal);
        private int dayFlagsDay;
        private bool hostsValidated;
        private bool deferHostValidation;
        private int lastStatusDay = -1;
        private int lastStatusMinute = -1;

        public bool IsReady => clock != null && hostsValidated && activeHosts.Count > 0;
        public GameTimeSnapshot CurrentGameTime => currentTime;
        public string RuntimeStatus => runtimeStatus;
#if UNITY_EDITOR
        public CoastalDayNight EditorClock => clock;
        public bool EditorHostsValidated => hostsValidated;
        public int EditorConfiguredHostCount => hosts == null ? 0 : hosts.Length;
        public int EditorInactiveHostCount
        {
            get
            {
                if (hosts == null) return 0;
                int count = 0;
                foreach (NpcActivityController host in hosts)
                    if (host == null || !host.isActiveAndEnabled) count++;
                return count;
            }
        }
        public int EditorRejectedHostCount => hostsValidated ? Math.Max(0, EditorConfiguredHostCount - EditorInactiveHostCount - activeHosts.Count) : 0;
        public NpcActivityController[] EditorGetHosts()
        {
            if (!hostsValidated) return Array.Empty<NpcActivityController>();
            var copy = new List<NpcActivityController>(activeHosts);
            copy.Sort((a, b) => string.Compare(a != null ? a.NpcId : null, b != null ? b.NpcId : null, StringComparison.Ordinal));
            return copy.ToArray();
        }
#endif

        private void Awake()
        {
            if (gameObject.scene.name != "Ilha_Principal") return;
            var workplaces = Resources.Load<GameObject>("IslandWorkplaces");
            if (!workplaces) return;
            var points = Instantiate(workplaces, Vector3.zero, Quaternion.identity, transform).transform;
            // Quem compartilha a mesma porta recebe espaço próprio para voltar para casa.
            foreach (var host in hosts)
                if (host && host.TryGetComponent<NpcUnityActivityPorts>(out var ports))
                    ports.HomePosition = points.Find("Home_" + host.NpcId);
        }

        /// <summary>Liga um sinal até o fim do dia. As exceções de rotina que dependem dele passam a valer no próximo quadro.</summary>
        public void RaiseForToday(string flag)
        {
            if (String.IsNullOrWhiteSpace(flag)) return;
            dayFlags[flag] = true;
            dayFlagsDay = currentTime?.AbsoluteDay ?? projection?.AbsoluteDay ?? 1;
            RefreshContext();
        }

        // A campanha pode retirar um morador antes da primeira validação ou com a rotina em curso.
        internal void Unregister(NpcActivityController host)
        {
            if (host == null || hosts == null) return;
            hosts = Array.FindAll(hosts, candidate => candidate != host);
            activeHosts.Remove(host);
            resumeAfterCleanup.Remove(host);
        }

        internal void Capture(out int day, List<string> flags)
        {
            day = currentTime?.AbsoluteDay ?? 1;
            foreach (KeyValuePair<string, bool> flag in dayFlags)
                if (flag.Value) flags.Add(flag.Key);
        }

        /// <summary>
        /// Recomeça o calendário num dia salvo (spec 245), com o relógio já na hora certa. Só vale antes do primeiro
        /// quadro das rotinas: depois dele, voltar no tempo as pararia.
        /// </summary>
        internal void Restore(int day, List<string> flags)
        {
            projection = new WorldClockProjection(day);
            currentTime = null;
            dayFlags.Clear();
            RefreshContext();
            foreach (string flag in flags) RaiseForToday(flag);
        }

        private void RefreshContext() =>
            worldContext = new WorldContextSnapshot(String.IsNullOrWhiteSpace(weather) ? "clear" : weather, dayFlags);

        private void OnEnable()
        {
            projection = new WorldClockProjection();
            dayFlags.Clear();
            RefreshContext();
            currentTime = null;
            lastStatusDay = -1;
            lastStatusMinute = -1;
            runtimeStatus = String.Empty;
            activeHosts.Clear();
            candidates.Clear();
            hostIdCounts.Clear();
            reportedDiagnostics.Clear();
            hostsValidated = false;
            deferHostValidation = true;
        }

        private void Update()
        {
            double operationalSeconds = Time.timeAsDouble;
            if (!hostsValidated)
            {
                if (deferHostValidation)
                    deferHostValidation = false;
                else
                    ValidateHosts();
            }

            if (clock == null)
            {
                ReportOnce("missing_clock", "NPC world integration: missing CoastalDayNight reference.");
                return;
            }

            if (!projection.TryProject(clock.Hour, out GameTimeSnapshot time, out string clockError))
            {
                ReportOnce("clock:" + clockError, "NPC world integration clock: " + clockError + ". NPC schedules are not advanced until time is valid and monotonic.");
                return;
            }

            currentTime = time;
            if (dayFlags.Count > 0 && time.AbsoluteDay != dayFlagsDay)
            {
                dayFlags.Clear();
                RefreshContext();
            }
            UpdateStatus(time);
#if UNITY_EDITOR
            PublishLiveStateIfDue(time);
#endif
            for (int i = 0; i < activeHosts.Count; i++)
            {
                NpcActivityController host = activeHosts[i];
                if (host == null || !host.isActiveAndEnabled)
                    continue;
                if (!host.IsReady && host.IsInitializationPending)
                    continue;

                if (resumeAfterCleanup.Contains(host) && !host.HasWorldSnapshot)
                {
                    // A disabled/re-enabled NPC rebuilt its controller; its first current-world tick will resolve anew.
                    resumeAfterCleanup.Remove(host);
                }
                else if (resumeAfterCleanup.Contains(host))
                {
                    ActivitySnapshot snapshot = host.CurrentActivitySnapshot;
                    if (snapshot == null || !snapshot.HasResidualOwnership)
                    {
                        if (host.Resume(host.CurrentIntent))
                            resumeAfterCleanup.Remove(host);
                        else
                            ReportOnce("resume:" + host.NpcId, "NPC " + host.NpcId + " could not resume after interruption cleanup.");
                    }
                }

                if (!host.TickFromWorld(time, worldContext, operationalSeconds))
                    ReportOnce("tick:" + host.NpcId + ":" + host.InitializationError,
                        "NPC " + host.NpcId + " world tick failed: " + (host.InitializationError ?? "unknown_reason") + ".");
            }
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            DeleteLiveState();
#endif
            if (currentTime == null)
                return;

            double operationalSeconds = Time.timeAsDouble;
            for (int i = 0; i < activeHosts.Count; i++)
            {
                NpcActivityController host = activeHosts[i];
                if (host == null || !host.isActiveAndEnabled)
                    continue;

                ActivitySnapshot snapshot = host.CancelExternal("world_driver_disabled");
                if (snapshot == null)
                    continue;

                if (snapshot.HasResidualOwnership)
                    resumeAfterCleanup.Add(host);
                else
                    host.Resume(host.CurrentIntent);
            }
        }

        /// <summary>Exercises the existing cancel/cleanup/resume path without starting a parallel activity workflow.</summary>
        public bool InterruptNpcForValidation(string npcId)
        {
            if (String.IsNullOrWhiteSpace(npcId) || !hostsValidated || currentTime == null)
                return false;

            for (int i = 0; i < activeHosts.Count; i++)
            {
                NpcActivityController host = activeHosts[i];
                if (host == null || !String.Equals(host.NpcId, npcId, StringComparison.Ordinal))
                    continue;

                ActivitySnapshot snapshot = host.CancelExternal("validation_interruption");
                if (snapshot == null)
                    return false;

                if (snapshot.HasResidualOwnership)
                    resumeAfterCleanup.Add(host);
                else if (!host.Resume(host.CurrentIntent))
                    return false;

                Debug.Log("NPC integration interruption requested: npc=" + npcId + " execution=" +
                    (snapshot.ExecutionId ?? "-") + " state=" + snapshot.State + " residual=" + snapshot.HasResidualOwnership, this);
                return true;
            }

            return false;
        }

#if UNITY_EDITOR
        // Estado ao vivo da Rotina (spec 127, FR-006): Library/FreyjaStudioBridge/schedule-live.json a cada 1 s.
        // Só existe em Play Mode no Editor; some ao sair do Play Mode. Nada é inventado: sem tick, o NPC sai como idle.
        private const string LiveStateFileName = "schedule-live.json";
        private static readonly string[] LiveDayNames = { "monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday" };
        private double nextLiveStateAt;
        private bool liveStateFailureReported;

        private void PublishLiveStateIfDue(GameTimeSnapshot time)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < nextLiveStateAt)
                return;
            nextLiveStateAt = now + 1.0;
            try
            {
                WriteLiveState(time);
            }
            catch (Exception exception)
            {
                if (!liveStateFailureReported)
                {
                    liveStateFailureReported = true;
                    Debug.LogWarning("Estado ao vivo da Rotina não foi gravado: " + exception.Message, this);
                }
            }
        }

        private void WriteLiveState(GameTimeSnapshot time)
        {
            var json = new StringBuilder();
            json.Append("{\n  \"schemaVersion\": 1,\n  \"gameMinute\": ").Append(time.MinuteOfDay)
                .Append(",\n  \"dayOfWeek\": ").Append(LiveJson(LiveDayNames[time.Weekday]))
                .Append(",\n  \"updatedAtUtc\": ").Append(LiveJson(DateTime.UtcNow.ToString("o")))
                .Append(",\n  \"npcs\": [");
            bool first = true;
            for (int i = 0; i < activeHosts.Count; i++)
            {
                NpcActivityController host = activeHosts[i];
                if (host == null)
                    continue;
                ActivityIntent intent = host.CurrentIntent;
                ActivitySnapshot snapshot = host.CurrentActivitySnapshot;
                json.Append(first ? "\n" : ",\n").Append("    { \"npcId\": ").Append(LiveJson(host.NpcId))
                    .Append(", \"entryId\": ").Append(LiveJson(intent != null ? intent.EntryId : null))
                    .Append(", \"activityId\": ").Append(LiveJson(snapshot != null ? snapshot.IntendedActivityId ?? snapshot.ExecutedActivityId : intent != null ? intent.ActivityId : null))
                    .Append(", \"state\": ").Append(LiveJson(LiveStateName(snapshot)))
                    .Append(", \"reason\": ").Append(LiveJson(snapshot != null ? snapshot.ReasonCode : null)).Append(" }");
                first = false;
            }
            json.Append(first ? "]\n}\n" : "\n  ]\n}\n");

            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/FreyjaStudioBridge"));
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, LiveStateFileName);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, json.ToString(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private static string LiveStateName(ActivitySnapshot snapshot)
        {
            if (snapshot == null) return "idle";
            switch (snapshot.State)
            {
                case ActivityState.Pending:
                case ActivityState.Preparing:
                case ActivityState.Moving: return "preparing";
                case ActivityState.Executing: return "running";
                case ActivityState.CleaningUp: return "exiting";
                case ActivityState.Completed: return "completed";
                case ActivityState.Failed: return "failed";
                case ActivityState.Cancelled: return "cancelled";
                default: return "idle";
            }
        }

        private static string LiveJson(string value)
        {
            if (value == null) return "null";
            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r") + "\"";
        }

        private void DeleteLiveState()
        {
            try
            {
                string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/FreyjaStudioBridge/" + LiveStateFileName));
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (IOException)
            {
                // Arquivo em uso: o próximo Play Mode o substitui; a Rotina trata um arquivo antigo como "jogo parado".
            }
        }
#endif

        private void ValidateHosts()
        {
            activeHosts.Clear();
            candidates.Clear();
            hostIdCounts.Clear();

            if (clock == null)
                ReportOnce("missing_clock", "NPC world integration: missing CoastalDayNight reference.");
            if (hosts == null || hosts.Length == 0)
            {
                ReportOnce("missing_hosts", "NPC world integration: no NPC hosts are configured.");
                hostsValidated = true;
                return;
            }

            var references = new HashSet<NpcActivityController>();
            for (int i = 0; i < hosts.Length; i++)
            {
                NpcActivityController host = hosts[i];
                if (host == null)
                {
                    ReportOnce("null_host:" + i, "NPC world integration: host reference at index " + i + " is missing.");
                    continue;
                }
                if (!references.Add(host))
                {
                    ReportOnce("duplicate_reference:" + i, "NPC world integration: the same controller is listed more than once at index " + i + ".");
                    continue;
                }
                if (!host.isActiveAndEnabled)
                {
                    ReportOnce("inactive_host:" + i, "NPC world integration: host at index " + i + " is inactive and will not be ticked.");
                    continue;
                }
                if (String.IsNullOrWhiteSpace(host.NpcId))
                {
                    ReportOnce("blank_id:" + i, "NPC world integration: host at index " + i + " has no stable NPC ID.");
                    continue;
                }

                hostIdCounts.TryGetValue(host.NpcId, out int count);
                hostIdCounts[host.NpcId] = count + 1;
                if (!host.IsReady)
                {
                    ReportOnce("not_ready:" + host.NpcId, "NPC " + host.NpcId + " host is not ready: " + (host.InitializationError ?? "initialization_pending") + ".");
                    continue;
                }

                candidates.Add(host);
            }

            foreach (KeyValuePair<string, int> pair in hostIdCounts)
                if (pair.Value > 1)
                    ReportOnce("duplicate_id:" + pair.Key, "NPC world integration: duplicate host ID '" + pair.Key + "'; every host with this ID is skipped.");

            for (int i = 0; i < candidates.Count; i++)
            {
                NpcActivityController host = candidates[i];
                if (hostIdCounts[host.NpcId] == 1)
                    activeHosts.Add(host);
            }

            hostsValidated = true;
            if (activeHosts.Count == 0)
                ReportOnce("no_valid_hosts", "NPC world integration has no valid, unique, initialized NPC hosts.");
            else
                runtimeStatus = "NPC world integration ready: " + activeHosts.Count + " unique host(s); waiting for first world tick.";
        }

        private void UpdateStatus(GameTimeSnapshot time)
        {
            if (lastStatusDay == time.AbsoluteDay && lastStatusMinute == time.MinuteOfDay)
                return;

            lastStatusDay = time.AbsoluteDay;
            lastStatusMinute = time.MinuteOfDay;
            runtimeStatus = "Day " + time.AbsoluteDay + " " + (time.MinuteOfDay / 60).ToString("D2") + ":" +
                (time.MinuteOfDay % 60).ToString("D2") + " | active NPC hosts " + activeHosts.Count + ".";
        }

        private void ReportOnce(string key, string message)
        {
            if (!reportedDiagnostics.Add(key))
                return;
            runtimeStatus = message;
            Debug.LogError(message, this);
        }
    }
}
