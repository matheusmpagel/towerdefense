using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TowerDefense.Combate;
using TowerDefense.Core;
using TowerDefense.Visual;

namespace TowerDefense.UI
{
    /// <summary>
    /// Controlador de Quick-Time Events (QTE) dos Bosses (New Input System):
    /// - Boss Mago: 5 letras aleatórias uma por vez em 8 segundos reais.
    /// - Boss Invocador: 5 círculos verdes brilhantes espalhados pelo mapa clicáveis em 8 segundos reais.
    /// Publica o resultado via CentralDeAvisos.AvisarQteConcluido.
    /// </summary>
    public class ControladorQteBoss : MonoBehaviour
    {
        private enum ModoQte
        {
            Nenhum = 0,
            Letras = 1,
            OrbesVerdes = 2
        }

        private const float RaioCliqueOrbe = 0.95f;

        private Font _fonte;
        private Camera _cameraPrincipal;

        // UI do modo Letras (Boss Mago)
        private GameObject _raizPainelLetras;
        private Text _textoLetraAtual;
        private Text _textoProgressoLetras;
        private Text _textoTempoLetras;
        private Image _barraTempoLetras;
        private Image[] _etapasLetras;

        // UI do modo Orbes Verdes (Boss Invocador — banner no topo para manter o mapa livre)
        private GameObject _raizBannerOrbes;
        private Text _textoProgressoOrbes;
        private Text _textoTempoOrbes;
        private Image _barraTempoOrbes;
        private Image[] _etapasOrbes;

        private readonly List<OrbeVerdeInstancia> _orbesAtivos = new List<OrbeVerdeInstancia>();

        private ModoQte _modoAtual = ModoQte.Nenhum;
        private Inimigo _bossAtual;
        private char[] _letras;
        private int _totalAlvo;
        private int _progressoAtual;
        private float _duracaoTotal;
        private float _tempoRestante;

        private class OrbeVerdeInstancia
        {
            public GameObject Raiz;
            public Transform Halo;
            public Transform Anel;
            public float Fase;
        }

        public void Construir(Transform canvasPai, Font fonte)
        {
            _fonte = fonte;
            _cameraPrincipal = Camera.main;

            ConstruirPainelLetras(canvasPai);
            ConstruirBannerOrbes(canvasPai);
        }

        private void ConstruirPainelLetras(Transform canvasPai)
        {
            _raizPainelLetras = CriarPainel(canvasPai, "PainelQteBossLetras",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 30f), new Vector2(540f, 320f), new Color(0.88f, 0.16f, 0.28f, 0.96f));

            var fundoInterno = CriarPainel(_raizPainelLetras.transform, "FundoInterno",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-10f, -10f), new Color(0.08f, 0.09f, 0.14f, 0.96f));

            CriarTexto(fundoInterno.transform, "TituloQte", "BOSS MAGO — RAIO DESTRUIDOR!", 24,
                TextAnchor.MiddleCenter, new Color(1.0f, 0.36f, 0.42f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(-24f, 34f));

            CriarTexto(fundoInterno.transform, "SubtituloQte", "APERTE A LETRA PARA CANCELAR O ATAQUE", 16,
                TextAnchor.MiddleCenter, new Color(0.86f, 0.90f, 0.96f, 0.95f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -48f), new Vector2(-24f, 24f));

            var caixaLetra = CriarPainel(fundoInterno.transform, "CaixaLetra",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 8f), new Vector2(116f, 116f), new Color(1.0f, 0.78f, 0.18f, 1f));

            var mioloLetra = CriarPainel(caixaLetra.transform, "MioloLetra",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-8f, -8f), new Color(0.14f, 0.16f, 0.24f, 1f));

            _textoLetraAtual = CriarTexto(mioloLetra.transform, "LetraAtual", "A", 68,
                TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            _textoLetraAtual.fontStyle = FontStyle.Bold;

            _etapasLetras = CriarIndicadoresEtapas(fundoInterno.transform, 5, 78f);

            _textoProgressoLetras = CriarTexto(fundoInterno.transform, "TextoProgresso", "Letra 1 / 5", 16,
                TextAnchor.MiddleLeft, new Color(0.76f, 0.86f, 0.96f, 1f),
                new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 38f), new Vector2(0f, 24f));

            _textoTempoLetras = CriarTexto(fundoInterno.transform, "TextoTempo", "8.0s", 18,
                TextAnchor.MiddleRight, new Color(1.0f, 0.80f, 0.28f, 1f),
                new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 38f), new Vector2(0f, 24f));

            var fundoBarra = CriarPainel(fundoInterno.transform, "BarraTempoFundo",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 16f), new Vector2(-48f, 16f), new Color(0.18f, 0.20f, 0.28f, 1f));

            var barraFill = CriarPainel(fundoBarra.transform, "BarraTempoPreenchimento",
                Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(1.0f, 0.34f, 0.36f, 1f));
            _barraTempoLetras = barraFill.GetComponent<Image>();

            _raizPainelLetras.SetActive(false);
        }

        private void ConstruirBannerOrbes(Transform canvasPai)
        {
            _raizBannerOrbes = CriarPainel(canvasPai, "BannerQteBossOrbes",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -96f), new Vector2(600f, 134f), new Color(0.18f, 0.94f, 0.44f, 0.96f));

            var fundoInterno = CriarPainel(_raizBannerOrbes.transform, "FundoInternoOrbes",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-8f, -8f), new Color(0.06f, 0.11f, 0.10f, 0.95f));

            CriarTexto(fundoInterno.transform, "TituloOrbes", "BOSS INVOCADOR — CLIQUE NOS ORBES VERDES!", 21,
                TextAnchor.MiddleCenter, new Color(0.32f, 1.0f, 0.54f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -8f), new Vector2(-20f, 30f));

            _etapasOrbes = CriarIndicadoresEtapas(fundoInterno.transform, 5, 64f);

            _textoProgressoOrbes = CriarTexto(fundoInterno.transform, "ProgressoOrbes", "Orbes: 0 / 5", 16,
                TextAnchor.MiddleLeft, new Color(0.82f, 0.96f, 0.88f, 1f),
                new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f),
                new Vector2(22f, 34f), new Vector2(0f, 22f));

            _textoTempoOrbes = CriarTexto(fundoInterno.transform, "TempoOrbes", "8.0s", 18,
                TextAnchor.MiddleRight, new Color(1.0f, 0.86f, 0.30f, 1f),
                new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-22f, 34f), new Vector2(0f, 22f));

            var fundoBarra = CriarPainel(fundoInterno.transform, "BarraTempoOrbesFundo",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), new Vector2(-44f, 14f), new Color(0.14f, 0.22f, 0.18f, 1f));

            var barraFill = CriarPainel(fundoBarra.transform, "BarraTempoOrbesFill",
                Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.24f, 0.96f, 0.48f, 1f));
            _barraTempoOrbes = barraFill.GetComponent<Image>();

            _raizBannerOrbes.SetActive(false);
        }

        private Image[] CriarIndicadoresEtapas(Transform pai, int quantidade, float posY)
        {
            var etapas = new Image[quantidade];
            float espacamento = 42f;
            float inicioX = -((quantidade - 1) * espacamento) * 0.5f;
            for (int i = 0; i < quantidade; i++)
            {
                var pip = CriarPainel(pai, $"Etapa_{i + 1}",
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                    new Vector2(inicioX + i * espacamento, posY), new Vector2(26f, 14f),
                    new Color(0.24f, 0.28f, 0.36f, 1f));
                etapas[i] = pip.GetComponent<Image>();
            }
            return etapas;
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnQteIniciado += AoQteLetrasIniciado;
            CentralDeAvisos.OnQteOrbesIniciado += AoQteOrbesIniciado;
            CentralDeAvisos.OnQteConcluido += AoQteConcluido;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnQteIniciado -= AoQteLetrasIniciado;
            CentralDeAvisos.OnQteOrbesIniciado -= AoQteOrbesIniciado;
            CentralDeAvisos.OnQteConcluido -= AoQteConcluido;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            LimparOrbes();
        }

        private void AoQteLetrasIniciado(Inimigo boss, char[] letras, float duracaoSegundos)
        {
            if (boss == null || letras == null || letras.Length == 0 || _raizPainelLetras == null)
                return;

            EncerrarVisual();
            _modoAtual = ModoQte.Letras;
            _bossAtual = boss;
            _letras = letras;
            _totalAlvo = letras.Length;
            _progressoAtual = 0;
            _duracaoTotal = Mathf.Max(0.5f, duracaoSegundos);
            _tempoRestante = _duracaoTotal;

            _raizPainelLetras.SetActive(true);
            AtualizarVisualLetras();
        }

        private void AoQteOrbesIniciado(Inimigo boss, int quantidadeOrbes, float duracaoSegundos)
        {
            if (boss == null || quantidadeOrbes <= 0 || _raizBannerOrbes == null)
                return;

            EncerrarVisual();
            _modoAtual = ModoQte.OrbesVerdes;
            _bossAtual = boss;
            _letras = null;
            _totalAlvo = quantidadeOrbes;
            _progressoAtual = 0;
            _duracaoTotal = Mathf.Max(0.5f, duracaoSegundos);
            _tempoRestante = _duracaoTotal;

            SpawnarOrbesNoMapa(quantidadeOrbes);
            _raizBannerOrbes.SetActive(true);
            AtualizarVisualOrbes();
        }

        private void AoQteConcluido(Inimigo boss, bool sucesso)
        {
            if (boss == _bossAtual || boss == null)
                EncerrarVisual();
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            EncerrarVisual();
        }

        private void EncerrarVisual()
        {
            _modoAtual = ModoQte.Nenhum;
            _bossAtual = null;
            LimparOrbes();

            if (_raizPainelLetras != null)
                _raizPainelLetras.SetActive(false);
            if (_raizBannerOrbes != null)
                _raizBannerOrbes.SetActive(false);
        }

        private void Update()
        {
            if (_modoAtual == ModoQte.Nenhum)
                return;

            if (_bossAtual == null || !_bossAtual.EstaVivo)
            {
                EncerrarVisual();
                return;
            }

            // Tempo real (não escalado pelo botão 2x) para que o jogador sempre tenha 8 segundos justos
            _tempoRestante -= Time.unscaledDeltaTime;
            AtualizarBarraTempo();

            if (_tempoRestante <= 0f)
            {
                Inimigo boss = _bossAtual;
                EncerrarVisual();
                CentralDeAvisos.AvisarQteConcluido(boss, sucesso: false);
                return;
            }

            if (_modoAtual == ModoQte.Letras)
            {
                ProcessarEntradaLetras();
            }
            else if (_modoAtual == ModoQte.OrbesVerdes)
            {
                AnimarOrbes();
                ProcessarCliqueOrbes();
            }
        }

        private void ProcessarEntradaLetras()
        {
            var teclado = Keyboard.current;
            if (teclado == null || _letras == null || _progressoAtual >= _letras.Length)
                return;

            Key teclaEsperada = ConverterLetraParaKey(_letras[_progressoAtual]);
            if (teclaEsperada != Key.None && teclado[teclaEsperada].wasPressedThisFrame)
            {
                _progressoAtual++;
                if (_progressoAtual >= _totalAlvo)
                {
                    Inimigo boss = _bossAtual;
                    EncerrarVisual();
                    CentralDeAvisos.AvisarQteConcluido(boss, sucesso: true);
                }
                else
                {
                    AtualizarVisualLetras();
                }
            }
        }

        private void ProcessarCliqueOrbes()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
                return;

            if (_cameraPrincipal == null)
                _cameraPrincipal = Camera.main;
            if (_cameraPrincipal == null)
                return;

            Vector2 posTela = mouse.position.ReadValue();
            Vector3 posMundo = _cameraPrincipal.ScreenToWorldPoint(
                new Vector3(posTela.x, posTela.y, -_cameraPrincipal.transform.position.z));
            posMundo.z = 0f;

            for (int i = _orbesAtivos.Count - 1; i >= 0; i--)
            {
                var orbe = _orbesAtivos[i];
                if (orbe.Raiz == null)
                {
                    _orbesAtivos.RemoveAt(i);
                    continue;
                }

                if (Vector2.Distance(posMundo, orbe.Raiz.transform.position) <= RaioCliqueOrbe)
                {
                    Vector3 posEstouro = orbe.Raiz.transform.position;
                    Destroy(orbe.Raiz);
                    _orbesAtivos.RemoveAt(i);
                    CriarEstouroOrbe(posEstouro);

                    _progressoAtual++;
                    if (_progressoAtual >= _totalAlvo)
                    {
                        Inimigo boss = _bossAtual;
                        EncerrarVisual();
                        CentralDeAvisos.AvisarQteConcluido(boss, sucesso: true);
                    }
                    else
                    {
                        AtualizarVisualOrbes();
                    }
                    break;
                }
            }
        }

        private void SpawnarOrbesNoMapa(int quantidade)
        {
            LimparOrbes();
            var posicoesEscolhidas = new List<Vector2>(quantidade);

            for (int i = 0; i < quantidade; i++)
            {
                Vector2 pos = SortearPosicaoLivreNoMapa(posicoesEscolhidas);
                posicoesEscolhidas.Add(pos);
                _orbesAtivos.Add(CriarOrbeVerdeVisual(pos, i));
            }
        }

        private static Vector2 SortearPosicaoLivreNoMapa(List<Vector2> jaEscolhidas)
        {
            const float minX = -11.5f;
            const float maxX = 11.5f;
            const float minY = -4.2f;
            const float maxY = 4.8f;
            const float distanciaMinima = 3.2f;

            for (int tentativa = 0; tentativa < 40; tentativa++)
            {
                var candidato = new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));
                bool muitoPerto = false;
                for (int i = 0; i < jaEscolhidas.Count; i++)
                {
                    if (Vector2.Distance(candidato, jaEscolhidas[i]) < distanciaMinima)
                    {
                        muitoPerto = true;
                        break;
                    }
                }
                if (!muitoPerto)
                    return candidato;
            }

            return new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));
        }

        private static OrbeVerdeInstancia CriarOrbeVerdeVisual(Vector2 posicao, int indice)
        {
            var raiz = new GameObject($"OrbeVerdeQTE_{indice + 1}");
            raiz.transform.position = new Vector3(posicao.x, posicao.y, 0f);

            // Halo brilhante externo
            var haloObj = new GameObject("Halo");
            haloObj.transform.SetParent(raiz.transform, false);
            haloObj.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
            var haloSr = haloObj.AddComponent<SpriteRenderer>();
            haloSr.sprite = FabricaSprites.Circulo;
            haloSr.color = new Color(0.18f, 1.0f, 0.44f, 0.38f);
            haloSr.sortingOrder = 26;

            // Anel pulsante
            var anelObj = new GameObject("Anel");
            anelObj.transform.SetParent(raiz.transform, false);
            anelObj.transform.localScale = new Vector3(0.82f, 0.82f, 1f);
            var anelSr = anelObj.AddComponent<SpriteRenderer>();
            anelSr.sprite = FabricaSprites.AnelAlcance;
            anelSr.color = new Color(0.45f, 1.0f, 0.62f, 0.95f);
            anelSr.sortingOrder = 27;

            // Núcleo verde vivo
            var nucleoObj = new GameObject("Nucleo");
            nucleoObj.transform.SetParent(raiz.transform, false);
            nucleoObj.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
            var nucleoSr = nucleoObj.AddComponent<SpriteRenderer>();
            nucleoSr.sprite = FabricaSprites.Circulo;
            nucleoSr.color = new Color(0.16f, 0.96f, 0.42f, 1f);
            nucleoSr.sortingOrder = 28;

            // Brilho central claro
            var brilhoObj = new GameObject("Brilho");
            brilhoObj.transform.SetParent(raiz.transform, false);
            brilhoObj.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            var brilhoSr = brilhoObj.AddComponent<SpriteRenderer>();
            brilhoSr.sprite = FabricaSprites.Circulo;
            brilhoSr.color = new Color(0.84f, 1.0f, 0.88f, 0.92f);
            brilhoSr.sortingOrder = 29;

            return new OrbeVerdeInstancia
            {
                Raiz = raiz,
                Halo = haloObj.transform,
                Anel = anelObj.transform,
                Fase = indice * 1.15f
            };
        }

        private void AnimarOrbes()
        {
            float t = Time.unscaledTime * 6f;
            for (int i = 0; i < _orbesAtivos.Count; i++)
            {
                var orbe = _orbesAtivos[i];
                if (orbe.Raiz == null) continue;

                float pulso = 1f + Mathf.Sin(t + orbe.Fase) * 0.16f;
                if (orbe.Halo != null)
                    orbe.Halo.localScale = new Vector3(1.55f * pulso, 1.55f * pulso, 1f);
                if (orbe.Anel != null)
                    orbe.Anel.localScale = new Vector3(0.82f * pulso, 0.82f * pulso, 1f);
            }
        }

        private void LimparOrbes()
        {
            for (int i = 0; i < _orbesAtivos.Count; i++)
            {
                if (_orbesAtivos[i].Raiz != null)
                    Destroy(_orbesAtivos[i].Raiz);
            }
            _orbesAtivos.Clear();
        }

        private void CriarEstouroOrbe(Vector3 posicao)
        {
            var obj = new GameObject("EstouroOrbeQTE");
            obj.transform.position = posicao;
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = FabricaSprites.AnelAlcance;
            sr.color = new Color(0.32f, 1.0f, 0.56f, 0.95f);
            sr.sortingOrder = 30;
            StartCoroutine(AnimarEstouroOrbe(obj, sr));
        }

        private static IEnumerator AnimarEstouroOrbe(GameObject obj, SpriteRenderer sr)
        {
            const float duracao = 0.24f;
            float decorrido = 0f;
            while (decorrido < duracao && obj != null)
            {
                decorrido += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(decorrido / duracao);
                float escala = Mathf.Lerp(0.5f, 1.7f, t);
                obj.transform.localScale = new Vector3(escala, escala, 1f);
                sr.color = new Color(0.32f, 1.0f, 0.56f, Mathf.Lerp(0.95f, 0f, t));
                yield return null;
            }
            if (obj != null)
                Destroy(obj);
        }

        private void AtualizarVisualLetras()
        {
            if (_letras == null || _progressoAtual >= _letras.Length)
                return;

            _textoLetraAtual.text = _letras[_progressoAtual].ToString();
            _textoProgressoLetras.text = $"Letra {_progressoAtual + 1} / {_totalAlvo}";

            for (int i = 0; i < _etapasLetras.Length; i++)
            {
                if (i < _progressoAtual)
                    _etapasLetras[i].color = new Color(0.24f, 0.90f, 0.46f, 1f);
                else if (i == _progressoAtual)
                    _etapasLetras[i].color = new Color(1.0f, 0.80f, 0.22f, 1f);
                else
                    _etapasLetras[i].color = new Color(0.24f, 0.28f, 0.36f, 1f);
            }

            AtualizarBarraTempo();
        }

        private void AtualizarVisualOrbes()
        {
            _textoProgressoOrbes.text = $"Orbes: {_progressoAtual} / {_totalAlvo}";

            for (int i = 0; i < _etapasOrbes.Length; i++)
            {
                _etapasOrbes[i].color = i < _progressoAtual
                    ? new Color(0.24f, 0.96f, 0.48f, 1f)
                    : new Color(0.20f, 0.30f, 0.24f, 1f);
            }

            AtualizarBarraTempo();
        }

        private void AtualizarBarraTempo()
        {
            float fracao = Mathf.Clamp01(_tempoRestante / _duracaoTotal);
            string textoSeg = $"{Mathf.Max(0f, _tempoRestante):0.0}s";

            if (_modoAtual == ModoQte.Letras)
            {
                if (_barraTempoLetras != null)
                    _barraTempoLetras.rectTransform.anchorMax = new Vector2(fracao, 1f);
                if (_textoTempoLetras != null)
                    _textoTempoLetras.text = textoSeg;
            }
            else if (_modoAtual == ModoQte.OrbesVerdes)
            {
                if (_barraTempoOrbes != null)
                    _barraTempoOrbes.rectTransform.anchorMax = new Vector2(fracao, 1f);
                if (_textoTempoOrbes != null)
                    _textoTempoOrbes.text = textoSeg;
            }
        }

        private static Key ConverterLetraParaKey(char letra)
        {
            switch (char.ToUpperInvariant(letra))
            {
                case 'A': return Key.A;
                case 'B': return Key.B;
                case 'C': return Key.C;
                case 'D': return Key.D;
                case 'E': return Key.E;
                case 'F': return Key.F;
                case 'G': return Key.G;
                case 'H': return Key.H;
                case 'I': return Key.I;
                case 'J': return Key.J;
                case 'K': return Key.K;
                case 'L': return Key.L;
                case 'M': return Key.M;
                case 'N': return Key.N;
                case 'O': return Key.O;
                case 'P': return Key.P;
                case 'Q': return Key.Q;
                case 'R': return Key.R;
                case 'S': return Key.S;
                case 'T': return Key.T;
                case 'U': return Key.U;
                case 'V': return Key.V;
                case 'W': return Key.W;
                case 'X': return Key.X;
                case 'Y': return Key.Y;
                case 'Z': return Key.Z;
                default: return Key.None;
            }
        }

        private GameObject CriarPainel(Transform pai, string nome, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta, Color cor)
        {
            var obj = new GameObject(nome);
            obj.transform.SetParent(pai, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var img = obj.AddComponent<Image>();
            img.color = cor;
            return obj;
        }

        private Text CriarTexto(Transform pai, string nome, string conteudo, int tamanhoFonte,
            TextAnchor alinhamento, Color cor, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var obj = new GameObject(nome);
            obj.transform.SetParent(pai, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;

            var txt = obj.AddComponent<Text>();
            txt.font = _fonte;
            txt.text = conteudo;
            txt.fontSize = tamanhoFonte;
            txt.alignment = alinhamento;
            txt.color = cor;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }
    }
}
