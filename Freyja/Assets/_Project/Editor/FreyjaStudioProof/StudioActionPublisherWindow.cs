using System;
using System.Linq;
using Freyja.Studio.Actions;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    // Janela mínima do publicador (spec 115, T009): escolhe ação da biblioteca, ID, modelo e capability;
    // mostra o planejamento (diff ou motivo) e só grava ao confirmar.
    public sealed class StudioActionPublisherWindow : EditorWindow
    {
        private static readonly string[] Templates = { "in_place", "at_slot" };
        private int actionIndex, templateIndex;
        private string activityId = "studio_", capability = "sit";
        private PublishPlan plan;
        private Vector2 scroll;

        [MenuItem("Freyja/Studio Proof/Publicar ação como atividade")]
        private static void Open() => GetWindow<StudioActionPublisherWindow>("Publicar ação");

        private void OnGUI()
        {
            // Só lê: criar o asset fica para o importador, nunca dentro do OnGUI.
            StudioActionLibrary library = AssetDatabase.LoadAssetAtPath<StudioActionLibrary>(StudioProofActionImporter.LibraryPath);
            System.Collections.Generic.IReadOnlyList<StudioAction> actions = library ? library.Actions : Array.Empty<StudioAction>();
            if (actions.Count == 0)
            {
                EditorGUILayout.HelpBox("A biblioteca não tem ações importadas. Importe uma ação v4 antes de publicar.", MessageType.Info);
                return;
            }

            actionIndex = Mathf.Clamp(actionIndex, 0, actions.Count - 1);
            var labels = actions.Select(a => a.ActionId + " · rev " + a.Revision).ToArray();
            actionIndex = EditorGUILayout.Popup("Ação", actionIndex, labels);
            activityId = EditorGUILayout.TextField("ID da atividade", activityId);
            templateIndex = EditorGUILayout.Popup("Modelo", templateIndex, Templates);
            if (Templates[templateIndex] == "at_slot")
                capability = EditorGUILayout.TextField("Capability do slot", capability);

            if (GUILayout.Button("Planejar"))
            {
                StudioAction action = actions[actionIndex];
                var source = new PublishSource { ActionId = action.ActionId, Revision = action.Revision, UntilStop = action.IsLifecycle && action.RepeatMode == "until_stop",
                    Route = action.HasGoto ? new System.Collections.Generic.List<Freyja.Studio.Actions.StudioActionRouteStep>(action.Route()) : null };
                string activities = System.IO.File.ReadAllText(StudioActionPublisher.ActivitiesPath);
                string recipes = System.IO.File.ReadAllText(StudioActionPublisher.RecipesPath);
                plan = StudioActionPublisher.Plan(activities, recipes, source, activityId, Templates[templateIndex], capability);
            }

            if (plan == null) return;
            EditorGUILayout.LabelField("Estado", plan.Status + " · " + plan.Reason);
            if (!string.IsNullOrEmpty(plan.Diff))
                EditorGUILayout.HelpBox(plan.Diff, MessageType.None);

            using (new EditorGUI.DisabledScope(!plan.Writes))
            {
                if (GUILayout.Button("Confirmar e gravar"))
                {
                    StudioActionPublisher.Apply(plan, StudioActionPublisher.ActivitiesPath, StudioActionPublisher.RecipesPath);
                    AssetDatabase.Refresh();
                    ShowNotification(new GUIContent("Publicada: " + plan.ActivityId));
                    plan = null;
                }
            }
        }
    }
}
