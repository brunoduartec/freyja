using System.Collections;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Spec 183: passagem da mina. Quando o jogador entra na caixa local desta peça, a tela escurece,
    /// ele é levado até <see cref="destino"/> (posição e direção) e a tela clareia. Usada nas duas pontas
    /// do túnel (boca da ruína ↔ pé da escada; alto da escada ↔ alçapão da ilhota).
    /// </summary>
    public sealed class PassagemMina : MonoBehaviour
    {
        public Transform destino;
        public Vector3 tamanho = new Vector3(1f, 2f, 0.6f);
        public float escurecer = 0.45f;

        static float bloqueadaAte;
        static float opacidade;
        static Texture2D preto;
        static PassagemMina ativa;
        CaisPlayerController jogador;

        /// <summary>A tela está escura e Nilo muda de lugar. A peça destruída no meio da travessia não conta.</summary>
        internal static bool Crossing => ativa != null && atravessando;
        static bool atravessando;

        void Update()
        {
            if (!destino || Time.time < bloqueadaAte) return;
            if (!jogador) jogador = FindAnyObjectByType<CaisPlayerController>();
            if (!jogador) return;
            var local = transform.InverseTransformPoint(jogador.transform.position + Vector3.up * 0.5f);
            if (Mathf.Abs(local.x) > tamanho.x / 2 || Mathf.Abs(local.y) > tamanho.y / 2 || Mathf.Abs(local.z) > tamanho.z / 2) return;
            bloqueadaAte = Time.time + escurecer * 2 + 1f;
            StartCoroutine(Atravessar());
        }

        IEnumerator Atravessar()
        {
            ativa = this;
            atravessando = true;
            for (float t = 0; t < escurecer; t += Time.unscaledDeltaTime) { opacidade = t / escurecer; yield return null; }
            opacidade = 1;
            var corpo = jogador.Body;
            if (corpo) corpo.enabled = false;
            jogador.transform.SetPositionAndRotation(destino.position, Quaternion.Euler(0, destino.eulerAngles.y, 0));
            if (corpo) corpo.enabled = true;
            Physics.SyncTransforms();
            // A câmera chega junto, em vez de atravessar a ilha enquanto a tela clareia.
            yield return null;
            var rig = FindAnyObjectByType<CaisCameraRig>();
            if (rig) rig.ResetView(rig.Yaw);
            yield return new WaitForSecondsRealtime(0.25f);
            for (float t = 0; t < escurecer; t += Time.unscaledDeltaTime) { opacidade = 1 - t / escurecer; yield return null; }
            opacidade = 0;
            atravessando = false;
        }

        void OnGUI()
        {
            if (opacidade <= 0 || ativa != this) return;
            if (!preto) { preto = new Texture2D(1, 1); preto.SetPixel(0, 0, Color.black); preto.Apply(); }
            GUI.depth = -1000;
            GUI.color = new Color(1, 1, 1, opacidade);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), preto);
            GUI.color = Color.white;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, tamanho);
        }
    }
}
