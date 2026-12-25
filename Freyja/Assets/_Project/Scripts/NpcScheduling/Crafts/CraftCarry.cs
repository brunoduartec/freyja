using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>
    /// A caixa ou o cesto que um morador leva de um posto a outro (spec 245). As pernas seguem o passo; só os braços e a
    /// peça são daqui. Termina quando ele começa o trabalho seguinte ou para no caminho.
    /// </summary>
    internal sealed class CraftCarry
    {
        // Parado por mais que isto, ele já não está entregando nada.
        private const float Patience = 6f;
        private readonly CraftPose pose;
        private readonly Transform hips;
        private GameObject piece;
        private CraftMotion hold;
        private Transform actor;
        private Vector3 lastPosition;
        private readonly float[] place = new float[6];
        private float still, height;

        internal CraftCarry(Animator animator)
        {
            pose = new CraftPose(animator);
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        }

        internal bool IsActive => hold != null;

        /// <summary>De onde se medem as mãos: a carga sobe e desce com o quadril, na altura dele.</summary>
        internal static Vector3 Grip(float standing, float walking) => new Vector3(0f, Mathf.Lerp(standing, walking, .6f), 0f);

        internal void Begin(CraftMotion carrying, Transform body)
        {
            End();
            piece = CraftKit.Create(carrying.pieces[0].name, body);
            if (!piece) return;
            hold = carrying;
            actor = body;
            lastPosition = body.position;
            still = 0f;
            height = hips.position.y - body.position.y;
        }

        internal void End()
        {
            if (piece) Object.Destroy(piece);
            piece = null;
            hold = null;
        }

        internal void Apply(float deltaSeconds)
        {
            if (hold == null || !actor) return;
            still = (actor.position - lastPosition).sqrMagnitude > 1e-6f ? 0f : still + deltaSeconds;
            lastPosition = actor.position;
            if (still > Patience)
            {
                End();
                return;
            }
            Vector3 grip = Grip(height, hips.position.y - actor.position.y);
            pose.Apply(hold, actor, grip, 0f, 1f);
            CraftPiece part = hold.pieces[0];
            part.Path.Sample(0f, place);
            CraftKit.Place(piece.transform, actor.position + actor.rotation * (grip + new Vector3(place[0], place[1], place[2])),
                actor.rotation * Quaternion.Euler(place[3], place[4], place[5]), part.scale);
        }
    }
}
