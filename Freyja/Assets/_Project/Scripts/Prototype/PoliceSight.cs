using Freyja.NpcScheduling.Unity;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype
{
    internal sealed class PoliceSight
    {
        internal const float Range = 13f;
        private static readonly int Occluders = LayerMask.GetMask("Default", "CaisSolid", "Mina");
        private readonly RaycastHit[] hits = new RaycastHit[24];
        private readonly Transform player, first, second;

        internal PoliceSight(Transform player, Transform first, Transform second)
        {
            this.player = player;
            this.first = first;
            this.second = second;
        }

        internal bool Sees(Transform officer, Vector3 feet)
        {
            Vector3 offset = feet - officer.position;
            Vector3 horizontal = CompanionTrail.Flat(offset);
            if (offset.sqrMagnitude > Range * Range || Mathf.Abs(offset.y) > 3f) return false;
            if (horizontal.sqrMagnitude > 1.4f * 1.4f &&
                Vector3.Dot(horizontal.normalized, CompanionTrail.Flat(officer.forward).normalized) < .52f) return false;
            Vector3 eyes = officer.position + Vector3.up * 1.55f;
            return Clear(eyes, feet + Vector3.up * 1.35f) || Clear(eyes, feet + Vector3.up * .95f);
        }

        internal bool CanReach(Vector3 officer, Vector3 feet)
        {
            if ((officer - feet).sqrMagnitude > 1.15f * 1.15f || Mathf.Abs(officer.y - feet.y) > .65f) return false;
            return NavMesh.SamplePosition(feet, out var target, .55f, NavMesh.AllAreas) &&
                !NavMesh.Raycast(officer, target.position, out _, NavMesh.AllAreas) &&
                Clear(officer + Vector3.up * .8f, feet + Vector3.up * .8f);
        }

        internal bool Clear(Vector3 from, Vector3 to)
        {
            Vector3 towards = to - from;
            float length = towards.magnitude;
            int count = Physics.RaycastNonAlloc(from, towards.normalized, hits, length, Occluders, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                Transform part = hits[i].collider.transform;
                if (part.IsChildOf(first) || part.IsChildOf(second) || part.IsChildOf(player)) continue;
                // Os corpos animados dos moradores não escondem Nilo.
                // O colisor deles fica na raiz, acima do modelo animado.
                if (part.GetComponentInParent<Animator>() != null || part.GetComponentInParent<NpcActivityController>() != null) continue;
                return false;
            }
            return true;
        }
    }
}
