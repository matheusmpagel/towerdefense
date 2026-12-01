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
    /// Controlador unificado de Quick-Time Events (QTE) dos 5 Bosses exclusivos (New Input System ONLY):
    /// - Suguru Geto: bolinhas verdes no mapa (5, 7 e 10 com destaque "UZUMAKI").
    /// - Killua Zoldyck: setas direcionais aleatórias na mesma interface de teclado (10 em 8s; 20 em 15s).
    /// - Akainu: cliques rápidos em ESPAÇO com barra de resistência (10, 15 e 30 em 10s).
    /// - Toshiro Hitsugaya: cristais de gelo clicáveis no mapa (5, 8 e 10 em 8s) com borda congelada na tela.
    /// - Sephiroth: Supernova em 2 etapas (4 fendas roxas/brancas no mapa + 4 letras na tela em 10s) com arena escurecida.
    /// Publica o resultado via CentralDeAvisos.AvisarQteConcluido.
    /// </summary>
    public class ControladorQteBoss : MonoBehaviour
    {
        private enum EtapaAtiva
        {
            Nenhuma = 0,
            Letras = 1,
            Setas = 2,
            BarraEspaco = 3,
            AlvosNoMapa = 4
        }

        private enum EstiloAlvoMapa
        {
            OrbeVerde,
            CristalGelo,
            FendaVazio
        }

        private const float RaioCliqueAlvo = 1.05f;

        private Font _fonte;
        private Camera _cameraPrincipal;

        // Overlays atmosféricos (borda congelada do Toshiro, arena escurecida do Sephiroth, texto grande "UZUMAKI")
        private GameObject _overlayBordaCongelada;
        private GameObject _overlayArenaEscura;
        private GameObject _painelDestaqueGrande;
        private Text _textoDestaqueGrande;

        // UI do painel central de Teclado (Letras, Setas e Barra de Espaço)
        private GameObject _raizPainelTeclado;
        private Image _bordaPainelTeclado;
        private Text _textoTituloTeclado;
        private Text _textoSubtituloTeclado;
        private Image _bordaCaixaTecla;
        private Text _textoTeclaAtual;
        private Text _textoLegendaTecla;
        private GameObject _containerBarraResistencia;
        private Image _barraResistenciaFill;
        private Text _textoProgressoTeclado;
        private Text _textoTempoTeclado;
        private Image _barraTempoTeclado;

        // UI do banner superior de Alvos no Mapa (Orbes Verdes, Cristais de Gelo, Fendas do Vazio)
        private GameObject _raizBannerMapa;
        private Image _bordaBannerMapa;
        private Text _textoTituloMapa;
        private Text _textoSubtituloMapa;
        private Image _barraProgressoMapa;
        private Text _textoProgressoMapa;
        private Text _textoTempoMapa;
        private Image _barraTempoMapa;

        private readonly List<AlvoMapaInstancia> _alvosAtivos = new List<AlvoMapaInstancia>();

        private DadosQteBoss _dadosAtuais;
        private EtapaAtiva _etapaAtual = EtapaAtiva.Nenhuma;
        private EstiloAlvoMapa _estiloAlvoAtual;
        private Inimigo _bossAtual;
        private char[] _letras;
        private DirecaoSetaQte[] _setas;
        private int _totalAlvo;
        private int _progressoAtual;
        private float _duracaoTotal;
        private float _tempoRestante;
        private float _pulsoCaixaTecla;

        private class AlvoMapaInstancia
        {
            public GameObject Raiz;
            public Transform Halo;
            public Transform Anel;
            public float Fase;
            public EstiloAlvoMapa Estilo;
        }

        public void Construir(Transform canvasPai, Font fonte)
        {
            _fonte = fonte != null ? fonte : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _cameraPrincipal = Camera.main;

            ConstruirOverlaysAtmosfericos(canvasPai);
            ConstruirPainelTeclado(canvasPai);
            ConstruirBannerAlvosMapa(canvasPai);
        }

        private void ConstruirOverlaysAtmosfericos(Transform canvasPai)
        {
            // Arena escurecida (Sephiroth — Supernova)
            _overlayArenaEscura = CriarPainel(canvasPai, "OverlayArenaEscuraQte",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.03f, 0.01f, 0.07f, 0.54f));
            _overlayArenaEscura.GetComponent<Image>().raycastTarget = false;
            _overlayArenaEscura.SetActive(false);

            // Borda congelada (Toshiro — Zero Absoluto)
            _overlayBordaCongelada = new GameObject("OverlayBordaCongeladaQte");
            _overlayBordaCongelada.transform.SetParent(canvasPai, false);
            var rectGelo = _overlayBordaCongelada.AddComponent<RectTransform>();
            rectGelo.anchorMin = Vector2.zero;
            rectGelo.anchorMax = Vector2.one;
            rectGelo.offsetMin = Vector2.zero;
            rectGelo.offsetMax = Vector2.zero;

            Color corBordaExterna = new Color(0.56f, 0.92f, 1.0f, 0.62f);
            Color corBordaInterna = new Color(0.76f, 0.97f, 1.0f, 0.28f);
            float espExt = 28f;
            float espInt = 56f;

            // 4 faixas externas + 4 faixas suaves internas formando moldura congelada
            CriarFaixaSemRaycast(_overlayBordaCongelada.transform, "GeloTopoExt", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, espExt), corBordaExterna);
            CriarFaixaSemRaycast(_overlayBordaCongelada.transform, "GeloBaseExt", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, espExt), corBordaExterna);
            CriarFaixaSemRaycast(_overlayBordaCongelada.transform, "GeloEsqExt", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(espExt, 0f), corBordaExterna);
            CriarFaixaSemRaycast(_overlayBordaCongelada.transform, "GeloDirExt", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(espExt, 0f), corBordaExterna);

            CriarFaixaSemRaycast(_overlayBordaCongelada.transform, "GeloTopoInt", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, espInt), corBordaInterna);
            CriarFaixaSemRaycast(_overlayBordaCongelada.transform, "GeloBaseInt", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, espInt), corBordaInterna);
            CriarFaixaSemRaycast(_overlayBordaCongelada.transform, "GeloEsqInt", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(espInt, 0f), corBordaInterna);
            CriarFaixaSemRaycast(_overlayBordaCongelada.transform, "GeloDirInt", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(espInt, 0f), corBordaInterna);
            _overlayBordaCongelada.SetActive(false);

            // Texto grande dramático não-bloqueante (ex.: "UZUMAKI" durante o QTE final do Suguru Geto)
            _painelDestaqueGrande = new GameObject("PainelDestaqueGrandeQte");
            _painelDestaqueGrande.transform.SetParent(canvasPai, false);
            var rectDestaque = _painelDestaqueGrande.AddComponent<RectTransform>();
            rectDestaque.anchorMin = new Vector2(0.5f, 0.5f);
            rectDestaque.anchorMax = new Vector2(0.5f, 0.5f);
            rectDestaque.pivot = new Vector2(0.5f, 0.5f);
            rectDestaque.anchoredPosition = new Vector2(0f, 120f);
            rectDestaque.sizeDelta = new Vector2(960f, 140f);

            _textoDestaqueGrande = CriarTexto(_painelDestaqueGrande.transform, "TextoDestaqueGrande", "UZUMAKI", 96,
                TextAnchor.MiddleCenter, new Color(0.84f, 0.42f, 1.0f, 0.88f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _textoDestaqueGrande.raycastTarget = false;
            var outline = _textoDestaqueGrande.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.08f, 0.02f, 0.14f, 0.95f);
            outline.effectDistance = new Vector2(4f, -4f);
            _painelDestaqueGrande.SetActive(false);
        }

        private void ConstruirPainelTeclado(Transform canvasPai)
        {
            _raizPainelTeclado = CriarPainel(canvasPai, "PainelQteBossTeclado",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 30f), new Vector2(620f, 356f), new Color(0.88f, 0.16f, 0.28f, 0.96f));
            _bordaPainelTeclado = _raizPainelTeclado.GetComponent<Image>();

            var fundoInterno = CriarPainel(_raizPainelTeclado.transform, "FundoInterno",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-10f, -10f), new Color(0.07f, 0.09f, 0.14f, 0.97f));

            _textoTituloTeclado = CriarTexto(fundoInterno.transform, "TituloQte", "ATAQUE DO CHEFE!", 24,
                TextAnchor.MiddleCenter, new Color(1.0f, 0.42f, 0.44f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(-24f, 34f));

            _textoSubtituloTeclado = CriarTexto(fundoInterno.transform, "SubtituloQte", "APERTE A TECLA PARA CANCELAR", 16,
                TextAnchor.MiddleCenter, new Color(0.86f, 0.90f, 0.96f, 0.95f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -48f), new Vector2(-24f, 24f));

            var caixaTecla = CriarPainel(fundoInterno.transform, "CaixaTecla",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 18f), new Vector2(220f, 114f), new Color(1.0f, 0.78f, 0.18f, 1f));
            _bordaCaixaTecla = caixaTecla.GetComponent<Image>();

            var mioloTecla = CriarPainel(caixaTecla.transform, "MioloTecla",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-8f, -8f), new Color(0.13f, 0.16f, 0.24f, 1f));

            _textoTeclaAtual = CriarTexto(mioloTecla.transform, "TeclaAtual", "A", 64,
                TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                new Vector2(0f, 6f), Vector2.zero);

            _textoLegendaTecla = CriarTexto(mioloTecla.transform, "LegendaTecla", "", 16,
                TextAnchor.LowerCenter, new Color(0.76f, 0.90f, 1.0f, 0.96f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0f),
                new Vector2(0f, 4f), new Vector2(0f, -8f));

            // Barra de resistência / progresso (usada na Barra de Espaço do Akainu e no progresso de Setas/Letras)
            _containerBarraResistencia = CriarPainel(fundoInterno.transform, "BarraResistenciaFundo",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 76f), new Vector2(-60f, 24f), new Color(0.14f, 0.18f, 0.26f, 1f));

            var resFill = CriarPainel(_containerBarraResistencia.transform, "BarraResistenciaFill",
                Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.24f, 0.90f, 0.52f, 1f));
            _barraResistenciaFill = resFill.GetComponent<Image>();

            _textoProgressoTeclado = CriarTexto(fundoInterno.transform, "TextoProgresso", "Progresso: 0 / 5", 17,
                TextAnchor.MiddleLeft, new Color(0.78f, 0.88f, 0.98f, 1f),
                new Vector2(0f, 0f), new Vector2(0.6f, 0f), new Vector2(0f, 0f),
                new Vector2(28f, 42f), new Vector2(0f, 24f));

            _textoTempoTeclado = CriarTexto(fundoInterno.transform, "TextoTempo", "8.0s", 19,
                TextAnchor.MiddleRight, new Color(1.0f, 0.82f, 0.30f, 1f),
                new Vector2(0.6f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-28f, 42f), new Vector2(0f, 24f));

            var fundoBarra = CriarPainel(fundoInterno.transform, "BarraTempoFundo",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 18f), new Vector2(-56f, 16f), new Color(0.18f, 0.20f, 0.28f, 1f));

            var barraFill = CriarPainel(fundoBarra.transform, "BarraTempoPreenchimento",
                Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(1.0f, 0.34f, 0.36f, 1f));
            _barraTempoTeclado = barraFill.GetComponent<Image>();

            _raizPainelTeclado.SetActive(false);
        }

        private void ConstruirBannerAlvosMapa(Transform canvasPai)
        {
            _raizBannerMapa = CriarPainel(canvasPai, "BannerQteBossMapa",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -94f), new Vector2(720f, 142f), new Color(0.18f, 0.94f, 0.44f, 0.96f));
            _bordaBannerMapa = _raizBannerMapa.GetComponent<Image>();

            var fundoInterno = CriarPainel(_raizBannerMapa.transform, "FundoInternoMapa",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-8f, -8f), new Color(0.06f, 0.09f, 0.13f, 0.96f));

            _textoTituloMapa = CriarTexto(fundoInterno.transform, "TituloMapa", "CLIQUE NOS ALVOS NO MAPA!", 22,
                TextAnchor.MiddleCenter, new Color(0.32f, 1.0f, 0.54f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -8f), new Vector2(-20f, 30f));

            _textoSubtituloMapa = CriarTexto(fundoInterno.transform, "SubtituloMapa", "", 15,
                TextAnchor.MiddleCenter, new Color(0.84f, 0.90f, 0.96f, 0.95f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -38f), new Vector2(-20f, 22f));

            var barraProgFundo = CriarPainel(fundoInterno.transform, "BarraProgressoMapaFundo",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 58f), new Vector2(-44f, 14f), new Color(0.14f, 0.20f, 0.24f, 1f));

            var barraProgFill = CriarPainel(barraProgFundo.transform, "BarraProgressoMapaFill",
                Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.24f, 0.96f, 0.52f, 1f));
            _barraProgressoMapa = barraProgFill.GetComponent<Image>();

            _textoProgressoMapa = CriarTexto(fundoInterno.transform, "ProgressoMapa", "Alvos: 0 / 5", 16,
                TextAnchor.MiddleLeft, new Color(0.84f, 0.96f, 0.90f, 1f),
                new Vector2(0f, 0f), new Vector2(0.6f, 0f), new Vector2(0f, 0f),
                new Vector2(22f, 32f), new Vector2(0f, 22f));

            _textoTempoMapa = CriarTexto(fundoInterno.transform, "TempoMapa", "8.0s", 18,
                TextAnchor.MiddleRight, new Color(1.0f, 0.86f, 0.30f, 1f),
                new Vector2(0.6f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-22f, 32f), new Vector2(0f, 22f));

            var fundoBarra = CriarPainel(fundoInterno.transform, "BarraTempoMapaFundo",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), new Vector2(-44f, 14f), new Color(0.14f, 0.22f, 0.18f, 1f));

            var barraFill = CriarPainel(fundoBarra.transform, "BarraTempoMapaFill",
                Vector2.zero, Vector2.one, new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.24f, 0.96f, 0.48f, 1f));
            _barraTempoMapa = barraFill.GetComponent<Image>();

            _raizBannerMapa.SetActive(false);
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnQteIniciado += AoQteLetrasLegado;
            CentralDeAvisos.OnQteOrbesIniciado += AoQteOrbesLegado;
            CentralDeAvisos.OnQteSolicitado += AoQteSolicitado;
            CentralDeAvisos.OnQteConcluido += AoQteConcluido;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnQteIniciado -= AoQteLetrasLegado;
            CentralDeAvisos.OnQteOrbesIniciado -= AoQteOrbesLegado;
            CentralDeAvisos.OnQteSolicitado -= AoQteSolicitado;
            CentralDeAvisos.OnQteConcluido -= AoQteConcluido;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            LimparAlvosMapa();
        }

        private void AoQteLetrasLegado(Inimigo boss, char[] letras, float duracaoSegundos)
        {
            AoQteSolicitado(new DadosQteBoss
            {
                Boss = boss,
                Tipo = TipoQteBoss.Letras,
                Titulo = "ATAQUE DO CHEFE!",
                Subtitulo = "APERTE AS LETRAS PARA CANCELAR",
                CorTema = new Color(0.95f, 0.24f, 0.34f, 1f),
                Letras = letras,
                QuantidadeAlvo = letras != null ? letras.Length : 5,
                DuracaoSegundos = duracaoSegundos
            });
        }

        private void AoQteOrbesLegado(Inimigo boss, int quantidadeOrbes, float duracaoSegundos)
        {
            AoQteSolicitado(new DadosQteBoss
            {
                Boss = boss,
                Tipo = TipoQteBoss.OrbesVerdes,
                Titulo = "SUGURU GETO — CLIQUE NOS ORBES VERDES!",
                Subtitulo = "DESTRUA TODOS OS ORBES ANTES QUE O TEMPO ACABE",
                CorTema = new Color(0.18f, 0.94f, 0.44f, 1f),
                QuantidadeAlvo = quantidadeOrbes,
                DuracaoSegundos = duracaoSegundos
            });
        }

        private void AoQteSolicitado(DadosQteBoss dados)
        {
            if (dados == null || dados.Boss == null)
                return;

            EncerrarVisual();

            _dadosAtuais = dados;
            _bossAtual = dados.Boss;
            _duracaoTotal = Mathf.Max(0.5f, dados.DuracaoSegundos);
            _tempoRestante = _duracaoTotal;
            _progressoAtual = 0;

            if (_overlayBordaCongelada != null)
                _overlayBordaCongelada.SetActive(dados.BordaCongelada);
            if (_overlayArenaEscura != null)
                _overlayArenaEscura.SetActive(dados.EscurecerArena);
            if (_painelDestaqueGrande != null)
            {
                bool temDestaque = !string.IsNullOrEmpty(dados.DestaqueGrande);
                _painelDestaqueGrande.SetActive(temDestaque);
                if (temDestaque && _textoDestaqueGrande != null)
                {
                    _textoDestaqueGrande.text = dados.DestaqueGrande.ToUpperInvariant();
                    _textoDestaqueGrande.color = new Color(dados.CorTema.r, dados.CorTema.g, dados.CorTema.b, 0.90f);
                }
            }

            switch (dados.Tipo)
            {
                case TipoQteBoss.OrbesVerdes:
                    IniciarEtapaAlvosMapa(dados.QuantidadeAlvo, EstiloAlvoMapa.OrbeVerde,
                        dados.Titulo, dados.Subtitulo, dados.CorTema);
                    break;

                case TipoQteBoss.CristaisGelo:
                    IniciarEtapaAlvosMapa(dados.QuantidadeAlvo, EstiloAlvoMapa.CristalGelo,
                        dados.Titulo, dados.Subtitulo, dados.CorTema);
                    break;

                case TipoQteBoss.FendasELetras:
                    _letras = dados.Letras;
                    IniciarEtapaAlvosMapa(dados.QuantidadeAlvo, EstiloAlvoMapa.FendaVazio,
                        dados.Titulo, dados.Subtitulo, dados.CorTema);
                    break;

                case TipoQteBoss.Setas:
                    _setas = dados.Setas;
                    _totalAlvo = _setas != null ? _setas.Length : 0;
                    if (_totalAlvo <= 0) { EncerrarVisual(); return; }
                    _etapaAtual = EtapaAtiva.Setas;
                    AbrirPainelTeclado(dados.Titulo, dados.Subtitulo, dados.CorTema);
                    AtualizarVisualTeclado();
                    break;

                case TipoQteBoss.BarraEspaco:
                    _totalAlvo = Mathf.Max(1, dados.QuantidadeAlvo);
                    _etapaAtual = EtapaAtiva.BarraEspaco;
                    AbrirPainelTeclado(dados.Titulo, dados.Subtitulo, dados.CorTema);
                    AtualizarVisualTeclado();
                    break;

                case TipoQteBoss.Letras:
                    _letras = dados.Letras;
                    _totalAlvo = _letras != null ? _letras.Length : 0;
                    if (_totalAlvo <= 0) { EncerrarVisual(); return; }
                    _etapaAtual = EtapaAtiva.Letras;
                    AbrirPainelTeclado(dados.Titulo, dados.Subtitulo, dados.CorTema);
                    AtualizarVisualTeclado();
                    break;
            }
        }

        private void IniciarEtapaAlvosMapa(int quantidade, EstiloAlvoMapa estilo, string titulo, string subtitulo, Color corTema)
        {
            _etapaAtual = EtapaAtiva.AlvosNoMapa;
            _estiloAlvoAtual = estilo;
            _totalAlvo = Mathf.Max(1, quantidade);
            _progressoAtual = 0;

            if (_bordaBannerMapa != null) _bordaBannerMapa.color = corTema;
            if (_textoTituloMapa != null)
            {
                _textoTituloMapa.text = string.IsNullOrEmpty(titulo) ? "CLIQUE NOS ALVOS!" : titulo.ToUpperInvariant();
                _textoTituloMapa.color = corTema;
            }
            if (_textoSubtituloMapa != null)
                _textoSubtituloMapa.text = string.IsNullOrEmpty(subtitulo) ? "" : subtitulo.ToUpperInvariant();
            if (_barraProgressoMapa != null)
                _barraProgressoMapa.color = corTema;

            SpawnarAlvosNoMapa(_totalAlvo, estilo);
            if (_raizBannerMapa != null)
                _raizBannerMapa.SetActive(true);
            AtualizarVisualAlvosMapa();
        }

        private void AbrirPainelTeclado(string titulo, string subtitulo, Color corTema)
        {
            if (_raizBannerMapa != null)
                _raizBannerMapa.SetActive(false);

            if (_bordaPainelTeclado != null) _bordaPainelTeclado.color = corTema;
            if (_bordaCaixaTecla != null) _bordaCaixaTecla.color = corTema;
            if (_textoTituloTeclado != null)
            {
                _textoTituloTeclado.text = string.IsNullOrEmpty(titulo) ? "QTE DO CHEFE!" : titulo.ToUpperInvariant();
                _textoTituloTeclado.color = corTema;
            }
            if (_textoSubtituloTeclado != null)
                _textoSubtituloTeclado.text = string.IsNullOrEmpty(subtitulo) ? "" : subtitulo.ToUpperInvariant();
            if (_barraResistenciaFill != null)
                _barraResistenciaFill.color = corTema;

            if (_raizPainelTeclado != null)
                _raizPainelTeclado.SetActive(true);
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
            _etapaAtual = EtapaAtiva.Nenhuma;
            _dadosAtuais = null;
            _bossAtual = null;
            _letras = null;
            _setas = null;
            LimparAlvosMapa();

            if (_raizPainelTeclado != null) _raizPainelTeclado.SetActive(false);
            if (_raizBannerMapa != null) _raizBannerMapa.SetActive(false);
            if (_overlayBordaCongelada != null) _overlayBordaCongelada.SetActive(false);
            if (_overlayArenaEscura != null) _overlayArenaEscura.SetActive(false);
            if (_painelDestaqueGrande != null) _painelDestaqueGrande.SetActive(false);
        }

        private void Update()
        {
            if (_etapaAtual == EtapaAtiva.Nenhuma)
                return;

            if (_bossAtual == null || !_bossAtual.EstaVivo)
            {
                EncerrarVisual();
                return;
            }

            // Tempo real (não escalado pelo botão 2x) para janela justa
            _tempoRestante -= Time.unscaledDeltaTime;
            AtualizarBarraTempo();

            if (_painelDestaqueGrande != null && _painelDestaqueGrande.activeSelf)
            {
                float pulso = 1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.06f;
                _painelDestaqueGrande.transform.localScale = Vector3.one * pulso;
            }

            if (_pulsoCaixaTecla > 0f && _bordaCaixaTecla != null)
            {
                _pulsoCaixaTecla = Mathf.Max(0f, _pulsoCaixaTecla - Time.unscaledDeltaTime * 6f);
                _bordaCaixaTecla.transform.localScale = Vector3.one * (1f + _pulsoCaixaTecla * 0.14f);
            }

            if (_tempoRestante <= 0f)
            {
                Inimigo boss = _bossAtual;
                EncerrarVisual();
                CentralDeAvisos.AvisarQteConcluido(boss, sucesso: false);
                return;
            }

            switch (_etapaAtual)
            {
                case EtapaAtiva.Letras:
                    ProcessarEntradaLetras();
                    break;
                case EtapaAtiva.Setas:
                    ProcessarEntradaSetas();
                    break;
                case EtapaAtiva.BarraEspaco:
                    ProcessarEntradaEspaco();
                    break;
                case EtapaAtiva.AlvosNoMapa:
                    AnimarAlvosMapa();
                    ProcessarCliqueAlvosMapa();
                    break;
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
                _pulsoCaixaTecla = 1f;
                _progressoAtual++;
                if (_progressoAtual >= _totalAlvo)
                {
                    ConcluirComSucesso();
                }
                else
                {
                    AtualizarVisualTeclado();
                }
            }
        }

        private void ProcessarEntradaSetas()
        {
            var teclado = Keyboard.current;
            if (teclado == null || _setas == null || _progressoAtual >= _setas.Length)
                return;

            Key teclaEsperada = ConverterSetaParaKey(_setas[_progressoAtual]);
            if (teclaEsperada != Key.None && teclado[teclaEsperada].wasPressedThisFrame)
            {
                _pulsoCaixaTecla = 1f;
                _progressoAtual++;
                if (_progressoAtual >= _totalAlvo)
                {
                    ConcluirComSucesso();
                }
                else
                {
                    AtualizarVisualTeclado();
                }
            }
        }

        private void ProcessarEntradaEspaco()
        {
            var teclado = Keyboard.current;
            if (teclado == null)
                return;

            if (teclado[Key.Space].wasPressedThisFrame)
            {
                _pulsoCaixaTecla = 1f;
                _progressoAtual++;
                if (_progressoAtual >= _totalAlvo)
                {
                    ConcluirComSucesso();
                }
                else
                {
                    AtualizarVisualTeclado();
                }
            }
        }

        private void ProcessarCliqueAlvosMapa()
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

            for (int i = _alvosAtivos.Count - 1; i >= 0; i--)
            {
                var alvo = _alvosAtivos[i];
                if (alvo.Raiz == null)
                {
                    _alvosAtivos.RemoveAt(i);
                    continue;
                }

                if (Vector2.Distance(posMundo, alvo.Raiz.transform.position) <= RaioCliqueAlvo)
                {
                    Vector3 posEstouro = alvo.Raiz.transform.position;
                    EstiloAlvoMapa estilo = alvo.Estilo;
                    Destroy(alvo.Raiz);
                    _alvosAtivos.RemoveAt(i);
                    CriarEstouroAlvo(posEstouro, estilo);

                    _progressoAtual++;
                    if (_progressoAtual >= _totalAlvo)
                    {
                        // Sephiroth (2 etapas): após clicar nas 4 fendas do vazio, entra imediatamente na etapa das 4 letras!
                        if (_dadosAtuais != null && _dadosAtuais.Tipo == TipoQteBoss.FendasELetras
                            && _letras != null && _letras.Length > 0)
                        {
                            LimparAlvosMapa();
                            _etapaAtual = EtapaAtiva.Letras;
                            _totalAlvo = _letras.Length;
                            _progressoAtual = 0;
                            AbrirPainelTeclado(
                                "SEPHIROTH — SUPERNOVA (ETAPA 2/2)",
                                "DIGITE AS 4 LETRAS RAPIDAMENTE PARA REVERTER O COLAPSO!",
                                new Color(0.86f, 0.56f, 1.0f, 1f));
                            AtualizarVisualTeclado();
                        }
                        else
                        {
                            ConcluirComSucesso();
                        }
                    }
                    else
                    {
                        AtualizarVisualAlvosMapa();
                    }
                    break;
                }
            }
        }

        private void ConcluirComSucesso()
        {
            Inimigo boss = _bossAtual;
            EncerrarVisual();
            CentralDeAvisos.AvisarQteConcluido(boss, sucesso: true);
        }

        private void SpawnarAlvosNoMapa(int quantidade, EstiloAlvoMapa estilo)
        {
            LimparAlvosMapa();
            var posicoesEscolhidas = new List<Vector2>(quantidade);

            for (int i = 0; i < quantidade; i++)
            {
                Vector2 pos = SortearPosicaoLivreNoMapa(posicoesEscolhidas);
                posicoesEscolhidas.Add(pos);
                _alvosAtivos.Add(CriarAlvoMapaVisual(pos, i, estilo));
            }
        }

        private static Vector2 SortearPosicaoLivreNoMapa(List<Vector2> jaEscolhidas)
        {
            const float minX = -11.4f;
            const float maxX = 11.4f;
            const float minY = -4.2f;
            const float maxY = 4.5f;
            float distanciaMinima = jaEscolhidas.Count >= 7 ? 2.3f : 3.0f;

            for (int tentativa = 0; tentativa < 45; tentativa++)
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

        private static AlvoMapaInstancia CriarAlvoMapaVisual(Vector2 posicao, int indice, EstiloAlvoMapa estilo)
        {
            Color corHalo, corNucleo, corAnel, corCentro;
            Sprite spriteNucleo;
            float rotacaoInicial = 0f;

            switch (estilo)
            {
                case EstiloAlvoMapa.CristalGelo:
                    corHalo = new Color(0.45f, 0.90f, 1.0f, 0.42f);
                    corNucleo = new Color(0.54f, 0.94f, 1.0f, 0.98f);
                    corAnel = new Color(0.84f, 0.98f, 1.0f, 0.92f);
                    corCentro = Color.white;
                    spriteNucleo = FabricaSprites.Quadrado;
                    rotacaoInicial = 45f; // Losango de cristal
                    break;

                case EstiloAlvoMapa.FendaVazio:
                    corHalo = new Color(0.56f, 0.14f, 0.96f, 0.50f);
                    corNucleo = new Color(0.20f, 0.04f, 0.38f, 0.98f);
                    corAnel = new Color(0.95f, 0.92f, 1.0f, 0.96f);
                    corCentro = Color.white;
                    spriteNucleo = FabricaSprites.Quadrado;
                    rotacaoInicial = 45f;
                    break;

                default: // OrbeVerde (Suguru Geto)
                    corHalo = new Color(0.18f, 1.0f, 0.44f, 0.38f);
                    corNucleo = new Color(0.16f, 0.95f, 0.40f, 0.98f);
                    corAnel = new Color(0.75f, 1.0f, 0.80f, 0.92f);
                    corCentro = new Color(0.92f, 1.0f, 0.94f, 0.95f);
                    spriteNucleo = FabricaSprites.Circulo;
                    break;
            }

            var raiz = new GameObject($"AlvoQTE_{estilo}_{indice + 1}");
            raiz.transform.position = new Vector3(posicao.x, posicao.y, 0f);

            var haloObj = new GameObject("Halo");
            haloObj.transform.SetParent(raiz.transform, false);
            haloObj.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
            var haloSr = haloObj.AddComponent<SpriteRenderer>();
            haloSr.sprite = FabricaSprites.Circulo;
            haloSr.color = corHalo;
            haloSr.sortingOrder = 26;

            var nucleoObj = new GameObject("Nucleo");
            nucleoObj.transform.SetParent(raiz.transform, false);
            nucleoObj.transform.localScale = estilo == EstiloAlvoMapa.FendaVazio
                ? new Vector3(0.70f, 1.15f, 1f)
                : new Vector3(0.84f, 0.84f, 1f);
            nucleoObj.transform.localRotation = Quaternion.Euler(0f, 0f, rotacaoInicial);
            var nucleoSr = nucleoObj.AddComponent<SpriteRenderer>();
            nucleoSr.sprite = spriteNucleo;
            nucleoSr.color = corNucleo;
            nucleoSr.sortingOrder = 27;

            var centroObj = new GameObject("CentroBrilho");
            centroObj.transform.SetParent(raiz.transform, false);
            centroObj.transform.localScale = estilo == EstiloAlvoMapa.FendaVazio
                ? new Vector3(0.24f, 0.72f, 1f)
                : new Vector3(0.36f, 0.36f, 1f);
            centroObj.transform.localRotation = Quaternion.Euler(0f, 0f, rotacaoInicial);
            var centroSr = centroObj.AddComponent<SpriteRenderer>();
            centroSr.sprite = spriteNucleo;
            centroSr.color = corCentro;
            centroSr.sortingOrder = 28;

            var anelObj = new GameObject("AnelAlvo");
            anelObj.transform.SetParent(raiz.transform, false);
            anelObj.transform.localScale = new Vector3(0.64f, 0.64f, 1f);
            var anelSr = anelObj.AddComponent<SpriteRenderer>();
            anelSr.sprite = FabricaSprites.AnelAlcance;
            anelSr.color = corAnel;
            anelSr.sortingOrder = 29;

            return new AlvoMapaInstancia
            {
                Raiz = raiz,
                Halo = haloObj.transform,
                Anel = anelObj.transform,
                Fase = indice * 1.15f,
                Estilo = estilo
            };
        }

        private void AnimarAlvosMapa()
        {
            float t = Time.unscaledTime * 5.2f;
            for (int i = 0; i < _alvosAtivos.Count; i++)
            {
                var alvo = _alvosAtivos[i];
                if (alvo.Raiz == null) continue;

                float pulso = 1f + Mathf.Sin(t + alvo.Fase) * 0.16f;
                if (alvo.Halo != null)
                    alvo.Halo.localScale = new Vector3(1.55f * pulso, 1.55f * pulso, 1f);
                if (alvo.Anel != null)
                    alvo.Anel.localScale = new Vector3(0.62f * (2f - pulso), 0.62f * (2f - pulso), 1f);
            }
        }

        private void CriarEstouroAlvo(Vector3 posicao, EstiloAlvoMapa estilo)
        {
            Color cor = estilo switch
            {
                EstiloAlvoMapa.CristalGelo => new Color(0.62f, 0.96f, 1.0f, 0.95f),
                EstiloAlvoMapa.FendaVazio => new Color(0.86f, 0.56f, 1.0f, 0.95f),
                _ => new Color(0.28f, 1.0f, 0.52f, 0.95f)
            };

            var obj = new GameObject("EstouroAlvoQTE");
            obj.transform.position = posicao;
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = FabricaSprites.AnelAlcance;
            sr.color = cor;
            sr.sortingOrder = 30;
            StartCoroutine(AnimarEstouroAlvo(obj, sr, cor));
        }

        private IEnumerator AnimarEstouroAlvo(GameObject obj, SpriteRenderer sr, Color cor)
        {
            float decorrido = 0f;
            const float duracao = 0.25f;
            while (decorrido < duracao && obj != null)
            {
                decorrido += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(decorrido / duracao);
                float esc = Mathf.Lerp(0.35f, 1.45f, p);
                obj.transform.localScale = new Vector3(esc, esc, 1f);
                sr.color = new Color(cor.r, cor.g, cor.b, (1f - p) * 0.95f);
                yield return null;
            }
            if (obj != null) Destroy(obj);
        }

        private void LimparAlvosMapa()
        {
            for (int i = 0; i < _alvosAtivos.Count; i++)
            {
                if (_alvosAtivos[i].Raiz != null)
                    Destroy(_alvosAtivos[i].Raiz);
            }
            _alvosAtivos.Clear();
        }

        private void AtualizarVisualTeclado()
        {
            float fracaoProg = _totalAlvo > 0 ? Mathf.Clamp01((float)_progressoAtual / _totalAlvo) : 0f;
            if (_barraResistenciaFill != null)
                _barraResistenciaFill.rectTransform.anchorMax = new Vector2(fracaoProg, 1f);

            if (_etapaAtual == EtapaAtiva.Letras && _letras != null && _progressoAtual < _letras.Length)
            {
                if (_textoTeclaAtual != null)
                {
                    _textoTeclaAtual.fontSize = 66;
                    _textoTeclaAtual.text = _letras[_progressoAtual].ToString();
                }
                if (_textoLegendaTecla != null)
                    _textoLegendaTecla.text = "TECLA";
                if (_textoProgressoTeclado != null)
                    _textoProgressoTeclado.text = $"Letra {_progressoAtual + 1} / {_totalAlvo}";
            }
            else if (_etapaAtual == EtapaAtiva.Setas && _setas != null && _progressoAtual < _setas.Length)
            {
                DirecaoSetaQte dir = _setas[_progressoAtual];
                if (_textoTeclaAtual != null)
                {
                    _textoTeclaAtual.fontSize = 62;
                    _textoTeclaAtual.text = ObterSimboloSeta(dir);
                }
                if (_textoLegendaTecla != null)
                    _textoLegendaTecla.text = ObterNomeSeta(dir);
                if (_textoProgressoTeclado != null)
                    _textoProgressoTeclado.text = $"Seta {_progressoAtual + 1} / {_totalAlvo}";
            }
            else if (_etapaAtual == EtapaAtiva.BarraEspaco)
            {
                if (_textoTeclaAtual != null)
                {
                    _textoTeclaAtual.fontSize = 36;
                    _textoTeclaAtual.text = "ESPAÇO";
                }
                if (_textoLegendaTecla != null)
                    _textoLegendaTecla.text = "APERTE RAPIDAMENTE!";
                if (_textoProgressoTeclado != null)
                    _textoProgressoTeclado.text = $"Resistência: {_progressoAtual} / {_totalAlvo}";
            }

            AtualizarBarraTempo();
        }

        private void AtualizarVisualAlvosMapa()
        {
            float fracaoProg = _totalAlvo > 0 ? Mathf.Clamp01((float)_progressoAtual / _totalAlvo) : 0f;
            if (_barraProgressoMapa != null)
                _barraProgressoMapa.rectTransform.anchorMax = new Vector2(fracaoProg, 1f);

            string rotulo = _estiloAlvoAtual switch
            {
                EstiloAlvoMapa.CristalGelo => "Cristais",
                EstiloAlvoMapa.FendaVazio => "Fendas",
                _ => "Orbes"
            };

            if (_textoProgressoMapa != null)
                _textoProgressoMapa.text = $"{rotulo}: {_progressoAtual} / {_totalAlvo}";

            AtualizarBarraTempo();
        }

        private void AtualizarBarraTempo()
        {
            float fracao = _duracaoTotal > 0f ? Mathf.Clamp01(_tempoRestante / _duracaoTotal) : 0f;
            string textoTempo = $"{Mathf.Max(0f, _tempoRestante):0.0}s";

            if (_etapaAtual == EtapaAtiva.AlvosNoMapa)
            {
                if (_textoTempoMapa != null) _textoTempoMapa.text = textoTempo;
                if (_barraTempoMapa != null)
                {
                    _barraTempoMapa.rectTransform.anchorMax = new Vector2(fracao, 1f);
                    _barraTempoMapa.color = Color.Lerp(
                        new Color(1.0f, 0.22f, 0.24f, 1f),
                        new Color(0.24f, 0.96f, 0.48f, 1f),
                        fracao);
                }
            }
            else
            {
                if (_textoTempoTeclado != null) _textoTempoTeclado.text = textoTempo;
                if (_barraTempoTeclado != null)
                {
                    _barraTempoTeclado.rectTransform.anchorMax = new Vector2(fracao, 1f);
                    _barraTempoTeclado.color = Color.Lerp(
                        new Color(1.0f, 0.16f, 0.18f, 1f),
                        new Color(1.0f, 0.72f, 0.18f, 1f),
                        fracao);
                }
            }
        }

        private static string ObterSimboloSeta(DirecaoSetaQte dir)
        {
            return dir switch
            {
                DirecaoSetaQte.Cima => "▲",
                DirecaoSetaQte.Baixo => "▼",
                DirecaoSetaQte.Esquerda => "◄",
                DirecaoSetaQte.Direita => "►",
                _ => "?"
            };
        }

        private static string ObterNomeSeta(DirecaoSetaQte dir)
        {
            return dir switch
            {
                DirecaoSetaQte.Cima => "SETA CIMA",
                DirecaoSetaQte.Baixo => "SETA BAIXO",
                DirecaoSetaQte.Esquerda => "SETA ESQUERDA",
                DirecaoSetaQte.Direita => "SETA DIREITA",
                _ => ""
            };
        }

        private static Key ConverterSetaParaKey(DirecaoSetaQte dir)
        {
            return dir switch
            {
                DirecaoSetaQte.Cima => Key.UpArrow,
                DirecaoSetaQte.Baixo => Key.DownArrow,
                DirecaoSetaQte.Esquerda => Key.LeftArrow,
                DirecaoSetaQte.Direita => Key.RightArrow,
                _ => Key.None
            };
        }

        private static Key ConverterLetraParaKey(char letra)
        {
            char c = char.ToUpperInvariant(letra);
            if (c < 'A' || c > 'Z')
                return Key.None;
            return (Key)((int)Key.A + (c - 'A'));
        }

        private static void CriarFaixaSemRaycast(Transform pai, string nome,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 tam, Color cor)
        {
            var obj = CriarPainel(pai, nome, anchorMin, anchorMax, pivot, pos, tam, cor);
            obj.GetComponent<Image>().raycastTarget = false;
        }

        private static GameObject CriarPainel(Transform pai, string nome,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 tam, Color cor)
        {
            var obj = new GameObject(nome);
            obj.transform.SetParent(pai, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = tam;
            var img = obj.AddComponent<Image>();
            img.color = cor;
            return obj;
        }

        private Text CriarTexto(Transform pai, string nome, string conteudo, int tamanhoFonte,
            TextAnchor alinhamento, Color cor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 tam)
        {
            var obj = new GameObject(nome);
            obj.transform.SetParent(pai, false);
            var rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = tam;
            var txt = obj.AddComponent<Text>();
            txt.font = _fonte;
            txt.text = conteudo;
            txt.fontSize = tamanhoFonte;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = alinhamento;
            txt.color = cor;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }
    }
}
