using System;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>Quem mora em cada casa e quando Nilo pode entrar nela. O que não está na tabela é público.</summary>
    internal static class HouseAccess
    {
        // A chave é o BuildingReveal.DisplayName. Levantado no Editor; os moradores vêm do GDD.
        internal static readonly IReadOnlyDictionary<string, string[]> Residents =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["Casa de Amélia Faria"] = new[] { "Amélia Faria", "Sara Faria", "Tomás Faria" },
                ["Casa de Artur Marçal"] = new[] { "Artur Marçal", "Rosa Marçal", "Caio Marçal" },
                ["Casa de Cecília Moura"] = new[] { "Cecília Moura" },
                ["Casa de Joaquim"] = new[] { "Joaquim Neves" },
                ["Casa de Raul Marçal"] = new[] { "Raul Marçal", "Nina Marçal" },
                ["Casa de Teresa Faria"] = new[] { "Teresa Faria", "Clara Faria" },
                ["Casa dos Batista"] = new[] { "Ivo Batista", "Helena Batista", "Luana Batista" },
                ["Casa dos Costa"] = new[] { "Inês Costa", "Marina Costa" },
                ["Casa dos Gomes"] = new[] { "Vítor Gomes", "André Gomes" },
                ["Casa dos Neves"] = new[] { "Elisa Neves", "Mauro Neves", "Duda Neves" },
                ["Casa dos Nogueira"] = new[] { "Bento Nogueira", "Joana Nogueira", "Rita Nogueira" },
                ["Casa dos Pires"] = new[] { "Nuno Pires", "Lídia Pires", "Bia Pires" },
                ["Casa dos Seixas"] = new[] { "Dalva Seixas", "Osvaldo Seixas" }
            };

        /// <summary>A casa em que esta pessoa mora, ou nulo.</summary>
        internal static string HomeOf(string person)
        {
            foreach (var (house, people) in Residents)
                if (person != null && Array.IndexOf(people, person) >= 0) return house;
            return null;
        }

        internal static bool IsPrivate(string house) => house != null && Residents.ContainsKey(house);

        internal static bool SameHouse(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        /// <summary>Basta conhecer um morador. Sem nenhum vivo, não há mais a quem pedir.</summary>
        internal static bool IsOpen(string house, Func<string, bool> met, Func<string, bool> dead)
        {
            if (house == null || !Residents.TryGetValue(house, out string[] people)) return true;
            bool anyoneAlive = false;
            foreach (string person in people)
            {
                if (met(person)) return true;
                anyoneAlive |= !dead(person);
            }
            return !anyoneAlive;
        }

        /// <summary>Só a passagem de fora para dentro é barrada: quem já está dentro nunca fica preso.</summary>
        internal static bool Bars(string from, string to, Func<string, bool> open) =>
            to != null && !SameHouse(from, to) && !open(to);

        /// <summary>Do passo barrado, sobra o que corre ao longo da fachada.</summary>
        internal static Vector3 Slide(Vector3 from, Vector3 to, Quaternion house, Func<Vector3, bool> barred)
        {
            Vector3 step = Quaternion.Inverse(house) * new Vector3(to.x - from.x, 0f, to.z - from.z);
            var first = new Vector3(step.x, 0f, 0f);
            var second = new Vector3(0f, 0f, step.z);
            if (Mathf.Abs(step.z) > Mathf.Abs(step.x)) (first, second) = (second, first);
            // Primeiro o eixo em que Nilo mais anda: rente à fachada, é o dela.
            foreach (Vector3 part in new[] { first, second })
            {
                Vector3 spot = from + house * part;
                spot.y = to.y;
                if (part.sqrMagnitude > 0f && !barred(spot)) return spot;
            }
            return new Vector3(from.x, to.y, from.z);
        }
    }
}
