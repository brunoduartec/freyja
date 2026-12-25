using System;
using System.IO;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// O arquivo da partida (spec 245). Grava num temporário e troca, guardando a versão anterior: uma queda no meio da
    /// gravação deixa sempre um dos dois inteiro.
    /// </summary>
    internal static class SaveFile
    {
        internal const int Version = 1;

        internal enum Found { Nothing, Good, Damaged, Unknown }

        private static string folder;

        /// <summary>Os testes trocam a pasta para não tocar na partida de quem joga. Nulo volta à do usuário.</summary>
        internal static string Folder
        {
            get => folder ?? Path.Combine(Application.persistentDataPath, "Partida");
            set => folder = value;
        }

        internal static string Current => Path.Combine(Folder, "partida.json");
        internal static string Previous => Path.Combine(Folder, "partida.anterior.json");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetFolder() => folder = null;

        /// <returns>Falso se o disco recusou; a partida anterior continua lá.</returns>
        internal static bool Write(SavedGame game)
        {
            string temporary = Current + ".tmp";
            try
            {
                game.Version = Version;
                Directory.CreateDirectory(Folder);
                File.WriteAllText(temporary, JsonUtility.ToJson(game));
                if (File.Exists(Current)) File.Replace(temporary, Current, Previous);
                else File.Move(temporary, Current);
                return true;
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("A partida não foi gravada: " + problem.Message);
                return false;
            }
        }

        /// <summary>Apaga a partida e a cópia. Só por escolha do jogador ou no fim da história.</summary>
        internal static bool Erase()
        {
            try
            {
                // A cópia sai primeiro: uma falha no meio não pode ressuscitar a partida mais antiga.
                foreach (string path in new[] { Previous, Current + ".tmp", Current })
                    if (File.Exists(path)) File.Delete(path);
                return true;
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("A partida guardada não foi apagada: " + problem.Message);
                return false;
            }
        }

        /// <summary>A partida guardada, ou nulo. Com o arquivo danificado, vale a cópia anterior.</summary>
        internal static SavedGame Read(out Found found)
        {
            SavedGame game = Open(Current, out found);
            // De uma versão desconhecida não se volta à cópia: seria perder progresso sem avisar.
            if (found is Found.Good or Found.Unknown) return game;
            SavedGame previous = Open(Previous, out Found older);
            if (older != Found.Good) return null;
            found = Found.Good;
            try
            {
                // Senão a próxima gravação guardaria o arquivo danificado como cópia.
                File.Copy(Previous, Current, true);
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("A cópia da partida não voltou ao lugar: " + problem.Message);
            }
            return previous;
        }

        private static SavedGame Open(string path, out Found found)
        {
            found = Found.Nothing;
            try
            {
                if (!File.Exists(path)) return null;
                found = Found.Damaged;
                var game = JsonUtility.FromJson<SavedGame>(File.ReadAllText(path));
                if (game == null || game.Version < 1) return null;
                if (game.Version != Version)
                {
                    found = Found.Unknown;
                    return null;
                }
                if (game.Day < 1 || game.Day > Campaign.LastDay || game.CalendarDay < 1 || !(game.Hour >= 0f && game.Hour < 24f))
                    return null;
                found = Found.Good;
                return game;
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or ArgumentException)
            {
                Debug.LogWarning("A partida guardada não pôde ser lida: " + problem.Message);
                return null;
            }
        }
    }
}
