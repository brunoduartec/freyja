using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Freyja.Studio.Actions;

namespace Freyja.StudioProof.Tests
{
    // Ponte do botão Publicar (spec 155, T003): pedidos processados em pastas temporárias, sem tocar nos JSON reais.
    public sealed class StudioProofActionPublishBridgeTests
    {
        private const string ActionId = "0561ba65-657c-4835-a2b0-dd82efc7eb51";
        private const string RequestId = "7f1c2a3e-1b2c-4d5e-8f90-abcdef012345";
        private const string Revision = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string OtherRevision = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
        private static readonly BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string EmptyActivities = "{\n  \"activities\": [\n  ]\n}";
        private const string EmptyRecipes = "{\n  \"recipes\": [\n  ]\n}";

        private string dir, bridge, activitiesPath, recipesPath;
        private StudioAction action;

        [Serializable] private sealed class Suggestions { public string activityId; public string template; }
        [Serializable] private sealed class ResponseFile
        {
            public string requestId; public string status; public string diagnostic; public string activityId;
            public string template; public string capability; public Suggestions suggestions;
        }

        // O UnityGLTF 2.25.1 vem com uma pasta sem .meta e reclama a cada Refresh. Só essa mensagem é tolerada.
        private readonly System.Collections.Generic.List<string> errors = new System.Collections.Generic.List<string>();
        private void Record(string message, string trace, LogType type)
        {
            if (type != LogType.Log && type != LogType.Warning &&
                !(message.Contains("org.khronos.unitygltf") && message.Contains("has no meta file"))) errors.Add(message);
        }

        [SetUp] public void Setup()
        {
            errors.Clear();
            Application.logMessageReceived += Record;
            LogAssert.ignoreFailingMessages = true;
            dir = Path.Combine(Application.temporaryCachePath, "publish-bridge-tests-" + Guid.NewGuid().ToString("N"));
            bridge = Path.Combine(dir, "bridge");
            Directory.CreateDirectory(bridge);
            activitiesPath = Path.Combine(dir, "activities.json");
            recipesPath = Path.Combine(dir, "recipes.json");
            // O publicador valida com os loaders do jogo (idle/wander/sit obrigatórios): parte de cópias dos arquivos reais.
            File.Copy(Path.Combine(Application.dataPath, "_Project/NpcScheduling/Data/activities.json"), activitiesPath);
            File.Copy(Path.Combine(Application.dataPath, "_Project/NpcScheduling/Data/execution/recipes.json"), recipesPath);

            action = ScriptableObject.CreateInstance<StudioAction>();
            var so = new SerializedObject(action);
            so.FindProperty("actionId").stringValue = ActionId;
            so.FindProperty("revision").stringValue = Revision;
            so.FindProperty("actionName").stringValue = "Varrer pátio";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown] public void Cleanup()
        {
            if (action) UnityEngine.Object.DestroyImmediate(action);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Application.logMessageReceived -= Record;
            LogAssert.ignoreFailingMessages = false;
            Assert.That(errors, Is.Empty);
        }

        [Test] public void PrimeiraPublicacaoSemConfirmacaoApenasPlaneja()
        {
            var before = (File.ReadAllText(activitiesPath), File.ReadAllText(recipesPath));
            Request(confirm: false, fields: Fields("studio_varrer_patio", "in_place"));
            Run();
            var response = Response();
            Assert.That(response.status, Is.EqualTo("planned"));
            Assert.That(response.requestId, Is.EqualTo(RequestId));
            Assert.That(File.ReadAllText(activitiesPath), Is.EqualTo(before.Item1));
            Assert.That(File.ReadAllText(recipesPath), Is.EqualTo(before.Item2));
            Assert.That(File.Exists(Path.Combine(bridge, "action-publish-request.json")), Is.False);
        }

        [Test] public void PrimeiraPublicacaoComConfirmacaoGravaReceita()
        {
            Request(confirm: true, fields: Fields("studio_varrer_patio", "in_place"));
            Run();
            var response = Response();
            Assert.That(response.status, Is.EqualTo("published"));
            Assert.That(response.activityId, Is.EqualTo("studio_varrer_patio"));
            Assert.That(File.ReadAllText(recipesPath), Does.Contain("\"activityId\": \"studio_varrer_patio\""));
            Assert.That(File.ReadAllText(activitiesPath), Does.Contain("\"id\": \"studio_varrer_patio\""));
        }

        [Test] public void RepublicacaoSemCamposReaproveitaReceitaESaiNoop()
        {
            Request(confirm: true, fields: Fields("studio_varrer_patio", "in_place"));
            Run();
            Request(confirm: false, fields: "");
            Run();
            Assert.That(Response().status, Is.EqualTo("noop"));
            Assert.That(Response().activityId, Is.EqualTo("studio_varrer_patio"));
        }

        [Test] public void SemCamposSemReceitaPedeEntradaComSugestoes()
        {
            Request(confirm: false, fields: "");
            Run();
            var response = Response();
            Assert.That(response.status, Is.EqualTo("needs_input"));
            Assert.That(response.suggestions.activityId, Is.EqualTo("studio_varrer_patio"));
            Assert.That(response.suggestions.template, Is.EqualTo("in_place"));
        }

        [Test] public void IdJaUsadoPorOutraAtividadeRecusa()
        {
            File.WriteAllText(activitiesPath, "{\n  \"activities\": [\n    {\n      \"id\": \"studio_varrer_patio\",\n      \"targetKind\": \"location\",\n      \"label\": \"Outra\"\n    }\n  ]\n}");
            Request(confirm: true, fields: Fields("studio_varrer_patio", "in_place"));
            Run();
            Assert.That(Response().status, Is.EqualTo("refused"));
            Assert.That(Response().diagnostic, Is.EqualTo("activity_id_in_use"));
        }

        [Test] public void ReceitaEditadaManualmenteRecusa()
        {
            Request(confirm: true, fields: Fields("studio_varrer_patio", "in_place"));
            Run();
            File.WriteAllText(recipesPath, File.ReadAllText(recipesPath).Replace("\"point\": \"target\"", "\"point\": \"approach\""));
            var edited = File.ReadAllText(recipesPath);
            Request(confirm: true, fields: "");
            Run();
            Assert.That(Response().status, Is.EqualTo("refused"));
            Assert.That(Response().diagnostic, Is.EqualTo("recipe_manually_edited"));
            Assert.That(File.ReadAllText(recipesPath), Is.EqualTo(edited));
        }

        [Test] public void PlayModeRecusaSemGravar()
        {
            var before = File.ReadAllText(recipesPath);
            Request(confirm: true, fields: Fields("studio_varrer_patio", "in_place"));
            Run(playing: true);
            Assert.That(Response().status, Is.EqualTo("refused"));
            Assert.That(Response().diagnostic, Is.EqualTo("play_mode: Saia do Play Mode para publicar a ação."));
            Assert.That(File.ReadAllText(recipesPath), Is.EqualTo(before));
        }

        [Test] public void CompilandoRecusaSemGravar()
        {
            var before = File.ReadAllText(recipesPath);
            Request(confirm: true, fields: Fields("studio_varrer_patio", "in_place"));
            Run(compiling: true);
            Assert.That(Response().status, Is.EqualTo("refused"));
            Assert.That(Response().diagnostic, Does.StartWith("compiling: "));
            Assert.That(File.ReadAllText(recipesPath), Is.EqualTo(before));
        }

        [Test] public void RevisaoDivergenteRecusa()
        {
            var before = File.ReadAllText(recipesPath);
            Request(confirm: true, fields: Fields("studio_varrer_patio", "in_place"), revision: OtherRevision);
            Run();
            Assert.That(Response().status, Is.EqualTo("refused"));
            Assert.That(Response().diagnostic, Does.StartWith("revision_mismatch: "));
            Assert.That(File.ReadAllText(recipesPath), Is.EqualTo(before));
        }

        // ---- fachada de reflexão e arquivos ----
        private static string Fields(string activityId, string template) =>
            "\"activityId\":\"" + activityId + "\",\"template\":\"" + template + "\",";

        private void Request(bool confirm, string fields, string revision = Revision)
        {
            var json = "{\"requestId\":\"" + RequestId + "\",\"actionId\":\"" + ActionId + "\",\"revision\":\"" + revision + "\"," +
                fields + "\"confirm\":" + (confirm ? "true" : "false") + ",\"createdAtUtc\":\"" + DateTime.UtcNow.ToString("o") + "\"}";
            File.WriteAllText(Path.Combine(bridge, "action-publish-request.json"), json);
        }

        private void Run(bool playing = false, bool compiling = false)
        {
            LogAssert.ignoreFailingMessages = true;
            var bridgeType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofActionPublishBridge")).First(t => t != null);
            var handle = bridgeType.GetMethod("Handle", Any);
            Func<bool> isPlaying = () => playing;
            Func<bool> isCompiling = () => compiling;
            Func<string, StudioAction> find = id => id == ActionId ? action : null;
            handle.Invoke(null, new object[] { bridge, activitiesPath, recipesPath, isPlaying, find, isCompiling });
        }

        private ResponseFile Response() =>
            JsonUtility.FromJson<ResponseFile>(File.ReadAllText(Path.Combine(bridge, "action-publish-response.json")));
    }
}
