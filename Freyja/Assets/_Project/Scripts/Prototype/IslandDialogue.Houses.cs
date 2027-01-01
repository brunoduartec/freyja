using System.Linq;
using Freyja.Prototype.Missions;
using UnityEngine;

namespace Freyja.Prototype
{
    // Casas particulares: Nilo só entra onde já conhece alguém. Nas outras, bate à porta.
    public sealed partial class IslandDialogue
    {
        private HouseDoors houses;
        // Conversa pela porta fechada: não vale o alcance, que a parede negaria.
        private Resident knocked;

        /// <summary>A casa fechada em cuja porta Nilo está, ou nulo.</summary>
        private string DoorAtHand => houses != null ? houses.AtHand : null;

        /// <summary>Casa em que Nilo ainda não pode entrar.</summary>
        internal bool HouseClosed(string house) => AtNight && NightPlan.Locks(house) || !HouseAccess.IsOpen(house,
            name => faces.All.Any(face => face.Name == name), IsDeadResident) &&
            // Casa que confia abre a porta mesmo sem conversa antes.
            !(HouseAccess.IsPrivate(house) && Missions?.Get<CompanionTasks>()?.TrustOf(house) == HouseTrust.Confia);

        private bool IsDeadResident(string name) =>
            cinematics != null && cinematics.Campaign != null && cinematics.Campaign.IsDead(name);

        private void SetUpHouses()
        {
            if (player == null || !player.TryGetComponent(out CaisPlayerController nilo)) return;
            houses = gameObject.AddComponent<HouseDoors>();
            houses.Init(nilo, cinematics, residents.Select(resident => resident.Anchor).ToArray(),
                residents.Select(resident => resident.Name == "Lara" || resident.Name == "Breno").ToArray(),
                house => !HouseClosed(house), notice => ShowExplorationNotice(AtNight ? NightPlan.Locked : notice));
            nilo.Gate = HoldAtFacade;
        }

        // Garantia além da porta: nem pelo vão aberto para o dono, nem onde a folha faltar.
        private Vector3 HoldAtFacade(Vector3 from, Vector3 to)
        {
            BuildingReveal house = BuildingReveal.At(to);
            if (house == null) return to;
            string origin = BuildingReveal.At(from)?.DisplayName;
            if (!HouseAccess.Bars(origin, house.DisplayName, name => !HouseClosed(name))) return to;
            houses.Refuse();
            return HouseAccess.Slide(from, to, house.transform.rotation, spot =>
                HouseAccess.Bars(origin, BuildingReveal.At(spot)?.DisplayName, name => !HouseClosed(name)));
        }

        private bool Knock()
        {
            string house = DoorAtHand;
            if (AtNight && NightPlan.Locks(house))
            {
                cinematics.Nights.Knock(house);
                return true;
            }
            Resident nurse = NurseOnVisit;
            Resident host = nurse != null && CanAnswer(nurse, house) ? nurse
                : System.Array.Find(residents, resident => HouseAccess.Residents[house].Contains(resident.Name) && CanAnswer(resident, house));
            if (host == null)
            {
                string where = nurse != null && house == "Casa dos Costa" ? NurseLocation(nurse) : null;
                ShowExplorationNotice(where == null ? "Ninguém atende."
                    : where == house ? "Inês atende em domicílio."
                    : $"Procurar Inês · {where}");
                return true;
            }
            PauseRoutinesAt(host.Anchor);
            speaker = knocked = host;
            StartConversationLines();
            session.SetModalOpen(true);
            return true;
        }

        private bool CanAnswer(Resident resident, string house)
        {
            if (resident.Anchor == null || !resident.Anchor.gameObject.activeInHierarchy || IsDeadResident(resident.Name) ||
                WaitingForCrabs(resident) ||
                cinematics != null && cinematics.Busy(resident.Name)) return false;
            BuildingReveal inside = BuildingReveal.At(resident.Anchor.position);
            return inside != null && HouseAccess.SameHouse(inside.DisplayName, house);
        }
    }
}
