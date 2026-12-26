using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Freyja.Prototype;
using Freyja.Prototype.Missions;
using UnityEditor;
using UnityEngine;

namespace Freyja.EditorTools
{
    /// <summary>
    /// Tira as três fotografias antigas da M03 com a câmera do jogo, em Play Mode: gente de hoje sai, figurantes
    /// entram em pose e a imagem vira sépia. A mesma câmera garante que a foto se encaixe na paisagem.
    /// </summary>
    public static class OldPhotos
    {
        private const string Folder = "Assets/_Project/Resources/Missions/";
        private const int Width = 480, Height = 360;
        private static readonly List<GameObject> props = new List<GameObject>();

        [MenuItem("Freyja/Missões/Refazer fotos antigas (em Play Mode)")]
        public static string Take()
        {
            var dialogue = Object.FindFirstObjectByType<IslandDialogue>();
            if (!Application.isPlaying || dialogue == null) return "entre em Play Mode antes";
            var hidden = new List<Renderer>();
            foreach (Animator body in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) Hide(body.transform, hidden);
            foreach (string modern in new[] { "Lampião", "Anel", "Seta", "Marcador", "Tampa", "Canal", "Pedra_Clara", "Ferramentas", "Canteiro", "Elo" })
                foreach (Transform thing in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                    if (thing.name.StartsWith(modern)) Hide(thing, hidden);
            Stairs(dialogue);
            Shoot(0);
            Queue(dialogue);
            Shoot(1);
            foreach (Transform thing in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (thing.name.StartsWith("StoneWell")) Hide(thing, hidden);
            Rim(dialogue);
            Shoot(2);
            foreach (Renderer part in hidden) if (part != null) part.enabled = true;
            AssetDatabase.Refresh();
            for (int i = 0; i < 3; i++)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + $"Foto_{i}.png");
                importer.textureType = TextureImporterType.Default;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return "3 fotos";
        }

        private static void Hide(Transform root, List<Renderer> hidden)
        {
            foreach (Renderer part in root.GetComponentsInChildren<Renderer>())
                if (part.enabled)
                {
                    part.enabled = false;
                    hidden.Add(part);
                }
        }

        // Escada da horta: a pedra desce de mão em mão.
        private static void Stairs(IslandDialogue dialogue)
        {
            Vector3 at = PhotoMission.Views[0];
            Carrier(dialogue, "Mauro Neves", at + new Vector3(-1.7f, 0f, 4.4f), 185f, "Pedra_Quadrada");
            Carrier(dialogue, "Bento Nogueira", at + new Vector3(-1.9f, 0f, 2.6f), 180f, "Pedra_Redonda");
            Carrier(dialogue, "Raul Marçal", at + new Vector3(-1.4f, 0f, 1.2f), 170f, "Pedra_Quadrada");
            Carrier(dialogue, "Rosa Marçal", at + new Vector3(.5f, 0f, .6f), 200f, "Pedra_Redonda");
            Pile(at + new Vector3(2.4f, 0f, -.2f), 5);
        }

        // Largo: crianças na fila; quem enche os baldes tem um bicho no ombro.
        private static void Queue(IslandDialogue dialogue)
        {
            Vector3 at = PhotoMission.Views[1];
            string[] children = { "Tomás Faria", "Bia Pires", "Duda Neves", "Nina Marçal" };
            for (int i = 0; i < children.Length; i++)
                Carrier(dialogue, children[i], at + new Vector3(.9f + 1.15f * i, 0f, -.4f + .35f * i), 250f, "Balde");
            Transform keeper = Carrier(dialogue, "Cecília Moura", at + new Vector3(-.75f, 0f, -.1f), 160f, "Balde");
            var lizard = Object.FindFirstObjectByType<LizardPatrol>(FindObjectsInactive.Include);
            if (lizard == null) return;
            GameObject pet = Object.Instantiate(lizard.GetComponentInChildren<Animator>(true).gameObject, null);
            props.Add(pet);
            pet.GetComponent<Animator>().enabled = false;
            foreach (Renderer part in pet.GetComponentsInChildren<Renderer>(true)) part.enabled = true;
            pet.SetActive(true);
            pet.transform.SetPositionAndRotation(keeper.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.LeftUpperArm).position + Vector3.up * .07f, Quaternion.Euler(0f, 250f, 0f));
            pet.transform.localScale = lizard.transform.lossyScale * 1.25f;
        }

        // Cisterna: a borda pela metade, com uma falha embaixo.
        private static void Rim(IslandDialogue dialogue)
        {
            Vector3 center = PhotoMission.Well;
            for (int layer = 0; layer < 3; layer++)
                for (int i = 0; i < 11; i++)
                {
                    float angle = (i + .5f * layer) * Mathf.PI * 2f / 11f;
                    var side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    if (layer == 0 && Vector3.Angle(side, PhotoMission.PaleSide) < 17f || layer == 2 && side.x + side.z < .2f) continue;
                    GameObject stone = Prop("Pedra_Quadrada", PhotoMission.Ground(center) + side * .85f + Vector3.up * (.24f * layer), -angle * Mathf.Rad2Deg);
                    stone.transform.localScale *= 1.25f;
                }
            Carrier(dialogue, "Osvaldo Seixas", center + new Vector3(-1.7f, 0f, .5f), 100f, "Pedra_Quadrada");
            Carrier(dialogue, "Bento Nogueira", center + new Vector3(1.5f, 0f, -1.3f), 310f, "Pedra_Quadrada");
            Carrier(dialogue, "Mauro Neves", center + new Vector3(.9f, 0f, 1.7f), 200f, null);
            Pile(center + new Vector3(-2.7f, 0f, -1.4f), 6);
        }

        private static GameObject Prop(string model, Vector3 place, float turn)
        {
            GameObject made = CampaignMission.Put(model, place, turn);
            props.Add(made);
            return made;
        }

        private static void Pile(Vector3 place, int count)
        {
            for (int i = 0; i < count; i++)
                Prop(i % 2 == 0 ? "Pedra_Quadrada" : "Pedra_Redonda", PhotoMission.Ground(place + new Vector3(.42f * (i % 3), 0f, .4f * (i / 3))) + Vector3.up * (i == count - 1 ? .25f : 0f), 37f * i).transform.localScale *= 1.3f;
        }

        private static Transform Carrier(IslandDialogue dialogue, string resident, Vector3 place, float turn, string load)
        {
            GameObject body = Object.Instantiate(dialogue.ResidentModel(resident).gameObject, null);
            props.Add(body);
            foreach (Renderer part in body.GetComponentsInChildren<Renderer>(true)) part.enabled = true;
            var animator = body.GetComponent<Animator>();
            animator.enabled = false;
            body.transform.SetPositionAndRotation(PhotoMission.Ground(place, 4f), Quaternion.Euler(0f, turn, 0f));
            if (load == null) return body.transform;
            // Braços à frente, apontados para as mãos na altura da barriga.
            Vector3 hold = animator.GetBoneTransform(HumanBodyBones.Spine).position + body.transform.forward * .42f + Vector3.up * .06f;
            foreach ((HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand, float side) in new[]
                     { (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, -1f), (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 1f) })
            {
                Transform arm = animator.GetBoneTransform(upper), fore = animator.GetBoneTransform(lower), palm = animator.GetBoneTransform(hand);
                Vector3 elbow = arm.position + Vector3.down * .22f + body.transform.right * (.1f * side) + body.transform.forward * .08f;
                arm.rotation = Quaternion.FromToRotation(fore.position - arm.position, elbow - arm.position) * arm.rotation;
                fore.rotation = Quaternion.FromToRotation(palm.position - fore.position, hold + body.transform.right * (.13f * side) - fore.position) * fore.rotation;
            }
            GameObject burden = Prop(load, hold + Vector3.down * (load == "Balde" ? .3f : .04f), turn);
            if (load != "Balde") burden.transform.localScale *= 1.25f;
            return body.transform;
        }

        private static void Shoot(int index)
        {
            Camera camera = Camera.main;
            float size = camera.orthographicSize;
            Vector3 rest = camera.transform.position;
            camera.orthographicSize = PhotoMission.HalfHeight;
            camera.transform.position = PhotoMission.Ground(PhotoMission.Views[index]) + Vector3.up - camera.transform.forward * 60f;
            var film = new RenderTexture(Width * 2, Height * 2, 24);
            RenderTexture screen = camera.targetTexture;
            camera.targetTexture = film;
            camera.Render();
            camera.targetTexture = screen;
            camera.orthographicSize = size;
            camera.transform.position = rest;
            RenderTexture.active = film;
            var shot = new Texture2D(film.width, film.height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, film.width, film.height), 0, 0);
            RenderTexture.active = null;
            var print = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            float mean = 0f;
            foreach (Color dot in shot.GetPixels()) mean += dot.grayscale;
            // Exposição igual para as três, no largo claro ou na encosta escura.
            float gain = .34f / Mathf.Max(.05f, mean / (Width * Height * 4));
            var random = new System.Random(243 + index);
            Color dark = new Color(.20f, .13f, .09f), light = new Color(.96f, .88f, .70f);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float tone = shot.GetPixel(x * 2, y * 2).grayscale * .6f + shot.GetPixel(x * 2 + 1, y * 2 + 1).grayscale * .4f;
                    float edge = new Vector2((x / (float)Width - .5f) * 1.15f, (y / (float)Height - .5f) * 1.15f).sqrMagnitude;
                    tone = Mathf.Clamp01(Mathf.Pow(Mathf.Clamp01(tone * gain * 1.7f), .8f) + ((float)random.NextDouble() - .5f) * .06f - edge * .5f);
                    print.SetPixel(x, y, Color.Lerp(dark, light, tone));
                }
            print.Apply();
            File.WriteAllBytes(Folder + $"Foto_{index}.png", print.EncodeToPNG());
            Object.DestroyImmediate(film);
            foreach (GameObject prop in props) Object.DestroyImmediate(prop);
            props.Clear();
        }
    }
}
