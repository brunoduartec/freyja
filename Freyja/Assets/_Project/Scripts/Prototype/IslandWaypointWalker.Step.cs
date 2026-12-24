using UnityEngine;

namespace Freyja.Prototype
{
    // Entre a navegação e o posto faltam poucos passos (spec 245): perto demais para uma rota, longe demais para um salto.
    public sealed partial class IslandWaypointWalker
    {
        private const float StepSpeed = 1f, StepTurn = 260f, TurningPace = .55f;
        private const float StepReach = .03f, StepAngle = 4f;
        // Abaixo disso o passo é de lado, sem virar o corpo para onde vai.
        private const float SideStep = .35f;
        // Distância até a navegação que o agente ainda recupera sem que se note.
        private const float WarpReach = .12f;

        private Vector3 stepPosition, stepVelocity;
        private Quaternion stepRotation;
        private bool stepping, leavingPost;

        public bool IsStepping => stepping;

        /// <summary>Anda em linha reta até o ponto e termina exatamente nele. Falso quando já está lá.</summary>
        internal bool TryStepTo(Vector3 position, Quaternion rotation)
        {
            if (!isActiveAndEnabled || IsWalking || Following || !NeedsStep(position, rotation)) return false;
            BeginStep(position, rotation);
            return true;
        }

        internal void StopStep()
        {
            stepping = leavingPost = false;
            stepVelocity = Vector3.zero;
        }

        private bool NeedsStep(Vector3 position, Quaternion rotation) =>
            (position - transform.position).sqrMagnitude > StepReach * StepReach ||
            Quaternion.Angle(rotation, transform.rotation) > StepAngle;

        private void BeginStep(Vector3 position, Quaternion rotation)
        {
            stepPosition = position;
            stepRotation = rotation;
            stepVelocity = Vector3.zero;
            stepping = true;
        }

        /// <returns>Verdadeiro enquanto o passo comanda o corpo neste quadro.</returns>
        private bool UpdateStep()
        {
            if (!stepping) return false;
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f) return true;

            Vector3 way = stepPosition - transform.position;
            Vector3 flat = Flat(way);
            float left = flat.magnitude;
            bool walking = left > StepReach;
            // Vira para onde anda e só no fim assume a direção do posto.
            Quaternion facing = left > SideStep ? Quaternion.LookRotation(flat) : stepRotation;
            Quaternion before = transform.rotation;
            Quaternion turned = Quaternion.RotateTowards(before, facing, StepTurn * deltaTime);
            float pace = left > SideStep ? Mathf.Clamp01(Mathf.InverseLerp(120f, 30f, Quaternion.Angle(turned, facing))) : 1f;
            Vector3 moved = Vector3.MoveTowards(transform.position, stepPosition, StepSpeed * pace * deltaTime);
            transform.SetPositionAndRotation(moved, turned);
            movementDirection = walking ? flat / left : Vector3.zero;
            // Girando no lugar, os pés continuam pisando.
            float shown = Mathf.Max(StepSpeed * pace, Quaternion.Angle(before, turned) > .5f ? TurningPace : 0f);
            stepVelocity = turned * Vector3.forward * shown;

            bool there = (moved - stepPosition).sqrMagnitude < 1e-6f;
            if (leavingPost && there)
            {
                StopStep();
                if (!StartAgent(moved)) FinishMove(WaypointMoveStatus.Failed, lastReason);
            }
            else if (there && Quaternion.Angle(turned, stepRotation) < .1f)
            {
                transform.rotation = stepRotation;
                StopStep();
            }
            return true;
        }

        // Um posto pode ficar fora da navegação, junto ao banco ou atrás do balcão. A saída é andada, não saltada.
        private bool TryLeavePost(Vector3 start)
        {
            start += Vector3.up * agent.baseOffset;
            Vector3 gap = Flat(start - transform.position);
            if (gap.sqrMagnitude <= WarpReach * WarpReach) return false;
            Vector3 onward = path.corners.Length > 1 ? Flat(path.corners[1] - path.corners[0]) : gap;
            BeginStep(start, Quaternion.LookRotation(onward.sqrMagnitude > .0001f ? onward : gap));
            leavingPost = true;
            return true;
        }
    }
}
