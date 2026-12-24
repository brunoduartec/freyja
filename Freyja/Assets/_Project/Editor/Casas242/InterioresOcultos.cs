using System.Collections.Generic;
using System.Linq;
using Freyja.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Olha cada casa fechada por fora, em 144 direções, e separa o interior: o que a câmera do jogo não mostra
/// (Concealed) e os móveis que só aparecem por portas e janelas (Distant). O resto é a casca da casa.
/// Refazer depois de mudar paredes, janelas ou móveis (spec 242).
/// </summary>
public static class InterioresOcultos
{
    private const int Size = 1024, Turns = 24;
    // Parte da superfície da peça exposta para fora. Acima disto é casca: precisa aparecer e fazer sombra.
    private const float ShellShare = .04f;
    // Pisos e divisórias barram o sol e fecham a vista pela janela. Só somem de longe, e se a câmera do jogo não os mostra.
    private const float PanelSize = 1.5f;
    private static readonly float[] Pitches = { -8f, 4f, 18f, 35.26f, 55f, 80f };
    private static readonly Quaternion GameView = Quaternion.Euler(35.26f, 45f, 0f);

    [MenuItem("Freyja/Casas/Refazer interiores ocultos")]
    public static void Refazer()
    {
        int hidden = 0, far = 0, total = 0;
        foreach (BuildingReveal house in Object.FindObjectsByType<BuildingReveal>(FindObjectsSortMode.None))
        {
            // A mina tem visibilidade própria.
            if (house.Floors.Length == 0) continue;
            Renderer[] parts = Parts(house);
            float[] share = Exposure(parts), game = VisibleArea(parts, new[] { GameView }, 4);
            bool[] inside = parts.Select((part, i) => share[i] < ShellShare && !IsDoor(part) && !IsOuterWall(part) && IsSolid(part)).ToArray();
            Renderer[] concealed = parts.Where((part, i) => inside[i] && game[i] == 0f && !IsPanel(part)).ToArray();
            Renderer[] distant = parts.Where((part, i) => inside[i] && game[i] > 0f != IsPanel(part)).ToArray();
            total += parts.Length;
            hidden += concealed.Length;
            far += distant.Length;
            if (house.Concealed.SequenceEqual(concealed) && house.Distant.SequenceEqual(distant)) continue;
            Undo.RecordObject(house, "Interiores ocultos");
            house.Concealed = concealed;
            house.Distant = distant;
            EditorUtility.SetDirty(house);
            EditorSceneManager.MarkSceneDirty(house.gameObject.scene);
        }
        Debug.Log($"Interiores ocultos: de {total} peças, {hidden} não aparecem na câmera do jogo e {far} só se percebem de perto.");
    }

    internal static Renderer[] Parts(BuildingReveal house) => house.GetComponentsInChildren<Renderer>()
        .Where(part => part.enabled && part.shadowCastingMode != ShadowCastingMode.ShadowsOnly &&
            part is MeshRenderer && part.GetComponent<MeshFilter>()?.sharedMesh != null).ToArray();

    // A folha abre em cenas; o que está atrás dela conta como visível, e ela nunca some.
    internal static bool IsDoor(Renderer part) => HasName(part, name =>
        name.StartsWith("porta") || name.StartsWith("folha_porta") || name.EndsWith("_porta") && !name.StartsWith("parede"));

    // Nas casas pintadas (spec 239), um painel por face leva o reboco inteiro. Os outros só têm o lado de dentro,
    // mas sem eles a janela mostraria o gramado atrás da casa.
    private static bool IsOuterWall(Renderer part) => HasName(part, name =>
        name.StartsWith("parede") || name.StartsWith("empena") || name.StartsWith("painel_vao"));

    private static bool HasName(Renderer part, System.Predicate<string> matches)
    {
        for (Transform t = part.transform; t != null && t.GetComponent<BuildingReveal>() == null; t = t.parent)
            if (matches(t.name.ToLowerInvariant())) return true;
        return false;
    }

    // Vidro e recorte deixam ver o que está atrás.
    private static bool IsSolid(Renderer part) => part.sharedMaterials.All(m => m == null || m.renderQueue < 2450);

    private static float[] Sides(Renderer part)
    {
        Vector3 size = Vector3.Scale(part.localBounds.size, part.transform.lossyScale);
        float[] sides = { Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z) };
        System.Array.Sort(sides);
        return sides;
    }

    private static bool IsPanel(Renderer part) => Sides(part)[1] > PanelSize;

    // Área média vista de fora sobre a área média de uma caixa solta, que é um quarto da superfície.
    internal static float[] Exposure(Renderer[] parts)
    {
        Quaternion[] directions = Directions();
        float[] area = VisibleArea(parts, directions);
        for (int i = 0; i < parts.Length; i++)
        {
            float[] s = Sides(parts[i]);
            area[i] /= directions.Length * Mathf.Max(.0001f, (s[0] * s[1] + s[1] * s[2] + s[0] * s[2]) * .5f);
        }
        return area;
    }

    private static Quaternion[] Directions() => Pitches.SelectMany(pitch =>
        Enumerable.Range(0, Turns).Select(turn => Quaternion.Euler(pitch, turn * 360f / Turns, 0f))).ToArray();

    // Área de cada peça, em m², somada em todas as direções.
    internal static float[] VisibleArea(Renderer[] parts, Quaternion[] directions, int tiles = 1)
    {
        var material = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Editor/Casas242/IdDaPeca.shader"));
        var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { antiAliasing = 1 };
        var pixels = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true);
        var buffer = new CommandBuffer();
        var area = new float[parts.Length];
        var count = new int[parts.Length + 1];
        Bounds bounds = parts[0].bounds;
        foreach (Renderer part in parts) bounds.Encapsulate(part.bounds);
        float radius = bounds.extents.magnitude, half = radius / tiles, pixel = Mathf.Pow(2f * half / Size, 2f);
        int id = Shader.PropertyToID("_PecaId");
        RenderTexture previous = RenderTexture.active;
        try
        {
            // Em ladrilhos, a mesma vista ganha detalhe para não perder frestas.
            foreach (Quaternion rotation in directions)
            for (int tile = 0; tile < tiles * tiles; tile++)
            {
                float x = (tile % tiles * 2 + 1) * half - radius, y = (tile / tiles * 2 + 1) * half - radius;
                Matrix4x4 view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) *
                    Matrix4x4.TRS(bounds.center - rotation * Vector3.forward * (radius + 1f), rotation, Vector3.one).inverse;
                buffer.Clear();
                buffer.SetRenderTarget(target);
                buffer.ClearRenderTarget(true, true, Color.clear);
                buffer.SetViewProjectionMatrices(view, Matrix4x4.Ortho(x - half, x + half, y - half, y + half, .1f, radius * 2f + 2f));
                for (int i = 0; i < parts.Length; i++)
                {
                    if (IsDoor(parts[i])) continue;
                    int number = i + 1;
                    buffer.SetGlobalVector(id, new Vector4((number & 255) / 255f, (number >> 8) / 255f, 0f, 1f));
                    Material[] materials = parts[i].sharedMaterials;
                    for (int k = 0; k < materials.Length; k++)
                        if (materials[k] != null && materials[k].renderQueue < 2450) buffer.DrawRenderer(parts[i], material, k, 0);
                }
                Graphics.ExecuteCommandBuffer(buffer);
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                System.Array.Clear(count, 0, count.Length);
                foreach (Color32 color in pixels.GetRawTextureData<Color32>())
                    if (color.a != 0) count[Mathf.Min(color.r | color.g << 8, parts.Length)]++;
                for (int i = 0; i < parts.Length; i++) area[i] += count[i + 1] * pixel;
            }
        }
        finally
        {
            RenderTexture.active = previous;
            buffer.Release();
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(pixels);
            Object.DestroyImmediate(material);
        }
        return area;
    }
}
