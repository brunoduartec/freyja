using System;
using System.Linq;
using System.Text.RegularExpressions;
using Freyja.Prototype;
using UnityEditor;
using UnityEngine;
using Face = Freyja.Prototype.BuildingReveal.Face;

internal static class Construcoes220
{
    private const string Art = "Assets/_Project/Art/Environment/";
    private const string B2 = "B2Modular158/";
    private const string Cais = "CaisModular171/";
    private const string Faria = "CasaFaria185/";
    private const string Neves = "CasaNeves187/";
    private const string Palette = "PaletaCasas195/Materiais/";
    private const string Wood = B2 + "Materiais/madeira_castanha";
    private const string DarkWood = B2 + "Materiais/madeira_escura";
    private const string Stone = B2 + "Materiais/calcario_claro";
    private const string Glass = B2 + "Materiais/vidro_claro_da_janela";
    private const string WorkshopWood = Cais + "Materiais/pier_madeira_estrutural";
    private const string Teal = Cais + "Materiais/madeira_azul_petroleo";
    private const string Red = Palette + "madeira_vermelho_oxido";

    internal static GameObject Create(string lotName)
    {
        switch (lotName)
        {
            case "Faria (Amélia)": return Amelia();
            case "Joaquim": return Joaquim();
            case "Oficina (Nina)": return Workshop();
            case "galinheiro": return Coop();
            default: throw new ArgumentException("Lote desconhecido: " + lotName, nameof(lotName));
        }
    }

    private static GameObject Amelia()
    {
        Transform root = Group(null, "Casa_Amelia_220");
        const float width = 5.9f, depth = 5.9f, story = 2.6f;
        Transform ground = Group(root, "Térreo");
        Transform upper = Group(root, "Piso superior");
        Transform stair = Group(root, "Escada");
        string cream = Palette + "reboco_caiado";
        var lowerWalls = Walls(ground, width, depth, 0, story, cream, Red, 1.25f);
        var upperWalls = Walls(upper, width, depth, story, story, cream, Red, 0);
        Deck(ground, -2.95f, 2.95f, -2.95f, 2.95f, 0);
        Box(ground, "Embasamento", 0, -.25f, 0, width, .17f, depth, Stone);

        const float stairLeft = 1.28f, stairRight = 2.85f, foot = -2.34f, landing = 1.18f;
        Deck(upper, -2.95f, stairLeft, -2.95f, 2.95f, story);
        Deck(upper, stairLeft, 2.95f, landing, 2.95f, story);
        // The right side of the upper deck is open until the landing.
        const int stepCount = 18;
        float tread = (landing - foot) / stepCount;
        float rise = story / stepCount;
        float stairX = (stairLeft + stairRight) * .5f;
        for (int i = 0; i < stepCount; i++)
        {
            float top = rise * (i + 1);
            Box(stair, "Degrau " + (i + 1), stairX, top - .5f * (rise + .02f),
                foot + (i + .5f) * tread, stairRight - stairLeft, rise + .02f, tread, DarkWood);
        }

        Box(upper, "Corrimão do vão", stairLeft - .04f, story + .84f, (landing - 2.95f) * .5f,
            .12f, .12f, landing + 2.95f, DarkWood, false);
        for (float z = -2.8f; z < landing; z += .43f)
            Box(upper, "Balaústre", stairLeft - .04f, story + .44f, z, .08f, .84f, .08f, DarkWood, false);
        BoxCollider guard = upper.gameObject.AddComponent<BoxCollider>();
        guard.center = new Vector3(stairLeft - .04f, story + .46f, (landing - 2.95f) * .5f);
        guard.size = new Vector3(.12f, .92f, landing + 2.95f);

        Place(ground, Faria + "bancada_preparo_145", "Bancada de preparo", -2.24f, 0, 2.12f, 1.55f, .91f, .63f, 90);
        Place(ground, B2 + "fogao", "Fogão", -1.03f, 0, 2.33f, .76f, 1.04f, .69f);
        Place(ground, B2 + "mesa", "Mesa da família", -1.45f, 0, .23f, 1.26f, .76f, .87f);
        Place(ground, B2 + "cadeira", "Cadeira da mesa", -1.55f, 0, -.5f, .43f, .88f, .45f, 180);
        Place(ground, B2 + "louca", "Louça posta", -1.65f, .76f, .25f, .42f, .22f, .32f, solid: false);
        Place(ground, Faria + "poltrona", "Poltrona", -2.03f, 0, -1.88f, .89f, .93f, .82f);
        Place(ground, B2 + "armario", "Armário", .9f, 0, 2.43f, 1.03f, 1.65f, .48f);

        Place(upper, B2 + "cama_individual", "Cama de Amélia", -2.2f, story, 1.66f, .9f, .72f, 1.76f);
        Place(upper, B2 + "cama_individual", "Cama de Sara", -.9f, story, 1.66f, .9f, .72f, 1.76f);
        Place(upper, B2 + "cama_individual", "Cama de Tomás", -2.23f, story, -1.45f, .84f, .65f, 1.55f);
        Place(upper, B2 + "mesa", "Mesa de estudo", -.36f, story, -2.37f, 1.15f, .76f, .63f);
        Place(upper, Faria + "grupo_livros", "Livros e cadernos", -.59f, story + .76f, -2.37f, .39f, .25f, .29f, solid: false);
        Place(upper, B2 + "cadeira", "Cadeira de estudo", -.31f, story, -1.75f, .43f, .88f, .45f);
        Transform roof = Roof(root, width, depth, 2 * story, 1.07f, Palette + "telha_tostada_escura", cream);

        var low = Floor(width, depth, 0, lowerWalls, Renderers(roof, upper));
        low.Areas = new[]
        {
            Volume(width, depth, -.25f, .36f),
            new Bounds(new Vector3(stairX, .55f, (foot + landing) * .5f), new Vector3(stairRight - stairLeft, 1.92f, landing - foot + .33f))
        };
        var high = Floor(width, depth, story, upperWalls, Renderers(roof));
        high.Areas = new[]
        {
            Volume(width, depth, story - .34f, story + .36f),
            new Bounds(new Vector3(stairX, 1.92f, (foot + landing) * .5f), new Vector3(stairRight - stairLeft, 1.58f, landing - foot + .33f))
        };
        InteriorLight(ground, new Vector3(-.6f, 2.36f, .55f), 3.1f);
        InteriorLight(upper, new Vector3(-.7f, 4.96f, .5f), 2.9f);
        Reveal(root, low, high);
        return root.gameObject;
    }

    private static GameObject Joaquim()
    {
        Transform root = Group(null, "Casa_Joaquim_220");
        const float width = 3.95f, depth = 3.7f;
        var walls = Walls(root, width, depth, 0, 2.45f, Palette + "reboco_creme_esverdeado", Teal, 1.12f);
        Deck(root, -width / 2, width / 2, -depth / 2, depth / 2, 0);
        Place(root, B2 + "cama_individual", "Cama de Joaquim", -1.21f, 0, .77f, .9f, .67f, 1.58f);
        Place(root, B2 + "mesa", "Mesa das sementes", 1.21f, 0, .78f, .9f, .78f, .63f);
        Place(root, B2 + "cadeira", "Cadeira", 1.19f, 0, .15f, .43f, .88f, .42f);
        Place(root, Neves + "caixa_sementes", "Caixa de sementes", 1.23f, .78f, .81f, .47f, .21f, .3f, solid: false);
        Place(root, B2 + "fogao", "Fogão", -.02f, 0, 1.36f, .65f, .82f, .55f);
        Place(root, Neves + "enxadas", "Enxadas", -1.4f, 0, -1.27f, .54f, 1.25f, .22f, 90);
        Transform roof = Roof(root, width, depth, 2.45f, .79f, Palette + "telha_musgo", Palette + "reboco_creme_esverdeado");
        InteriorLight(root, new Vector3(0, 2.29f, .42f), 2.75f);
        Reveal(root, Floor(width, depth, 0, walls, Renderers(roof)));
        return root.gameObject;
    }

    private static GameObject Workshop()
    {
        Transform root = Group(null, "Oficina_Nina_220");
        const float width = 4.95f, depth = 3.7f;
        var walls = Walls(root, width, depth, 0, 2.5f, WorkshopWood, Teal, 1.75f);
        Deck(root, -width / 2, width / 2, -depth / 2, depth / 2, 0, Stone);
        Place(root, Faria + "bancada_preparo_145", "Bancada de reparos", -.68f, 0, 1.32f, 1.9f, .91f, .67f);
        Place(root, "ArmazemModular172/cavalete_oficina_105", "Cavalete", 1.45f, 0, .66f, .92f, .76f, .58f, 90);
        Place(root, Cais + "interior_estante_125", "Estante de materiais", -1.94f, 0, -.17f, 1.36f, 1.61f, .39f, 90);
        Place(root, B2 + "caixa", "Caixa de ferramentas", -.99f, .91f, 1.35f, .43f, .23f, .27f, solid: false);
        Box(root, "Tábua na bancada", -.18f, .91f, 1.28f, .63f, .06f, .22f, DarkWood, false);
        Box(root, "Tábua no cavalete", 1.45f, .76f, .66f, 1.4f, .07f, .21f, Wood, false);
        Place(root, Neves + "enxadas", "Cabos a reparar", 1.8f, 0, 1.43f, .55f, 1.21f, .27f);
        Transform roof = Roof(root, width, depth, 2.5f, .7f, B2 + "Materiais/largo_argila_tostada", WorkshopWood);
        InteriorLight(root, new Vector3(0, 2.29f, .42f), 2.75f);
        Reveal(root, Floor(width, depth, 0, walls, Renderers(roof)));
        return root.gameObject;
    }

    private static GameObject Coop()
    {
        Transform root = Group(null, "Galinheiro_Seixas_220");
        const float width = 2.9f, depth = 2.7f;
        Walls(root, width, depth, .12f, 1.44f, WorkshopWood, Red, .79f, .99f, reveal: false);
        Deck(root, -width / 2, width / 2, -depth / 2, depth / 2, .12f);
        Roof(root, width, depth, 1.56f, .54f, B2 + "Materiais/largo_argila_laranja", WorkshopWood);
        Place(root, B2 + "porta", "Porta de serviço aberta", -.48f, .14f, -1.03f, .68f, .94f, .08f, -65);
        for (int i = 0; i < 3; i++)
            Place(root, B2 + "caixa", "Ninho " + (i + 1), -.79f + i * .55f, .16f, .91f, .47f, .35f, .51f);
        Place(root, "CasaSeixas193/cesto_ovos", "Cesto de ovos", -.79f, .51f, .91f, .3f, .2f, .3f, solid: false);
        Box(root, "Poleiro inferior", .82f, .52f, -.2f, .11f, .1f, 1.43f, DarkWood);
        Box(root, "Poleiro superior", 1.08f, .76f, -.14f, .11f, .1f, 1.44f, DarkWood);
        Box(root, "Degrau de serviço", 0, -.08f, -1.48f, .86f, .2f, .42f, Wood);
        return root.gameObject;
    }

    private static BuildingReveal.Section[] Walls(Transform root, float width, float depth, float y, float height,
        string surface, string trim, float opening, float doorHeight = 2.03f, bool reveal = true)
    {
        return new[]
        {
            Wall(root, Face.Front, width, y, height, -depth / 2, 0, surface, trim, opening),
            Wall(root, Face.Right, depth, y, height, -width / 2, -90, surface, trim, 0),
            Wall(root, Face.Back, width, y, height, -depth / 2, 180, surface, trim, 0),
            Wall(root, Face.Left, depth, y, height, -width / 2, 90, surface, trim, 0)
        };

        BuildingReveal.Section Wall(Transform parent, Face face, float length, float baseY, float h, float offset,
            float yaw, string plaster, string frame, float door)
        {
            Quaternion turn = Quaternion.Euler(0, yaw, 0);
            Transform side = Group(parent, face.ToString(), new Vector3(0, baseY, 0) + turn * new Vector3(0, 0, offset), turn);
            float gap = door > 0 ? door : Mathf.Min(1.12f, length * .34f);
            float bottom = door > 0 ? 0 : h * .36f;
            float top = door > 0 ? doorHeight : h * .76f;
            float span = (length - gap) / 2;
            Box(side, "Painel esquerdo", -(gap + span) / 2, 0, 0, span, h, .16f, plaster);
            Box(side, "Painel direito", (gap + span) / 2, 0, 0, span, h, .16f, plaster);
            Box(side, "Verga", 0, top, 0, gap + .004f, h - top, .16f, plaster);
            if (door > 0 && doorHeight > 1.5f)
            {
                Place(side, B2 + "porta", "Folha aberta", -gap / 2 - .06f, .025f, .38f,
                    .75f, top - .08f, .085f, 96, material: frame);
                if (door > 1.5f)
                    Place(side, B2 + "porta", "Segunda folha aberta", gap / 2 + .06f, .025f, .38f,
                        .75f, top - .08f, .085f, -96, material: frame);
            }
            if (bottom > 0)
            {
                Box(side, "Peitoril de parede", 0, 0, 0, gap + .004f, bottom, .16f, plaster);
                Box(side, "Caixilho", 0, bottom, 0, gap, top - bottom, .055f, Glass);
                Box(side, "Travessa", 0, bottom, -.095f, gap + .14f, .075f, .08f, frame, false);
                Box(side, "Pinázio", 0, bottom + .075f, -.06f, .045f, top - bottom - .075f, .1f, frame, false);
            }
            Box(side, "Ombreira esquerda", -gap / 2 - .035f, bottom, -.1f, .07f, top - bottom, .09f, frame, false);
            Box(side, "Ombreira direita", gap / 2 + .035f, bottom, -.1f, .07f, top - bottom, .09f, frame, false);
            Box(side, "Guarnição superior", 0, top, -.1f, gap + .14f, .09f, .09f, frame, false);
            Box(side, "Friso esquerdo", -(gap + span) / 2, .08f, -.081f, span, .16f, .052f, frame, false);
            Box(side, "Friso direito", (gap + span) / 2, .08f, -.081f, span, .16f, .052f, frame, false);
            var section = new BuildingReveal.Section { Faces = face, Structure = Renderers(side) };
            if (reveal)
            {
                Transform low = Group(side, "Mureta do corte");
                if (door > 0)
                {
                    Box(low, "Mureta esquerda", -(gap + span) / 2, 0, 0, span, 1f, .16f, plaster, false);
                    Box(low, "Mureta direita", (gap + span) / 2, 0, 0, span, 1f, .16f, plaster, false);
                }
                else
                {
                    Box(low, "Mureta contínua", 0, 0, 0, length, 1f, .16f, plaster, false);
                }
                low.gameObject.SetActive(false);
                section.LowWalls = new[] { low };
            }
            return section;
        }
    }

    private static void Deck(Transform root, float left, float right, float front, float back, float top, string material = Wood)
    {
        Place(root, B2 + "piso", "Assoalho", (left + right) / 2, top - .14f, (front + back) / 2,
            right - left, .14f, back - front, material: material);
    }

    private static Transform Roof(Transform root, float width, float depth, float baseY, float height,
        string tile, string gable)
    {
        Transform roof = Group(root, "Telhado");
        float span = width + .48f;
        float slopeDepth = depth / 2 + .24f;
        int panels = Mathf.CeilToInt(span / 2.2f);
        float panelWidth = span / panels;
        for (int i = 0; i < panels; i++)
        {
            float x = (i + .5f) * panelWidth - span / 2;
            Place(roof, B2 + "agua", "Água frontal", x, baseY, -slopeDepth / 2,
                panelWidth + .01f, height, slopeDepth, solid: false, material: tile);
            Place(roof, B2 + "agua", "Água traseira", x, baseY, slopeDepth / 2,
                panelWidth + .01f, height, slopeDepth, 180f, false, tile);
            Place(roof, B2 + "cumeeira", "Cumeeira", x, baseY + height - .08f, 0,
                panelWidth, .14f, .31f, solid: false, material: tile);
        }
        Place(roof, B2 + "empena", "Empena esquerda", -width / 2, baseY - .035f, 0,
            .16f, height - .05f, depth, solid: false, material: gable);
        Place(roof, B2 + "empena", "Empena direita", width / 2, baseY - .035f, 0,
            .16f, height - .05f, depth, 180f, false, gable);
        return roof;
    }

    private static BuildingReveal.Floor Floor(float width, float depth, float elevation,
        BuildingReveal.Section[] walls, Renderer[] hidden) =>
        new BuildingReveal.Floor
        {
            Interior = Volume(width, depth, elevation - .25f, elevation + .36f),
            Elevation = elevation,
            Sections = walls,
            Hidden = hidden
        };

    private static Bounds Volume(float width, float depth, float bottom, float top) =>
        new Bounds(new Vector3(0, (bottom + top) / 2, 0), new Vector3(width - .14f, top - bottom, depth - .14f));

    private static void Reveal(Transform root, params BuildingReveal.Floor[] floors)
    {
        var reveal = root.gameObject.AddComponent<BuildingReveal>();
        reveal.Interior = floors[0].Interior;
        reveal.Floors = floors;
    }

    private static void InteriorLight(Transform root, Vector3 position, float range)
    {
        Light light = Group(root, "Luz interna", position).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, .72f, .43f);
        light.intensity = .72f;
        light.range = range;
    }

    private static Renderer[] Renderers(params Transform[] parts) =>
        parts.SelectMany(part => part.GetComponentsInChildren<Renderer>(true)).ToArray();

    private static Transform Group(Transform parent, string name, Vector3 position = default, Quaternion? rotation = null)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.localPosition = position;
        group.localRotation = rotation ?? Quaternion.identity;
        return group;
    }

    private static Transform Box(Transform parent, string name, float x, float y, float z, float width, float height,
        float depth, string material, bool solid = true) =>
        Place(parent, B2 + "parede_lisa", name, x, y, z, width, height, depth, solid: solid, material: material);

    private static Transform Place(Transform parent, string asset, string name, float x, float y, float z, float width,
        float height, float depth, float yaw = 0, bool solid = true, string material = null)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + asset + ".fbx");
        if (model == null) throw new InvalidOperationException("Modelo ausente: " + asset);
        Transform slot = Group(parent, name, new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0));
        Transform fit = Group(slot, "Malha");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, fit);
        var meshes = instance.GetComponentsInChildren<MeshRenderer>(true);
        if (meshes.Length == 0) throw new InvalidOperationException("Modelo sem malha: " + asset);

        string materialsFolder = asset.Substring(0, asset.IndexOf('/')) + "/Materiais/";
        Material surface = material == null ? null : LoadMaterial(material);
        Bounds bounds = new Bounds();
        bool first = true;
        foreach (MeshRenderer mesh in meshes)
        {
            Bounds local = mesh.localBounds;
            Matrix4x4 matrix = fit.worldToLocalMatrix * mesh.localToWorldMatrix;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 offset = new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                Vector3 point = matrix.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, offset));
                if (first) bounds = new Bounds(point, Vector3.zero);
                else bounds.Encapsulate(point);
                first = false;
            }

            Material[] materials = mesh.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                string slug = materials[i] == null ? "" : Regex.Replace(materials[i].name.ToLowerInvariant(), "[^a-z0-9]+", "_");
                materials[i] = surface ?? AssetDatabase.LoadAssetAtPath<Material>(Art + materialsFolder + slug + ".mat")
                    ?? materials[i];
            }
            mesh.sharedMaterials = materials;
        }

        var size = new Vector3(width, height, depth);
        Vector3 source = bounds.size;
        if (Mathf.Min(source.x, source.y, source.z) <= .00001f)
            throw new InvalidOperationException("Modelo sem volume: " + asset);
        fit.localScale = new Vector3(size.x / source.x, size.y / source.y, size.z / source.z);
        fit.localPosition = -Vector3.Scale(fit.localScale, new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));

        if (solid)
        {
            BoxCollider collider = slot.gameObject.AddComponent<BoxCollider>();
            collider.center = Vector3.up * (height / 2);
            collider.size = size;
        }

        return slot;
    }

    private static Material LoadMaterial(string path) =>
        AssetDatabase.LoadAssetAtPath<Material>(Art + path + ".mat")
        ?? throw new InvalidOperationException("Material ausente: " + path);
}
