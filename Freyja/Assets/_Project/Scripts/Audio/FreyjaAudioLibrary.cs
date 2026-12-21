using System;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Audio
{
    /// <summary>Clipes do jogo por nome. Preenchida por Freyja/Áudio/Atualizar biblioteca (spec 228).</summary>
    public sealed class FreyjaAudioLibrary : ScriptableObject
    {
        public const string ResourcePath = "Audio/FreyjaAudioLibrary";

        [Serializable]
        public sealed class Entry
        {
            public string key;
            public AudioClip[] clips;
        }

        [SerializeField] private List<Entry> entries = new();

        private Dictionary<string, AudioClip[]> lookup;

        public IReadOnlyList<Entry> Entries => entries;

        public void SetEntries(List<Entry> value)
        {
            entries = value;
            lookup = null;
        }

        /// <summary>Clipes de uma chave. "Gaivota" reúne Gaivota_1, Gaivota_2...</summary>
        public AudioClip[] Get(string key)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<string, AudioClip[]>(StringComparer.Ordinal);
                foreach (Entry entry in entries)
                    if (entry != null && !string.IsNullOrEmpty(entry.key)) lookup[entry.key] = entry.clips;
            }
            return key != null && lookup.TryGetValue(key, out AudioClip[] clips) ? clips : null;
        }
    }
}
