using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Freyja.Audio;
using Freyja.Environment;
using Freyja.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Freyja.EditorTools.Audio
{
    /// <summary>
    /// Volta rápida da spec 228 em Play Mode: título, exploração, caderno, pista anotada e noite.
    /// Em batch: -executeMethod Freyja.EditorTools.Audio.FreyjaAudioSmokeTest.RunBatch
    /// </summary>
    [InitializeOnLoad]
    internal static class FreyjaAudioSmokeTest
    {
        // O Play Mode recarrega os assemblies: o estado do teste fica na SessionState.
        private const string RunningKey = "freyja.audio228.running";
        private const string StepKey = "freyja.audio228.step";
        private const string BatchKey = "freyja.audio228.batch";
        private const string ReportKey = "freyja.audio228.report";
        private const string FailedKey = "freyja.audio228.failed";

        static FreyjaAudioSmokeTest()
        {
            if (!SessionState.GetBool(RunningKey, false)) return;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private const string ScenePath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static double stepAt;

        private static int step
        {
            get => SessionState.GetInt(StepKey, 0);
            set => SessionState.SetInt(StepKey, value);
        }

        public static void RunBatch()
        {
            SessionState.SetBool(BatchKey, true);
            Run();
        }

        [MenuItem("Freyja/Áudio/Teste rápido em Play Mode")]
        public static void Run()
        {
            step = 0;
            SessionState.SetString(ReportKey, string.Empty);
            SessionState.SetBool(FailedKey, false);
            SessionState.SetBool(RunningKey, true);
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            if (stepAt == 0) stepAt = EditorApplication.timeSinceStartup + 8;
            if (EditorApplication.timeSinceStartup < stepAt) return;
            stepAt = EditorApplication.timeSinceStartup + 4;
            var panels = Object.FindFirstObjectByType<IslandInterfacePanels>();
            var dialogue = Object.FindFirstObjectByType<IslandDialogue>();
            var clock = Object.FindFirstObjectByType<CoastalDayNight>();
            switch (step++)
            {
                case 0:
                    Expect("título: valsa", Layers().Contains("Titulo_SpookyWaltz"));
                    Expect("título: mar de dia", Layers().Contains("Mar_Dia"));
                    clock?.SetHour(10f);
                    panels.GetType().GetMethod("Close", Private)!.Invoke(panels, new object[] { true });
                    break;
                case 1:
                    Expect("exploração de dia: música ambiente baixa", Volume("Caderno_Intervention_SemMelodia") is > 0f and < 0.2f);
                    Expect("exploração de dia: mar abaixo de 0,35", Volume("Mar_Dia") is > 0f and < 0.35f);
                    Expect("exploração: vento", Layers().Contains("Campo_Vento"));
                    // Em batch o cursor não é capturado e OpenNotebook recusa; abre o caderno direto.
                    if (!dialogue.OpenNotebook())
                        dialogue.GetType().GetField("readingNotebook", Private)!.SetValue(dialogue, true);
                    break;
                case 2:
                    Expect("caderno: música de pensar sobe", Volume("Caderno_Intervention_SemMelodia") > 0.3f);
                    Expect("caderno: ambiente abafado", FreyjaAudio.AmbientCutoff < 1000f);
                    dialogue.RegisterObservedClue("T228", "Teste", "Cais", "Teste de áudio");
                    break;
                case 3:
                    Expect("pista: lápis tocou", Played("Lapis_Escrever"));
                    dialogue.GetType().GetMethod("ClosePanel", Private)!.Invoke(dialogue, null);
                    clock?.SetHour(22f);
                    break;
                case 4:
                    stepAt = EditorApplication.timeSinceStartup + 6;
                    break;
                case 5:
                    Expect("noite: mar noturno", Layers().Contains("Mar_Noite"));
                    Expect("noite: música", Layers().Contains("Noite_Mysterious"));
                    Expect("noite: ambiente aberto", FreyjaAudio.AmbientCutoff > 20000f);
                    Finish();
                    break;
            }
        }

        private static float Volume(string layer)
        {
            Transform child = GameObject.Find("FreyjaAudio")?.transform.Find(layer);
            return child != null ? child.GetComponent<AudioSource>().volume : 0f;
        }

        private static HashSet<string> Layers()
        {
            GameObject root = GameObject.Find("FreyjaAudio");
            var names = new HashSet<string>();
            if (root == null) return names;
            foreach (Transform child in root.transform)
                if (child.GetComponent<AudioSource>().volume > 0.001f) names.Add(child.name);
            return names;
        }

        private static bool Played(string clip)
        {
            GameObject root = GameObject.Find("FreyjaAudio");
            return root != null && root.GetComponents<AudioSource>().Any(source => source.clip != null && source.clip.name == clip);
        }

        private static void Expect(string label, bool ok)
        {
            SessionState.SetString(ReportKey, SessionState.GetString(ReportKey, string.Empty) +
                (ok ? "OK    " : "FALHA ") + label + "\n");
            if (!ok) SessionState.SetBool(FailedKey, true);
        }

        private static void Finish()
        {
            EditorApplication.update -= Tick;
            stepAt = 0;
            SessionState.SetBool(RunningKey, false);
            bool failed = SessionState.GetBool(FailedKey, false);
            Debug.Log("[Teste de áudio 228]\n" + SessionState.GetString(ReportKey, string.Empty) +
                "Camadas finais: " + string.Join(", ", Layers()));
            bool batch = SessionState.GetBool(BatchKey, false);
            SessionState.SetBool(BatchKey, false);
            if (batch) EditorApplication.Exit(failed ? 1 : 0);
            else EditorApplication.ExitPlaymode();
        }
    }
}
