using System.Collections.Generic;
using Kind = Freyja.Prototype.Missions.TouchMotion.Kind;

namespace Freyja.Prototype.Missions
{
    // A lista do que dá para mexer. Peça nova: uma linha com o nome dela na cena, sem número nem “INT-”.
    // As frases são observações de Nilo sobre a peça. Nenhuma pode parecer pista nem acusar alguém.
    public sealed partial class IslandTouches
    {
        internal enum Act { Look, Sit, Lamp, Radio, Stove, Clock, Cat, Hens, Spyglass, Shell }
        internal enum Puff { None, Water, Dust, Gold }

        internal sealed class Rule
        {
            internal string[] Names;
            internal string Label, Sound;
            internal string[] Lines = System.Array.Empty<string>();
            internal Act Does = Act.Look;
            internal Kind Move = Kind.None;
            internal Puff Burst = Puff.None;
            internal float Volume = .6f, Reach = 1.15f;
            /// <summary>Peça comum: perde para as mais interessantes ao lado.</summary>
            internal float Weight;
            /// <summary>Anda pela ilha.</summary>
            internal bool Alive;
            /// <summary>No alto de um poste.</summary>
            internal bool High;
            /// <summary>Tem encosto: a frente é o lado de trás do eixo da peça.</summary>
            internal bool Backed;
        }

        private static Rule Make(string names, string label, string sound, Kind move, params string[] lines) =>
            new Rule { Names = names.Split('|'), Label = label, Sound = sound, Move = move, Lines = lines };

        internal static IEnumerable<Rule> Rules()
        {
            // Sentar
            yield return new Rule { Names = new[] { "cadeira", "cadeira madeira", "interior cadeira de madeira", "cadeira da mesa", "cadeira de estudo", "poltrona", "sofa" },
                Label = "Sentar", Does = Act.Sit, Backed = true, Reach = .9f, Weight = .25f };
            yield return new Rule { Names = new[] { "banco", "banco madeira", "item banquinho", "tronco" }, Label = "Sentar", Does = Act.Sit, Reach = .9f, Weight = .25f };

            // Luz e fogo
            yield return new Rule { Names = new[] { "lanterna", "lanterna tripo", "lampião da mesa", "castical", "arandela" }, Does = Act.Lamp, Label = "Acender o lampião" };
            yield return new Rule { Names = new[] { "vidro do lampião" }, Does = Act.Lamp, Label = "Acender o lampião", High = true };
            yield return new Rule { Names = new[] { "fogao", "fogão" }, Does = Act.Stove, Label = "Examinar o fogão" };
            Rule oven = Make("forno pao", "Espiar o forno", "Item_Metal", Kind.None, "O calor bate no rosto. Cheira a casca queimada.", "Tijolo preto de anos de pão.");
            oven.Burst = Puff.Gold;
            yield return oven;
            Rule ashes = Make("lareira caida", "Remexer as cinzas", "Pedra_Solta", Kind.None, "Cinza velha e um prego torto.", "Faz muito tempo que ninguém se esquenta aqui.");
            ashes.Burst = Puff.Dust;
            yield return ashes;

            // Coisas que funcionam
            yield return new Rule { Names = new[] { "radio" }, Does = Act.Radio, Label = "Ligar o rádio", Sound = "Item_Trinco",
                Lines = new[] { "Chiado, chiado… e uma valsa, vinda do continente.", "A mesma valsa. Aqui só pega uma estação." } };
            yield return new Rule { Names = new[] { "relogio" }, Does = Act.Clock, Label = "Ver as horas", Sound = "Item_Trinco", Volume = .4f };
            yield return Make("criado despertador", "Dar corda no despertador", "Caixinha_Corda", Kind.Hop, "Tique-taque. Alguém vai acordar cedo.");
            yield return Make("globo", "Girar o globo", "Manivela", Kind.Spin, "O dedo para no meio do mar. Aqui, mais ou menos.", "O dedo para num deserto. Longe de tudo, igual.", "A ilha não aparece. Alguém fez um pontinho a lápis.");
            yield return Make("maquina costura", "Rodar a máquina de costura", "Manivela", Kind.Hop, "A agulha sobe e desce sem linha.");
            yield return Make("manequim", "Girar o manequim", "Madeira_Ranger", Kind.Spin, "Ele para de costas. Falta de educação.");
            yield return Make("balanca|balanca pratos", "Experimentar a balança", "Item_Metal", Kind.Sway, "O prato desce, pensa um pouco e volta.", "Minha mão pesa meio quilo. Ou a balança mente.");
            yield return Make("pier guincho com gancho", "Girar o guincho", "Manivela", Kind.Rock, "O gancho sobe um palmo e a corrente reclama.");
            yield return Make("motor de popa", "Puxar a corda do motor", "Manivela", Kind.Rock, "Tosse, tosse e morre.", "Quase pegou. Quase.");
            Rule flush = Make("vaso sanitario", "Puxar a descarga", "Agua_Correr", Kind.None, "Funciona. Uma coisa na ilha funciona de primeira.");
            flush.Volume = .8f;
            yield return flush;
            Rule tap = Make("pia|pia bancada|lavatorio", "Lavar as mãos", "Agua_Correr", Kind.None, "Água fria, com gosto de pedra.", "A água sai fina. Aqui ninguém deixa torneira aberta.");
            tap.Burst = Puff.Water;
            yield return tap;
            yield return Make("berco", "Balançar o berço", "Madeira_Ranger", Kind.Rock, "Vazio, ainda. Balança macio.");

            // Água de fora
            Rule fountain = Make("fonte de peixe", "Molhar as mãos no chafariz", "Agua_Correr", Kind.None, "Gelada. O peixe de pedra não pisca.", "A água corre pelos dedos e volta para a bacia.");
            fountain.Burst = Puff.Water;
            yield return fountain;
            Rule well = Make("poço (tripo", "Puxar um balde d'água", "Manivela", Kind.None, "O balde volta pela metade. A corda é comprida.", "Lá embaixo a água responde com eco.");
            well.Burst = Puff.Water;
            yield return well;

            // Bichos
            yield return new Rule { Names = System.Array.Empty<string>(), Does = Act.Cat, Label = "Fazer carinho", Alive = true, Reach = 1.3f,
                Lines = new[] { " ronrona e fecha os olhos.", " encosta a cabeça na minha mão.", " deixa. Por enquanto.", " se estica todo e pede mais." } };
            yield return new Rule { Names = new[] { "galinha marrom", "galinha branca" }, Does = Act.Hens, Label = "Jogar milho", Alive = true, Reach = 2f, Sound = "Passo_Areia",
                Lines = new[] { "Correria. Cada uma acha que o milho é só dela.", "Elas ciscam como se eu não existisse mais." } };
            yield return Make("ninho", "Espiar o ninho", "Passo_Grama", Kind.None, "Palha morna. Alguém acabou de sair daqui.");
            yield return Make("poleiro inferior", "Testar o poleiro", "Madeira_Ranger", Kind.None, "Aguenta uma galinha. Não aguenta um Nilo.");

            // Praia, mirante e barcos
            yield return new Rule { Names = new[] { "concha" }, Does = Act.Shell, Label = "Pegar a concha", Reach = 1f };
            yield return new Rule { Names = new[] { "luneta" }, Does = Act.Spyglass, Label = "Olhar pela luneta", Sound = "Item_Metal", Reach = 1.4f };
            yield return Make("coqueiro", "Sacudir o coqueiro", "Passo_Grama", Kind.Rock, "Nenhum coco. Só uma formiga na testa.", "As folhas chiam lá no alto. Os cocos nem ligam.");
            yield return Make("rede — varal|rede — monte|interior suporte de rede|pier rede de pesca", "Passar a mão na rede", "Item_Pano", Kind.Sway, "Nó firme, sal seco. Tem um remendo mais novo que o resto.", "Cheira a mar e a peixe. Mais a peixe.");
            yield return Make("bote-dos-visitantes|barco-do-pescador", "Bater no casco", "Barco_Bater", Kind.Rock, "Soa oco e firme. Madeira boa.");
            yield return Make("galpao boia circular|boia", "Apertar a boia", "Item_Couro", Kind.Sway, "Dura de sol. Ainda boia, acho.");
            yield return Make("flutuadores", "Balançar os flutuadores", "Item_Madeira", Kind.Sway, "Batem uns nos outros, toc toc toc.");
            yield return Make("remos|suporte remos", "Pegar num remo", "Item_Madeira", Kind.Rock, "O cabo é liso de tanta mão.", "Mais pesado do que parece. Devolvo.");
            yield return Make("suporte varas", "Experimentar uma vara", "Item_Madeira", Kind.Rock, "Flexível. Falta linha e falta paciência.");
            yield return Make("pier cabeco de amarracao", "Puxar a amarra", "Madeira_Ranger", Kind.None, "Nó de quem sabe. Não cede nem um dedo.");
            yield return Make("pier corda enrolada reaproveitada|item rolo corda|cabos a reparar", "Mexer na corda", "Item_Pano", Kind.Hop, "Áspera, com sal nas dobras.", "Corda enrolada com capricho. Deixo igual.");
            yield return Make("pescado", "Cutucar o peixe", "Item_Couro", Kind.Hop, "Olho claro. É de hoje.", "Escorrega. Limpo a mão na calça.");
            yield return Make("veleiro", "Empurrar o veleirinho", "Item_Madeira", Kind.Rock, "Balança como se tivesse onda.");

            // Flores e horta
            yield return Make("geranios|margaridas|flor de sol|vasos|flor amarela|flor branca|flor lilas", "Cheirar as flores", "Passo_Grama", Kind.Sway, "Cheiro leve, quase só de terra molhada.", "Uma abelha chega primeiro. Espero a vez.", "Espirro. Valeu a pena mesmo assim.");
            yield return Make("manjericao|temperos", "Esfregar uma folha", "Passo_Grama", Kind.Sway, "O cheiro fica nos dedos. Dá fome.", "Manjericão. Ou algo que quer ser manjericão.");
            yield return Make("babosa|trepadeira", "Tocar nas folhas", "Passo_Grama", Kind.Sway, "Folha grossa, cheia d'água.");
            yield return Make("colheita|caixa couves|caixa tomates|caixa laranjas|cesto pao|cesto", "Olhar a cesta", "Item_Madeira", Kind.Hop, "Coisa da ilha mesmo. Ainda tem terra.", "Está contado. Melhor não pegar.");
            yield return Make("enxadas", "Pegar na enxada", "Item_Metal", Kind.Rock, "Cabo gasto em dois lugares. As mãos são sempre as mesmas.");
            yield return Make("varal", "Mexer no varal", "Vento_Rajada", Kind.Sway, "Roupa quase seca. O vento faz o resto.");
            yield return Make("lenha|lenha empilhada", "Bater na lenha", "Tabua_Estalo", Kind.None, "Soa seca. Queima bem.", "Uma aranha muda de tora.");

            // Cozinha e mesa
            yield return Make("panela|panela caneca", "Levantar a tampa", "Item_Metal", Kind.Hop, "Caldo ralo, muito tempero.", "Cheiro de peixe com coentro.", "Vazia e bem areada.");
            yield return Make("moringa", "Beber da moringa", "Agua_Correr", Kind.Hop, "Fresca, com gosto de barro.");
            yield return Make("louca|louça posta|utensilios cozinha", "Mexer na louça", "Item_Metal", Kind.Hop, "Um prato lascado. Ninguém jogou fora.", "Tudo no lugar. Devolvo igual.");
            yield return Make("paes|fornada|tabuleiros pao|grade resfriamento|estante paes", "Cheirar o pão", null, Kind.None, "Casca dura, miolo que ainda solta vapor.", "A barriga responde antes de mim.");
            yield return Make("masseira", "Apertar a massa", "Item_Couro", Kind.None, "Afunda e volta devagar. Ainda está crescendo.");
            yield return Make("pa pao", "Pegar na pá", "Item_Madeira", Kind.Rock, "Comprida. Dá para pôr pão no forno e cutucar o vizinho.");
            yield return Make("sacos graos", "Afundar a mão nos grãos", "Passo_Areia", Kind.Hop, "Frio e macio. Dava para ficar a tarde toda.");
            yield return Make("potes conserva|bancada frascos", "Bater no vidro", "Pedra_Encaixe", Kind.Hop, "Pimenta, eu acho. Não vou provar para saber.", "A tampa não cede. Melhor assim.");
            yield return Make("cesto de ovos|cesto ovos", "Contar os ovos", "Passo_Grama", Kind.None, "Nove. Ou dez. Perdi a conta no azul.");

            // Quartos e salas
            yield return Make("cama casal|cama individual|cama de amélia|cama de sara|cama de tomás|cama de joaquim", "Alisar a colcha", "Item_Pano", Kind.None, "Colchão de palha. Afunda no meio.", "A colcha foi remendada com três tecidos.", "Cheira a sol.");
            yield return Make("roupa dobrada|roupas conserto|xale", "Tocar no tecido", "Item_Pano", Kind.Hop, "Pano grosso, ponto miúdo.", "Dobrado em quatro. Dobro de volta.");
            yield return Make("cabideiro", "Mexer no cabideiro", "Item_Pano", Kind.Rock, "Um casaco pesado de maresia.", "Ele balança, mas não cai. Por pouco.");
            yield return Make("botas|chinelos", "Examinar o calçado", "Item_Couro", Kind.Hop, "Sola gasta do lado de fora.");
            Rule cupboard = Make("armario|armario alto|armário|armário de manutenção|armario enfermagem", "Abrir o armário", "Madeira_Ranger", Kind.None, "Pano, pote, mais pano. Fecho de novo.", "Cheiro de madeira velha e sabão.", "Tudo empilhado com cuidado. Não mexo em nada.");
            cupboard.Weight = .35f;
            yield return cupboard;
            Rule trunk = Make("bau|maleta atendimento|cesta costura", "Espiar dentro", "Item_Trinco", Kind.None, "Coisas de quem mora aqui. Nada que seja da minha conta.", "Fecha com um estalo bem alto.");
            trunk.Weight = .35f;
            yield return trunk;
            Rule books = Make("grupo livros|livros|livros e cadernos|almanaque|livro do altar|estante cadernos pedidos", "Folhear um livro", "Livro_Folhear", Kind.None, "Uma flor seca marca a página.", "As bordas estão amareladas. Alguém leu isto muitas vezes.", "Um capítulo inteiro sobre ventos.", "Letra miúda. Fecho antes de me perder.");
            books.Weight = .2f;
            yield return books;
            yield return Make("caderno e lapis|item tinteiro pena", "Testar a pena", "Lapis_Escrever", Kind.Hop, "Um risquinho no canto. Ninguém vai notar.");
            yield return Make("quadro aula", "Passar o dedo na lousa", "Lapis_Escrever", Kind.None, "Giz na ponta do dedo. Alguém desenhou um barco no canto.");
            yield return Make("carteira", "Experimentar a carteira", "Madeira_Ranger", Kind.Hop, "Pequena demais. Há um nome riscado por baixo, gasto de mão.");
            yield return Make("mapa ilha", "Examinar o mapa da parede", "Mapa_Desdobrar", Kind.None, "A ilha feita a mão. O largo ficou maior do que é.");

            // Oficinas e depósitos
            yield return Make("item ferramentas pote|caixa de ferramentas|caixa de pequenos reparos|caixa pequenos reparos|caixa de reparos|bandeja ferragens|painel ferramentas|estojo facas", "Mexer nas ferramentas", "Item_Metal", Kind.Hop, "Tudo limpo e engraxado.", "Falta uma chave. Sempre falta uma.");
            yield return Make("item lata oleo|item almotolia|latas querosene|latas de querosene", "Sacudir a lata", "Item_Metal", Kind.Hop, "Meio cheia. Cheira forte.", "Faz glu-glu. Ainda tem bastante.");
            yield return Make("item panos ganchos", "Mexer nos panos", "Item_Pano", Kind.Sway, "Panos de polir vidro. Um deles ainda brilha.");
            yield return Make("bancada de reparos|cavalete|cavalete oficina|tábua na bancada", "Passar a mão na madeira", "Item_Madeira", Kind.None, "Lixada há pouco. A serragem gruda nos dedos.");
            Rule barrel = Make("barril baixo", "Bater no barril", "Item_Madeira", Kind.Rock, "Cheio. O som morre logo.", "Oco. Bom tambor.");
            barrel.Weight = .3f;
            yield return barrel;
            Rule crate = Make("pier caixa de pesca reaproveitada|estrado carga", "Cutucar a caixa", "Item_Madeira", Kind.Hop, "Pregada às pressas, mas firme.", "Cheira a sal e a peixe de ontem.");
            crate.Weight = .45f;
            yield return crate;

            // Embaixo da ilha
            Rule crystal = Make("cristais grandes|cristais medios", "Tocar nos cristais", "Caixinha", Kind.None, "Vibram na ponta dos dedos, como um copo.", "Gelados. Cada um tem a sua nota.");
            crystal.Burst = Puff.Gold;
            yield return crystal;
        }

        private static readonly string[] ShellLines =
        {
            "Dentro dela, o mar.", "Cor de unha.", "Lascada, mas bonita.", "Esta tinha dono. Ele saiu andando.", "Lisa como um botão."
        };
    }
}
