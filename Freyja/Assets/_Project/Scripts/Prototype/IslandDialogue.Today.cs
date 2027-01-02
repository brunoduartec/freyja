using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // Aba “Hoje”: o objetivo do dia e os próximos passos à esquerda; a acusação e os registros à direita.
    public sealed partial class IslandDialogue
    {
        private string DayGoal
        {
            get
            {
                if (StoryDay > Campaign.LastDay) return null;
                if (Cured(StoryDay)) return "Hoje ninguém morre.";
                string goal = StoryDay > 1 || Knows(EntryId.SunsetWarning) || RulesKnown
                    ? "Impedir a morte de hoje, antes de o sol baixar." : "Descobrir o que há de errado aqui.";
                return StoryDay > 1 || RulesKnown ? $"Dia {StoryDay} de {Campaign.LastDay}. {goal}" : goal;
            }
        }

        private void DrawToday(Rect left, Rect right)
        {
            GUILayout.BeginArea(left);
            DrawHeading("Hoje");
            notebookScroll = GUILayout.BeginScrollView(notebookScroll);
            if (DayGoal is string goal) GUILayout.Label(goal, paperBody);
            if (RulesKnown && StoryDay <= Campaign.LastDay && !Cured(StoryDay))
                GUILayout.Label("O lagarto rosa traz de volta quem acordou trocado. Na mão errada, ele foge.", paperMeta);
            GUILayout.Label("E entender o mistério da ilha.", paperMeta);
            List<string> steps = TodaySteps.Pick(PierObjective, leads.ConvertAll(lead => lead.Text));
            if (steps.Count > 0)
            {
                GUILayout.Space(10f);
                GUILayout.Label(steps.Count > 1 ? "Próximos passos" : "Próximo passo", paperMeta);
            }
            foreach (string step in steps)
            {
                GUILayout.Label(step, paperBody);
                int landmark = CitedLandmark(step);
                if (landmark >= 0)
                {
                    Rect row = GUILayoutUtility.GetRect(RecordWidth, 30f, GUILayout.ExpandWidth(false));
                    SmallButton(new Rect(row.x, row.y, 130f, 28f), "Ver no mapa", () => ShowOnMap(landmark));
                }
                GUILayout.Space(8f);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            GUILayout.BeginArea(right);
            detailScroll = GUILayout.BeginScrollView(detailScroll);
            DrawAccusations();
            DrawHeading("Registros recentes");
            for (int i = notebook.Count - 1; i >= 0; i--) DrawListed(notebook[i]);
            if (notebook.Count == 0) GUILayout.Label("Nenhum registro ainda.", paperBody);
            GUILayout.EndScrollView();
            if (pinnedEntry != null) DrawPinned();
            else if (CanAccuse) PaperAction(accusations.Current(StoryDay) != null ? "Mudar a acusação" : "Desconfiar de alguém", BeginAccusation);
            GUILayout.EndArea();
        }

        /// <summary>O primeiro lugar do mapa que o texto cita, ou -1.</summary>
        private static int CitedLandmark(string text)
        {
            foreach (string place in SpokenPlaces.Cited(text))
            {
                int landmark = System.Array.FindIndex(Landmarks, one => one.Name == place);
                if (landmark >= 0) return landmark;
            }
            return -1;
        }
    }
}
