using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Freyja.Audio;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// M05 · A voz de Ivo: o largo devolve o som de todo lado. De três pontos, Nilo separa a primeira onda do eco e
    /// marca de onde ela vem; as três linhas se cruzam na sala de aula, onde está a etiqueta de Luana.
    /// </summary>
    internal sealed class VoiceMission : CampaignMission
    {
        internal const string Label = "Etiqueta";
        private const string Lead = "M05", Scene = "M05_VozDeIvo", Heard = "M05_Voz", Found = "M05_Etiqueta", Habit = "M05_Sara";
        private const float CallSeconds = 1.9f, Tolerance = 32f, Ring = 1.7f;

        private static readonly Vector3 Plaza = new Vector3(399.5f, 7f, -4f), Source = new Vector3(412.6f, 7f, -3.2f),
            Door = new Vector3(408.6f, 9.9f, -3.2f);
        internal static readonly Vector3 Desk = new Vector3(415.4f, 7.98f, -1.55f);
        private static readonly Vector3[] Points = { new Vector3(401f, 7f, 2.6f), new Vector3(394f, 7f, -7.4f), new Vector3(400.5f, 7f, -10f) };
        // De que lados o eco volta em cada ponto, em graus a partir da voz.
        private static readonly float[][] Echoes = { new[] { 75f, 160f }, new[] { -80f, -150f }, new[] { -95f, 120f } };

        private readonly GameObject[] rings = new GameObject[3], lines = new GameObject[3];
        private readonly List<(Transform Wave, Vector3 From, Vector3 To, float Start, float Size)> waves =
            new List<(Transform, Vector3, Vector3, float, float)>();
        private GameObject arrow, cross, label;
        private int listening = -1, marked;
        private float called, nextCall;
        private bool open, solved;

        private bool Today => Campaign.Day == 2 && Clock.Hour >= 8f && Clock.Hour < 17.5f;
        internal bool Solved => solved;
        internal bool Listening => listening >= 0;
        // Da primeira chamada até a etiqueta, a dupla deixa o largo e a porta da escola.
        internal override QuietZone? Quiet => !open && !solved || !Today || Picked || !Near(Plaza, 20f) ? (QuietZone?)null
            : new QuietZone(Plaza, 14f, Listening);
        // Devolvida à mesa (spec 256), ela continua contando como achada.
        private bool Picked => Dialogue.Has(Label) || Dialogue.HasEntry(Found);

        // Sem a escuta, a cena ainda acontece mais tarde.
        internal override bool Holds(string scene) => scene == Scene && !solved && !Picked && Clock.Hour < 15f;

        internal override MissionMeter? Meter => listening >= 0
            ? new MissionMeter(null, Time.time < called + CallSeconds ? "“Nilo! Me dá uma mão!”" : "Vire-se para a primeira onda e marque")
            : open && !solved && Near(Plaza, 15f) ? new MissionMeter(null, $"Direções da voz: {marked} de 3") : (MissionMeter?)null;

        protected override void Prepare()
        {
            for (int i = 0; i < Points.Length; i++)
            {
                int index = i;
                rings[i] = Put("Anel", Ground(Points[i]) + Vector3.up * .02f);
                Glow(rings[i]);
                rings[i].SetActive(false);
                Spot(Points[i], Ring, () => rings[index].activeSelf && listening != index ? "Escutar daqui" : null, () => Listen(index), reaching: true);
            }
            Spot(() => Player.position, .5f, () => listening >= 0 && Time.time > called + CallSeconds ? "Marcar este lado" : null, Mark, reaching: true);
            arrow = Put("Seta", Plaza, 0f, null, 1.1f);
            cross = Put("Marcador", Door, 0f, null, 2.2f);
            Glow(arrow);
            Glow(cross);
            arrow.SetActive(false);
            cross.SetActive(false);
            label = Item(Label, "Etiqueta riscada", "Pegar a etiqueta", Desk, -20f, "Etiqueta de mesa. O nome de Luana está riscado.", "Pano",
                after: Pick, range: 1.9f);
            label.SetActive(false);
            Talk("Sara Faria", "Achei esta etiqueta riscada. A Luana costuma fazer isso?",
                "Vamos por partes. Ela deixa cada mesa com o nome virado pra porta, pra ninguém se sentir visita. Se borra uma letra, refaz a etiqueta. Riscar o próprio nome? Nunca. Nem o Tomás faz isso, e ele risca até parede.",
                Habit, () => Picked);
            Talk("Sara Faria", "Os policiais entraram na sala da Luana?",
                "Ficaram na porta. Perguntaram às crianças por três jovens. O mais alto leu os nomes das mesas em voz alta. Quando chegou no da Luana, já estava riscado.",
                "M05_Porta", () => Campaign.Police.Present && Picked);
        }

        private void Pick()
        {
            Dialogue.Note(Found, false, "Etiqueta de mesa", "Sala de aula", "A etiqueta de Luana estava na mesa dela, com o nome riscado. A letra é a mesma das outras.");
            Close();
            Dialogue.SetLead(Lead, "Perguntar a Sara, no salão, como Luana costuma arrumar a sala.");
        }

        private void Update()
        {
            if (Campaign.Day >= 2 && !label.activeSelf && !Dialogue.HasEntry(Found)) label.SetActive(true);
            if (Dialogue.HasLead(Lead) && (Dialogue.HasEntry(Habit) || Campaign.Day > 2)) Dialogue.SetLead(Lead, null);
            if (open && !solved && (!Today || Picked)) Close();
            Animate();
            if (Board.Paused || Scenes.Staged || solved || !Today || Picked) return;
            if (!open)
            {
                if (Near(Plaza, 13f)) Begin();
                return;
            }
            if (listening >= 0)
            {
                if (!Near(Points[listening], Ring + .3f)) StopListening();
                return;
            }
            // De vez em quando ela chama de novo, sem dizer de onde.
            if (Time.time < nextCall || !Near(Plaza, 15f)) return;
            nextCall = Time.time + 16f;
            MissionBoard.Sound("Voz_Longe", .35f);
        }

        private void Begin()
        {
            open = true;
            nextCall = Time.time + 16f;
            foreach (GameObject ring in rings) ring.SetActive(true);
            MissionBoard.Sound("Voz_Longe", .6f);
            Dialogue.Tell(Scenes.PatrolWithin(Plaza, 16f) ? "É a voz de Ivo. Os policiais nem viraram a cabeça." : "Lara: “Isso é o Ivo, mas tem eco. Fica parado num dos anéis e escuta de que lado vem primeiro.”");
            Dialogue.SetLead(Lead, "Escutar a voz de três pontos do largo e marcar de que lado ela vem.");
        }

        private void Close()
        {
            open = false;
            StopListening();
            foreach (GameObject ring in rings) ring.SetActive(false);
            foreach (GameObject line in lines) if (line != null) line.SetActive(false);
        }

        private Vector3? NextPoint => Enumerable.Range(0, Points.Length).Where(i => rings[i].activeSelf).OrderBy(i => (Points[i] - Player.position).sqrMagnitude)
            .Select(i => (Vector3?)(Points[i] + Vector3.up * .3f)).FirstOrDefault();

        internal override CompanionHints.Hint HintFor(string lead) => lead != Lead ? null : Picked
            ? CompanionHints.Make("M05-sara", CompanionHints.Says("Lara", "A Sara dá aula com ela. Ninguém conhece melhor aquela sala. Levanta a mão antes."))
            : solved ? CompanionHints.Make("M05-sala", CompanionHints.Says("Breno", "As linhas se cruzam na escola. Vamos olhar lá dentro. Você primeiro, Nilão."))
            : CompanionHints.Make("M05-voz", CompanionHints.Says("Lara", "Fica parado num daqueles pontos e escuta. O eco chega depois e mais fraco."),
                CompanionHints.Says("Breno", "A primeira onda é a verdadeira. O resto é parede se metendo.")).Toward(() => NextPoint);

        // A escuta

        private Vector3 TrueWay(int point)
        {
            Vector3 way = Source - Points[point];
            way.y = 0f;
            return way.normalized;
        }

        private void Listen(int point)
        {
            if (Scenes.PatrolWithin(Points[point], 11f))
            {
                Dialogue.Tell("Os passos dos policiais cobrem a voz. Espero eles se afastarem.");
                return;
            }
            listening = point;
            Call();
        }

        private void Call()
        {
            called = Time.time;
            foreach (var old in waves) Destroy(old.Wave.gameObject);
            waves.Clear();
            Vector3 way = TrueWay(listening);
            Send(way, 0f, 1f);
            for (int i = 0; i < 2; i++) Send(Quaternion.Euler(0f, Echoes[listening][i], 0f) * way, .55f + .35f * i, .5f - .1f * i);
        }

        // O som tem lado no alto-falante e o mesmo lado na tela: três arcos que chegam de lá.
        private void Send(Vector3 way, float delay, float strength)
        {
            float pan = Vector3.Dot(way, new Vector3(.7071f, 0f, -.7071f));
            FreyjaAudio.Play("Voz_Longe", AudioBus.Effects, .9f * strength, 0f, pan, delay);
            Vector3 here = Ground(Points[listening]) + Vector3.up * .1f;
            for (int i = 0; i < 3; i++)
            {
                GameObject wave = Put("Onda", here + way * 5.5f, Mathf.Atan2(-way.x, -way.z) * Mathf.Rad2Deg, null, .01f);
                Glow(wave);
                waves.Add((wave.transform, here + way * 5.5f, here + way * 1f, Time.time + delay + .16f * i, (.55f + .75f * strength) * (1f - .12f * i)));
            }
        }

        private void Animate()
        {
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                (Transform wave, Vector3 from, Vector3 to, float start, float size) = waves[i];
                float t = (Time.time - start) / .95f;
                wave.localScale = Vector3.one * (t is > 0f and < 1f ? size * Mathf.Min(1f, 5f * t, 5f * (1f - t)) : .001f);
                wave.position = Vector3.Lerp(from, to, t);
                if (t < 1f) continue;
                Destroy(wave.gameObject);
                waves.RemoveAt(i);
            }
            bool aiming = listening >= 0 && Time.time > called + CallSeconds;
            if (arrow.activeSelf != aiming) arrow.SetActive(aiming);
            if (aiming) arrow.transform.SetPositionAndRotation(Player.position + Player.forward * (1.15f + .08f * Mathf.Sin(Time.time * 6f)) + Vector3.up * .1f,
                Quaternion.Euler(0f, Player.eulerAngles.y, 0f));
            if (cross.activeSelf)
            {
                cross.transform.SetPositionAndRotation(Door + Vector3.up * (.15f * Mathf.Sin(Time.time * 3f)), Quaternion.Euler(0f, Time.time * 90f, 0f));
                if (Picked || Campaign.Day > 2) cross.SetActive(false);
            }
        }

        private void StopListening()
        {
            listening = -1;
            arrow.SetActive(false);
        }

        private void Mark()
        {
            int point = listening;
            Vector3 facing = Player.forward;
            facing.y = 0f;
            Vector3 way = TrueWay(point);
            if (Vector3.Angle(facing, way) > Tolerance)
            {
                MissionBoard.Sound("Negar", .5f);
                Dialogue.Tell("Dali só volta o eco. A voz chega antes.");
                Call();
                return;
            }
            rings[point].SetActive(false);
            StopListening();
            marked++;
            MissionBoard.Sound("Etapa");
            MissionBurst.Sparks(Player.position + way + Vector3.up * .4f, 10);
            StartCoroutine(Draw(point));
            if (marked < 3)
            {
                Dialogue.Tell(marked == 1 ? "Uma direção marcada. Faltam duas." : "Duas direções. Falta uma.");
                return;
            }
            solved = true;
            Dialogue.Note(Heard, false, "Escuta no largo", "Largo", "De três pontos do largo, a voz de Ivo vinha da sala de aula. Ivo estava na escadaria, do outro lado.");
            Dialogue.SetLead(Lead, "As três direções se cruzam na sala de aula. Entrar e ver quem chamou.");
            Board.Win("A voz vem da escola", "Ivo está na escadaria, longe dali", Player.position);
            cross.SetActive(true);
        }

        // A linha corre do ponto até a escola e fica no chão até alguém entrar lá.
        private IEnumerator Draw(int point)
        {
            Transform line = Lay(point, out Vector3 from, out Vector3 to);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 1.4f)
            {
                Stretch(line, from, to, t);
                yield return null;
            }
            Stretch(line, from, to, 1f);
        }

        private Transform Lay(int point, out Vector3 from, out Vector3 to)
        {
            from = Ground(Points[point]) + Vector3.up * .06f;
            to = new Vector3(Source.x, from.y, Source.z);
            GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(line.GetComponent<Collider>());
            line.name = "Direção da voz";
            line.GetComponent<Renderer>().sharedMaterial = MissionBurst.Bright;
            line.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lines[point] = line;
            line.transform.rotation = Quaternion.LookRotation(to - from);
            return line.transform;
        }

        internal override void Capture(SavedPage page)
        {
            page.Write("aberta", open);
            page.Write("resolveu", solved);
            for (int i = 0; i < Points.Length; i++) page.Write("lado" + i, lines[i] != null);
        }

        internal override void Restore(SavedPage page)
        {
            open = page.Is("aberta");
            solved = page.Is("resolveu");
            nextCall = Time.time + 16f;
            for (int i = 0; i < Points.Length; i++)
            {
                bool done = page.Is("lado" + i);
                if (done) marked++;
                rings[i].SetActive(open && !done);
                if (open && done) Stretch(Lay(i, out Vector3 from, out Vector3 to), from, to, 1f);
            }
            cross.SetActive(open && solved);
        }

        private static void Stretch(Transform line, Vector3 from, Vector3 to, float share)
        {
            Vector3 end = Vector3.Lerp(from, to, Mathf.Max(.01f, share));
            line.position = (from + end) * .5f;
            line.localScale = new Vector3(.09f, .02f, (end - from).magnitude);
        }

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get
            {
                yield return ("M05: voz localizada", () =>
                {
                    if (solved) return;
                    solved = true;
                    Close();
                });
            }
        }
    }
}
