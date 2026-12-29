using System.Collections.Generic;

namespace Freyja.Prototype
{
    /// <summary>
    /// Título curto de cada registro do caderno (spec 241). Diz o assunto, como Nilo anotaria, e não conclui nada:
    /// quem falou e onde foi continuam escritos à parte.
    /// </summary>
    public static class NotebookTitles
    {
        public const int Longest = 28;
        private const string Death = "morte_", Delivery = "entrega_";

        public static readonly IReadOnlyDictionary<string, string> ById = new Dictionary<string, string>
        {
            ["NoiteNoBote"] = "Uma noite no bote",
            ["PatrulhaNoCais"] = "Os dois do continente",
            ["RescueCount"] = "O pé de Breno no cais",
            ["SunsetWarning"] = "A previsão de Artur",
            ["Aboard"] = "Nem um pé no cais",
            ["IvoListed"] = "Quando puseram o nome",
            ["LandingRule"] = "Quem entra na conta",
            ["BoatDelay"] = "O pedido de Luana",
            ["NextBoat"] = "O próximo barco",
            ["Helena"] = "A gravidez de Helena",
            ["BlueRibbon"] = "Tira azul na manga",
            ["IvoDeparture"] = "A partida de Ivo",
            ["IvoLunch"] = "O almoço de Ivo",
            ["ColdLunch"] = "A marmita intacta",
            ["RibbonAtHome"] = "A mão sobre a tira",
            ["Celina"] = "A rede de Celina",
            ["CaioSentAway"] = "O nome de Caio riscado",
            ["RosaCrossedNames"] = "Os nomes riscados",
            ["CaioTired"] = "Só cansado, diz Caio",
            ["CaioAdmits"] = "Caio admite o medo",
            ["VillageBelief"] = "O dia em que falta um",
            ["LizardCalms"] = "O bicho que acalma",
            ["NunoNumbers"] = "Nuno chama por número",
            ["LidiaOnNuno"] = "Mania antiga de Nuno",
            ["DalvaOnRosa"] = "Rosa calada demais",
            ["CaioOnRosa"] = "Por que Rosa se cala",
            ["IvoOnVoice"] = "Ivo não saiu do degrau",
            ["OsvaldoHeardIvo"] = "O martelo na escada",
            ["DudaOnSara"] = "Recreio antes da hora",
            ["HelenaCovers"] = "Tudo ótimo, diz Helena",
            ["HelenaAdmits"] = "O “já vou” de Luana",
            ["DudaOnMauro"] = "Mauro não fala nem só",
            ["ElisaOnMauro"] = "A bronca de Elisa",
            ["LuanaCovers"] = "Tudo igual, diz Luana",
            ["LuanaAdmits"] = "De quem você é filha?",
            ["OsvaldoOnIvo"] = "Uma batida só",
            ["CaioLizard"] = "Comida para o lagarto",
            ["RosaGarden"] = "Onde Caio se esconde",
            ["MauroMessage"] = "A pressa de Artur",
            ["LizardInHand"] = "O lagarto na mão",
            ["CaioNotMine"] = "A mão certa",
            ["RosaAfterCure"] = "Artur e Caio na rede",
            ["SaraOnLuana"] = "A conta no quadro",
            ["HelenaOnIvo"] = "O degrau pela metade",
            ["M01_Tira"] = "Quem prendeu a tira",
            ["M01_Atalho"] = "Por trás da padaria",
            ["M02_Registro"] = "Riscados, mas em terra",
            ["M02_Bote"] = "Quem viu o bote",
            ["M02_Abrigo"] = "A porta dos Neves",
            ["M02_Conta"] = "A laranja na conta",
            ["M03_Passagem"] = "A subida da cisterna",
            ["TiroNoMotor"] = "O furo no motor",
            ["BuscaDaDupla"] = "O que os dois perguntam",
            ["M05_Porta"] = "Os dois na porta da sala",
            ["M07_Barco"] = "O barco volta hoje",
            ["M08_Costa"] = "Um bote do outro lado",
            ["PartidaPolicial"] = "Dois a menos",
            ["M03_Visto"] = "Receber não é concordar",
            ["M03_Rita"] = "Vinte e duas xícaras",
            ["M03_Luana"] = "Ninguém levantou a mão",
            ["M04_Data"] = "A data de Celina",
            ["M04_Registro"] = "A manhã de Celina",
            ["M04_Maura"] = "Joaquim conheceu Maura",
            ["M04_Lagarto"] = "O lagarto de Maura",
            ["Garrafa"] = "O bilhete da garrafa",
            ["Garrafa_Vítor"] = "Vítor leu o bilhete",
            ["Garrafa_André"] = "André leu o bilhete",
            ["Garrafa_Rosa"] = "Rosa leu o bilhete",
            ["M04_Terra"] = "A terra clara da mina",
            ["M05_Voz"] = "A voz veio da escola",
            ["M05_Sara"] = "Como Luana arruma a sala",
            ["M06_Boca"] = "A segunda boca",
            ["M06_Joaquim"] = "O que Joaquim mostrou",
            ["M06_Acusacao"] = "O nome dos Seixas",
            ["M06_Correcao"] = "Corrigir no mesmo lugar",
            ["M06_Dalva"] = "Quem assinou e quem mandou",
            ["M06_Oferta"] = "Dalva iria no lugar",
            ["M06_Ivo"] = "Ivo quer ficar",
            ["M07_Terra"] = "De onde vem o barro",
            ["M07_Adiado"] = "O embarque adiado",
            ["M08_Rosa"] = "A gravação de Rosa",
            ["M08_Lista"] = "O risco errado",
            ["M09_Travessia"] = "Além da cabeça de pedra",
            ["CrabPlea"] = "Os caranguejos de Tomás",
            ["HatOrigin"] = "De onde veio o chapéu",
            ["E05"] = "O visto no aviso",
            ["VistoLuana"] = "A letra do pai de Luana",
            ["TiraAzul"] = "Ivo parou a obra",
            ["C06"] = "O lagarto e Artur",
            ["C06b2"] = "O lagarto e Luana",
            ["C08"] = "O mesmo píer",
            ["C09"] = "O galo e a contagem",
            ["C12"] = "Dalva no lugar de Ivo",
            ["C13"] = "A mala no cais",
            ["C14"] = "O casaco do bebê",
            ["C16"] = "A mesma mesa",
            ["C17"] = "A mesa no largo"
        };

        /// <summary>Um objeto examinado já tem nome próprio e fica com ele.</summary>
        public static string Of(string id, string source) =>
            ById.TryGetValue(id, out string title) ? title : id.StartsWith(Death) ? "A morte de " + source : id.StartsWith(Delivery) ? "A entrega do lagarto" : source;
    }
}
