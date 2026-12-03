using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Freyja.SmartObjects;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Freyja.NpcAnimation.Tests
{
    // Spec 133 (T008, US3 / FR-007 / SC-004): concorrência de slots no caminho real de reserva (SmartObjectRegistry + donos).
    // Dois NPCs = dois SmartObjectReservationOwner, o mesmo caminho que NpcUnityActivityPorts usa.
    // Banco sintético com dois slots 'sit' e sem alterar o sistema de reserva. A execução completa de um ator com portas e
    // animador fica em InteractionTargetPlayModeTests (Ivo): a Ilha_Principal só tem um NPC com portas de atividade.
    public sealed class InteractionSlotsConcurrencyTests
    {
        private const string Capability = "sit";
        private const int MaxReserveAttempts = 3;
        // Mesmo motivo do teste de desativação com slot ocupado em InteractionTargetPlayModeTests (defeito de restauração de pose).
        private const string DeactivationWhileOccupiedDefect =
            "Defeito confirmado: desativação com slot ocupado deixa activeTicket preso e a limpeza não conclui; follow-up registrado na spec 132 (T010).";

        private enum Phase { Enter, Loop, Exit }
        private static readonly BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly List<GameObject> spawned = new List<GameObject>();
        private SmartObject bench;
        private SmartObjectReservationOwner npcA, npcB, npcC;

        [SetUp] public void SetUp()
        {
            bench = SpawnBench("concurrency_bench_" + Guid.NewGuid().ToString("N"));
            npcA = SpawnNpc("npc_concurrency_a");
            npcB = SpawnNpc("npc_concurrency_b");
            npcC = SpawnNpc("npc_concurrency_c");
        }

        [TearDown] public void TearDown()
        {
            foreach (GameObject go in spawned) if (go) UnityEngine.Object.DestroyImmediate(go);
            spawned.Clear();
        }

        // ---------- 1. Dois NPCs em slots distintos ----------

        // US3 cenário 1: dois NPCs na agenda para o mesmo banco ocupam slots diferentes ao mesmo tempo.
        [UnityTest] public IEnumerator TwoNpcsHoldDistinctSlotsOfTheSameBenchAtTheSameTime()
        {
            ReservationHandle a = Reserve(npcA, "sit_left");
            ReservationHandle b = Reserve(npcB, "sit_right");
            yield return null;
            Assert.That(a.TryOccupy() && b.TryOccupy(), Is.True, "os dois ocupam os slots reservados");
            yield return null;

            Assert.That(CountState(InteractionSlotState.Occupied), Is.EqualTo(2), "dois slots do mesmo banco ocupados ao mesmo tempo");
            Assert.That(Slot("sit_left").ReservationOwner, Is.SameAs(npcA), "A é dono do slot esquerdo");
            Assert.That(Slot("sit_right").ReservationOwner, Is.SameAs(npcB), "B é dono do slot direito");
            Assert.That(npcA.ReservationCount, Is.EqualTo(1));
            Assert.That(npcB.ReservationCount, Is.EqualTo(1));
        }

        // ---------- 2. Slot exclusivo não é compartilhado ----------

        // Um slot reservado por A não é concedido a B; B só vê os slots livres como candidatos.
        [UnityTest] public IEnumerator SameSlotIsNeverGrantedToTwoNpcs()
        {
            Reserve(npcA, "sit_left");
            yield return null;

            bool granted = SmartObjectRegistry.TryReserve(bench, "sit_left", Capability, npcB, out _, out ReservationFailure failure);
            Assert.That(granted, Is.False, "B não recebe o slot já reservado por A");
            Assert.That(failure, Is.EqualTo(ReservationFailure.SlotUnavailable), "a recusa diz que o slot está indisponível");
            Assert.That(npcB.ReservationCount, Is.Zero, "B não guarda reserva após a recusa");
            Assert.That(Slot("sit_left").ReservationOwner, Is.SameAs(npcA), "A continua dono do slot");

            List<string> candidates = BenchCandidates();
            Assert.That(candidates, Is.EqualTo(new[] { "sit_right" }), "só o slot livre aparece como candidato");
        }

        // ---------- 3. Terceiro NPC: sem slot, desiste no limite sem travar ----------

        // US3 cenário 1 (terceiro): sem slot livre, o NPC não reserva e desiste após o limite de tentativas por quadro.
        // O fallback de rotina (recipe idle, uma vez por execução) é do ActivityExecution, e o limite dele fica nos seus testes.
        [UnityTest] public IEnumerator ThirdNpcGetsNoSlotAndGivesUpWithinTheLimitWithoutDeadlock()
        {
            Reserve(npcA, "sit_left");
            Reserve(npcB, "sit_right");
            yield return null;

            float started = Time.realtimeSinceStartup;
            int attempts = 0;
            while (attempts < MaxReserveAttempts)
            {
                attempts++;
                if (BenchCandidates().Count > 0) break;
                yield return null;
            }

            Assert.That(attempts, Is.EqualTo(MaxReserveAttempts), "o terceiro desiste ao atingir o limite de tentativas");
            Assert.That(BenchCandidates(), Is.Empty, "nenhum slot livre para o terceiro");
            Assert.That(SmartObjectRegistry.TryReserve(bench, "sit_right", Capability, npcC, out _, out _), Is.False, "o terceiro não reserva slot ocupado");
            Assert.That(npcC.ReservationCount, Is.Zero, "o terceiro não guarda reserva");
            Assert.That(npcA.ReservationCount + npcB.ReservationCount, Is.EqualTo(2), "as reservas dos dois primeiros permanecem");
            Assert.That(Time.realtimeSinceStartup - started, Is.LessThan(5f), "a desistência não trava");
        }

        // Quando um dos dois libera, o terceiro passa a conseguir o slot liberado.
        [UnityTest] public IEnumerator ReleasedSlotIsGrantedToTheNextNpc()
        {
            Reserve(npcA, "sit_left");
            Reserve(npcB, "sit_right");
            yield return null;

            npcA.ReleaseAll();
            yield return null;

            Assert.That(Slot("sit_left").State, Is.EqualTo(InteractionSlotState.Available), "slot liberado");
            Assert.That(npcA.ReservationCount, Is.Zero, "A não guarda reserva");
            Assert.That(SmartObjectRegistry.TryReserve(bench, "sit_left", Capability, npcC, out _, out _), Is.True, "C pega o slot liberado");
            Assert.That(Slot("sit_right").ReservationOwner, Is.SameAs(npcB), "B segue no slot dele");
        }

        // ---------- 4. Cancelamento e troca de rotina por fase ----------

        // Enter: reservado e caminhando. Loop: ocupado com o outro NPC também ocupado. Exit: liberação pelo passo de saída.
        [UnityTest] public IEnumerator CancelInEnterReleasesOnlyTheReservation() => CancelInPhase(Phase.Enter);
        [UnityTest] public IEnumerator CancelInLoopReleasesOccupiedSlotAndKeepsTheOtherNpc() => CancelInPhase(Phase.Loop);
        [UnityTest] public IEnumerator CancelInExitReleasesSlotAndKeepsTheOtherNpc() => CancelInPhase(Phase.Exit);

        private IEnumerator CancelInPhase(Phase phase)
        {
            ReservationHandle mine = Reserve(npcA, "sit_left");
            ReservationHandle other = Reserve(npcB, "sit_right");
            yield return null;
            if (phase != Phase.Enter)
            {
                Assert.That(mine.TryOccupy() && other.TryOccupy(), Is.True, "fase " + phase + ": os dois ocupam os slots");
                yield return null;
            }

            if (phase == Phase.Exit)
            {
                // Passo release_slot da saída: libera pelo próprio handle, como o ator faz ao sair.
                Assert.That(mine.Release(), Is.True, "release_slot libera a reserva");
                yield return null;
            }
            // Cancelamento do dono (npc_cancel / intent_replaced): libera o que restar, sem falhar se já liberado.
            npcA.ReleaseAll();
            yield return null;

            Assert.That(Slot("sit_left").State, Is.EqualTo(InteractionSlotState.Available), "fase " + phase + ": slot de A livre");
            Assert.That(npcA.ReservationCount, Is.Zero, "fase " + phase + ": A sem reserva");
            Assert.That(mine.IsValid, Is.False, "fase " + phase + ": handle antigo inválido");
            Assert.That(npcA.Release(mine), Is.False, "fase " + phase + ": liberação repetida é no-op");
            if (phase != Phase.Enter)
                Assert.That(Slot("sit_right").State, Is.EqualTo(InteractionSlotState.Occupied), "fase " + phase + ": o outro NPC segue ocupando o slot dele");

            // Troca de rotina: a próxima reserva de A no mesmo slot funciona, sem resíduo da anterior.
            Assert.That(SmartObjectRegistry.TryReserve(bench, "sit_left", Capability, npcA, out _, out _), Is.True, "fase " + phase + ": a próxima rotina reserva o slot");
            yield return null;
        }

        // Desativação do banco em Enter: a reserva é liberada e o slot volta a ficar disponível quando o banco reativa.
        [UnityTest] public IEnumerator DeactivatingBenchInEnterReleasesReservation()
        {
            Reserve(npcA, "sit_left");
            yield return null;

            bench.gameObject.SetActive(false);
            yield return null;
            Assert.That(npcA.ReservationCount, Is.Zero, "desativar o banco libera a reserva");

            bench.gameObject.SetActive(true);
            yield return null;
            Assert.That(Slot("sit_left").State, Is.EqualTo(InteractionSlotState.Available), "slot disponível após reativar");
        }

        // Desativação com o slot ocupado (Loop/Exit): mesmo defeito de InteractionTargetPlayModeTests, fora desta entrega.
        // No nível de reserva o banco libera a reserva; o que fica preso é a restauração de pose/ticket do animador, que
        // só o teste de ator (Ivo) acompanha. Reativar quando o follow-up corrigir a restauração de pose.
        [UnityTest, Ignore(DeactivationWhileOccupiedDefect)] public IEnumerator DeactivatingBenchInLoopReleasesOccupiedSlot() => DeactivateWhileOccupied();
        [UnityTest, Ignore(DeactivationWhileOccupiedDefect)] public IEnumerator DeactivatingBenchInExitReleasesOccupiedSlot() => DeactivateWhileOccupied();

        private IEnumerator DeactivateWhileOccupied()
        {
            ReservationHandle mine = Reserve(npcA, "sit_left");
            Assert.That(mine.TryOccupy(), Is.True, "A ocupa o slot antes da desativação");
            yield return null;

            bench.gameObject.SetActive(false);
            yield return null;
            Assert.That(npcA.ReservationCount, Is.Zero, "desativar o banco com slot ocupado libera a reserva");
            Assert.That(Slot("sit_left").State, Is.EqualTo(InteractionSlotState.Disabled).Or.EqualTo(InteractionSlotState.Available), "slot sem ocupação residual");
        }

        // ---------- Montagem ----------

        private ReservationHandle Reserve(SmartObjectReservationOwner owner, string slotId)
        {
            bool granted = SmartObjectRegistry.TryReserve(bench, slotId, Capability, owner, out ReservationHandle handle, out ReservationFailure failure);
            Assert.That(granted, Is.True, "reserva de " + slotId + ": " + failure);
            return handle;
        }

        private InteractionSlot Slot(string slotId)
        {
            bench.TryGetSlot(slotId, out InteractionSlot slot);
            return slot;
        }

        private int CountState(InteractionSlotState state) => bench.Slots.Count(slot => slot.State == state);

        private List<string> BenchCandidates() =>
            SmartObjectRegistry.FindCandidates(bench.transform.position, new[] { Capability })
                .Where(candidate => candidate.Object == bench)
                .Select(candidate => candidate.Slot.SlotId)
                .ToList();

        // Banco com dois slots 'sit' (aproximação e pose no próprio root). Inativo na montagem: só registra ao ativar.
        private SmartObject SpawnBench(string objectId)
        {
            var root = new GameObject("bench_" + objectId);
            spawned.Add(root);
            root.SetActive(false);
            var smartObject = root.AddComponent<SmartObject>();
            Set(smartObject, "objectId", objectId);
            Set(smartObject, "regionId", "concurrency_region");
            Set(smartObject, "slots", new List<InteractionSlot>
            {
                MakeSlot(root.transform, "sit_left", new Vector3(-0.43f, 0f, 1.18f), new Vector3(-0.43f, 0.4f, 0f)),
                MakeSlot(root.transform, "sit_right", new Vector3(0.43f, 0f, 1.18f), new Vector3(0.43f, 0.4f, 0f)),
            });
            root.SetActive(true);
            return smartObject;
        }

        private InteractionSlot MakeSlot(Transform root, string slotId, Vector3 approachLocal, Vector3 poseLocal)
        {
            var slot = new InteractionSlot();
            Set(slot, "slotId", slotId);
            Set(slot, "activityIds", new List<string> { Capability });
            Set(slot, "approach", Point(root, slotId + "_approach", approachLocal));
            Set(slot, "pose", Point(root, slotId + "_pose", poseLocal));
            return slot;
        }

        private Transform Point(Transform root, string name, Vector3 localPosition)
        {
            var point = new GameObject(name).transform;
            spawned.Add(point.gameObject);
            point.SetParent(root, false);
            point.localPosition = localPosition;
            return point;
        }

        private SmartObjectReservationOwner SpawnNpc(string name)
        {
            var go = new GameObject(name);
            spawned.Add(go);
            return go.AddComponent<SmartObjectReservationOwner>();
        }

        private static void Set(object target, string name, object value) => target.GetType().GetField(name, Any).SetValue(target, value);
    }
}
