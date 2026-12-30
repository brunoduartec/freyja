using UnityEngine;

namespace Freyja.Prototype
{
    internal sealed partial class HotelEscape
    {
        private const float Flight = .6f, Fall = 9.8f;
        // Instantes do clipe Jump01: impulso já dado e pés de volta ao chão.
        private const float Sprung = .2f, Grounded = 1.03f;
        private static Transform Bone(HotelActor actor, HumanBodyBones bone) => actor.Bone(bone);
        private readonly int[] action = new int[3];
        // Instante do salto de Nilo, Lara e Breno.
        private static readonly float[] Leap = { 2.39f, 1.39f, .54f };
        private bool aiming;
        private Vector3? ropeNear, ropeFar;

        // Corre até a borda, salta com impulso, voa com gravidade e absorve a queda no fundo do bote.
        private void Embark(HotelActor actor, int index, float begin, float along, float weight, float dt)
        {
            float start = Leap[index];
            Vector3 from = takeOff[index], edge = At(3.76f, 0, 27 + along), deck = boat.TransformPoint(index == 1 ? .45f : index == 0 ? -.43f : -.23f, .21f, along);
            // Breno volta-se para o motor na partida e pilota de lado, sem perder a polícia de vista.
            float final = index == 1 ? -90 : index == 0 ? 8 : age < Launch - .95f ? -120 : age < Launch + .66f ? -172 : -143;
            float aim = Quaternion.LookRotation(new Vector3(edge.x - from.x, 0, edge.z - from.z)).eulerAngles.y;
            if (age < begin)
            {
                actor.Move(from, aim, dt, .16f);
                return;
            }
            if (age < start)
            {
                float u = (age - begin) / (start - begin);
                actor.Move(Vector3.Lerp(from, edge, u * u * (1.5f - .5f * u)), Mathf.LerpAngle(aim, 90, u), dt, .1f);
                return;
            }
            float air = age - start;
            if (air < Flight)
            {
                if (action[index] == 0)
                {
                    action[index] = 1;
                    actor.Play("Jump", .13f, Sprung, (Grounded - Sprung) / Flight);
                }
                float lift = (deck.y - edge.y + .5f * Fall * Flight * Flight) / Flight;
                Vector3 p = Vector3.Lerp(edge, deck, air / Flight);
                p.y = edge.y + lift * air - .5f * Fall * air * air;
                actor.Move(p, 90, dt, .12f);
                return;
            }
            if (action[index] == 1)
            {
                action[index] = 2;
                actor.Rate(1.15f);
                Thud(weight);
            }
            if (air > Flight + (index == 0 ? .07f : .18f) && action[index] == 2)
            {
                action[index] = 3;
                actor.Play(index == 2 ? "Rest" : "Locomotion", .36f, index * .8f);
            }
            actor.Move(deck, air < Flight + .16f ? 90 : final, dt, .2f);
        }

        // Velocidade constante e uma freada de 'tail' segundos.
        private static float Arrive(float t, float total, float tail)
        {
            float cruise = 1 / (total - tail / 2);
            if (t <= 0) return 0;
            if (t >= total) return 1;
            if (t < total - tail) return cruise * t;
            float u = t - total + tail;
            return cruise * (total - tail + u - u * u / (2 * tail));
        }

        private void Board(float dt)
        {
            float launch = Mathf.Max(0, age - Launch);
            // Perde propulsão no impacto, depois deriva com velocidade decrescente.
            float thrust = Mathf.Min(launch, Hit - Launch);
            float coast = 1 - Mathf.Exp(-(launch - thrust));
            trim = -4.5f * Hold(age, Launch + .1f, Hit + .3f, .4f);
            FloatBoat(new Vector3(.49f, 0, 1.36f) * (.49f * thrust * (thrust + 2 * coast)), dt);
            // Solta a amarra e dá um passo até o motor.
            Embark(breno, 2, 0, Mathf.Lerp(-1.09f, -1.29f, Ease((age - Launch + 1.15f) / .55f)), 1.1f, dt);
            Embark(lara, 1, .5f, -.17f, .85f, dt);
            Embark(hero, 0, 1.5f, -.23f, .8f, dt);
            CrewLooks();
            bob = Mathf.Sin(age * 1.9f);
            woman.Lean = 0;
            woman.Move(At(4.15f + age * .52f, .32f + .08f * bob, 29.3f + age * .82f), 195, dt, .4f);
            woman.Focus = Bone(hero, HumanBodyBones.Head).position;
            float run = age - Chase;
            const float stop = Shot - .51f - Chase, late = Shot - .12f - Chase;
            if (run >= 0)
            {
                Vector3 lead = At(2.47f, 0, Mathf.Lerp(4.8f, 21.15f, Arrive(run, stop, .7f)));
                Vector3 second = At(1 + .12f * Noise(21, age), 0, Mathf.Lerp(3.4f, 20.93f, Arrive(run - .1f, late, .8f)));
                if (!arrived)
                {
                    arrived = true;
                    Group(woman, false);
                    cape.gameObject.SetActive(false);
                    Police(true);
                    officer.Place(lead, 0);
                    partner.Place(second, 0);
                    partner.Play("Locomotion", 0, .7f);
                }
                officer.Move(lead, 22 * Ease((run - stop + .9f) / .7f), dt, .12f);
                partner.Move(second, 30 * Ease((run - late + .9f) / .7f), dt, .14f);
                officer.Focus = partner.Focus = Bone(breno, HumanBodyBones.Head).position;
                if (!aiming && run > stop - .22f)
                {
                    aiming = true;
                    officer.Play("Aim", .3f);
                }
                if (run > late - .1f) partner.Play("Talk", .3f);
            }
            if (age < 1.96f)
                Frame(At(8.64f - .12f * age, 2.36f, 23.46f + .06f * age), At(4.85f, .55f, 26.7f), 43);
            else if (age < Chase + .24f)
                Frame(At(1.59f, 2.16f, 28.36f), At(4.38f + .14f * (age - 1.96f), 1.09f, 27), 39);
            else if (age < Chase + .24f + HarbourView)
            {
                float pan = Ease((age - Chase - .24f) / HarbourView);
                Frame(At(14.3f - pan * 1.8f, 3.12f + pan, 17.3f + pan * 2),
                    At(.8f, 4.49f - pan * 2, 5.1f + pan * 3.2f), 51);
            }
            else if (age < Hit)
                Frame(officer.transform.position + new Vector3(.16f, 1.68f, -1.57f), boat.position + new Vector3(-1.17f, 1.18f, 0), 37);
            else
                Frame(engine.transform.position + new Vector3(1.32f, .74f, -1.62f), engine.transform.position + new Vector3(-.03f, .37f, .34f), 47);
        }

        // Quem está a bordo acompanha o próximo a saltar, depois a polícia, e se abaixa no tiro.
        private void CrewLooks()
        {
            Vector3 Face(HotelActor actor) => Bone(actor, HumanBodyBones.Head).position;
            bool pursued = age > Launch - .5f;
            Vector3 threat = pursued ? Face(officer) : Vector3.zero;
            breno.Focus = pursued ? age > Launch - .5f && age < Launch + .7f ? engine.Cord : threat
                : age < 1.3f ? boat.position : age < 2.3f ? Face(lara) : Face(hero);
            lara.Focus = pursued ? threat : age < 1.2f ? Face(breno) : Face(hero);
            hero.Focus = pursued ? threat : age < 1.4f ? Face(lara) : age < 2.3f ? boat.position + Vector3.up * .5f : Face(lara);
            // O arranque joga os corpos para trás. No impacto, cada um reage a seu tempo.
            float kick = Tug(age - Launch - .25f);
            hero.Lean = -5 * kick;
            lara.Lean = 4 * kick;
            breno.Lean = 3 * kick;
            if (age > Shot + .07f) lara.Play("Crouch", .17f);
            // Nilo se agarra ao banco quando o bote arranca. No tiro, só se encolhe mais.
            if (age > Launch + .42f) hero.Play("Crouch", .34f, .9f);
            // Breno se agacha para dar a partida e pilota assim, com a mão na cana.
            if (age > Launch - .85f) breno.Play("Crouch", .36f, .4f);
        }

        private void Pose(float dt)
        {
            ropeNear = ropeFar = null;
            if (beat == Beat.Room && age < 9.4f)
            {
                if (age < 2.65f) Wake();
                else
                {
                    hero.Watch(dt);
                    lara.Watch(dt);
                    breno.Watch(dt);
                    var sleeve = Bone(hero, HumanBodyBones.RightLowerArm);
                    float grab = Ease((age - 3.02f) / .34f) * (1 - Ease((age - 5.45f) / .4f));
                    lara.Reach(false, sleeve.position + new Vector3(.09f, .03f, 0), Vector3.left + Vector3.down * .25f, Vector3.up, grab, 34, 30);
                }
                return;
            }
            hero.Watch(dt);
            lara.Watch(dt);
            breno.Watch(dt);
            if (woman.gameObject.activeSelf)
            {
                woman.Watch(dt);
                Beckon();
                cape.SetPositionAndRotation(woman.transform.position, woman.transform.rotation);
            }
            if (beat == Beat.Run) Footfall();
            if (beat != Beat.Board) return;
            var crew = new[] { hero, lara, breno };
            for (int i = 0; i < crew.Length; i++)
                crew[i].SteadyArms(-.18f, .22f, Hold(age, Leap[i] - .06f, Leap[i] + Flight + .55f, .2f));
            hero.Bend(HumanBodyBones.Chest, 17 * Ease((age - Shot - .1f) / .2f));
            CastOff();
            // Lara estende a mão. Nilo a alcança depois do salto.
            float offer = Hold(age, 2.0f, 3.55f, .34f);
            Vector3 meet = Vector3.Lerp(Bone(lara, HumanBodyBones.RightUpperArm).position, Bone(hero, HumanBodyBones.LeftUpperArm).position, .55f) + Vector3.down * .14f;
            Vector3 toward = (Bone(hero, HumanBodyBones.LeftUpperArm).position - Bone(lara, HumanBodyBones.RightUpperArm).position).normalized;
            var palm = lara.Reach(false, meet, toward, Vector3.up, offer);
            lara.Fingers(false, 9, 15, offer);
            hero.Reach(true, palm.position + toward * .05f, -toward, Vector3.up, Hold(age, 2.62f, 3.55f, .28f), 24, 18);
            if (!arrived) return;
            officer.Watch(dt);
            partner.Watch(dt);
            Aim();
            police.Wear();
            StartMotor();
        }

        // Acorda na segunda batida: vira o rosto para a porta e ergue o tronco.
        private void Wake()
        {
            float rise = Ease((age - 1.42f) / .8f);
            // Pouco tronco: a mochila faz parte da malha e sairia do colchão.
            hero.Bend(HumanBodyBones.Chest, 4 * rise);
            hero.Bend(HumanBodyBones.Neck, 13 * rise);
            var head = Bone(hero, HumanBodyBones.Head);
            float turn = 34 * Ease((age - .42f) / .34f) + 23 * Ease((age - 1.3f) / .42f);
            head.rotation = Quaternion.AngleAxis(-turn, Vector3.right) * head.rotation;
            LayLeg(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftFoot);
            LayLeg(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightFoot);
            breno.Reach(false, Upstairs(.13f + .07f * Mathf.Cos(age * 22), 1.46f, .4f), Vector3.left, Vector3.up, 1, 77, 72);
        }

        // O clipe é de pé e deixa um joelho no ar. A manta foi modelada com as duas pernas no colchão (manta.py).
        private void LayLeg(HumanBodyBones hip, HumanBodyBones ankle)
        {
            Transform thigh = Bone(hero, hip);
            Vector3 along = Bone(hero, ankle).position - thigh.position;
            float drop = Upstairs(0, .607f, 0).y - thigh.position.y;
            Vector3 flat = Vector3.ProjectOnPlane(along, Vector3.up).normalized;
            Vector3 level = flat * Mathf.Sqrt(along.sqrMagnitude - drop * drop) + Vector3.up * drop;
            thigh.rotation = Quaternion.FromToRotation(along, level) * thigh.rotation;
        }

        // “Por aqui”: a mão sai do peito, abre para o lado com a palma para cima e chama com dois toques.
        // Em movimento, ela aponta o caminho.
        private void Beckon()
        {
            var t = woman.transform;
            float flow = beat == Beat.Run ? Ease(drift) : 0;
            float cycle = Mathf.Repeat(beat == Beat.Room ? age - 9.42f : age, 2.7f);
            float open = Hold(cycle, .06f, 2.5f, .46f);
            float call = Mathf.Min(1, Tug(cycle - .86f) + Tug(cycle - 1.42f)) * open;
            Vector3 goal = Vector3.Lerp(new Vector3(-.25f, 1.23f, .34f), new Vector3(-.58f, 1.2f + .08f * call, .2f), open);
            goal.z += .07f * Mathf.Sin(Mathf.PI * open);
            Vector3 fingers = Vector3.Slerp(new Vector3(.12f, .8f, .5f), new Vector3(-.93f, .14f + .55f * call, .3f), open);
            Vector3 back = Vector3.Slerp(new Vector3(-.1f, -.4f, 1), new Vector3(-.12f - .3f * call, -1, .12f), open);
            goal = Vector3.Lerp(goal, new Vector3(-.3f, 1.34f + .03f * bob, .6f), flow);
            fingers = Vector3.Slerp(fingers, new Vector3(-.05f, .08f, 1), flow);
            back = Vector3.Slerp(back, new Vector3(-.35f, 1, 0), flow);
            woman.Reach(true, t.position + t.rotation * goal, t.rotation * fingers, t.rotation * back, 1);
            woman.Fingers(true, Mathf.Lerp(4 + 34 * call, 3, flow), Mathf.Lerp(9 + 30 * call, 6, flow));
            woman.Reach(false, t.position + t.rotation * new Vector3(.44f, .93f + .03f * bob, -.26f), t.rotation * new Vector3(.3f, -.5f, -1),
                t.rotation * new Vector3(.4f, 1, -.4f), .75f * flow);
            woman.Fingers(false, 6, 12, .75f * flow);
        }

        // Breno agacha, dá o repelão na corda e a recolhe com as duas mãos.
        private void CastOff()
        {
            float bend = Hold(age, 1.36f, Hauled + .3f, .34f);
            if (bend <= 0) return;
            float haul = Mathf.Clamp01((age - Untie) / .3f), beatOf = (age - Untie) * 8.2f;
            breno.Bend(HumanBodyBones.Spine, (27 + 5 * Mathf.Sin(beatOf) * haul) * bend);
            breno.Bend(HumanBodyBones.Chest, 9 * bend);
            float flick = Tug(age - Untie + .08f);
            // As mãos se alternam: uma avança pela corda enquanto a outra a traz para o corpo.
            float swing = Mathf.Sin(beatOf) * haul;
            Vector3 near = boat.TransformPoint(-.5f - .09f * swing, 1.03f + .2f * flick - .04f * swing, -1.03f);
            Vector3 far = boat.TransformPoint(-.36f + .09f * swing, 1.02f + .12f * flick + .05f * swing, -.89f);
            Vector3 reach = (near - Bone(breno, HumanBodyBones.LeftUpperArm).position).normalized;
            var left = breno.Reach(true, near, reach + Vector3.down * .4f, Vector3.up, bend, 48, 46);
            var right = breno.Reach(false, far, reach + Vector3.down * .4f, Vector3.up, bend, 48, 46);
            if (bend < .72f) return;
            Vector3 palm = (reach + Vector3.down * .4f).normalized * .075f;
            ropeNear = left.position + palm;
            ropeFar = right.position + palm;
        }

        // Dois puxões na partida do motor. No impacto, protege o rosto.
        private void StartMotor()
        {
            float start = Hold(age, Launch - .55f, Launch + .62f, .22f);
            float pull = Tug(age - Launch + .2f) + Tug(age - Launch - .19f);
            breno.Bend(HumanBodyBones.Spine, 14 * start - 15 * pull * start);
            breno.Reach(false, engine.Cord + (breno.transform.right * .27f - breno.transform.forward * .33f + Vector3.up * .1f) * Mathf.Min(pull, 1),
                Vector3.down + breno.transform.forward * .4f, breno.transform.forward + Vector3.up, start, 62, 60);
            float steer = Hold(age, Launch + .5f, Hit + .1f, .26f);
            breno.Bend(HumanBodyBones.Spine, 16 * steer);
            // Os dedos cruzam o punho e fecham por baixo. O pulso fica atrás e acima dele.
            Vector3 across = boat.TransformDirection(-.86f, -.42f, -.2f).normalized;
            breno.Reach(true, engine.Grip - across * .06f + Vector3.up * .036f, across, Vector3.up - across * .3f, steer, 66, 72);
            float duck = Ease((age - Hit + .04f) / .2f);
            if (duck <= 0) return;
            float flinch = 1 + .16f * Mathf.Exp((Hit - age) * 5) * Mathf.Sin((age - Hit) * 30);
            breno.Bend(HumanBodyBones.Spine, 11 * duck * flinch);
            breno.Bend(HumanBodyBones.Chest, 5 * duck);
            var head = Bone(breno, HumanBodyBones.Head);
            Vector3 front = breno.transform.forward, side = breno.transform.right;
            breno.Reach(true, head.position + front * .2f + Vector3.up * .1f - side * .06f, side + Vector3.up * .5f, front, duck, 14, 16);
            breno.Reach(false, head.position + front * .24f + Vector3.down * .02f + side * .08f, -side + Vector3.up * .7f, front, Ease((age - Hit - .03f) / .24f), 14, 16);
        }

        private void Aim()
        {
            float ready = Ease((age - Shot + .72f) / .36f);
            var shoulder = Bone(officer, HumanBodyBones.RightUpperArm).position;
            float after = age - Shot;
            float recoil = after < 0 ? 0 : (1 - Mathf.Exp(-after * 70)) * Mathf.Exp(-after * 8.5f);
            Vector3 line = (engine.Vent - shoulder).normalized;
            Vector3 direction = (line + Vector3.up * (.34f * recoil)).normalized;
            // Coronhada curta: o tronco recebe o coice.
            officer.Bend(HumanBodyBones.Chest, -7 * recoil);
            var wrist = officer.Reach(false, shoulder + direction * (.58f - .07f * recoil) + Vector3.down * .03f, direction, officer.transform.right * .25f + Vector3.up, ready, 62, 66);
            Vector3 across = Vector3.Cross(Vector3.up, direction).normalized;
            officer.Reach(true, wrist.position + direction * .05f - across * .035f - Vector3.up * .035f, direction + across * .5f, Vector3.up - across, ready, 44, 48);
            if (ready <= 0) HandPose.Curl(officer.Body, false, 60, 62);
            Vector3 knuckles = (Bone(officer, HumanBodyBones.RightMiddleProximal).position - wrist.position).normalized;
            Quaternion carried = Quaternion.LookRotation(knuckles, officer.transform.forward + Vector3.up * .2f);
            Quaternion aimed = Quaternion.LookRotation(direction);
            Quaternion hold = Quaternion.Slerp(carried, aimed, ready);
            gun.SetPositionAndRotation(wrist.position + hold * new Vector3(0, .01f, .095f), hold);
        }
    }
}
