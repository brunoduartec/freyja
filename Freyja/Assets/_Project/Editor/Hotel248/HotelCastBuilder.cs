using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Freyja.EditorTools
{
    /// <summary>Monta os controladores do elenco da fuga (248) com os clipes que o projeto já tem.</summary>
    internal static class HotelCastBuilder
    {
        private const string Out = "Assets/_Project/Resources/Hotel248/";
        private const string Loops = "Assets/_Project/Art/Animations/Hotel248/";
        private const string Basic = "Assets/ThirdParty/Kevin Iglesias/Human Basic Motions FREE/";
        private const string Library = "Assets/ThirdParty/Quaternius/Universal Animation Library/UAL1_Standard.fbx";

        private static AnimationClip Load(string path, string clip) => AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>().First(c => c.name == clip || c.name == "Armature|" + clip);
        private static AnimationClip Human(string sex, string clip) =>
            Load($"{Basic}Human{sex}@{clip}.fbx", $"Human{sex}@{clip}");

        // Os clipes da biblioteca chegam sem repetição. Copiar evita alterar o import de terceiros.
        private static AnimationClip Loop(string clip)
        {
            string path = Loops + clip + ".anim";
            var copy = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (copy) return copy;
            copy = Object.Instantiate(Load(Library, clip));
            copy.name = clip;
            var settings = AnimationUtility.GetAnimationClipSettings(copy);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(copy, settings);
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        [MenuItem("Freyja/Hotel 248/Montar elenco")]
        internal static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Loops.TrimEnd('/')))
                AssetDatabase.CreateFolder("Assets/_Project/Art/Animations", "Hotel248");
            string[] shared = { "Idle01", "Walk01_Forward", "Run01_Forward", "Sprint01_Forward", "Idle02", "Talk01", "Jump01" };
            var male = shared.ToDictionary(n => n, n => Human("M", n));

            AssetDatabase.DeleteAsset(Out + "Elenco.controller");
            var cast = AnimatorController.CreateAnimatorControllerAtPath(Out + "Elenco.controller");
            cast.AddParameter("Gait", AnimatorControllerParameterType.Float);
            var locomotion = cast.CreateBlendTreeInController("Locomotion", out var tree);
            tree.blendParameter = "Gait";
            tree.useAutomaticThresholds = false;
            for (int i = 0; i < 4; i++) tree.AddChild(male[shared[i]], i);
            var machine = cast.layers[0].stateMachine;
            machine.defaultState = locomotion;
            void State(string name, Motion motion) => machine.AddState(name).motion = motion;
            State("Rest", male["Idle02"]);
            State("Talk", male["Talk01"]);
            State("Jump", male["Jump01"]);
            State("Crouch", Loop("Crouch_Idle_Loop"));
            State("Aim", Loop("Pistol_Idle_Loop"));

            AssetDatabase.DeleteAsset(Out + "ElencoF.overrideController");
            var women = new AnimatorOverrideController(cast);
            women.ApplyOverrides(shared.Select(n => new KeyValuePair<AnimationClip, AnimationClip>(male[n], Human("F", n))).ToList());
            AssetDatabase.CreateAsset(women, Out + "ElencoF.overrideController");
            // A farda recorta a malha destes dois moradores durante a cena. A build precisa poder lê-la.
            // Só esta linha do .meta: salvar pelo ModelImporter congela o esqueleto e troca a escala do avatar.
            foreach (string model in new[] { "NovosMoradores/RaulMarcal/RaulMarcal.fbx", "Elenco045/Artur.fbx" })
            {
                string path = "Assets/_Project/Art/Characters/Residents/" + model, settings = File.ReadAllText(path + ".meta");
                if (!settings.Contains("isReadable: 0")) continue;
                File.WriteAllText(path + ".meta", settings.Replace("isReadable: 0", "isReadable: 1"));
                AssetDatabase.ImportAsset(path);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
