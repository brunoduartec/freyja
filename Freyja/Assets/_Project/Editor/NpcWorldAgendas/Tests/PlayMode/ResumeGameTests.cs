using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Freyja.NpcWorldAgendas.Tests
{
    // spec 245: a ilha retomada numa tarde do dia 2 devolve o mesmo estado que recebeu.
    public sealed class ResumeGameTests
    {
        private const string IslandPath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        private const string Residents = "/Ilha v3 — teste/Moradores/";
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly Vector3 Square = new Vector3(400f, 7.04f, -3.06f);
        private string folder;

        private static Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).First(t => t != null);
        private static T Read<T>(object game, string field) => (T)game.GetType().GetField(field, Any).GetValue(game);
        private static string[] Names(object game, string field) => ((IEnumerable)Read<object>(game, field)).Cast<string>().OrderBy(name => name).ToArray();
        private static string[] Rows(object game, string field) => ((IEnumerable)Read<object>(game, field)).Cast<object>().Select(JsonUtility.ToJson).ToArray();

        private const string Afternoon = "{\"Version\":1,\"Hour\":14.35,\"CalendarDay\":2,\"Day\":2,\"DayFlags\":[],\"Position\":{\"x\":400,\"y\":7.1,\"z\":-3.06}," +
            "\"Yaw\":90,\"Trail\":[],\"Played\":[\"hoje_2\",\"morte_1\",\"M05_TrintaEUm\"],\"Spent\":[],\"Opened\":[],\"Left\":[],\"Events\":[],\"Dead\":[\"Raul Marçal\"]," +
            "\"Victim\":\"\",\"SunSeen\":true,\"LizardMoved\":true,\"LizardHome\":{\"x\":411.6,\"y\":10.3,\"z\":12.6}," +
            "\"Notebook\":[{\"Id\":\"E01\",\"Source\":\"Aviso de embarque\",\"Location\":\"Galpão do cais\",\"Content\":\"A passagem de Ivo.\",\"Time\":\"Dia 1 · 08:10\",\"Testimony\":false}]," +
            "\"Leads\":[{\"Scene\":\"campanha\",\"Text\":\"O lagarto foi visto perto da cisterna.\"}," +
            // StepMission.Quadrada em Facts já abriu a orientação para o degrau.
            "{\"Scene\":\"M01_Degrau\",\"Text\":\"Buscar a cunha de Ivo com Mauro, na horta, ou na mesa da casa dele.\"}]," +
            "\"Faces\":[{\"Name\":\"Nuno Pires\",\"Place\":\"Cais\",\"Landmark\":\"Cais\",\"Time\":\"Dia 1 · 08:30\"}]," +
            "\"Asked\":[\"Nuno Pires|Quando sai o próximo barco?|0\"],\"NamedPlaces\":[\"Largo\"],\"VisitedPlaces\":[\"Largo\"]," +
            "\"Hypothesis\":\"Luana não dorme.\",\"Pinned\":\"E01\",\"DrawingDay\":-1,\"MissionStarted\":true," +
            "\"Items\":[{\"Id\":\"line-spool\",\"Name\":\"Carretel\",\"Quantity\":1}],\"Collected\":[\"teste\"],\"Suspect\":\"Rosa Marçal\",\"Lost\":\"Raul Marçal\",\"Known\":[\"Nuno Pires\"]," +
            "\"Facts\":[\"polícia.presente\",\"MineMission.luz\",\"MineMission.em pe\",\"StepMission.Quadrada\",\"PierMission.adiado\",\"FeastMission.vem Costa\",\"objeto.Pe_De_Cabra\",\"chuva.passou\"]," +
            "\"Numbers\":[{\"Name\":\"MineMission.tabuas\",\"Value\":0},{\"Name\":\"PumpMission.nivel0\",\"Value\":1},{\"Name\":\"caranguejos.etapa\",\"Value\":3}]," +
            "\"LaraGuided\":true,\"HintAsked\":true,\"Commented\":[]}";

        [UnitySetUp] public IEnumerator ResumeAfternoon()
        {
            folder = Path.Combine(Path.GetTempPath(), "freyja-" + Path.GetRandomFileName());
            Find("Freyja.Prototype.SaveFile").GetProperty("Folder", Any).SetValue(null, folder);
            Find("Freyja.Prototype.SaveKeeper").GetField("resuming", Any)
                .SetValue(null, JsonUtility.FromJson(Afternoon, Find("Freyja.Prototype.SavedGame")));
            LogAssert.ignoreFailingMessages = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IslandPath, new LoadSceneParameters(LoadSceneMode.Single));
            LogAssert.ignoreFailingMessages = true; // CoastalGrass.LateUpdate já existe na cena
        }

        [UnityTearDown] public IEnumerator UnloadIsland()
        {
            Scene island = SceneManager.GetActiveScene();
            LogAssert.ignoreFailingMessages = true;
            SceneManager.SetActiveScene(SceneManager.CreateScene("Depois da ilha retomada"));
            yield return SceneManager.UnloadSceneAsync(island);
            LogAssert.ignoreFailingMessages = false;
            Find("Freyja.SmartObjects.SmartObjectRegistry").GetMethod("ResetForTests", Any)?.Invoke(null, null);
            Find("Freyja.Prototype.SaveFile").GetProperty("Folder", Any).SetValue(null, null);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [UnityTest] public IEnumerator TheIslandComesBackAsItWasSaved()
        {
            object expected = JsonUtility.FromJson(Afternoon, Find("Freyja.Prototype.SavedGame"));
            // Além do escuro mais longo da volta.
            yield return new WaitForSecondsRealtime(4f);

            Component keeper = UnityEngine.Object.FindObjectsByType(Find("Freyja.Prototype.SaveKeeper"), FindObjectsSortMode.None).Cast<Component>().Single();
            object now = keeper.GetType().GetMethod("Capture", Any).Invoke(keeper, null);

            Assert.That(Read<int>(now, "Day"), Is.EqualTo(2));
            Assert.That(Read<int>(now, "CalendarDay"), Is.EqualTo(2), "as rotinas aceitaram o dia salvo");
            Assert.That(Read<float>(now, "Hour"), Is.InRange(14.34f, 14.5f));
            Assert.That(Vector3.Distance(Read<Vector3>(now, "Position"), Square), Is.LessThan(.5f));
            foreach (string field in new[] { "Dead", "Asked", "Collected" })
                Assert.That(Names(now, field), Is.EqualTo(Names(expected, field)), field);
            foreach (string field in new[] { "Notebook", "Leads", "Faces", "Items" })
                Assert.That(Rows(now, field), Is.EqualTo(Rows(expected, field)), field);
            Assert.That(Names(now, "Played"), Is.SupersetOf(Names(expected, "Played")));
            Assert.That(Names(now, "Played"), Has.No.Member("hoje_1"));
            foreach (string field in new[] { "Facts", "Known" })
                Assert.That(Names(now, field), Is.SupersetOf(Names(expected, field)), field);
            Assert.That(Rows(now, "Numbers"), Is.SupersetOf(Rows(expected, "Numbers")), "missões");
            Assert.That(Read<string>(now, "Suspect"), Is.EqualTo("Rosa Marçal"));
            Assert.That(Read<string>(now, "Lost"), Is.EqualTo("Raul Marçal"));
            Assert.That(GameObject.Find("Mina_Barricada"), Is.Null, "a mina aberta continua aberta");
            Assert.That(GameObject.Find("Patrulha do continente"), Is.Not.Null, "a dupla segue em terra");
            Assert.That(Read<string>(now, "Hypothesis"), Is.EqualTo("Luana não dorme."));
            Assert.That(Read<string>(now, "Pinned"), Is.EqualTo("E01"));
            Assert.That(Read<bool>(now, "LizardMoved"), Is.True);

            // A busca por caminho também encontra filhos inativos. A campanha mantém o modelo na cena.
            var residents = GameObject.Find(Residents.TrimEnd('/')).transform;
            var absent = residents.Find("Raul Marçal");
            Assert.That(absent, Is.Not.Null, "o modelo continua na cena");
            Assert.That(absent.gameObject.activeSelf, Is.False, "quem morreu não volta");
            Assert.That(absent.gameObject.activeInHierarchy, Is.False);
            foreach (string friend in new[] { "Amiga de coral", "Amigo de verde" })
            {
                GameObject body = GameObject.Find(Residents + friend);
                Assert.That(body, Is.Not.Null, friend);
                Assert.That(Vector3.Distance(body.transform.position, Square), Is.LessThan(7f), friend + " ao lado de Nilo");
            }
        }
    }
}
