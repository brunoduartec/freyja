using Freyja.Environment;
using UnityEngine;
using static UnityEngine.HumanBodyBones;

namespace Freyja.Prototype.Cinematics
{
    // O tempo, os cortes, a legenda e o pulo continuam com CinematicDirector.
    // A coreografia usa a mesma abertura do guarda-corpo do resgate de Breno.
    [DefaultExecutionOrder(465)]
    internal sealed class PoliceLanding : MonoBehaviour
    {
        internal const string Night = "M02_NoiteNoBote", Arrival = "M05_Desembarque", Departure = "M09_PartidaPolicial";
        private CinematicTake take;
        private HotelActor nilo, lara, breno;
        private CampaignDirector campaign;
        private Transform nuno;
        private PoliceCast pair;
        private Transform hull, launch, bagL, bagB, motor;
        private LineRenderer cord;
        private Material twine;
        private bool night, leaving;
        private Vector3 berth;
        private float swell;
        private float TimeInShot => take.Elapsed;
        private Vector3 At(float x, float y, float z) => transform.position + new Vector3(x, y, z);
        private float Ramp(float start, float length) => Mathf.SmoothStep(0, 1, (TimeInShot - start) / length);
        private static Vector3 Head(HotelActor a) => a.Bone(HumanBodyBones.Head).position;

        internal static bool Directs(string scene) => scene is Night or Arrival or Departure;

        internal static PoliceLanding Begin(CinematicTake take, IslandInterfacePanels panels, OpeningSequence opening, CampaignDirector campaign)
        {
            var stage = new GameObject(take.Script.Id).AddComponent<PoliceLanding>();
            stage.transform.position = take.Script.Anchor;
            stage.night = take.Script.Id == Night;
            stage.leaving = take.Script.Id == Departure;
            stage.campaign = campaign;
            stage.take = take;
            stage.Setup(panels, opening);
            return stage;
        }

        private void Setup(IslandInterfacePanels panels, OpeningSequence opening)
        {
            var dialogue = panels.Dialogue;
            HotelActor Person(string name, Animator source, bool female = false)
            {
                var copy = PoliceCast.Copy(transform, source, name, female);
                take.Hide(source.transform);
                return copy;
            }
            nilo = Person("Nilo", panels.Player.GetComponentInChildren<Animator>());
            lara = Person("Lara", dialogue.ResidentModel("Lara"), true);
            breno = Person("Breno", dialogue.ResidentModel("Breno"));
            berth = opening.Berth.Berth;
            swell = opening.Berth.Amplitude;
            take.Hide(opening.Berth.transform);
            foreach (var c in Physics.OverlapSphere(At(0, .55f, 0), .38f))
                if (c.name.StartsWith("pier_corda_de_guarda")) take.Hide(c.transform);
            hull = Boat(opening);
            motor = PoliceDock.Motor(hull);
            if (!leaving)
            {
                var quilt = Instantiate(Resources.Load<GameObject>("Colcha249"), hull, false);
                quilt.transform.localPosition = Vector3.zero;
            }
            cord = PoliceDock.Cord(gameObject, out twine);
            if (night)
            {
                bagL = Pack();
                bagB = Pack();
                nilo.Place(At(1.36f, 0, -.85f), -55);
                lara.Place(At(1.25f, 0, 3.6f), 180);
                breno.Place(At(.44f, 0, 4.5f), 180);
            }
            else
            {
                launch = PoliceDock.Launch(transform, opening);
                nuno = take.Actor("Nuno").transform;
                foreach (var c in Physics.OverlapSphere(At(0, .5f, 3.6f), .27f))
                    if (c.name.StartsWith("pier_corda_de_guarda")) take.Hide(c.transform);
                pair = new PoliceCast(transform, dialogue.OfficerTemplate, dialogue.HarbourMaster);
                pair.First.Place(leaving ? BoardFirst : At(-2, -1, 3), leaving ? 60 : 90);
                pair.Second.Place(leaving ? BoardSecond : At(-2, -1, 4), 90);
                if (leaving)
                {
                    Watchers();
                    return;
                }
                PoliceDock.StackCrates(transform);
                nilo.Place(At(1.43f, 0, .38f), -90);
                lara.Place(berth + new Vector3(.23f, .6f, .4f), 90);
                breno.Place(berth + new Vector3(-.23f, .6f, -.45f), 90);
            }
        }

        private Vector3 BoardFirst => At(.74f, 0, 3.36f);
        private Vector3 BoardSecond => At(.62f, 0, 4.62f);

        // Atrás de Nuno, na mesma fila do desembarque.
        private void Watchers()
        {
            nilo.Place(At(1.15f, 0, 7.84f), 200);
            lara.Place(At(1.8f, 0, 7.67f), 215);
            breno.Place(At(.47f, 0, 8.07f), 190);
        }

        private Transform Boat(OpeningSequence opening)
        {
            var vessel = Instantiate(opening.Vessel, transform);
            foreach (var passenger in vessel.GetComponentsInChildren<BoatPassenger>(true))
                passenger.gameObject.SetActive(false);
            vessel.gameObject.SetActive(true);
            return vessel;
        }

        private Transform Pack()
        {
            var pivot = new GameObject("Mochila").transform;
            pivot.SetParent(transform, false);
            var pack = Instantiate(Resources.Load<GameObject>("Hotel248/Hotel").transform.Find("Bagagem"), pivot);
            pack.localPosition = -pack.GetComponent<MeshFilter>().sharedMesh.bounds.center;
            pivot.localScale = new Vector3(.56f, .46f, .55f);
            pack.gameObject.SetActive(true);
            return pivot;
        }

        private void LateUpdate()
        {
            if (take == null) return;
            float dt = Time.deltaTime;
            SeaSwell.Float(hull, berth, Quaternion.identity, swell, Time.timeSinceLevelLoad);
            if (night) Bedtime(dt);
            else if (leaving) Depart(dt);
            else Arrive(dt);
        }

        private void Tie(Vector3 a, Vector3 b) => PoliceDock.Hang(cord, a, b);

        private void Bedtime(float dt)
        {
            float t = TimeInShot;
            nilo.Focus = Head(t < 6 ? lara : breno);
            nilo.Watch(dt);
            Tie(At(.08f, .33f, 1.3f), hull.TransformPoint(.42f, .57f, 1.28f));
            Board(lara, bagL, true, 4.58f, dt);
            Board(breno, bagB, false, 7.25f, dt);
            // Na troca de peso, o amigo no cais se inclina e oferece apoio.
            float grip = Ramp(5.75f, .6f) * (1 - Ramp(7.6f, .52f));
            if (grip <= 0) return;
            // Aproximar os ombros antes de fechar as mãos, sem esticar o braço além do punho.
            var gap = breno.Bone(LeftUpperArm).position - lara.Bone(RightUpperArm).position;
            var excess = gap.normalized * Mathf.Max(0, gap.magnitude - .94f) * grip;
            breno.transform.position -= excess * .64f;
            lara.transform.position += excess * .36f;
            bagB.position -= excess * .64f;
            var hands = (lara.Bone(RightUpperArm).position + breno.Bone(LeftUpperArm).position) * .5f;
            lara.Reach(false, hands, Vector3.right, Vector3.up, grip, 32, 42);
            breno.Reach(true, hands, Vector3.left, Vector3.down, grip, 32, 42);
        }

        private void Board(HotelActor person, Transform bag, bool first, float start, float dt)
        {
            float t = TimeInShot;
            float step = Ramp(start, 1.05f), sit = Ramp(start + 1, .86f);
            float rest = Ramp(first ? 8.65f : 9.55f, 1.62f);
            float side = first ? -.275f : .275f;
            var foot = Vector3.Lerp(first ? At(1.25f, 0, 3.6f) : At(.44f, 0, 4.5f),
                first ? At(.66f, 0, .16f) : At(.21f, 0, .49f), Ramp(first ? .35f : 0, 2.95f));
            foot = Vector3.Lerp(foot, At(.12f, 0, first ? -.12f : .14f), Ramp(start - .95f, .9f));
            float help = first ? Ramp(5.18f, .64f) * (1 - Ramp(7.56f, .81f)) : 0;
            var point = Vector3.Lerp(foot, hull.TransformPoint(Mathf.Lerp(side, .435f, help), .55f, -.24f), step);
            point.y += Mathf.Sin(step * Mathf.PI) * .38f;
            float yaw = Mathf.Lerp(180, 270, Ramp(2.4f, .95f));
            if (first) yaw += 180 * Ramp(5.25f, .85f);
            person.Move(point, yaw, dt);
            if (!first && t > 5.35f && t < start)
            {
                person.Play("Crouch", .48f, .9f);
                person.Bend(Chest, 23 * Ramp(5.35f, .68f));
            }
            if (!first && t >= start && t < start + .64f) person.Play("Locomotion", .32f);
            if (t > start + .64f && rest == 0 && help < .01f) person.Play("Crouch", .54f, .9f);
            if (rest > 0) person.Play("Rest", .54f);
            if (!first && step == 0)
            {
                person.Bend(Chest, 31 * Ramp(3.4f, .68f));
                person.Reach(false, hull.TransformPoint(.51f, .64f, .72f), Vector3.down, Vector3.left,
                    Ramp(3.6f, .75f) * (1 - Ramp(5.32f, .62f)));
            }
            var pillow = hull.TransformPoint(side, .795f, .85f);
            var back = person.Bone(Chest).position - person.transform.forward * .19f;
            bag.SetPositionAndRotation(Vector3.Lerp(back, pillow, sit),
                Quaternion.Slerp(person.transform.rotation, hull.rotation, sit));
            if (rest <= 0) return;
            // Girar ao redor do quadril, apoiando a nuca sobre a mochila.
            var hip = person.Bone(Hips);
            var pivot = hip.position;
            var body = person.transform;
            body.rotation = Quaternion.Slerp(body.rotation, hull.rotation * Quaternion.Euler(90, 0, 0) *
                Quaternion.Euler(0, 180, 0), rest);
            body.position += pivot - hip.position;
            body.position += (pillow + hull.up * .167f - Head(person)) * rest;
            // Mãos sobre o abdome e pernas dentro da borda do casco.
            var stomach = hip.position + hull.up * .19f + hull.forward * .13f;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var hand = stomach + hull.right * (.105f * sign);
                person.Reach(sign < 0, hand, -hull.right * sign, hull.up, rest, 14, 19);
                var thigh = person.Bone(sign < 0 ? LeftUpperLeg : RightUpperLeg);
                var ankle = person.Bone(sign < 0 ? LeftFoot : RightFoot);
                var target = hull.TransformPoint(side + sign * .105f, .856f, -.74f);
                var turn = Quaternion.FromToRotation(ankle.position - thigh.position, target - thigh.position);
                thigh.rotation = Quaternion.Slerp(Quaternion.identity, turn, rest) * thigh.rotation;
            }
            person.Bend(LeftLowerLeg, 15 * rest);
            person.Bend(RightLowerLeg, 21 * rest);
        }

        private void Count()
        {
            // A fala deste take é uma cópia. A partida seguinte volta a resolver o total.
            for (int i = 0; i < take.Lines.Length; i++)
            {
                ref var line = ref take.Lines[i];
                if (line.Start <= TimeInShot && line.Text.Contains("{hoje}"))
                    line.Text = line.Text.Replace("{hoje}", campaign.CountOnLand);
                // Sem a conversa da véspera, o relato veio da tripulação do barco de mantimentos.
                if (line.Text.Contains("{relato}"))
                    line.Text = line.Text.Replace("{relato}", campaign.Police.Tipped ? "o Vítor" : "a tripulação do abastecimento");
            }
        }

        private const float Aboard = 4.1f, Untie = 7.2f, Underway = 9.1f;

        // Os dois embarcam juntos, soltam o cabo e saem para o mar aberto. Nuno desconta quando a lancha já vai longe.
        private void Depart(float dt)
        {
            float t = TimeInShot;
            if (t >= 11.9f && campaign.Police.Present) campaign.Police.Leave();
            Count();
            float turn = Ramp(Underway, 3.4f), way = Mathf.Max(0, t - Underway - .4f);
            var at = berth + PoliceDock.Beside + new Vector3(-.55f * Ramp(Untie + .7f, 1.5f) - .42f * way * way, 0, .16f * way);
            SeaSwell.Float(launch, at, Quaternion.Euler(0, 180 + 84 * turn, 0), swell, Time.timeSinceLevelLoad);
            StepAboard(pair.First, -.25f, .48f, Aboard, BoardFirst, dt);
            StepAboard(pair.Second, .23f, -.56f, Aboard + .95f, BoardSecond, dt);
            foreach (var officer in new[] { pair.First, pair.Second })
            {
                officer.Focus = t < Untie ? nuno.position + Vector3.up * 1.55f : (Vector3?)null;
                officer.Watch(dt);
            }
            float loose = Ramp(Untie, .8f);
            cord.enabled = loose < 1;
            if (cord.enabled)
            {
                var post = At(PoliceDock.Post.x, PoliceDock.Post.y, PoliceDock.Post.z);
                var hand = pair.Second.Bone(RightHand).position;
                pair.Second.Reach(false, post, Vector3.right, Vector3.up, Ramp(Untie - .9f, .7f) * (1 - loose), 35, 44);
                Tie(launch.TransformPoint(PoliceDock.Cleat), Vector3.Lerp(post, hand, loose));
            }
            foreach (var friend in new[] { nilo, lara, breno })
            {
                friend.Focus = launch.position + Vector3.up;
                friend.Watch(dt);
            }
            pair.Wear();
        }

        private void StepAboard(HotelActor person, float side, float z, float start, Vector3 from, float dt)
        {
            float walk = Ramp(start, .95f), go = Ramp(start + .9f, 1.04f);
            var seat = launch.TransformPoint(side, .61f, z);
            if (go >= 1)
            {
                // A bordo, o corpo acompanha o casco sem andar.
                person.Play("Crouch", .54f, .9f);
                person.Place(seat, launch.eulerAngles.y);
                return;
            }
            var edge = At(.25f, 0, side < 0 ? 3.33f : 3.95f);
            person.Move(Vector3.Lerp(Vector3.Lerp(from, edge, walk), seat, go) + Vector3.up * (.32f * Mathf.Sin(go * Mathf.PI)),
                Mathf.Lerp(-90, -180, go), dt);
        }

        // Corte da saída do bote para a praia. A dupla só se aproxima depois da fuga.
        private const float EscapeStart = 3.7f, EscapeLength = 3.3f;

        private void HideOnShore(HotelActor actor, Vector3 offset, float delay, float facing, float dt)
        {
            Vector3 end = PoliceDock.Cover + offset;
            var from = end + new Vector3(1.45f, -.38f, -5.6f);
            float elapsed = TimeInShot - EscapeStart - delay;
            if (elapsed <= 0 || !onShore)
                actor.Place(from, -15);
            float progress = Mathf.Clamp01(elapsed / 2.32f);
            Vector3 foot = Vector3.Lerp(from, end, progress);
            foot.x -= .48f * Mathf.Sin(progress * Mathf.PI);
            if (progress < 1) foot = CinematicTake.Ground(foot);
            actor.Move(foot, Mathf.Lerp(-15, facing, Ramp(EscapeStart + delay + 1.96f, .55f)), dt);
        }

        private bool onShore;

        private void Arrive(float dt)
        {
            float t = TimeInShot < EscapeStart ? TimeInShot : Mathf.Max(EscapeStart, TimeInShot - EscapeLength);
            if (t >= 2.24f && campaign.Police.Sleeping) campaign.Police.Reunite();
            if (t >= 13.22f && !campaign.Police.Present) campaign.Police.Land();
            Count();
            if (TimeInShot < EscapeStart)
            {
                StepOff(lara, hull, .32f, .24f, .25f, At(1.18f, 0, 1.65f), dt);
                StepOff(breno, hull, -.36f, -.34f, 1.55f, At(.46f, 0, .67f), dt);
                nilo.Focus = Head(lara);
                nilo.Watch(dt);
            }
            else
            {
                HideOnShore(nilo, Vector3.zero, .28f, 163, dt);
                HideOnShore(lara, PoliceDock.Lara, 0, 219, dt);
                HideOnShore(breno, PoliceDock.Breno, .53f, 157, dt);
                onShore = true;
                float pull = Ramp(16.68f + EscapeLength, .47f) * (1 - Ramp(18.1f + EscapeLength, .55f));
                lara.Reach(false, nilo.Bone(LeftUpperArm).position, -Vector3.up, Vector3.right, pull, 38, 52);
                nilo.Bend(Chest, 8 * pull);
                nilo.Focus = t < 16.55f ? (Vector3?)null : Head(lara);
                nilo.Watch(dt);
                lara.Focus = t < 16.55f ? (Vector3?)null : Head(nilo);
                lara.Watch(dt);
            }
            float approach = 1 - Ramp(3.7f + EscapeLength, 4.45f);
            var mooring = berth + PoliceDock.Beside + new Vector3(-17f * approach, 0, 3f * approach);
            SeaSwell.Float(launch, mooring, Quaternion.Euler(0, 180 - 76 * Mathf.SmoothStep(0, 1, approach * 3), 0), swell, Time.timeSinceLevelLoad);
            var a = pair.First;
            var b = pair.Second;
            StepOff(a, launch, -.25f, .48f, 11.32f + EscapeLength, At(.67f, 0, 3.42f), dt);
            StepOff(b, launch, .23f, -.56f, 12.21f + EscapeLength, At(.54f, 0, 4.4f), dt);
            a.Focus = t < 11 ? motor.position : nuno.position + Vector3.up * 1.55f;
            b.Focus = nuno.position + Vector3.up * 1.55f;
            a.Watch(dt);
            b.Watch(dt);

            var post = At(PoliceDock.Post.x, PoliceDock.Post.y, PoliceDock.Post.z);
            cord.enabled = t > 7.7f;
            if (cord.enabled)
            {
                float tie = Ramp(7.78f + EscapeLength, 1.38f);
                b.Reach(false, post, Vector3.right, Vector3.up, tie * (1 - Ramp(10.43f + EscapeLength, .74f)), 35, 44);
                Tie(launch.TransformPoint(PoliceDock.Cleat), Vector3.Lerp(b.Bone(RightHand).position, post, tie));
                a.Reach(true, a.Bone(LeftUpperArm).position + (motor.position - Head(a)).normalized * .64f,
                    Vector3.back, Vector3.up, Ramp(8.27f + EscapeLength, .42f) * (1 - Ramp(10.5f + EscapeLength, .53f)));
            }
            pair.Wear();
        }

        private void StepOff(HotelActor person, Transform boat, float side, float z, float start, Vector3 end, float dt)
        {
            float go = Ramp(start, 1.04f);
            var point = boat.TransformPoint(side, boat == hull ? .75f : .61f, z);
            float direction = boat == launch ? -1 : 1;
            var edge = At(.25f, 0, boat.position.z - transform.position.z + z * direction);
            if (boat == launch) edge.z = At(0, 0, side < 0 ? 3.33f : 3.95f).z;
            point = Vector3.Lerp(point, edge, go) + Vector3.up * (.32f * Mathf.Sin(go * Mathf.PI));
            float walk = Ramp(start + 1, 1.05f);
            person.Move(Vector3.Lerp(point, end, walk), Mathf.Lerp(90, 40, walk), dt);
        }

        internal void Close()
        {
            take = null;
            gameObject.SetActive(false);
            pair?.Dispose();
            if (twine) Destroy(twine);
            Destroy(gameObject);
        }
    }
}
