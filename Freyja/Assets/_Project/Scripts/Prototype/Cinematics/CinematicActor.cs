using UnityEngine;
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
        private float offerLeft, offerWeight;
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
        }

        public void Look(Transform role, Vector3 point)
        {
            lookRole = role;
            lookPoint = point;
            looking = role != null || point != Vector3.zero;
            bowed = false;
        }

        public void Bow() => looking = bowed = true;

        public void Walk(Vector3 destination, float seconds)
        {
            walkFrom = transform.position;
            walkTo = destination;
            walkSeconds = Mathf.Max(seconds, .01f);
            walkTime = 0f;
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

        /// <summary>Leva o objeto entre as mãos, erguido à frente do peito, seja qual for o clipe.</summary>
        public void Show(Transform item, Vector3 offset, Quaternion rotation)
        {
            Hold(item, offset, rotation);
            showing = true;
            showWeight = 1f;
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
            putEnd = rotation;
            putSeconds = Mathf.Max(seconds, .01f);
            putTime = 0f;
        }

        public void HoldOar(Transform oar) => oars.Add(oar);

        // O punho do remo acompanha a mão; a forqueta, na borda do barco, é o eixo.
        private void MoveOars()
        {
            for (int i = 0; i < oars.Count && i < 2; i++)
            {
                if (oars[i] == null) continue;
                Vector3 pivot = transform.TransformPoint(new Vector3(i == 0 ? -.62f : .62f, .5f, .38f));
                Vector3 hand = (i == 0 ? leftHand : rightHand).position;
                oars[i].SetPositionAndRotation(pivot, Quaternion.LookRotation(pivot - hand, Vector3.up));
            }
        }

        private void Carry()
        {
            if (held == null || leftHand == null || rightHand == null) return;
            if (putSeconds > 0f)
            {
                putTime += Time.deltaTime;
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
            // Quem abraça segurando algo o deixa pender às costas do outro.
            if (showing && hugWeight > 0f && hugged != null)
            {
                float ease = Mathf.SmoothStep(0f, 1f, hugWeight);
                Vector3 back = (hugged.leftArm.position + hugged.rightArm.position) * .5f + transform.rotation * new Vector3(0f, .0f, .16f);
                held.SetPositionAndRotation(Vector3.Lerp(held.position, back, ease), Quaternion.Slerp(held.rotation, transform.rotation * Quaternion.Euler(0f, 180f, 0f), ease));
            }
            // Mãos que se juntam recolhem o pano; o objeto tem cerca de meio metro de largura.
            if (foldSeconds > 0f) held.localScale = new Vector3(Mathf.Clamp(across.magnitude / .5f, .55f, 1.3f), 1f, 1f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (walkTime < walkSeconds)
            {
                walkTime += dt;
                transform.position = Vector3.Lerp(walkFrom, walkTo, walkTime / walkSeconds);
            }
            if (turnTime < turnSeconds && !aboard)
            {
                turnTime += dt;
                float yaw = Mathf.Lerp(yawFrom, yawTo, Mathf.SmoothStep(0f, 1f, turnTime / turnSeconds));
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            if (gesture.IsValid())
            {
                gestureLeft -= dt;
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
            TurnHead();
            UseBook();
            OfferHand();
            CarryRider();
            UseArms();
            // Depois dos braços, para o objeto não ficar um quadro atrás das mãos.
            Carry();
            AdvanceLeap();
            MoveOars();
        }

        private float rowLeft, rowTime, hugLeft, hugWeight, sleeveLeft, sleeveWeight, glowTime, glowSeconds;
        private CinematicActor hugged;
        private bool aboard;
        private Light glow;
        private Material[] lit;

        /// <summary>A bordo, o giro é relativo ao barco: só o barco vira o corpo.</summary>
        public void Board() => aboard = true;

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
                glowTime += dt;
                float t = Mathf.Clamp01(glowTime / glowSeconds);
                float power = Mathf.Sin(t * Mathf.PI) * (.85f + .15f * Mathf.Sin(glowTime * 9f));
                glow.intensity = 1.5f * power;
                foreach (Material material in lit)
                    if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", glow.color * (1.6f * power));
            }
            if (leftHand == null || rightHand == null || leftArm == null || rightArm == null) return;
            if (rowLeft > 0f)
            {
                rowLeft -= dt;
                rowTime += dt;
                // Puxa ao peito, solta por baixo e volta à frente: um ciclo a cada 2,4 s.
                float phase = rowTime * 2f * Mathf.PI / 2.4f;
                Vector3 grip = new Vector3(0f, -.42f + .1f * Mathf.Sin(phase), .62f + .24f * Mathf.Cos(phase));
                Reach(leftHand, Chest(-.3f, grip.y, grip.z));
                Reach(rightHand, Chest(.3f, grip.y, grip.z));
                HandPose.Curl(animator, true, 45f, 60f);
                HandPose.Curl(animator, false, 45f, 60f);
            }
            // As mãos acompanham o que pousam e só então baixam.
            showWeight = Mathf.MoveTowards(showWeight, showing && (putSeconds <= 0f || putTime < putSeconds) ? 1f : 0f, dt / .4f);
            if (showWeight > 0f && hugWeight < 1f)
            {
                float raise = Mathf.SmoothStep(0f, 1f, showWeight);
                Reach(leftHand, Vector3.Lerp(leftHand.position, Chest(-.24f, -.42f, .74f), raise));
                Reach(rightHand, Vector3.Lerp(rightHand.position, Chest(.24f, -.42f, .74f), raise));
            }
            hugLeft -= dt;
            hugWeight = Mathf.MoveTowards(hugWeight, hugLeft > 0f && hugged != null ? 1f : 0f, dt / .7f);
            if (hugWeight > 0f && hugged != null)
            {
                float weight = Mathf.SmoothStep(0f, 1f, hugWeight);
                Vector3 back = (hugged.leftArm.position + hugged.rightArm.position) * .5f + transform.forward * .15f;
                Vector3 left = back - transform.right * .1f + Vector3.down * .16f, right = back + transform.right * .1f + Vector3.down * .04f;
                HandPose.Reach(leftArm, leftHand.parent, leftHand, Vector3.Lerp(leftHand.position, left, weight), -transform.right);
                HandPose.Reach(rightArm, rightHand.parent, rightHand, Vector3.Lerp(rightHand.position, right, weight), transform.right);
                HandPose.Turn(animator, true, transform.right * .8f + Vector3.up * .3f, transform.forward, weight);
                HandPose.Turn(animator, false, -transform.right * .8f + Vector3.up * .3f, transform.forward, weight);
            }
            sleeveLeft -= dt;
            sleeveWeight = Mathf.MoveTowards(sleeveWeight, sleeveLeft > 0f ? 1f : 0f, dt / .5f);
            if (sleeveWeight <= 0f) return;
            float ease = Mathf.SmoothStep(0f, 1f, sleeveWeight);
            // A mão direita cruza o peito e vai e vem sobre a manga esquerda, onde se amarra a tira.
            Vector3 cuff = Vector3.Lerp(leftArm.position, leftHand.parent.position, .62f + .08f * Mathf.Sin(Time.time * 3.5f));
            Vector3 wrist = cuff + transform.forward * .1f + transform.right * .07f;
            HandPose.Reach(rightArm, rightHand.parent, rightHand, Vector3.Lerp(rightHand.position, wrist, ease),
                transform.right * .7f - transform.up);
            HandPose.Turn(animator, false, -transform.right + transform.up * .15f, transform.forward, ease);
            HandPose.Curl(animator, false, 30f * ease, 35f * ease);
        }

        public void Offer(Vector3 point, float seconds)
        {
            offerPoint = point;
            offerLeft = seconds;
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
            HandPose.Turn(animator, false, fingers, Vector3.down, weight);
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
            ShoulderPerch.Pose(animator, out Vector3 perch, out Quaternion rest);
            Vector3 palm = Vector3.Lerp(rightHand.position, animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position, .6f);
            // Um ponto atrás do começo e outro à frente do fim, para o corpo inteiro caber no caminho.
            riderPath[0] = riderFrom - riderFacing * BodyHalf;
            riderPath[1] = riderFrom;
            riderPath[2] = palm + Vector3.up * .03f;
            // Pelo lado de fora do braço, para não cruzar o rosto.
            riderPath[3] = rightHand.parent.position + Vector3.up * .05f + transform.right * .1f;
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
            Quaternion rest = way.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(way) : leapFacing;
            if (leapHost != null) ShoulderPerch.Pose(leapHost.animator, out goal, out rest);
            float arc = Mathf.Sin(progress * Mathf.PI) * (leapHost != null ? .22f : .05f);
            Vector3 position = Vector3.Lerp(leapFrom, goal, progress);
            // Para o chão, a queda acelera; para outro ombro, o arco basta.
            if (leapHost == null) position.y = Mathf.Lerp(leapFrom.y, goal.y, progress * progress);
            float size = Mathf.Lerp(leapSize, leapHost != null ? ShoulderPerch.Scale : 1f, progress);
            transform.SetPositionAndRotation(position + Vector3.up * arc, Quaternion.Slerp(leapFacing, rest, progress * 1.6f));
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

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
            if (lit != null)
                foreach (Material material in lit) Destroy(material);
        }
    }
}
