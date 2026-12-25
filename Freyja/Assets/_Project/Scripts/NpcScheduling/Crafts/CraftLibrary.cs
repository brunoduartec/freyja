using System;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>Os gestos de ofício de Resources/Oficios/gestos.json, por posto.</summary>
    internal static class CraftLibrary
    {
        private const string Path = "Oficios/gestos";

        [Serializable]
        internal sealed class Document
        {
            public CraftPost[] posts;
            public CraftMotion[] motions;
        }

        private static CraftPost[] posts;
        private static readonly Dictionary<string, CraftMotion> motions = new Dictionary<string, CraftMotion>(StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Forget()
        {
            posts = null;
            motions.Clear();
        }

        internal static bool TryFind(string post, string activity, string npcId, out CraftPost place, out CraftMotion motion)
        {
            place = null;
            motion = null;
            if (posts == null) Load();
            foreach (CraftPost candidate in posts)
            {
                if (candidate.post != post || Differs(candidate.activity, activity) || Differs(candidate.npc, npcId)) continue;
                // O gesto de um morador vence o gesto geral do posto.
                if (place == null || !string.IsNullOrEmpty(candidate.npc)) place = candidate;
            }
            return place != null && motions.TryGetValue(place.craft, out motion);
        }

        /// <summary>Onde fica a superfície de trabalho de um posto, a partir da pose.</summary>
        internal static bool TryFindWork(string post, out Vector3 work)
        {
            if (posts == null) Load();
            CraftPost place = Array.Find(posts, candidate => candidate.post == post);
            work = place?.Work ?? Vector3.zero;
            return place != null;
        }

        internal static bool TryGet(string id, out CraftMotion motion)
        {
            if (posts == null) Load();
            return motions.TryGetValue(id, out motion);
        }

        private static bool Differs(string wanted, string value) => !string.IsNullOrEmpty(wanted) && wanted != value;

        private static void Load()
        {
            posts = Array.Empty<CraftPost>();
            var text = Resources.Load<TextAsset>(Path);
            if (!text)
            {
                Debug.LogError("Gestos de ofício ausentes: Resources/" + Path + ".json. Os moradores usam só os clipes.");
                return;
            }
            Document document = JsonUtility.FromJson<Document>(text.text);
            foreach (CraftMotion motion in document.motions)
            {
                try
                {
                    motion.Prepare();
                    motions[motion.id] = motion;
                }
                catch (Exception problem)
                {
                    Debug.LogError("Gesto de ofício '" + motion.id + "' recusado: " + problem.Message);
                }
            }
            posts = document.posts;
        }
    }
}
