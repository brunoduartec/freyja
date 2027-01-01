using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Freyja.Prototype.Cinematics
{
    /// <summary>
    /// Cópia visual de um personagem dentro de uma cinematic: gestos por cima do Animator, giro e olhar da cabeça.
    /// Só existe enquanto a cena toca.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CinematicActor : MonoBehaviour
    {
        private const float Blend = .25f;
        private const float FoldCycle = 1.7f;
        private const float MaxYaw = 70f, MaxPitch = 30f;

        private Animator animator;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private AnimationClipPlayable gesture, fading;
        private float fadingWeight;
        private float ankleHeight, toeHeight;
        private float gestureLeft, gestureWeight;
        private bool gestureLoop;

        private float yawFrom, yawTo, turnTime, turnSeconds;
        private Transform head, neck;
        private Transform lookRole;
        private Vector3 lookPoint;
        private bool looking;
        private float lookWeight;
        private Transform leftHand, rightHand, held;
        private Vector3 heldOffset;
        private Quaternion heldRotation;
        private float foldTime, foldSeconds, foldWeight;

        private const float TearSeconds = .45f;
        private const float WalkTurnSeconds = .35f;
        private Transform leftArm, rightArm, open, sheet;
        private Vector3 openOffset, sheetOffset;
        private Quaternion openRotation, sheetRotation;
        private float armLength, writeLeft, tearTime = -1f, rightWeight;
        private Vector3 dropFrom, dropTo;
        private Quaternion dropRotation, dropEnd;
        private float dropTime, dropSeconds;
        private Vector3 walkFrom, walkTo;
        private float walkTime, walkSeconds;
        private bool bowed;
        private float loopFrom, loopTo;
        private Vector3 offerPoint;
        private float offerLeft, offerWeight, barLeft;
        private bool barring;
        private Transform rider;
        private Vector3 riderFrom, riderFacing;
        private readonly Vector3[] riderPath = new Vector3[6];
        private const float BodyHalf = .3f;
        private float riderTime, riderSeconds;

        public Transform Head => head != null ? head : transform;

        public void Init(Animator source)
        {
            animator = source;
            yawFrom = yawTo = transform.eulerAngles.y;
            if (animator == null) return;
            bodyRest = animator.transform.localRotation;
            // Fora do quadro a Unity para de mover os ossos, e pés, mãos e passada saem deles.
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (animator.isHuman)
            {
                head = animator.GetBoneTransform(HumanBodyBones.Head);
                neck = animator.GetBoneTransform(HumanBodyBones.Neck);
                leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                leftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                rightArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                if (rightArm != null && rightHand != null)
                    armLength = Vector3.Distance(rightArm.position, rightHand.parent.position) +
                        Vector3.Distance(rightHand.parent.position, rightHand.position);
            }
            if (animator.isHuman)
            {
                // A cópia chega de pé, na pose de espera.
                hipHeight = animator.GetBoneTransform(HumanBodyBones.Hips).position.y - transform.position.y;
                ankleHeight = Height(HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot);
                toeHeight = Height(HumanBodyBones.LeftToes, HumanBodyBones.RightToes);
            }
            graph = PlayableGraph.Create("Cinemática " + name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Ator", animator);
            mixer = AnimationMixerPlayable.Create(graph, 3);
            // Os animais não têm controlador: só os gestos do roteiro os movem.
            if (animator.runtimeAnimatorController != null)
                graph.Connect(AnimatorControllerPlayable.Create(graph, animator.runtimeAnimatorController), 0, mixer, 0);
            mixer.SetInputWeight(0, 1f);
            output.SetSourcePlayable(mixer);
            graph.Play();
        }

        public void Gesture(AnimationClip clip, bool loop, float seconds, float speed = 1f,
            float from = 0f, float to = 0f)
        {
            if (clip == null || !graph.IsValid()) return;
            if (gesture.IsValid())
            {
                // O gesto anterior continua no quadro em que está e some aos poucos sob o novo.
                DropFading();
                graph.Disconnect(mixer, 1);
                fading = gesture;
                fadingWeight = gestureWeight;
                graph.Connect(fading, 0, mixer, 2);
                gestureWeight = 0f;
            }
            gesture = AnimationClipPlayable.Create(graph, clip);
            gesture.SetApplyFootIK(false);
            gesture.SetApplyPlayableIK(false);
            speed = speed > 0f ? speed : 1f;
            gesture.SetSpeed(speed);
            graph.Connect(gesture, 0, mixer, 1);
            gestureLoop = loop;
            loopFrom = loop && to > from ? from : 0f;
            loopTo = loop && to > from ? to : clip.length;
            gestureLeft = seconds > 0f ? seconds : (clip.length - from) / speed;
            if (from > 0f)
            {
                // Começa já no meio da ação, sem a entrada do clipe.
                gesture.SetTime(from);
                if (!fading.IsValid()) gestureWeight = 1f;
            }
            Weigh();
            if (!animator.isHuman)
            {
                stride = NaturalSpeed();
                lastPlace = transform.position;
            }
            // Sem laço, o gesto congela no último quadro enquanto a mistura volta para a animação de base.
            if (!loop) gesture.SetDuration(clip.length);
        }

        private void Weigh()
        {
            float under = fading.IsValid() ? fadingWeight * (1f - gestureWeight) : 0f;
            mixer.SetInputWeight(0, 1f - gestureWeight - under);
            mixer.SetInputWeight(1, gestureWeight);
            mixer.SetInputWeight(2, under);
        }

        private void DropFading()
        {
            if (!fading.IsValid()) return;
            graph.Disconnect(mixer, 2);
            fading.Destroy();
        }

        public void Turn(float yaw, float seconds)
        {
            yawFrom = transform.eulerAngles.y;
            yawTo = yawFrom + Mathf.DeltaAngle(yawFrom, yaw);
            turnSeconds = Mathf.Max(seconds, .01f);
            turnTime = 0f;
            stepping = animator != null && animator.isHuman && !aboard && walkTime >= walkSeconds && Mathf.Abs(yawTo - yawFrom) > 12f &&
                animator.GetBoneTransform(HumanBodyBones.Hips).position.y - transform.position.y > hipHeight * .85f;
            if (!stepping) return;
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftFoot), right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            stepLeft = new Pose(left.position, left.rotation);
            stepRight = new Pose(right.position, right.rotation);
        }

        private bool stepping;
        private float hipHeight, floorLeft, floorRight;
        private Pose stepLeft, stepRight;

        // Pernas depois do clipe: quem vira parado troca um pé e depois o outro, e cada pé pisa no chão que tem embaixo.
        private void PlaceFeet()
        {
            if (!animator.isHuman) return;
            if (onBench) RestFeet();
            if (aboard) return;
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftFoot), right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            float wantLeft = FloorUnder(left), wantRight = FloorUnder(right), dt = Time.deltaTime;
            floorLeft = Mathf.MoveTowards(floorLeft, wantLeft, dt * 1.2f);
            floorRight = Mathf.MoveTowards(floorRight, wantRight, dt * 1.2f);
            float progress = turnTime / turnSeconds;
            if (stepping && (progress >= 1f || walkTime < walkSeconds)) stepping = false;
            if (!stepping && Mathf.Abs(floorLeft) < .004f && Mathf.Abs(floorRight) < .004f) return;
            Pose a = Foot(left, stepLeft, floorLeft, Mathf.Clamp01(progress * 2f)), b = Foot(right, stepRight, floorRight, Mathf.Clamp01(progress * 2f - 1f));
            // A bacia desce até o pé mais baixo alcançar.
            animator.GetBoneTransform(HumanBodyBones.Hips).position += Vector3.up * Mathf.Min(0f, Mathf.Min(floorLeft, floorRight));
            Plant(left, a);
            Plant(right, b);
        }

        // O clipe senta mais alto que o banco do barco: sem isto as botas atravessam o assoalho.
        private void RestFeet()
        {
            float floor = transform.parent.TransformPoint(Vector3.up * (cabinDeck ? .21f : Deck)).y + ankleHeight;
            foreach (HumanBodyBones bone in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                Transform foot = animator.GetBoneTransform(bone);
                if (foot.position.y < floor) Plant(foot, new Pose(new Vector3(foot.position.x, floor, foot.position.z), foot.rotation));
            }
        }

        private Pose Foot(Transform foot, Pose from, float floor, float swing)
        {
            var pose = new Pose(foot.position + Vector3.up * floor, foot.rotation);
            if (!stepping) return pose;
            float ease = Mathf.SmoothStep(0f, 1f, swing);
            return new Pose(Vector3.Lerp(from.position, pose.position, ease) + Vector3.up * (.05f * Mathf.Sin(swing * Mathf.PI)),
                Quaternion.Slerp(from.rotation, pose.rotation, ease));
        }

        private void Plant(Transform foot, Pose pose)
        {
            Transform knee = foot.parent, hip = knee.parent;
            Vector3 bend = Vector3.ProjectOnPlane(knee.position - (hip.position + foot.position) * .5f, foot.position - hip.position);
            HandPose.Reach(hip, knee, foot, pose.position, bend.sqrMagnitude > 1e-5f ? bend : transform.forward);
            foot.rotation = pose.rotation;
        }

        // Diferença entre o chão sob o pé e o do corpo; um poste ou uma mesa não contam como chão.
        private float FloorUnder(Transform foot)
        {
            float gap = CinematicTake.Ground(new Vector3(foot.position.x, transform.position.y, foot.position.z)).y - transform.position.y;
            return Mathf.Abs(gap) > .24f ? 0f : gap;
        }

        public void Look(Transform role, Vector3 point)
        {
            lookRole = role;
            lookPoint = point;
            looking = role != null || point != Vector3.zero;
            bowed = false;
        }

        public void Bow() => looking = bowed = true;

        /// <summary>Chega de uma vez, virado para onde andaria.</summary>
        internal void Arrive(Vector3 destination)
        {
            Vector3 way = Vector3.ProjectOnPlane(destination - transform.position, Vector3.up);
            walkSeconds = 0f;
            transform.position = destination;
            if (way.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(way);
        }

        public void Walk(Vector3 destination, float seconds)
        {
            walkFrom = transform.position;
            walkTo = destination;
            walkSeconds = Mathf.Max(seconds, .01f);
            walkTime = 0f;
            aside = 0f;
            stride = NaturalSpeed();
            Vector3 way = Vector3.ProjectOnPlane(destination - walkFrom, Vector3.up);
            if (way.sqrMagnitude > 1e-4f) Turn(Quaternion.LookRotation(way).eulerAngles.y, WalkTurnSeconds);
        }

        /// <summary>Objeto numa mão só: aberto na esquerda, ou na direita à espera de ser arrancado.</summary>
        public void HoldOneHanded(Transform item, Vector3 offset, Quaternion rotation, bool right)
        {
            if (right)
            {
                sheet = item;
                sheetOffset = offset;
                sheetRotation = rotation;
                item.gameObject.SetActive(false);
                return;
            }
            open = item;
            openOffset = offset;
            openRotation = rotation;
        }

        public void Write(float seconds) => writeLeft = seconds;

        public void Tear()
        {
            writeLeft = 0f;
            tearTime = 0f;
            if (sheet != null) sheet.gameObject.SetActive(true);
        }

        public void Drop(Vector3 ground, float yaw, float seconds)
        {
            tearTime = -1f;
            if (sheet == null) return;
            dropFrom = sheet.position;
            dropRotation = sheet.rotation;
            dropTo = ground;
            dropEnd = Quaternion.Euler(0f, yaw, 0f);
            dropSeconds = Mathf.Max(seconds, .01f);
            dropTime = 0f;
        }

        // Ponto diante do peito, em comprimentos de braço, para servir a corpos de alturas diferentes.
        private Vector3 Chest(float side, float height, float front) => (leftArm.position + rightArm.position) * .5f +
            transform.rotation * new Vector3(side, height, front) * armLength;

        // Caderno na esquerda; a direita risca, arranca a folha e a larga.
        private void UseBook()
        {
            if (leftArm == null || rightArm == null || leftHand == null || rightHand == null) return;
            float dt = Time.deltaTime;
            Quaternion page = transform.rotation * openRotation;
            Vector3 book = Chest(-.12f, -.42f, .62f) + transform.rotation * openOffset;
            if (open != null)
            {
                // Palma para cima, por baixo do caderno, com os dedos atravessados sob a lombada.
                Vector3 fingers = page * new Vector3(.8f, 0f, .6f).normalized;
                Reach(leftHand, book + page * new Vector3(-.07f, -.03f, 0f) - fingers * HandPose.Palm(animator, true));
                HandPose.Turn(animator, true, fingers, page * Vector3.down);
                open.SetPositionAndRotation(book, page);
            }
            writeLeft -= dt;
            bool busy = writeLeft > 0f || tearTime >= 0f;
            rightWeight = Mathf.MoveTowards(rightWeight, busy ? 1f : 0f, dt / .3f);
            if (rightWeight > 0f)
            {
                float weight = Mathf.SmoothStep(0f, 1f, rightWeight);
                // Os dedos tocam a página da direita; o punho fica acima dela.
                Vector3 fingers = page * new Vector3(-.4f, -.4f, .8f).normalized;
                Vector3 wrist = book + page * new Vector3(.09f + .035f * Mathf.Sin(Time.time * 11f), .06f, .02f) -
                    fingers * (HandPose.Palm(animator, false) * 1.7f);
                Vector3 back = page * Vector3.up;
                if (tearTime >= 0f)
                {
                    tearTime += dt;
                    float pull = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tearTime / TearSeconds));
                    wrist = Vector3.Lerp(wrist, Chest(.62f, -.12f, .5f), pull * pull);
                    fingers = Vector3.Slerp(fingers, transform.rotation * new Vector3(0f, -.35f, .94f), pull);
                    back = Vector3.Slerp(back, transform.up, pull);
                }
                Reach(rightHand, Vector3.Lerp(rightHand.position, wrist, weight));
                HandPose.Turn(animator, false, fingers, back, weight);
                HandPose.Curl(animator, false, 14f * weight, 20f * weight);
            }
            if (sheet == null || !sheet.gameObject.activeSelf) return;
            if (dropSeconds <= 0f)
            {
                sheet.SetPositionAndRotation(rightHand.position + transform.rotation * sheetOffset, transform.rotation * sheetRotation);
                return;
            }
            dropTime += dt;
            float fall = Mathf.Clamp01(dropTime / dropSeconds), swing = Mathf.Sin(fall * Mathf.PI * 3f) * (1f - fall);
            sheet.SetPositionAndRotation(Vector3.Lerp(dropFrom, dropTo, fall) + transform.right * (.18f * swing),
                Quaternion.Slerp(dropRotation, dropEnd, fall) * Quaternion.Euler(0f, 0f, 35f * swing));
        }

        /// <summary>Segura um objeto esticado entre as mãos (eixo X do objeto: da mão esquerda à direita).</summary>
        /// <param name="hanging">Pende só da mão direita.</param>
        public void Hold(Transform item, Vector3 offset, Quaternion rotation, float foldFor = 0f, bool hanging = false)
        {
            heldHanging = hanging;
            foldTime = 0f;
            foldSeconds = foldFor;
            foldWeight = foldFor > 0f ? 1f : 0f;
            held = item;
            heldOffset = offset;
            heldRotation = rotation;
        }

        // Abre os braços para esticar o pano e junta as mãos para dobrá-lo, por cima do clipe que estiver tocando.
        private void Fold()
        {
            if (foldWeight <= 0f) return;
            foldTime += Time.deltaTime;
            if (foldTime >= foldSeconds) foldWeight = Mathf.MoveTowards(foldWeight, 0f, Time.deltaTime / .4f);
            float open = foldWeight * (.5f - .5f * Mathf.Cos(foldTime * 2f * Mathf.PI / FoldCycle));
            Vector3 lift = Vector3.up * (.14f * open), side = transform.right * (.26f * open);
            Reach(leftHand, leftHand.position + lift - side);
            Reach(rightHand, rightHand.position + lift + side);
        }

        // Ombro e cotovelo levam a mão até o alvo; o cotovelo continua no plano em que o clipe o deixou.
        private static void Reach(Transform hand, Vector3 target)
        {
            Transform elbow = hand.parent, shoulder = elbow.parent;
            Quaternion grip = hand.rotation;
            float upper = Vector3.Distance(shoulder.position, elbow.position), lower = Vector3.Distance(elbow.position, hand.position);
            float reach = Mathf.Clamp(Vector3.Distance(shoulder.position, target), Mathf.Abs(upper - lower) + .01f, upper + lower - .01f);
            Vector3 toElbow = elbow.position - shoulder.position, toHand = hand.position - shoulder.position;
            Vector3 axis = Vector3.Cross(toHand, toElbow);
            if (axis.sqrMagnitude < 1e-6f) return;
            float wanted = Mathf.Acos(Mathf.Clamp((upper * upper + lower * lower - reach * reach) / (2f * upper * lower), -1f, 1f)) * Mathf.Rad2Deg;
            float bend = Vector3.Angle(-toElbow, hand.position - elbow.position);
            elbow.rotation = Quaternion.AngleAxis(wanted - bend, axis) * elbow.rotation;
            shoulder.rotation = Quaternion.FromToRotation(hand.position - shoulder.position, target - shoulder.position) * shoulder.rotation;
            hand.rotation = grip;
        }

        private bool showing;
        private float showWeight;
        private bool presentingFish, holdingCoat;

        /// <summary>Leva o objeto entre as mãos, erguido à frente do peito, seja qual for o clipe.</summary>
        public void Show(Transform item, Vector3 offset, Quaternion rotation, bool fish = false, bool coat = false)
        {
            Hold(item, offset, rotation);
            presentingFish = fish;
            holdingCoat = coat;
            showing = true;
            showWeight = 1f;
            var box = new Bounds();
            bool any = false;
            foreach (Renderer part in item.GetComponentsInChildren<Renderer>())
            {
                if (any) box.Encapsulate(part.bounds);
                else box = part.bounds;
                any = true;
            }
            // O objeto nasce de frente para o norte, como no plano das mãos: a largura dele separa as palmas.
            flat = box.extents.y < .04f;
            // Nem todo modelo tem o eixo no meio: o centro dele é que fica entre as palmas.
            Vector3 middle = box.center - item.position;
            if (any) heldOffset = new Vector3(-middle.x, heldOffset.y, .07f - middle.z);
            gripHalf = any ? Mathf.Clamp(flat ? box.extents.x * .75f : box.extents.x + .025f, .07f, .27f) : .13f;
        }

        private bool flat;
        private float gripHalf = .13f;

        // Palmas nas laterais do objeto, ou por baixo quando ele é fino, com o cotovelo para baixo e para fora.
        private void Grip(bool left, Vector3 middle, Quaternion facing, float weight)
        {
            Transform hand = left ? leftHand : rightHand, arm = left ? leftArm : rightArm;
            Vector3 side = facing * (left ? Vector3.left : Vector3.right), ahead = facing * Vector3.forward;
            Vector3 wrist = middle + side * gripHalf + (flat ? Vector3.up * Mathf.Lerp(heldOffset.y - .035f, heldOffset.y + .04f, putSeconds > 0f ? putTime / putSeconds : 0f) : Vector3.zero);
            HandPose.Reach(arm, hand.parent, hand, Vector3.Lerp(hand.position, wrist, weight), side * .6f - transform.up);
            Vector3 along = (hand.position - hand.parent.position).normalized;
            HandPose.Turn(animator, left, (ahead + along * .8f - side * .15f).normalized, flat ? side * .35f - transform.up : side - transform.up * .35f, weight);
            HandPose.Curl(animator, left, 14f * weight, 18f * weight);
        }

        // Quem abraça se inclina para o outro. Os dois se inclinam antes de qualquer mão procurar as costas.
        private void LeanIn()
        {
            if (leanFrame == Time.frameCount) return;
            leanFrame = Time.frameCount;
            hugLeft -= Time.deltaTime;
            hugWeight = Mathf.MoveTowards(hugWeight, hugLeft > 0f && hugged != null ? 1f : 0f, Time.deltaTime / .7f);
            Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            if (spine != null && hugWeight > 0f)
                spine.rotation = Quaternion.AngleAxis(12f * Mathf.SmoothStep(0f, 1f, hugWeight), transform.right) * spine.rotation;
        }

        // Quem pousa algo inclina o tronco na direção da mesa.
        private void Lean()
        {
            if (hugged != null)
            {
                LeanIn();
                hugged.LeanIn();
            }
            if (!showing || putSeconds <= 0f) return;
            putTime += Time.deltaTime;
            float after = Mathf.Clamp01((putTime - putSeconds) / .5f), down = Mathf.Clamp01(putTime / putSeconds);
            // Quanto mais baixo o lugar, mais o corpo se curva: as mãos precisam chegar lá com o objeto.
            float low = Mathf.Clamp(transform.position.y + .71f - putTo.y, 0f, .3f);
            float bend = (34f + 85f * low) * Mathf.SmoothStep(0f, 1f, down) * (1f - Mathf.SmoothStep(0f, 1f, after));
            Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            if (spine != null && bend > 0f) spine.rotation = Quaternion.AngleAxis(bend, transform.right) * spine.rotation;
        }

        private bool heldHanging;
        private Vector3 putFrom, putTo;
        private Quaternion putTurn, putEnd;
        private float putTime, putSeconds;
        private readonly System.Collections.Generic.List<Transform> oars = new System.Collections.Generic.List<Transform>();

        /// <summary>Pousa o objeto das mãos num ponto do mundo e o deixa lá.</summary>
        public void Put(Vector3 point, Quaternion rotation, float seconds)
        {
            if (held == null) return;
            putFrom = held.position;
            putTurn = held.rotation;
            putTo = point;
            // O peixe desce atravessado entre as mãos: dar meia-volta no ar o soltaria das palmas.
            putEnd = presentingFish && Quaternion.Angle(putTurn, rotation) > 90f ? rotation * Quaternion.Euler(0f, 180f, 0f) : rotation;
            putSeconds = Mathf.Max(seconds, .01f);
            putTime = 0f;
        }

        public void HoldOar(Transform oar) => oars.Add(oar);

        // Barco do pescador, em metros no eixo dele: altura do assoalho e das forquetas, que ficam sobre a borda.
        private const float Deck = .42f, RowlockHeight = .9f, RowlockSide = .96f, RowlockAhead = .28f;
        // Da forqueta ao punho e à pá, e quanto da remada é curso da mão.
        private const float OarGrip = .78f, OarBlade = 1.92f, Stroke = .16f;
        private const float StrokeSeconds = 2.4f;
        /// <summary>Quanto do casco fica dentro da água.</summary>
        internal const float Draft = .28f;

        private bool Rows => oars.Count == 2 && oars[0] != null && oars[1] != null && transform.parent != null;
        private float RowPhase => rowTime * 2f * Mathf.PI / StrokeSeconds;

        // O tronco vai à frente buscar a água e volta com a puxada. Antes da cabeça, que ainda olha para o alvo.
        private void LeanToRow()
        {
            if (!Rows) return;
            // Quem para de remar termina a volta e descansa com as pás fora da água.
            if (rowLeft > 0f || Mathf.Sin(RowPhase) > -.8f) rowTime += Time.deltaTime;
            rowLeft -= Time.deltaTime;
            Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            spine.rotation = Quaternion.AngleAxis(4f + 12f * Mathf.Cos(RowPhase), transform.right) * spine.rotation;
        }

        // O remo gira na forqueta e as mãos vão com ele: a pá entra na água na puxada e volta deitada, por cima.
        private void RowOars()
        {
            if (!Rows) return;
            Transform boat = transform.parent;
            Vector3 up = boat.up, ahead = transform.forward, right = transform.right;
            float pull = Mathf.Sin(RowPhase), blade = (cabinDeck ? 0 : Draft) + .08f - .2f * pull;
            float dip = Mathf.Asin((RowlockHeight - blade) / OarBlade), sweep = Mathf.Asin(Stroke * Mathf.Cos(RowPhase) / OarGrip);
            Vector3 middle = transform.position + up * (RowlockHeight - boat.InverseTransformPoint(transform.position).y) + ahead * RowlockAhead;
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                Vector3 side = left ? -right : right, rowlock = middle + side * (cabinDeck ? 1.11f : RowlockSide);
                Vector3 inboard = Mathf.Cos(dip) * (Mathf.Cos(sweep) * -side + Mathf.Sin(sweep) * ahead) + Mathf.Sin(dip) * up;
                oars[i].SetPositionAndRotation(rowlock, Quaternion.LookRotation(-inboard, Vector3.Slerp(up, ahead, Mathf.SmoothStep(0f, 1f, pull * 2f + .5f))));
                // Palma por cima do punho, dedos à frente e fechados em volta dele.
                Vector3 fingers = (Vector3.ProjectOnPlane(ahead, inboard).normalized - up * .3f).normalized;
                Transform hand = left ? leftHand : rightHand;
                HandPose.Reach(left ? leftArm : rightArm, hand.parent, hand, rowlock + inboard * OarGrip + up * .035f - fingers * (HandPose.Palm(animator, left) * .9f),
                    side * .6f - up - ahead * .3f);
                HandPose.Turn(animator, left, fingers, up);
                HandPose.Curl(animator, left, 55f, 60f);
            }
        }

        private void Carry()
        {
            if (held == null || leftHand == null || rightHand == null) return;
            if (putSeconds > 0f)
            {
                if (!showing) putTime += Time.deltaTime;
                float down = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(putTime / putSeconds));
                held.SetPositionAndRotation(Vector3.Lerp(putFrom, putTo, down), Quaternion.Slerp(putTurn, putEnd, down));
                return;
            }
            if (heldHanging)
            {
                Vector3 grip = Vector3.Lerp(rightHand.position, animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position, .8f);
                held.SetPositionAndRotation(grip + transform.rotation * heldOffset, transform.rotation * heldRotation);
                HandPose.Curl(animator, false, 50f, 65f);
                return;
            }
            Fold();
            Vector3 across = Vector3.ProjectOnPlane(rightHand.position - leftHand.position, Vector3.up);
            // Mãos quase juntas: a rede acompanha o corpo em vez de girar solta.
            Vector3 right = Vector3.Slerp(transform.right, across.normalized, Mathf.Clamp01(across.magnitude / .25f - .4f));
            Quaternion facing = Quaternion.LookRotation(Vector3.Cross(right, Vector3.up), Vector3.up);
            held.SetPositionAndRotation((leftHand.position + rightHand.position) * .5f + facing * heldOffset,
                facing * heldRotation);
            // Quem abraça segurando um pano o deixa pender da mão direita, recolhido entre ela e as costas do outro.
            if (showing && hugWeight > 0f && hugged != null)
            {
                float ease = Mathf.SmoothStep(0f, 1f, hugWeight);
                Vector3 palm = Vector3.Lerp(rightHand.position, animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position, .7f);
                // A origem do casaco é a gola. As pontas dos dedos prendem o tecido contra as costas.
                Vector3 support = holdingCoat ? palm - backOutward * .038f : palm - backOutward * .02f + Vector3.down * .07f;
                if (holdingCoat) HandPose.Curl(animator, false, 32f * ease, 42f * ease);
                held.SetPositionAndRotation(Vector3.Lerp(held.position, support, ease),
                    Quaternion.Slerp(held.rotation, Quaternion.LookRotation(-backOutward) * Quaternion.Euler(0f, 0f, 8f), ease));
                held.localScale = new Vector3(Mathf.Lerp(1f, .6f, ease), 1f, 1f);
            }
            // Mãos que se juntam recolhem o pano; o objeto tem cerca de meio metro de largura.
            if (foldSeconds > 0f) held.localScale = new Vector3(Mathf.Clamp(across.magnitude / .5f, .55f, 1.3f), 1f, 1f);
        }

        private float stride;
        private Vector3 lastPlace;
        private static readonly System.Collections.Generic.Dictionary<(AnimationClip, int), float> strides =
            new System.Collections.Generic.Dictionary<(AnimationClip, int), float>();

        // Sai e chega devagar: um quinto do trajeto para ganhar velocidade, outro para perdê-la.
        private static float Pace(float t)
        {
            const float Ramp = .15f;
            t = Mathf.Clamp01(t);
            float top = 1f / (1f - Ramp);
            if (t < Ramp) return .5f * top * t * t / Ramp;
            if (t > 1f - Ramp) return 1f - .5f * top * (1f - t) * (1f - t) / Ramp;
            return top * (t - .5f * Ramp);
        }

        // Metros por segundo que o clipe anda neste corpo: a velocidade com que o pé apoiado recua.
        private float NaturalSpeed() => gesture.IsValid() ? NaturalSpeed(gesture.GetAnimationClip()) : 0f;

        /// <summary>Mede cada clipe uma vez por porte. A cena chama antes de começar, porque a medida mexe na pose.</summary>
        internal float NaturalSpeed(AnimationClip clip)
        {
            if (clip == null || animator == null) return 0f;
            if (!animator.isHuman)
            {
                var animal = GetComponentInChildren<LizardPatrol>(true);
                return animal != null ? LizardPatrol.StrideLength / clip.length : 0f;
            }
            var key = (clip, Mathf.RoundToInt(animator.humanScale * 100f));
            if (strides.TryGetValue(key, out float known)) return known;
            const int Steps = 40;
            PlayableGraph probe = PlayableGraph.Create("Passada");
            probe.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var sample = AnimationClipPlayable.Create(probe, clip);
            AnimationPlayableOutput.Create(probe, "Passada", animator).SetSourcePlayable(sample);
            probe.Play();
            Transform left = animator.GetBoneTransform(HumanBodyBones.LeftFoot), right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            float way = 0f;
            Vector3 lastLeft = Vector3.zero, lastRight = Vector3.zero;
            for (int i = 0; i <= Steps; i++)
            {
                sample.SetTime(clip.length * i / Steps);
                probe.Evaluate();
                Vector3 a = transform.InverseTransformPoint(left.position), b = transform.InverseTransformPoint(right.position);
                if (i > 0) way += Mathf.Max(lastLeft.z - a.z, lastRight.z - b.z);
                lastLeft = a;
                lastRight = b;
            }
            probe.Destroy();
            float speed = way / clip.length;
            if (speed <= .1f) return 0f;
            return strides[key] = speed;
        }

        // O corpo do animal acompanha a inclinação do chão entre a frente e a anca.
        private void Tilt(float dt)
        {
            Vector3 ahead = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized * .16f;
            float rise = CinematicTake.Ground(transform.position + ahead).y - CinematicTake.Ground(transform.position - ahead).y;
            // Mais que isso é poste ou degrau ao lado, não ladeira.
            if (Mathf.Abs(rise) > .2f) rise = 0f;
            float pitch = Mathf.Clamp(-Mathf.Atan2(rise, .32f) * Mathf.Rad2Deg, -40f, 40f);
            Transform body = animator.transform;
            body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(pitch, 0f, 0f) * bodyRest, 1f - Mathf.Exp(-10f * dt));
        }

        private Quaternion bodyRest = Quaternion.identity;

        private const float Clearance = .65f;
        private const float AsideSpeed = .8f;
        private IReadOnlyList<Transform> crowd;
        private float aside;
        private bool facingStep;

        /// <summary>Quem o ator contorna ao andar: só nas cenas que tocam com o jogo correndo.</summary>
        internal void Mingle(IReadOnlyList<Transform> others)
        {
            crowd = others;
            // Alguém já ocupa o lugar de entrada: o ator começa ao lado.
            if (!Occupied(transform.position)) return;
            for (int i = 0; i < 16; i++)
            {
                Vector3 spot = transform.position + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * (Clearance * (i < 8 ? 1.2f : 2f));
                if (Occupied(spot) || !NavMesh.SamplePosition(spot, out NavMeshHit ground, .3f, NavMesh.AllAreas)) continue;
                transform.position = CinematicTake.Ground(ground.position);
                return;
            }
        }

        private bool Occupied(Vector3 spot)
        {
            foreach (Transform other in crowd)
                if (other != null && other.gameObject.activeInHierarchy && (other.position - spot).sqrMagnitude < Clearance * Clearance) return true;
            return false;
        }

        // Sai para o lado mais curto que esteja livre e volta à linha do roteiro depois de passar.
        private Vector3 Dodge(Vector3 step, float dt)
        {
            Vector3 way = Vector3.ProjectOnPlane(walkTo - walkFrom, Vector3.up);
            if (way.sqrMagnitude < 1e-4f) return step;
            way.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, way);
            float best = Free(step, way, side, 0f) ? 0f : float.MaxValue;
            if (best > 0f)
                foreach (Transform other in crowd)
                {
                    if (!InTheWay(other, step, way)) continue;
                    float across = Vector3.Dot(other.position - step, side);
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        float shift = across + sign * Clearance;
                        // Não troca de lado no meio do desvio por uma diferença pequena.
                        if (Mathf.Abs(shift - aside) < Mathf.Abs(best - aside) && Free(step, way, side, shift)) best = shift;
                    }
                }
            if (best < float.MaxValue) aside = Mathf.MoveTowards(aside, best, AsideSpeed * dt);
            return step + side * aside;
        }

        private static bool InTheWay(Transform other, Vector3 step, Vector3 way)
        {
            if (other == null || !other.gameObject.activeInHierarchy) return false;
            Vector3 gap = other.position - step;
            float along = Vector3.Dot(gap, way);
            return Mathf.Abs(gap.y) < 1.5f && along > -.6f && along < 1.6f;
        }

        private bool Free(Vector3 step, Vector3 way, Vector3 side, float shift)
        {
            foreach (Transform other in crowd)
                if (InTheWay(other, step, way) && Mathf.Abs(Vector3.Dot(other.position - step, side) - shift) < Clearance - .01f) return false;
            return shift == 0f || !NavMesh.SamplePosition(step, out _, .3f, NavMesh.AllAreas) ||
                NavMesh.SamplePosition(step + side * shift, out _, .3f, NavMesh.AllAreas);
        }

        // No desvio o corpo olha para onde anda; de volta à linha, para o destino.
        private void FaceStep(Vector3 moved, float dt)
        {
            if (Mathf.Abs(aside) > .02f) facingStep = true;
            moved.y = 0f;
            if (!facingStep || moved.sqrMagnitude < 1e-7f) return;
            Quaternion facing = Quaternion.LookRotation(moved);
            transform.rotation = Quaternion.Slerp(transform.rotation, facing, 1f - Mathf.Exp(-9f * dt));
            if (Mathf.Abs(aside) <= .02f && Quaternion.Angle(transform.rotation, facing) < 1f) facingStep = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (walkTime < walkSeconds)
            {
                walkTime += dt;
                Vector3 before = transform.position;
                Vector3 step = Vector3.Lerp(walkFrom, walkTo, Pace(walkTime / walkSeconds));
                if (crowd != null) step = Dodge(step, dt);
                // O chão entre os dois pontos tem degraus e rampas: a altura vem dele, não da reta.
                float floor = CinematicTake.Ground(new Vector3(step.x, before.y, step.z)).y;
                step.y = Mathf.Lerp(before.y, floor, 1f - Mathf.Exp(-14f * dt));
                transform.position = step;
                if (crowd != null && turnTime >= turnSeconds) FaceStep(step - before, dt);
                if (!animator.isHuman) Tilt(dt);
                if (stride > 0f && gesture.IsValid() && dt > 0f)
                {
                    float speed = Vector3.ProjectOnPlane(step - before, Vector3.up).magnitude / dt;
                    gesture.SetSpeed(Mathf.Clamp(speed / (stride * transform.lossyScale.x), .35f, animator.isHuman ? 1.9f : 6f));
                }
            }
            if (turnTime < turnSeconds && !aboard)
            {
                turnTime += dt;
                float yaw = Mathf.Lerp(yawFrom, yawTo, Mathf.SmoothStep(0f, 1f, turnTime / turnSeconds));
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            // Subindo pelo braço, as patas andam o que o corpo anda; no salto, quase param.
            if (!animator.isHuman && walkTime >= walkSeconds && gesture.IsValid() && gestureLeft > 0f && dt > 0f)
                gesture.SetSpeed(leapSeconds > 0f ? .5f : transform.parent != null || stride <= 0f ? 0f
                    : Mathf.Clamp(Vector3.Distance(transform.position, lastPlace) / dt / (stride * transform.lossyScale.x), 0f, 6f));
            lastPlace = transform.position;

            if (gesture.IsValid())
            {
                gestureLeft -= dt;
                // Sem controlador por baixo, o animal para no quadro em que está em vez de voltar à pose de montagem.
                if (!animator.isHuman && gestureLeft <= 0f)
                {
                    gestureLeft = dt;
                    gesture.SetSpeed(0f);
                }
                if (gestureLoop && gesture.GetTime() >= loopTo)
                    gesture.SetTime(loopFrom + (gesture.GetTime() - loopFrom) % (loopTo - loopFrom));
                float target = gestureLeft > 0f ? 1f : 0f;
                gestureWeight = Mathf.MoveTowards(gestureWeight, target, dt / Blend);
                if (gestureWeight >= 1f) DropFading();
                Weigh();
                if (gestureLeft <= 0f && gestureWeight <= 0f)
                {
                    graph.Disconnect(mixer, 1);
                    gesture.Destroy();
                    DropFading();
                }
            }

            lookWeight = Mathf.MoveTowards(lookWeight, looking ? 1f : 0f, dt / .4f);
        }

        // Depois da animação: a cabeça e o pescoço dividem o giro até o alvo, dentro de limites naturais.
        private void LateUpdate()
        {
            Settle();
            PlaceFeet();
            Lean();
            LeanToRow();
            TurnHead();
            UseBook();
            OfferHand();
            CarryRider();
            UseArms();
            Convulse();
            Strike();
            // Depois dos braços, para o objeto não ficar um quadro atrás das mãos.
            Carry();
            AdvanceLeap();
            RowOars();
        }

        // Começa em descanso, com as pás fora da água.
        private float rowTime = StrokeSeconds * .66f;
        private float rowLeft, hugLeft, hugWeight, sleeveLeft, sleeveWeight, glowTime, glowSeconds;
        private CinematicActor hugged;
        private Vector3 backOutward;
        private int leanFrame = -1;
        private bool aboard, onBench;
        private Light glow;
        private Material[] lit;

        /// <summary>A bordo, o giro é relativo ao barco: só o barco vira o corpo.</summary>
        /// <param name="bench">Sentado num banco do barco do pescador: os pés vão ao assoalho dele.</param>
        private bool cabinDeck;

        public void Board(bool bench = false)
        {
            aboard = true;
            onBench = bench;
            cabinDeck = bench && transform.parent != null && transform.parent.GetComponentInChildren<CabinBoat>() != null;
        }

        internal void Disembark() => aboard = onBench = false;

        public void Row(float seconds) => rowLeft = seconds;

        public void Hug(CinematicActor other, float seconds)
        {
            hugged = other;
            hugLeft = other != null ? seconds : 0f;
        }

        public void Sleeve(float seconds) => sleeveLeft = seconds;

        /// <summary>Luz rosa que cresce, pulsa e se apaga.</summary>
        public void Glow(float seconds)
        {
            glowSeconds = Mathf.Max(seconds, .01f);
            glowTime = 0f;
            if (glow != null) return;
            glow = new GameObject("Brilho").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.up * .25f;
            glow.color = new Color(1f, .45f, .72f);
            glow.range = 1.7f;
            var parts = new System.Collections.Generic.List<Material>();
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
                foreach (Material material in part.materials)
                {
                    material.EnableKeyword("_EMISSION");
                    parts.Add(material);
                }
            lit = parts.ToArray();
        }

        private void UseArms()
        {
            float dt = Time.deltaTime;
            if (glow != null)
            {
                // No auge do brilho, quem recebe o lagarto volta a si.
                if (glowTime < glowSeconds * .5f && glowTime + dt >= glowSeconds * .5f) HitStop.Hold(.12f);
                glowTime += dt;
                float t = Mathf.Clamp01(glowTime / glowSeconds);
                float power = Mathf.Sin(t * Mathf.PI) * (.85f + .15f * Mathf.Sin(glowTime * 9f));
                glow.intensity = 1.5f * power;
                foreach (Material material in lit)
                    if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", glow.color * (1.6f * power));
            }
            if (leftHand == null || rightHand == null || leftArm == null || rightArm == null) return;
            // As mãos acompanham o que pousam e só então baixam.
            showWeight = Mathf.MoveTowards(showWeight, showing && (putSeconds <= 0f || putTime < putSeconds) ? 1f : 0f, dt / .4f);
            if (showWeight > 0f && hugWeight < 1f)
            {
                float raise = Mathf.SmoothStep(0f, 1f, showWeight);
                Vector3 middle = presentingFish ? Chest(0f, -.16f, .79f) : Chest(0f, -.42f, .74f);
                Quaternion facing = transform.rotation;
                if (putSeconds > 0f && held != null)
                {
                    float down = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(putTime / putSeconds));
                    middle = Vector3.Lerp(putFrom, putTo, down) - facing * heldOffset;
                }
                Grip(true, middle, facing, raise);
                Grip(false, middle, facing, raise);
            }
            if (hugWeight > 0f && hugged != null)
            {
                float weight = Mathf.SmoothStep(0f, 1f, hugWeight);
                Embrace(true, weight);
                Embrace(false, weight);
            }
            sleeveLeft -= dt;
            sleeveWeight = Mathf.MoveTowards(sleeveWeight, sleeveLeft > 0f ? 1f : 0f, dt / .5f);
            if (sleeveWeight <= 0f) return;
            float ease = Mathf.SmoothStep(0f, 1f, sleeveWeight);
            // A mão direita cruza o peito e vai e vem sobre a manga esquerda, onde se amarra a tira.
            Vector3 cuff = Vector3.Lerp(leftArm.position, leftHand.parent.position, .62f + .08f * Mathf.Sin(Time.time * 3.5f));
            Vector3 wrist = cuff + transform.forward * .1f + transform.right * .07f;
            HandPose.Reach(rightArm, rightHand.parent, rightHand,
                Vector3.Lerp(rightHand.position, wrist, ease) + transform.forward * (.24f * Mathf.Sin(ease * Mathf.PI)),
                transform.right * .7f - transform.up);
            HandPose.Turn(animator, false, -transform.right + transform.up * .15f, transform.forward, ease);
            HandPose.Curl(animator, false, 30f * ease, 35f * ease);
        }

        // O pulso contorna o tronco do outro até onde o braço alcança, sempre por fora da roupa, e a mão segue a curva das costas.
        private void Embrace(bool left, float weight)
        {
            const float Across = .23f, Deep = .185f;
            Transform arm = left ? leftArm : rightArm, hand = left ? leftHand : rightHand;
            Vector3 side = left ? -transform.right : transform.right;
            Vector3 center = hugged.animator.GetBoneTransform(HumanBodyBones.Chest).position + Vector3.up * (left ? -.06f : .04f);
            float reach = .97f * ((hand.parent.position - arm.position).magnitude + (hand.position - hand.parent.position).magnitude);
            Vector3 Wrist(float turn) => center + transform.forward * (Mathf.Cos(turn) * Deep) + side * (Mathf.Sin(turn) * Across);
            float near = 40f * Mathf.Deg2Rad, far = 100f * Mathf.Deg2Rad;
            for (int i = 0; i < 8; i++)
            {
                float middle = (near + far) * .5f;
                if ((Wrist(middle) - arm.position).magnitude > reach) near = middle;
                else far = middle;
            }
            Vector3 outward = (transform.forward * (Mathf.Cos(far) * Across) + side * (Mathf.Sin(far) * Deep)).normalized;
            Vector3 along = (transform.forward * (Mathf.Sin(far) * Deep) - side * (Mathf.Cos(far) * Across)).normalized;
            HandPose.Reach(arm, hand.parent, hand, Vector3.Lerp(hand.position, Wrist(far), weight), side + Vector3.down * .3f);
            HandPose.Turn(animator, left, along - side * .35f + Vector3.up * .15f, outward, weight);
            if (!left) backOutward = outward;
        }

        /// <param name="barAfter">Passado esse tempo, a palma oferecida gira e barra a passagem.</param>
        public void Offer(Vector3 point, float seconds, float barAfter = 0f)
        {
            offerPoint = point;
            offerLeft = seconds;
            barLeft = barAfter;
            barring = barAfter > 0f;
        }

        // A palma fica no ponto pedido, virada para cima, com o cotovelo para fora.
        private void OfferHand()
        {
            if (rightHand == null || rightArm == null) return;
            offerLeft -= Time.deltaTime;
            offerWeight = Mathf.MoveTowards(offerWeight, offerLeft > 0f ? 1f : 0f, Time.deltaTime / .6f);
            if (offerWeight <= 0f) return;
            float weight = Mathf.SmoothStep(0f, 1f, offerWeight);
            Vector3 fingers = Vector3.ProjectOnPlane(offerPoint - rightArm.position, Vector3.up).normalized;
            if (fingers == Vector3.zero) fingers = transform.forward;
            Vector3 wrist = offerPoint - fingers * HandPose.Palm(animator, false);
            HandPose.Reach(rightArm, rightHand.parent, rightHand, Vector3.Lerp(rightHand.position, wrist, weight),
                transform.right - transform.up * .4f - transform.forward * .5f);
            Vector3 forearm = (rightHand.position - rightHand.parent.position).normalized;
            Vector3 reach = (fingers + forearm * .6f).normalized;
            if (barring)
            {
                barLeft -= Time.deltaTime;
                float turn = Mathf.SmoothStep(0, 1, -barLeft / .5f);
                Quaternion palm = Quaternion.Slerp(Quaternion.LookRotation(reach, Vector3.down),
                    Quaternion.LookRotation(Vector3.up + reach * .24f, -reach), turn);
                HandPose.Turn(animator, false, palm * Vector3.forward, palm * Vector3.up, weight);
                HandPose.Curl(animator, false, 4, 6);
            }
            else HandPose.Turn(animator, false, reach, Vector3.down, weight);
        }

        /// <summary>Um animal pequeno sobe da posição dele até a mão, segue pelo braço e para no ombro.</summary>
        public void Lift(Transform animal, float seconds)
        {
            if (rightHand == null || rightArm == null) return;
            rider = animal;
            riderFrom = animal.position;
            riderFacing = animal.forward;
            riderSeconds = Mathf.Max(seconds, .01f);
            riderTime = 0f;
        }

        // Depois do braço: o caminho segue os ossos do quadro atual, mesmo com a mão se erguendo.
        private void CarryRider()
        {
            if (rider == null) return;
            riderTime += Time.deltaTime;
            float progress = riderTime / riderSeconds;
            if (progress >= 1f)
            {
                ShoulderPerch.Attach(animator, rider);
                rider = null;
                return;
            }
            // O braço faz de ponte até ele chegar ao ombro.
            float bridge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, .4f, progress)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.8f, 1f, progress)));
            if (bridge > 0f)
            {
                HandPose.Reach(rightArm, rightHand.parent, rightHand, Vector3.Lerp(rightHand.position, Chest(.38f, -.3f, .66f), bridge),
                    transform.right * .6f - transform.up);
                HandPose.Turn(animator, false, transform.forward + (rightHand.position - rightHand.parent.position).normalized, Vector3.down, bridge);
            }
            ShoulderPerch.Pose(animator, out Vector3 perch, out Quaternion rest);
            Vector3 palm = Vector3.Lerp(rightHand.position, animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position, .6f);
            // Um ponto atrás do começo e outro à frente do fim, para o corpo inteiro caber no caminho.
            riderPath[0] = riderFrom - riderFacing * BodyHalf;
            riderPath[1] = riderFrom;
            riderPath[2] = palm + Vector3.up * .03f;
            // Pelo lado de fora do braço, para não cruzar o rosto.
            riderPath[3] = rightHand.parent.position + Vector3.up * .06f + transform.right * .05f;
            riderPath[4] = perch;
            riderPath[5] = perch + rest * Vector3.forward * BodyHalf;
            float size = Mathf.Lerp(1f, ShoulderPerch.Scale, Mathf.SmoothStep(0f, 1f, progress * 1.3f));
            float along = 1f + progress * 3f;
            Vector3 center = Along(along);
            // Anca e cabeça andam sobre a mesma linha: ele se dobra da pedra para a mão em vez de voar até ela.
            float reach = .22f * size / Mathf.Max(.1f, Vector3.Distance(Along(along - .2f), Along(along + .2f)) / .4f);
            Vector3 rear = Along(along - reach), front = Along(along + reach);
            float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.85f, 1f, progress));
            Quaternion facing = (front - rear).sqrMagnitude > 1e-6f ? Quaternion.LookRotation(front - rear, Vector3.up) : rest;
            rider.SetPositionAndRotation(Vector3.Lerp((rear + front) * .5f, center, settle), Quaternion.Slerp(facing, rest, settle));
            rider.localScale = Vector3.one * size;
        }

        private CinematicActor leapHost;
        private Vector3 leapFrom, leapTo;
        private Quaternion leapFacing;
        private float leapTime, leapSeconds, leapSize;

        /// <summary>O próprio animal salta, em arco, para outro ombro ou para o chão.</summary>
        public void Leap(CinematicActor host, Vector3 ground, float seconds)
        {
            leapHost = host;
            leapFrom = transform.position;
            leapFacing = transform.rotation;
            leapSize = transform.lossyScale.x;
            leapTo = ground;
            leapSeconds = Mathf.Max(seconds, .01f);
            leapTime = 0f;
            transform.SetParent(null, true);
        }

        private void AdvanceLeap()
        {
            if (leapSeconds <= 0f) return;
            leapTime += Time.deltaTime;
            float progress = Mathf.Clamp01(leapTime / leapSeconds);
            Vector3 goal = leapTo;
            Vector3 way = Vector3.ProjectOnPlane(leapTo - leapFrom, Vector3.up);
            Quaternion rest = way.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(way) : leapFacing, flight = rest;
            if (leapHost != null)
            {
                ShoulderPerch.Pose(leapHost.animator, out goal, out rest);
                // Voa de frente para onde vai e só se ajeita ao pousar.
                way = Vector3.ProjectOnPlane(goal - leapFrom, Vector3.up);
                flight = way.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(way) : rest;
            }
            float arc = Mathf.Sin(progress * Mathf.PI) * (leapHost != null ? .22f : .05f);
            Vector3 position = Vector3.Lerp(leapFrom, goal, progress);
            // Para o chão, a queda acelera; para outro ombro, o arco basta.
            if (leapHost == null) position.y = Mathf.Lerp(leapFrom.y, goal.y, progress * progress);
            float size = Mathf.Lerp(leapSize, leapHost != null ? ShoulderPerch.Scale : 1f, progress);
            transform.SetPositionAndRotation(position + Vector3.up * arc, Quaternion.Slerp(Quaternion.Slerp(leapFacing, flight, progress * 4f), rest, Mathf.InverseLerp(.7f, 1f, progress)) *
                Quaternion.Euler(-28f * Mathf.Cos(progress * Mathf.PI) * Mathf.Sin(progress * Mathf.PI) * 2f, 0f, 0f));
            transform.localScale = Vector3.one * size;
            if (progress < 1f) return;
            leapSeconds = 0f;
            yawFrom = yawTo = transform.eulerAngles.y;
            if (leapHost != null) ShoulderPerch.Attach(leapHost.animator, transform);
        }

        private Vector3 Along(float t)
        {
            t = Mathf.Clamp(t, 0f, riderPath.Length - 1.001f);
            int leg = (int)t;
            return Curve(riderPath[Mathf.Max(leg - 1, 0)], riderPath[leg], riderPath[leg + 1],
                riderPath[Mathf.Min(leg + 2, riderPath.Length - 1)], t - leg);
        }

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2f * b + (c - a) * t +
            (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        // Alguns clipes ajoelham acima do chão: o corpo desce até o joelho, o pé ou a ponta do pé encostar.
        private void Settle()
        {
            if (!animator.isHuman) return;
            const float Knee = .075f, Slack = .02f;
            float gap = float.MaxValue;
            void Lowest(HumanBodyBones bone, float height)
            {
                Transform part = animator.GetBoneTransform(bone);
                if (part != null) gap = Mathf.Min(gap, part.position.y - transform.position.y - height);
            }
            Lowest(HumanBodyBones.LeftFoot, ankleHeight);
            Lowest(HumanBodyBones.RightFoot, ankleHeight);
            Lowest(HumanBodyBones.LeftToes, toeHeight);
            Lowest(HumanBodyBones.RightToes, toeHeight);
            Lowest(HumanBodyBones.LeftLowerLeg, Knee);
            Lowest(HumanBodyBones.RightLowerLeg, Knee);
            if (gap <= Slack || gap > 1f) return;
            animator.GetBoneTransform(HumanBodyBones.Hips).position += Vector3.down * (gap - Slack);
        }

        private float Height(HumanBodyBones left, HumanBodyBones right)
        {
            Transform a = animator.GetBoneTransform(left), b = animator.GetBoneTransform(right);
            return a == null || b == null ? 0f : Mathf.Min(a.position.y, b.position.y) - transform.position.y;
        }

        private void TurnHead()
        {
            if (head == null || lookWeight <= 0f) return;
            Vector3 target = bowed ? head.position + transform.forward - transform.up * .7f : lookRole != null
                ? (lookRole.GetComponent<CinematicActor>() is { } other ? other.Head.position : lookRole.position + Vector3.up * 1.5f)
                : lookPoint;
            Vector3 direction = target - head.position;
            if (direction.sqrMagnitude < .01f) return;
            Vector3 local = Quaternion.Inverse(transform.rotation) * direction.normalized;
            float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -MaxYaw, MaxYaw);
            float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg, -MaxPitch, MaxPitch);
            Quaternion turn = transform.rotation * Quaternion.Euler(pitch, yaw, 0f) * Quaternion.Inverse(transform.rotation);
            if (neck != null) neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, .4f * lookWeight) * neck.rotation;
            Quaternion rest = neck != null ? Quaternion.Slerp(Quaternion.identity, turn, .6f) : turn;
            head.rotation = Quaternion.Slerp(Quaternion.identity, rest, lookWeight) * head.rotation;
        }

        private float trembleSeconds, trembleTime, screamLeft, fury;

        /// <summary>O corpo começa a falhar e piora até o grito.</summary>
        public void Tremble(float seconds)
        {
            trembleSeconds = Mathf.Max(seconds, .01f);
            trembleTime = 0f;
        }

        public void Scream(float seconds)
        {
            if (trembleSeconds <= 0f) Tremble(.01f);
            screamLeft = seconds;
        }

        // Depois do olhar e dos braços: o tremor passa por cima de tudo o que a cena pediu.
        private void Convulse()
        {
            if (trembleSeconds <= 0f || !animator.isHuman) return;
            float dt = Time.deltaTime;
            trembleTime += dt;
            screamLeft -= dt;
            // O grito sobe de um golpe e vai embora devagar.
            fury = Mathf.MoveTowards(fury, screamLeft > 0f ? 1f : 0f, dt / (screamLeft > 0f ? .16f : .9f));
            float ramp = Mathf.Clamp01(trembleTime / trembleSeconds);
            PossessedBody.Pose(animator, transform, Mathf.SmoothStep(0f, 1f, fury), Mathf.Max(fury, .65f * ramp * ramp), 0f);
        }

        private Material shadow;

        /// <summary>Só o contorno: quem olha vê alguém, mas não quem.</summary>
        public void Shroud()
        {
            if (shadow != null) return;
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
            {
                Material[] worn = part.sharedMaterials;
                if (worn.Length == 0 || worn[0] == null) continue;
                // O mesmo preto do vulto da chegada.
                if (shadow == null) shadow = new Material(worn[0]) { color = Color.black, mainTexture = null };
                for (int i = 0; i < worn.Length; i++) worn[i] = shadow;
                part.sharedMaterials = worn;
            }
        }

        private const float StrikeSeconds = .22f;
        private float stabSeconds, stabTime;

        /// <summary>A mão direita sobe devagar e desce de um golpe.</summary>
        public void Stab(float seconds)
        {
            stabSeconds = Mathf.Max(seconds, .01f);
            stabTime = 0f;
        }

        // Depois do tremor: o braço com a faca não se abre com o grito.
        private void Strike()
        {
            if (stabSeconds <= 0f || !animator.isHuman || rightArm == null || rightHand == null) return;
            stabTime += Time.deltaTime;
            float raise = Mathf.SmoothStep(0f, 1f, stabTime / stabSeconds), fall = Mathf.Clamp01((stabTime - stabSeconds) / StrikeSeconds);
            Vector3 up = transform.up, ahead = transform.forward, shoulder = rightArm.position;
            Vector3 high = shoulder + (up * .78f + ahead * .18f + transform.right * .1f) * armLength;
            Vector3 low = shoulder + (ahead * .88f - up * .2f - transform.right * .1f) * armLength;
            HandPose.Reach(rightArm, rightHand.parent, rightHand,
                Vector3.Lerp(Vector3.Lerp(rightHand.position, high, raise), low, fall * fall), transform.right + up * .2f);
        }

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
            if (shadow != null) Destroy(shadow);
            if (lit != null)
                foreach (Material material in lit) Destroy(material);
        }
    }
}
