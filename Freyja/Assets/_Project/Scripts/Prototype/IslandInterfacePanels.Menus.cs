using System;
using System.Collections.Generic;
using Freyja.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.Prototype
{
    // Título, pausa, confirmação de saída e Configurações (spec 241).
    public sealed partial class IslandInterfacePanels
    {
        private enum Exit { NewGame, Restart, ToTitle, Quit }

        private string LeaveWarning
        {
            get
            {
                if (leaving == Exit.NewGame)
                    return saved != null ? "A partida guardada será apagada.\n" + saved.Label : found == SaveFile.Found.Unknown
                        ? "A partida guardada é de outra versão\ndo jogo e será apagada." : "A partida danificada será apagada.";
                bool finished = saves != null && saves.Finished;
                if (leaving == Exit.Restart)
                    return "Você volta ao começo da história." + (finished ? "" : "\nA partida guardada será apagada.");
                if (finished) return "A história chegou ao fim.\nNão há partida para continuar.";
                return saves != null && saves.LastSaved != null ? "Partida salva.\n" + saves.LastSaved
                    : "Esta partida ainda não foi salva.\nO que você fez até aqui se perde.";
            }
        }

        // Nada é apagado até o jogador confirmar um novo jogo.
        private string TitleWarning => found switch
        {
            SaveFile.Found.Damaged => "A partida guardada está danificada\ne não pode ser aberta.",
            SaveFile.Found.Unknown => "A partida guardada é de outra versão\ndo jogo e não pode ser aberta.",
            _ => null
        };
        private const float SubtitleMaximum = 1.4f;

        // Os índices 0, 1 e 2 já estão gravados em freyja.quality.
        private static readonly int[] QualityLevels = { 2, 3, 5, 0 };
        private static readonly string[] QualityNames = { "Baixa", "Média", "Alta", "Superleve" };

        private readonly List<(string Label, Action Choose)> menu = new();
        private readonly List<Vector2Int> resolutions = new();
        private Exit leaving;
        private int leaveOption;
        private int editorQuality = -1;
        private GUIStyle warning, settingName, settingValue, settingSection, sampleLine;

        private void ListMenu()
        {
            menu.Clear();
            if (panel == Panel.Title)
            {
                if (saved != null) menu.Add(("Continuar · " + saved.Label, () => saves.Continue(saved)));
                menu.Add(("Novo jogo", AskForNewGame));
                menu.Add(("Configurações", OpenSettings));
                menu.Add(("Sair", Application.Quit));
            }
            else if (panel == Panel.Pause)
            {
                menu.Add(("Continuar", () => Close(true)));
                menu.Add(("Configurações", OpenSettings));
                if (opening != null) menu.Add(("Reiniciar e ver abertura", () => AskToLeave(Exit.Restart)));
                menu.Add(("Sair para o título", () => AskToLeave(Exit.ToTitle)));
                menu.Add(("Sair do jogo", () => AskToLeave(Exit.Quit)));
            }
            else
            {
                menu.Add(("Voltar", GoBack));
                menu.Add((leaving switch
                {
                    Exit.NewGame => "Começar novo jogo",
                    Exit.Restart => "Reiniciar e ver abertura",
                    Exit.ToTitle => "Sair para o título",
                    _ => "Sair do jogo"
                }, Leave));
            }
        }

        private void AskForNewGame()
        {
            if (found == SaveFile.Found.Nothing) StartNewGame();
            else AskToLeave(Exit.NewGame);
        }

        private void StartNewGame()
        {
            Close(true);
            if (opening != null) opening.Play();
            if (saves != null) saves.Begin();
        }

        private void AskToLeave(Exit exit)
        {
            leaving = exit;
            leaveOption = focus.Focused;
            Show(Panel.Leave);
        }

        private void Leave()
        {
            if (leaving == Exit.Quit)
            {
                Application.Quit();
                return;
            }
            if (leaving is Exit.NewGame or Exit.Restart) SaveFile.Erase();
            if (leaving == Exit.NewGame)
            {
                StartNewGame();
                return;
            }
            restartIntoOpening = leaving == Exit.Restart;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        private void DrawMenu(float width, float height)
        {
            bool titleScreen = panel == Panel.Title, asking = panel == Panel.Leave;
            float age = titleScreen ? Time.unscaledTime - menuOpenedAt : 10f;
            if (titleScreen)
            {
                // A câmera chega ao enquadramento sob o escuro e a cena se abre em seguida.
                IslandUiArt.Fill(new Rect(0, 0, width, height), new Color(.026f, .038f, .05f, 1f - Ease(age, .45f, 1.6f)));
                IslandUiArt.SideShade(new Rect(0, 0, width * .42f, height), .42f * Ease(age, .6f, 1.2f));
            }
            else
            {
                // A vila pode estar clara atrás do texto; o aviso é mais largo que o menu e pede mais fundo.
                IslandUiArt.Fill(new Rect(0, 0, width, height), new Color(.026f, .038f, .05f, asking ? .55f : .3f));
                IslandUiArt.SideShade(new Rect(0, 0, width * .72f, height));
            }

            float left = 64f;
            float y = height * .15f;
            float shown = Ease(age, .9f, 1.1f);
            title.fontSize = asking ? 52 : 88;
            title.alignment = TextAnchor.LowerLeft;
            string heading = titleScreen ? "FREYJA" : !asking ? "Pausa" : leaving switch
            {
                Exit.NewGame => "Começar de novo?", Exit.Restart => "Recomeçar o dia 1?", Exit.ToTitle => "Sair para o título?", _ => "Sair do jogo?"
            };
            ShadowLabel(new Rect(left - 4, y + (1f - shown) * 10f, 560, 112), heading, title, shown);
            y += 112;
            IslandUiArt.Fill(new Rect(left, y, 208f * shown, 1.5f), Fade(Ivory, .75f * shown));
            y += 26;
            if (asking)
            {
                ShadowLabel(new Rect(left, y - 8f, 460, 64), LeaveWarning, warning, 1f);
                y += 72;
            }

            ListMenu();
            for (int i = 0; i < menu.Count; i++)
                DrawOption(new Rect(left, y + i * 46, titleScreen ? saved != null ? 420 : 230 : 340, 42), menu[i].Label, menu[i].Choose,
                    Ease(age, 1.3f + i * .14f, .7f));
            if (titleScreen && TitleWarning != null)
                ShadowLabel(new Rect(left, y + menu.Count * 46 + 14f, 460, 64), TitleWarning, warning, Ease(age, 1.9f, .7f));
        }

        // A opção destacada avança um pouco e ganha o traço azul; as outras ficam mais discretas.
        private void DrawOption(Rect row, string label, Action choose, float visible)
        {
            bool highlighted = focus.Add(row, choose);
            if (highlighted)
                IslandUiArt.Fill(new Rect(row.x, row.center.y, 13f * visible, 2f), Fade(IslandUiArt.Blue, visible));
            ShadowLabel(new Rect(row.x + (highlighted ? 22f : 0f), row.y, row.width, row.height), label, menuOption,
                visible * (highlighted ? 1f : .82f));
        }

        private void OpenSettings()
        {
            returnTo = panel;
            resolutions.Clear();
            foreach (Resolution mode in Screen.resolutions)
            {
                var size = new Vector2Int(mode.width, mode.height);
                if (size.x >= 1024 && !resolutions.Contains(size)) resolutions.Add(size);
            }
            var current = new Vector2Int(Screen.width, Screen.height);
            if (!resolutions.Contains(current)) resolutions.Add(current);
            resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            Show(Panel.Settings);
        }

        private void CloseSettings()
        {
            FreyjaAudio.SavePreferences();
            PlayerPrefs.SetFloat(VolumePreference, volume);
            PlayerPrefs.SetFloat(SubtitlePreference, SubtitleScale);
            PlayerPrefs.Save();
            Show(returnTo, 1);
        }

        private void DrawSettings(float width, float height)
        {
            var book = new Rect((width - 856) * .5f, (height - 530) * .5f, 856, 530);
            IslandUiArt.Page(book, true);
            const float column = 354f, tall = 76f;
            float left = book.x + 38, right = book.center.x + 34, y = book.y + 26;
            GUI.Label(new Rect(left, y, column, 48), "Configurações", paperHeading);

            y = Section(left, y + 66, column, "Som");
            y = Slider(new Rect(left, y, column, tall), "Volume geral", volume, 0f, 1f, value => AudioListener.volume = volume = value);
            y = Slider(new Rect(left, y, column, tall), "Música", FreyjaAudio.MusicVolume, 0f, 1f, value => FreyjaAudio.MusicVolume = value);
            y = Slider(new Rect(left, y, column, tall), "Ambiente", FreyjaAudio.AmbientVolume, 0f, 1f, value => FreyjaAudio.AmbientVolume = value);
            Slider(new Rect(left, y, column, tall), "Efeitos e interface", FreyjaAudio.EffectsVolume, 0f, 1f, value => FreyjaAudio.EffectsVolume = value);

            y = Section(right, book.y + 36, column, "Tela");
            bool full = Screen.fullScreenMode != FullScreenMode.Windowed;
            y = Choice(new Rect(right, y, column, 46), "Tela cheia", full ? "Sim" : "Não", _ => Screen.fullScreenMode =
                full ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
            y = Choice(new Rect(right, y, column, 46), "Resolução", $"{Screen.width} × {Screen.height}", ChangeResolution);
            y = Choice(new Rect(right, y, column, 46), "Qualidade", QualityNames[Quality], step => SetQuality(Quality + step));

            y = Section(right, y + 14, column, "Leitura");
            y = Slider(new Rect(right, y, column, tall), "Tamanho da legenda", SubtitleScale, 1f, SubtitleMaximum, value => SubtitleScale = value);
            // Mesmo corpo da fala na conversa, que é desenhada numa tela de 900 de largura.
            sampleLine.fontSize = Mathf.RoundToInt(15f * SubtitleScale * 10f / 9f);
            GUI.Label(new Rect(right + 8, y, column - 16, 62), "“Cuidado com a beirada. Ainda falta firmar umas pedras.”", sampleLine);
            DrawButton(new Rect(right + column - 150, book.yMax - 74, 150, 38), "Voltar", CloseSettings, true);
        }

        private float Section(float x, float y, float width, string name)
        {
            GUI.Label(new Rect(x, y, width, 30), name, settingSection);
            IslandUiArt.Fill(new Rect(x, y + 31, width, 1.5f), Fade(Focus, .55f));
            return y + 42;
        }

        private void MarkSetting(Rect row) => IslandUiArt.Fill(row, Fade(IslandUiArt.Blue, .3f));

        private float Slider(Rect row, string label, float value, float from, float to, Action<float> change)
        {
            // De 5 em 5 por cento, sempre em números redondos.
            if (focus.Add(row, null, direction => change(Mathf.Clamp((Mathf.Round(value * 20f) + direction) / 20f, from, to)))) MarkSetting(row);
            GUI.Label(new Rect(row.x + 8, row.y + 2, row.width - 80, 30), label, settingName);
            GUI.Label(new Rect(row.xMax - 78, row.y + 2, 70, 30), $"{Mathf.RoundToInt(value * 100)}%", settingValue);

            // Um risco de tinta, reforçado até o valor, com a marca do lápis em cima.
            var track = new Rect(row.x + 10, row.y + row.height - 22, row.width - 20, 2);
            float x = Mathf.Lerp(track.x, track.xMax, Mathf.InverseLerp(from, to, value));
            IslandUiArt.Fill(track, Fade(Ink, .4f));
            IslandUiArt.Fill(new Rect(track.x, track.y - 1, x - track.x, 4), Focus);
            IslandUiArt.Fill(new Rect(x - 4, track.y - 8, 8, 18), Ink);

            int id = GUIUtility.GetControlID(FocusType.Passive);
            Event current = Event.current;
            var grip = new Rect(track.x - 8, track.y - 14, track.width + 16, 30);
            EventType kind = current.GetTypeForControl(id);
            if (kind == EventType.MouseDown && current.button == 0 && grip.Contains(current.mousePosition)) GUIUtility.hotControl = id;
            if (GUIUtility.hotControl == id && kind is EventType.MouseDown or EventType.MouseDrag)
            {
                change(Mathf.Lerp(from, to, Mathf.InverseLerp(track.x, track.xMax, current.mousePosition.x)));
                current.Use();
            }
            else if (GUIUtility.hotControl == id && kind == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                current.Use();
            }
            return row.yMax;
        }

        private float Choice(Rect row, string label, string value, Action<int> change)
        {
            // A seta da esquerda vem antes na ordem dos cliques; no resto da linha, clicar avança.
            var previous = new Rect(row.xMax - 196, row.y, 34, row.height);
            if (GUI.Button(previous, GUIContent.none, GUIStyle.none)) change(-1);
            if (focus.Add(row, () => change(1), change)) MarkSetting(row);
            GUI.Label(new Rect(row.x + 8, row.y, row.width - 198, row.height), label, settingName);
            settingValue.alignment = TextAnchor.MiddleCenter;
            GUI.Label(previous, "‹", settingValue);
            GUI.Label(new Rect(previous.xMax, row.y, 128, row.height), value, settingValue);
            GUI.Label(new Rect(row.xMax - 34, row.y, 34, row.height), "›", settingValue);
            settingValue.alignment = TextAnchor.MiddleRight;
            return row.yMax;
        }

        private void ChangeResolution(int step)
        {
            int current = Mathf.Max(0, resolutions.IndexOf(new Vector2Int(Screen.width, Screen.height)));
            Vector2Int next = resolutions[(current + step + resolutions.Count) % resolutions.Count];
            Screen.SetResolution(next.x, next.y, Screen.fullScreenMode);
        }

        private static int Quality
        {
            get
            {
                int level = QualitySettings.GetQualityLevel();
                return level == 0 ? 3 : level >= 4 ? 2 : level == 3 ? 1 : 0;
            }
        }

        private void SetQuality(int choice)
        {
            choice = (choice + QualityLevels.Length) % QualityLevels.Length;
            PlayerPrefs.SetInt(QualityPreference, choice);
            QualitySettings.SetQualityLevel(QualityLevels[choice], true);
        }

        private void LoadQuality()
        {
            if (Application.isEditor) editorQuality = QualitySettings.GetQualityLevel();
            int choice = PlayerPrefs.GetInt(QualityPreference, -1);
            if (choice >= 0 && choice < QualityLevels.Length && choice != Quality)
                QualitySettings.SetQualityLevel(QualityLevels[choice], true);
        }

        // No Editor, o nível escolhido em jogo ficaria gravado no projeto.
        private void RestoreEditorQuality()
        {
            if (editorQuality >= 0 && editorQuality != QualitySettings.GetQualityLevel())
                QualitySettings.SetQualityLevel(editorQuality, true);
        }

        private void InitializeSettingsStyles()
        {
            warning = MakeLabel(22, Ivory, FontStyle.Normal);
            settingName = new GUIStyle(MakeLabel(22, Ink, FontStyle.Normal)) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
            settingValue = new GUIStyle(settingName) { alignment = TextAnchor.MiddleRight };
            settingSection = new GUIStyle(settingName) { fontStyle = FontStyle.Bold, fontSize = 24 };
            sampleLine = MakeLabel(17, Ink, FontStyle.Normal);
        }
    }
}
