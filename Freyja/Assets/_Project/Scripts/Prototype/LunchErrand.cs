using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// A marmita que Luana manda para Ivo (spec 245, etapa 1). Opcional: quem não leva vê Luana levar, na E01.
    /// Criado pelo <see cref="CinematicDirector"/>, vive na cena: reiniciar zera tudo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LunchErrand : MonoBehaviour
    {
        /// <summary>Luana chama Ivo para comer e a marmita fica fria nas pedras.</summary>
        public const string Scene = "E01_TiraAzul";
        internal const string Lead = "marmita";
        private const string Item = "ivo-lunch";
        private const string Messenger = "Luana Batista";
        private const float LastOffer = 15f;
        // Horas do jogo entre a entrega e Luana aparecer: antes disso a comida não esfriou.
        private const float CoolingHours = 1f;

        private enum State { Waiting, Carrying, Delivered, Over }

        private CinematicDirector scenes;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private State state;
        private float deliveredAt;
        private ReadableClue onStones;

        internal bool Carrying => state == State.Carrying;
        internal bool Delivered => state == State.Delivered;
        /// <summary>A pergunta a Luana continua na lista depois de feita.</summary>
        internal bool Offered => state != State.Waiting || clock != null && CanOffer(FirstDay, scenes.HasPlayed(Scene), clock.Hour);
        /// <summary>A E01 espera o jogador entregar, para não tomar a marmita dele na porta.</summary>
        internal bool HoldsScene => Holds(Carrying, Delivered, clock != null ? clock.Hour : 0f, deliveredAt);
        private bool FirstDay => scenes.HasPlayed(Campaign.Today(1));

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight time)
        {
            scenes = director;
            panels = owner;
            clock = time;
        }

        public static bool CanOffer(bool firstDay, bool luanaCalled, float hour) =>
            firstDay && !luanaCalled && hour >= CoastalDayNight.DayStart && hour < LastOffer;

        public static bool Holds(bool carrying, bool delivered, float hour, float deliveredAt) =>
            carrying || delivered && hour >= deliveredAt && hour < deliveredAt + CoolingHours;

        /// <summary>Luana entrega a marmita. Devolve o aviso para a conversa.</summary>
        internal string Take(string place)
        {
            if (state != State.Waiting || !panels.Dialogue.Inventory.Give(Item, "Marmita", "Luana Batista · " + place)) return null;
            state = State.Carrying;
            panels.Dialogue.AddLead(Lead, "Leve o almoço a Ivo. Ele fica na escadaria até as 17h.");
            return "Guardado: Marmita";
        }

        /// <summary>Ivo recebe e põe de lado, onde a E01 a encontra.</summary>
        internal string HandOver()
        {
            if (!Carrying || !panels.Dialogue.Inventory.Remove(Item)) return null;
            state = State.Delivered;
            deliveredAt = clock.Hour;
            panels.Dialogue.CloseLead(Lead);
            LeaveOnStones();
            return null;
        }

        private void LeaveOnStones()
        {
            var script = Resources.Load<CinematicScript>("Cinematics/" + Scene);
            if (script == null || script.Left.Prefab == null) return;
            onStones = Instantiate(script.Left.Prefab, CinematicTake.Ground(script.Anchor + script.Left.Position),
                Quaternion.Euler(0f, script.Left.Yaw, 0f));
            onStones.name = "Marmita entregue";
            // Ainda é só o almoço dele: vira pista quando esfria.
            onStones.enabled = false;
        }

        internal void Capture(SavedPage page)
        {
            page.Write("estado", (int)state);
            page.Write("hora", deliveredAt);
        }

        /// <summary>Antes das cenas: a marmita fria que a E01 deixou muda conforme quem a levou.</summary>
        internal void Restore(SavedPage page, bool called)
        {
            state = (State)page.Count("estado");
            deliveredAt = page.Number("hora");
            if (Delivered && !called) LeaveOnStones();
        }

        /// <summary>Com a marmita já nas pedras, Luana chega de mãos vazias.</summary>
        internal void Prepare(CinematicTake take)
        {
            if (Delivered) take.HideProp(Messenger);
        }

        /// <summary>A E01 deixou a marmita fria: ela toma o lugar da que Nilo entregou.</summary>
        internal void Cool(ReadableClue cold)
        {
            if (!Delivered) return;
            if (onStones != null) Destroy(onStones.gameObject);
            cold.NextStep = "Ivo não tocou no almoço que você levou. Pergunte a Luana, no salão.";
        }

        private void Update()
        {
            if (!Carrying || scenes.IsPlaying || !scenes.HasPlayed(Scene) && FirstDay) return;
            state = State.Over;
            panels.Dialogue.Inventory.Remove(Item);
            panels.Dialogue.CloseLead(Lead);
            // Diz para onde foi o item: não pode ficar sob o aviso do caderno.
            panels.Dialogue.Tell("Luana levou o almoço ela mesma.");
        }
    }
}
