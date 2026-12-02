using System;
using System.Collections.Generic;

namespace Freyja.Studio.Actions
{
    // Ciclo v4 em tempo de execução (spec 114). Mesma regra de Tools/FreyjaStudioProof/action-lifecycle-state.js:
    // entrada, iterações e saída; pedido de término fecha a iteração corrente se couber no prazo, senão corta;
    // um pedido na entrada leva direto à saída; um pedido já na saída é ignorado.
    // Os eventos são entregues de forma incremental: cada evento tem seu próximo ponto pendente, então um salto
    // de quadro que cruza várias iterações entrega todos, em ordem de tempo, sem duplicar.
    public sealed class StudioActionLifecycle
    {
        public const int Enter = 0, Execute = 1, Exit = 2;
        private const double Eps = 1e-9;

        public struct Cursor
        {
            public int Phase;
            public int Iteration;
            public int SegmentIndex;
            public float LocalTime;
            public bool Finished;
        }

        public struct Delivery
        {
            // Índice em StudioAction.Events; -1 para o desanexo sintético do corte.
            public int EventIndex;
            public bool Attach;
            public double At;
            // spec 119: instância de prop do evento (ou do desanexo sintético).
            public string Instance;
        }

        public struct EventSpec
        {
            public int SegmentIndex;
            public bool Attach;
            // spec 119 (v7): transfer não muda o anexo da instância; só o encaixe, tratado no runtime.
            public bool Transfer;
            public double LocalSeconds;
            public string Instance;
        }

        private readonly double enterSeconds, iterationSeconds, exitSeconds;
        private readonly int[] phases;
        private readonly double[] durations, offsets;
        private readonly int[] enterSegments, executeSegments, exitSegments;
        private readonly EventSpec[] events;
        private readonly int[] nextIteration;
        private readonly bool[] done;
        private readonly bool untilStop;
        private readonly double maxWaitSeconds;
        private double exitStart;
        private bool cut, cutDone;
        // spec 119: estado de anexo e de "último anexo na execução" por instância de prop.
        private readonly Dictionary<string,bool> attachedBy = new Dictionary<string,bool>(StringComparer.Ordinal);
        private readonly Dictionary<string,bool> lastExecuteBy = new Dictionary<string,bool>(StringComparer.Ordinal);

        public double ExitStartSeconds => exitStart;
        public bool CutByDeadline => cut;
        public bool Attached
        {
            get { foreach (var value in attachedBy.Values) if (value) return true; return false; }
        }

        // naturalIterations: contagem da repetição (count), ou -1 para until_stop (sem fim natural).
        public StudioActionLifecycle(double[] durations, int[] phases, EventSpec[] events, bool untilStop, int naturalIterations, double maxWaitSeconds)
        {
            if (durations == null || phases == null || durations.Length != phases.Length || durations.Length < 1)
                throw new ArgumentException("Sequência de ciclo inválida.");
            this.durations = (double[])durations.Clone();
            this.phases = (int[])phases.Clone();
            offsets = new double[durations.Length];
            var enter = new List<int>(); var execute = new List<int>(); var exit = new List<int>();
            var last = Enter;
            for (var i = 0; i < durations.Length; i++)
            {
                if (!(durations[i] > 0) || double.IsNaN(durations[i]) || double.IsInfinity(durations[i]))
                    throw new ArgumentException("Duração de segmento inválida.");
                if (phases[i] < last || phases[i] > Exit) throw new ArgumentException("Fases fora de ordem.");
                last = phases[i];
                var list = phases[i] == Enter ? enter : phases[i] == Execute ? execute : exit;
                offsets[i] = list.Count == 0 ? 0 : OffsetAfter(list, durations);
                list.Add(i);
            }
            if (execute.Count == 0) throw new ArgumentException("A execução precisa de ao menos um segmento.");
            enterSeconds = Sum(enter, durations);
            iterationSeconds = Sum(execute, durations);
            exitSeconds = Sum(exit, durations);
            if (!(iterationSeconds > 0)) throw new ArgumentException("A iteração precisa ter duração positiva.");
            enterSegments = enter.ToArray(); executeSegments = execute.ToArray(); exitSegments = exit.ToArray();

            this.events = events ?? Array.Empty<EventSpec>();
            foreach (var ev in this.events)
            {
                if (ev.SegmentIndex < 0 || ev.SegmentIndex >= durations.Length || !(ev.LocalSeconds >= 0) ||
                    ev.LocalSeconds > durations[ev.SegmentIndex] + Eps)
                    throw new ArgumentException("Evento fora da sequência.");
            }
            nextIteration = new int[this.events.Length];
            done = new bool[this.events.Length];
            this.untilStop = untilStop;
            this.maxWaitSeconds = maxWaitSeconds;
            exitStart = untilStop || naturalIterations < 0 ? double.PositiveInfinity : enterSeconds + naturalIterations * iterationSeconds;
        }

        private static double OffsetAfter(List<int> list, double[] durations)
        {
            double total = 0;
            foreach (var index in list) total += durations[index];
            return total;
        }

        private static double Sum(List<int> list, double[] durations)
        {
            double total = 0;
            foreach (var index in list) total += durations[index];
            return total;
        }

        // Primeiro pedido de término vale; repetidos e pedidos fora de until_stop são no-op.
        public bool RequestStop(double now)
        {
            if (!untilStop || !double.IsFinite(now) || now < 0 || exitStart != double.PositiveInfinity) return false;
            double candidate;
            if (now < enterSeconds) candidate = enterSeconds;
            else
            {
                var k = Math.Floor((now - enterSeconds) / iterationSeconds + Eps);
                var iterationEnd = enterSeconds + (k + 1) * iterationSeconds;
                if (iterationEnd - now <= maxWaitSeconds + Eps) candidate = iterationEnd;
                else { candidate = now; cut = true; }
            }
            exitStart = candidate;
            return true;
        }

        public Cursor Resolve(double time)
        {
            var cursor = new Cursor();
            if (time + Eps >= exitStart)
            {
                cursor.Phase = Exit;
                var u = Math.Max(0, time - exitStart);
                cursor.Finished = u + Eps >= exitSeconds;
                if (exitSegments.Length == 0) cursor.SegmentIndex = -1;
                else if (cursor.Finished)
                {
                    var last = exitSegments[exitSegments.Length - 1];
                    cursor.SegmentIndex = last; cursor.LocalTime = (float)durations[last];
                }
                else Locate(exitSegments, u, ref cursor);
                return cursor;
            }
            if (time + Eps < enterSeconds)
            {
                cursor.Phase = Enter;
                Locate(enterSegments, time, ref cursor);
                return cursor;
            }
            cursor.Phase = Execute;
            var rel = time - enterSeconds;
            var k = (int)Math.Floor(rel / iterationSeconds + Eps);
            cursor.Iteration = Math.Max(0, k);
            Locate(executeSegments, Math.Max(0, rel - cursor.Iteration * iterationSeconds), ref cursor);
            return cursor;
        }

        private void Locate(int[] list, double u, ref Cursor cursor)
        {
            double start = 0;
            foreach (var index in list)
            {
                var end = start + durations[index];
                if (u + Eps < end)
                {
                    cursor.SegmentIndex = index; cursor.LocalTime = (float)Math.Max(0, u - start);
                    return;
                }
                start = end;
            }
            var lastIndex = list[list.Length - 1];
            cursor.SegmentIndex = lastIndex; cursor.LocalTime = (float)durations[lastIndex];
        }

        // Próximo evento devido até `now` (inclusive). Retorna false quando não há mais nada devido.
        public bool NextDelivery(double now, out Delivery delivery)
        {
            delivery = default(Delivery);
            while (true)
            {
                var bestAt = double.PositiveInfinity; var bestRank = 0; var bestType = 0; var bestIndex = -2; var bestEvent = -1; var bestSynthetic = false;
                for (var e = 0; e < events.Length; e++)
                {
                    var ev = events[e];
                    var offset = offsets[ev.SegmentIndex];
                    var phase = phases[ev.SegmentIndex];
                    double at; int rank = phase;
                    if (phase == Enter)
                    {
                        if (done[e]) continue;
                        at = offset + ev.LocalSeconds;
                    }
                    else if (phase == Exit)
                    {
                        if (done[e] || !double.IsFinite(exitStart)) continue;
                        at = exitStart + offset + ev.LocalSeconds;
                    }
                    else
                    {
                        var iterationStart = enterSeconds + nextIteration[e] * iterationSeconds;
                        if (iterationStart >= exitStart - Eps) continue;
                        at = iterationStart + offset + ev.LocalSeconds;
                        if (at > exitStart + Eps) continue;
                    }
                    if (at > now + Eps) continue;
                    // Mesmo instante: fase, depois detach < transfer < attach (spec 119), depois ordem do evento. Sem isso, o attach da
                    // próxima iteração chegava antes do detach da anterior (mesma instância, mesmo instante) e falhava com prop_already_attached.
                    var typeRank = ev.Transfer ? 1 : ev.Attach ? 2 : 0;
                    if (at < bestAt - Eps || Math.Abs(at - bestAt) <= Eps && (rank < bestRank || rank == bestRank && (typeRank < bestType || typeRank == bestType && e < bestIndex)))
                    {
                        bestAt = at; bestRank = rank; bestType = typeRank; bestIndex = e; bestEvent = e; bestSynthetic = false;
                    }
                }
                // Desanexo sintético do corte (um por instância anexada na execução): entra antes dos eventos de saída no mesmo instante.
                if (cut && !cutDone && double.IsFinite(exitStart) && exitStart <= now + Eps)
                {
                    if (bestEvent < 0 || exitStart < bestAt - Eps || Math.Abs(exitStart - bestAt) <= Eps && bestRank >= Exit)
                    {
                        bestAt = exitStart; bestRank = Execute; bestEvent = -1; bestSynthetic = true;
                    }
                }
                if (bestEvent < 0 && !bestSynthetic) return false;

                if (bestSynthetic)
                {
                    var instance = FirstCutInstance();
                    if (instance == null) { cutDone = true; continue; }
                    attachedBy[instance] = false;
                    delivery = new Delivery { EventIndex = -1, Attach = false, At = bestAt, Instance = instance };
                    return true;
                }

                var chosen = events[bestEvent];
                var rankOf = phases[chosen.SegmentIndex];
                if (rankOf == Execute) nextIteration[bestEvent]++; else done[bestEvent] = true;
                var key = chosen.Instance ?? string.Empty;
                if (chosen.Transfer) { }
                else if (chosen.Attach) { attachedBy[key] = true; lastExecuteBy[key] = rankOf == Execute; }
                else { attachedBy[key] = false; }
                delivery = new Delivery { EventIndex = bestEvent, Attach = chosen.Attach, At = bestAt, Instance = key };
                return true;
            }
        }

        // Primeira instância (ordem ordinal) anexada por um attach da execução e ainda sem desanexo sintético.
        private string FirstCutInstance()
        {
            var keys = new List<string>(attachedBy.Keys);
            keys.Sort(StringComparer.Ordinal);
            foreach (var key in keys)
                if (attachedBy[key] && lastExecuteBy.TryGetValue(key, out bool execute) && execute) return key;
            return null;
        }
    }
}
