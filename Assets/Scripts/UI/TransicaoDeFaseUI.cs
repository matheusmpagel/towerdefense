using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TowerDefense.Core;

namespace TowerDefense.UI
{
    /// <summary>
    /// Overlay de transição de fase em tela cheia (sortingOrder acima de toda a UI):
    /// - Nas transições (Onda 10 e Fase Secreta pós-Onda 15): tela fica branca rapidamente com tremor de câmera,
    ///   troca o mapa no pico branco e revela o novo cenário com o nome da fase no centro na cor do tema.
    /// - No início da fase: exibe apenas o nome da fase no centro na cor do tema.
    /// 100% movido a eventos (sem Update()): reage a CentralDeAvisos.OnBannerFase e OnTransicaoFaseSolicitada.
    /// </summary>
    public class TransicaoDeFaseUI : MonoBehaviour
    {
        private const float DuracaoFadeParaBranco = 0.55f;
        private const float DuracaoPicoBranco = 0.22f;
        private const float DuracaoFadeDoBranco = 0.50f;
        private const float DuracaoManterTitulo = 1.95f;
        private const float DuracaoFadeOutTitulo = 0.65f;
        private const float IntensidadeTremorMax = 0.34f;

        private Image _telaBranca;
        private CanvasGroup _grupoTitulo;
        private Text _textoTitulo;
        private RectTransform _rectTitulo;
        private Coroutine _rotinaAtiva;
        private Vector3 _posCameraOriginal = new Vector3(0f, 0f, -10f);
        private bool _cameraOriginalSalva;

        public void Construir(Font fonte)
        {
            var canvasObj = new GameObject("TransicaoFaseCanvas");
            canvasObj.transform.SetParent(transform, false);

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500; // Acima da HUD (100), Guia e Menu (200)

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Cortina branca em tela cheia (cobre inclusive a UI)
            var brancaObj = new GameObject("CortinaBranca");
            brancaObj.transform.SetParent(canvasObj.transform, false);
            var brancaRect = brancaObj.AddComponent<RectTransform>();
            brancaRect.anchorMin = Vector2.zero;
            brancaRect.anchorMax = Vector2.one;
            brancaRect.offsetMin = Vector2.zero;
            brancaRect.offsetMax = Vector2.zero;
            _telaBranca = brancaObj.AddComponent<Image>();
            _telaBranca.color = new Color(1f, 1f, 1f, 0f);
            _telaBranca.raycastTarget = false;

            // Contêiner do título temático no centro da tela
            var tituloHolder = new GameObject("BannerTituloFase");
            tituloHolder.transform.SetParent(canvasObj.transform, false);
            _rectTitulo = tituloHolder.AddComponent<RectTransform>();
            _rectTitulo.anchorMin = new Vector2(0.5f, 0.5f);
            _rectTitulo.anchorMax = new Vector2(0.5f, 0.5f);
            _rectTitulo.pivot = new Vector2(0.5f, 0.5f);
            _rectTitulo.anchoredPosition = new Vector2(0f, 36f);
            _rectTitulo.sizeDelta = new Vector2(1600f, 180f);

            _grupoTitulo = tituloHolder.AddComponent<CanvasGroup>();
            _grupoTitulo.alpha = 0f;
            _grupoTitulo.blocksRaycasts = false;
            _grupoTitulo.interactable = false;

            // Faixa escura sutil atrás do texto para destacar qualquer cor de tema
            var faixaObj = new GameObject("FaixaFundoTitulo");
            faixaObj.transform.SetParent(tituloHolder.transform, false);
            var faixaRect = faixaObj.AddComponent<RectTransform>();
            faixaRect.anchorMin = new Vector2(0.10f, 0.16f);
            faixaRect.anchorMax = new Vector2(0.90f, 0.84f);
            faixaRect.offsetMin = Vector2.zero;
            faixaRect.offsetMax = Vector2.zero;
            var faixaImg = faixaObj.AddComponent<Image>();
            faixaImg.color = new Color(0.03f, 0.04f, 0.08f, 0.68f);
            faixaImg.raycastTarget = false;

            var txtObj = new GameObject("TextoTituloFase");
            txtObj.transform.SetParent(tituloHolder.transform, false);
            var txtRect = txtObj.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;

            _textoTitulo = txtObj.AddComponent<Text>();
            _textoTitulo.font = fonte != null ? fonte : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _textoTitulo.text = "";
            _textoTitulo.fontSize = 84;
            _textoTitulo.fontStyle = FontStyle.Bold;
            _textoTitulo.alignment = TextAnchor.MiddleCenter;
            _textoTitulo.color = Color.white;
            _textoTitulo.raycastTarget = false;
            _textoTitulo.horizontalOverflow = HorizontalWrapMode.Overflow;
            _textoTitulo.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = txtObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.95f);
            outline.effectDistance = new Vector2(4f, -4f);

            var shadow = txtObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(6f, -6f);
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnBannerFase += AoBannerFase;
            CentralDeAvisos.OnTransicaoFaseSolicitada += AoTransicaoFaseSolicitada;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnBannerFase -= AoBannerFase;
            CentralDeAvisos.OnTransicaoFaseSolicitada -= AoTransicaoFaseSolicitada;
            RestaurarCamera();
        }

        private void AoBannerFase(string nomeFase, Color corTitulo)
        {
            if (_rotinaAtiva != null)
                StopCoroutine(_rotinaAtiva);

            _rotinaAtiva = StartCoroutine(RotinaBannerInicial(nomeFase, corTitulo));
        }

        private void AoTransicaoFaseSolicitada(string nomeFase, Color corTitulo, Action aoNoPicoBranco, Action aoConcluir)
        {
            if (_rotinaAtiva != null)
            {
                StopCoroutine(_rotinaAtiva);
                RestaurarCamera();
            }

            _rotinaAtiva = StartCoroutine(RotinaTransicaoCompleta(nomeFase, corTitulo, aoNoPicoBranco, aoConcluir));
        }

        private IEnumerator RotinaBannerInicial(string nomeFase, Color corTitulo)
        {
            DefinirAlphaBranco(0f);
            PrepararTitulo(nomeFase, corTitulo);

            // Fade-in rápido
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / 0.35f);
                _grupoTitulo.alpha = p;
                _rectTitulo.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, p);
                yield return null;
            }
            _grupoTitulo.alpha = 1f;
            _rectTitulo.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(1.85f);

            // Fade-out suave
            t = 0f;
            while (t < DuracaoFadeOutTitulo)
            {
                t += Time.unscaledDeltaTime;
                _grupoTitulo.alpha = 1f - Mathf.Clamp01(t / DuracaoFadeOutTitulo);
                yield return null;
            }

            _grupoTitulo.alpha = 0f;
            _rotinaAtiva = null;
        }

        private IEnumerator RotinaTransicaoCompleta(string nomeFase, Color corTitulo, Action aoNoPicoBranco, Action aoConcluir)
        {
            SalvarPosicaoCamera();
            _grupoTitulo.alpha = 0f;

            // 1. Tela fica gradativamente (mas rápido) branca + tremor crescente
            float t = 0f;
            while (t < DuracaoFadeParaBranco)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / DuracaoFadeParaBranco);
                DefinirAlphaBranco(p * p);
                AplicarTremorCamera(IntensidadeTremorMax * Mathf.Lerp(0.20f, 1f, p));
                yield return null;
            }
            DefinirAlphaBranco(1f);

            // 2. Pico branco: troca o mapa / expande ondas (15->25 na fase secreta)
            aoNoPicoBranco?.Invoke();

            t = 0f;
            while (t < DuracaoPicoBranco)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / DuracaoPicoBranco);
                AplicarTremorCamera(IntensidadeTremorMax * (1f - p));
                yield return null;
            }
            RestaurarCamera();

            // 3. Branca desaparece revelando a nova fase + nome da fase surge no centro na cor do tema
            PrepararTitulo(nomeFase, corTitulo);
            t = 0f;
            while (t < DuracaoFadeDoBranco)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / DuracaoFadeDoBranco);
                DefinirAlphaBranco(1f - p);
                _grupoTitulo.alpha = Mathf.Clamp01(p * 1.4f);
                _rectTitulo.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, p);
                yield return null;
            }
            DefinirAlphaBranco(0f);
            _grupoTitulo.alpha = 1f;
            _rectTitulo.localScale = Vector3.one;

            // Libera o início da onda / countdown assim que o novo mapa foi revelado
            aoConcluir?.Invoke();

            // 4. Mantém o título legível no centro e depois esmaece suavemente
            yield return new WaitForSecondsRealtime(DuracaoManterTitulo);

            t = 0f;
            while (t < DuracaoFadeOutTitulo)
            {
                t += Time.unscaledDeltaTime;
                _grupoTitulo.alpha = 1f - Mathf.Clamp01(t / DuracaoFadeOutTitulo);
                yield return null;
            }

            _grupoTitulo.alpha = 0f;
            _rotinaAtiva = null;
        }

        private void PrepararTitulo(string nomeFase, Color corTitulo)
        {
            if (_textoTitulo != null)
            {
                _textoTitulo.text = string.IsNullOrEmpty(nomeFase) ? "" : nomeFase.ToUpperInvariant();
                _textoTitulo.color = corTitulo;
            }
            if (_rectTitulo != null)
                _rectTitulo.localScale = Vector3.one;
        }

        private void DefinirAlphaBranco(float alpha)
        {
            if (_telaBranca != null)
                _telaBranca.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
        }

        private void SalvarPosicaoCamera()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                _posCameraOriginal = cam.transform.position;
                _cameraOriginalSalva = true;
            }
        }

        private void AplicarTremorCamera(float intensidade)
        {
            var cam = Camera.main;
            if (cam == null || !_cameraOriginalSalva)
                return;

            Vector2 desloc = UnityEngine.Random.insideUnitCircle * intensidade;
            cam.transform.position = new Vector3(
                _posCameraOriginal.x + desloc.x,
                _posCameraOriginal.y + desloc.y,
                _posCameraOriginal.z);
        }

        private void RestaurarCamera()
        {
            var cam = Camera.main;
            if (cam != null && _cameraOriginalSalva)
                cam.transform.position = _posCameraOriginal;
        }
    }
}
