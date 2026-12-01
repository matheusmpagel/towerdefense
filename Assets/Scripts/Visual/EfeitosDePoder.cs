using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;

namespace TowerDefense.Visual
{
    /// <summary>
    /// Efeitos visuais dos poderes, 100% orientados a eventos.
    /// Não conhece nenhum poder: só escuta a CentralDeAvisos.
    /// - OnPoderAtivado: nome do poder sobe acima da torre e um anel na cor do elemento se expande.
    /// - OnPoderAtingiu: clarão rápido no inimigo atingido pelo poder.
    /// Funciona com ou sem sprite de personagem.
    /// </summary>
    public class EfeitosDePoder : MonoBehaviour
    {
        [SerializeField] private float duracaoTexto = 1.2f;
        [SerializeField] private float subidaTexto = 0.9f;
        [SerializeField] private float escalaTexto = 0.045f;
        [SerializeField] private float raioAnel = 2.4f;
        [SerializeField] private float duracaoClarao = 0.18f;

        private readonly List<GameObject> _efeitosAtivos = new List<GameObject>();
        private readonly List<Sprite> _spritesGerados = new List<Sprite>();

        private void OnEnable()
        {
            CentralDeAvisos.OnPoderAtivado += AoPoderAtivado;
            CentralDeAvisos.OnPoderAtingiu += AoPoderAtingiu;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnPoderAtivado -= AoPoderAtivado;
            CentralDeAvisos.OnPoderAtingiu -= AoPoderAtingiu;
            StopAllCoroutines();
            LimparEfeitosAtivos();
        }

        private void LimparEfeitosAtivos()
        {
            for (int i = 0; i < _efeitosAtivos.Count; i++)
            {
                if (_efeitosAtivos[i] != null)
                    Destroy(_efeitosAtivos[i]);
            }
            _efeitosAtivos.Clear();

            for (int i = 0; i < _spritesGerados.Count; i++)
            {
                Sprite sp = _spritesGerados[i];
                if (sp != null)
                {
                    if (sp.texture != null)
                        Destroy(sp.texture);
                    Destroy(sp);
                }
            }
            _spritesGerados.Clear();
        }

        private void AoPoderAtivado(Torre torre, string nomePoder)
        {
            if (torre == null) return;

            Color cor = torre.Elemento.ObterCor();
            Vector3 origem = torre.transform.position;
            StartCoroutine(TextoFlutuante(origem + new Vector3(0f, 0.75f, 0f), nomePoder, cor));
            StartCoroutine(Anel(origem, cor));
        }

        private void AoPoderAtingiu(Torre torre, Inimigo inimigo)
        {
            if (torre == null || inimigo == null) return;
            StartCoroutine(Clarao(inimigo.transform.position, torre.Elemento.ObterCor()));
        }

        private IEnumerator TextoFlutuante(Vector3 posicao, string texto, Color cor)
        {
            var obj = new GameObject("TextoPoder");
            obj.transform.position = posicao;
            obj.transform.localScale = Vector3.one * escalaTexto;
            var sr = obj.AddComponent<SpriteRenderer>();
            Sprite sp = FabricaFontePixel.CriarSpriteTextoPixel(texto, cor, new Color(0f, 0f, 0f, 0.85f));
            sr.sprite = sp;
            sr.sortingOrder = 40;

            _efeitosAtivos.Add(obj);
            _spritesGerados.Add(sp);

            float t = 0f;
            while (t < duracaoTexto && obj != null)
            {
                t += Time.deltaTime;
                float p = t / duracaoTexto;
                obj.transform.position = posicao + new Vector3(0f, subidaTexto * p, 0f);
                // Pequeno "pop" no começo
                float pop = p < 0.15f ? Mathf.Lerp(1.4f, 1f, p / 0.15f) : 1f;
                obj.transform.localScale = Vector3.one * escalaTexto * pop;
                sr.color = new Color(1f, 1f, 1f, p < 0.7f ? 1f : Mathf.Lerp(1f, 0f, (p - 0.7f) / 0.3f));
                yield return null;
            }

            _efeitosAtivos.Remove(obj);
            _spritesGerados.Remove(sp);
            if (sp != null)
            {
                if (sp.texture != null)
                    Destroy(sp.texture);
                Destroy(sp);
            }
            if (obj != null)
                Destroy(obj);
        }

        private IEnumerator Anel(Vector3 centro, Color cor)
        {
            var obj = new GameObject("AnelPoder");
            obj.transform.position = centro;
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = FabricaSprites.AnelAlcance;
            sr.sortingOrder = 18;
            _efeitosAtivos.Add(obj);

            const float duracao = 0.45f;
            float t = 0f;
            while (t < duracao && obj != null)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duracao);
                float escala = Mathf.Lerp(0.3f, raioAnel, 1f - (1f - p) * (1f - p));
                obj.transform.localScale = new Vector3(escala, escala, 1f);
                sr.color = new Color(cor.r, cor.g, cor.b, Mathf.Lerp(0.9f, 0f, p));
                yield return null;
            }

            _efeitosAtivos.Remove(obj);
            if (obj != null) Destroy(obj);
        }

        private IEnumerator Clarao(Vector3 posicao, Color cor)
        {
            var obj = new GameObject("ClaraoPoder");
            obj.transform.position = posicao;
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = FabricaSprites.Circulo;
            sr.sortingOrder = 20;
            _efeitosAtivos.Add(obj);

            float t = 0f;
            while (t < duracaoClarao && obj != null)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / duracaoClarao);
                float escala = Mathf.Lerp(0.25f, 0.7f, p);
                obj.transform.localScale = new Vector3(escala, escala, 1f);
                sr.color = new Color(cor.r, cor.g, cor.b, Mathf.Lerp(0.85f, 0f, p));
                yield return null;
            }

            _efeitosAtivos.Remove(obj);
            if (obj != null) Destroy(obj);
        }
    }
}
