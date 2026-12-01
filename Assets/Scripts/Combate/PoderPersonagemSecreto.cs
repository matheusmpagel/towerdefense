using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TowerDefense.Core;

namespace TowerDefense.Combate
{
    public enum TipoPoderSecreto
    {
        Nenhum = 0,
        Fernanda = 1,
        SkullKid = 2,
        TungTungTungSahur = 3
    }

    /// <summary>
    /// Controla os poderes exclusivos dos personagens secretos:
    /// - Fernanda (REPROVADO): fica parada; com Boss ativo, exibe balão "TÁ REPROVADO!!!" e mata o Boss instantaneamente.
    /// - Skull Kid (MAJORA): invoca a Lua atrás da UI no canto superior direito; após 1 min ela cai, treme a tela, fica branca 5s e crasha o jogo.
    /// - Tung Tung Tung Sahur (DANIEL67AURA): aparece gigante no meio da tela e crasha o jogo.
    /// </summary>
    public class PoderPersonagemSecreto : MonoBehaviour
    {
        [SerializeField] private TipoPoderSecreto tipoPoder = TipoPoderSecreto.Nenhum;

        private Torre _torre;
        private bool _efeitoAcionado;
        private bool _jogoEncerrado;

        private void Awake()
        {
            _torre = GetComponent<Torre>();
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnInimigoSpawnado += AoInimigoSpawnado;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnInimigoSpawnado -= AoInimigoSpawnado;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
        }

        private void Start()
        {
            if (tipoPoder == TipoPoderSecreto.Fernanda)
            {
                VerificarBossAtivoParaFernanda();
            }
            else if (tipoPoder == TipoPoderSecreto.SkullKid)
            {
                _efeitoAcionado = true;
                StartCoroutine(RotinaLuaMajora());
            }
            else if (tipoPoder == TipoPoderSecreto.TungTungTungSahur)
            {
                _efeitoAcionado = true;
                StartCoroutine(RotinaTungTungSahur());
            }
        }

        private void AoInimigoSpawnado(Inimigo inimigo)
        {
            if (_jogoEncerrado || tipoPoder != TipoPoderSecreto.Fernanda || _efeitoAcionado)
                return;

            if (inimigo != null && inimigo.EhBoss && inimigo.EstaVivo)
            {
                _efeitoAcionado = true;
                StartCoroutine(RotinaFernandaReprovado());
            }
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _jogoEncerrado = true;
        }

        private void VerificarBossAtivoParaFernanda()
        {
            if (_efeitoAcionado || _jogoEncerrado)
                return;

            var inimigos = FindObjectsByType<Inimigo>();
            for (int i = 0; i < inimigos.Length; i++)
            {
                if (inimigos[i] != null && inimigos[i].EhBoss && inimigos[i].EstaVivo)
                {
                    _efeitoAcionado = true;
                    StartCoroutine(RotinaFernandaReprovado());
                    return;
                }
            }
        }

        // --- 1. FERNANDA: "TÁ REPROVADO!!!" -> mata Boss instantaneamente ---
        private IEnumerator RotinaFernandaReprovado()
        {
            var (canvasObj, canvasTransform) = CriarCanvasOverlay("OverlayFernandaReprovado", 320);
            Font fonte = CarregarFonte();

            // Fundo escuro suave
            CriarPainel(canvasTransform, "Fundo", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.55f));

            // Sprite gigante da Fernanda
            var spriteObj = new GameObject("SpriteFernandaGrande");
            spriteObj.transform.SetParent(canvasTransform, false);
            var spRect = spriteObj.AddComponent<RectTransform>();
            spRect.anchorMin = new Vector2(0.5f, 0.5f);
            spRect.anchorMax = new Vector2(0.5f, 0.5f);
            spRect.pivot = new Vector2(0.5f, 0.5f);
            spRect.anchoredPosition = new Vector2(-240f, -20f);
            spRect.sizeDelta = new Vector2(460f, 460f);
            var spImg = spriteObj.AddComponent<Image>();
            spImg.sprite = _torre != null ? _torre.SpriteVisual : null;
            spImg.preserveAspect = true;

            // Rabicho do balão de fala apontando para o sprite
            var pontaObj = CriarPainel(canvasTransform, "PontaBalao",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(18f, 32f), new Vector2(54f, 54f), Color.white);
            pontaObj.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var outlinePonta = pontaObj.AddComponent<Outline>();
            outlinePonta.effectColor = Color.black;
            outlinePonta.effectDistance = new Vector2(4f, -4f);

            // Balão de fala branco
            var balaoBorda = CriarPainel(canvasTransform, "BalaoFalaBorda",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(280f, 70f), new Vector2(560f, 180f), Color.black);

            var balaoInterno = CriarPainel(balaoBorda.transform, "BalaoFalaBranco",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-12f, -12f), Color.white);

            var txt = CriarTexto(balaoInterno.transform, "TextoReprovado", "TÁ REPROVADO!!!", 52,
                TextAnchor.MiddleCenter, new Color(0.82f, 0.08f, 0.12f, 1f), fonte,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24f, -16f));
            txt.fontStyle = FontStyle.Bold;

            CentralDeAvisos.PublicarLog("[Fernanda] TÁ REPROVADO!!!");

            yield return new WaitForSecondsRealtime(2.6f);

            // Elimina instantaneamente qualquer Boss ativo na onda
            var inimigos = FindObjectsByType<Inimigo>();
            for (int i = 0; i < inimigos.Length; i++)
            {
                if (inimigos[i] != null && inimigos[i].EhBoss && inimigos[i].EstaVivo)
                {
                    inimigos[i].ReceberDano(Mathf.Max(999999, inimigos[i].VidaMaximaEfetiva * 10));
                }
            }

            if (canvasObj != null)
                Destroy(canvasObj);

            // Permite disparar novamente caso outro Boss apareça
            _efeitoAcionado = false;
        }

        // --- 2. SKULL KID: Lua atrás da UI -> após 1 min cai, treme, tela branca 5s e crasha ---
        private IEnumerator RotinaLuaMajora()
        {
            // SortingOrder 50: fica atrás da HUD principal (sortingOrder 100) no canto superior direito
            var (canvasObj, canvasTransform) = CriarCanvasOverlay("OverlayLuaMajora", 50);
            var canvas = canvasObj.GetComponent<Canvas>();

            Sprite spriteLua = Resources.Load<Sprite>("Sprites/LuaMajora");

            var luaObj = new GameObject("LuaMajora");
            luaObj.transform.SetParent(canvasTransform, false);
            var luaRect = luaObj.AddComponent<RectTransform>();
            luaRect.anchorMin = new Vector2(1f, 1f);
            luaRect.anchorMax = new Vector2(1f, 1f);
            luaRect.pivot = new Vector2(0.5f, 0.5f);
            luaRect.anchoredPosition = new Vector2(-72f, -54f);
            luaRect.sizeDelta = new Vector2(230f, 230f);

            var luaImg = luaObj.AddComponent<Image>();
            luaImg.sprite = spriteLua;
            luaImg.preserveAspect = true;
            luaImg.color = Color.white;

            CentralDeAvisos.PublicarLog("[Skull Kid] A Lua foi invocada... restam 60 segundos!");

            // Aguarda 1 minuto
            yield return new WaitForSeconds(60f);

            if (_jogoEncerrado || canvasObj == null)
                yield break;

            // Traz a Lua para a frente de tudo e começa a cair (crescendo cada vez mais)
            canvas.sortingOrder = 350;
            luaRect.anchorMin = new Vector2(0.5f, 0.5f);
            luaRect.anchorMax = new Vector2(0.5f, 0.5f);
            Vector2 posInicial = new Vector2(888f, 486f);
            Vector2 posFinal = Vector2.zero;
            luaRect.anchoredPosition = posInicial;

            Camera cam = Camera.main;
            Vector3 posCamOriginal = cam != null ? cam.transform.position : Vector3.zero;

            const float duracaoQueda = 6.0f;
            float decorrido = 0f;
            while (decorrido < duracaoQueda)
            {
                decorrido += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(decorrido / duracaoQueda);
                float curva = t * t; // acelera conforme cai

                float tamanho = Mathf.Lerp(230f, 2400f, curva);
                luaRect.sizeDelta = new Vector2(tamanho, tamanho);
                luaRect.anchoredPosition = Vector2.Lerp(posInicial, posFinal, t);

                if (cam != null)
                {
                    float intensidade = Mathf.Lerp(0.05f, 0.65f, curva);
                    cam.transform.position = posCamOriginal + new Vector3(
                        Random.Range(-intensidade, intensidade),
                        Random.Range(-intensidade, intensidade), 0f);
                }

                yield return null;
            }

            // Impacto! Tela branca + tremor muito forte por 5 segundos
            var telaBranca = CriarPainel(canvasTransform, "TelaBrancaImpacto",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, Color.white);
            telaBranca.transform.SetAsLastSibling();

            float tempoBranco = 0f;
            while (tempoBranco < 5.0f)
            {
                tempoBranco += Time.unscaledDeltaTime;
                if (cam != null)
                {
                    float intensidade = Mathf.Lerp(1.1f, 0.25f, tempoBranco / 5.0f);
                    cam.transform.position = posCamOriginal + new Vector3(
                        Random.Range(-intensidade, intensidade),
                        Random.Range(-intensidade, intensidade), 0f);
                }
                yield return null;
            }

            if (cam != null)
                cam.transform.position = posCamOriginal;

            ForcarCrashDoJogo(canvasTransform, "A LUA CAIU.");
        }

        // --- 3. TUNG TUNG TUNG SAHUR: aparece gigante no meio da tela e crasha o jogo ---
        private IEnumerator RotinaTungTungSahur()
        {
            var (canvasObj, canvasTransform) = CriarCanvasOverlay("OverlayTungTung", 360);

            CriarPainel(canvasTransform, "Fundo", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.85f));

            var imgObj = new GameObject("SpriteTungTungGigante");
            imgObj.transform.SetParent(canvasTransform, false);
            var rect = imgObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(740f, 740f);

            var img = imgObj.AddComponent<Image>();
            img.sprite = _torre != null ? _torre.SpriteVisual : null;
            img.preserveAspect = true;

            Camera cam = Camera.main;
            Vector3 posCamOriginal = cam != null ? cam.transform.position : Vector3.zero;

            float t = 0f;
            while (t < 1.6f)
            {
                t += Time.unscaledDeltaTime;
                float escala = 1f + Mathf.Sin(t * 24f) * 0.06f;
                rect.localScale = new Vector3(escala, escala, 1f);
                if (cam != null)
                {
                    cam.transform.position = posCamOriginal + new Vector3(
                        Random.Range(-0.45f, 0.45f), Random.Range(-0.45f, 0.45f), 0f);
                }
                yield return null;
            }

            if (cam != null)
                cam.transform.position = posCamOriginal;

            ForcarCrashDoJogo(canvasTransform, "TUNG TUNG TUNG SAHUR");
        }

        private void ForcarCrashDoJogo(Transform canvasTransform, string motivo)
        {
#if UNITY_EDITOR
            // No Editor: congela o jogo sem fechar o Unity Editor para permitir testar com segurança
            Time.timeScale = 0f;
            Debug.LogError($"[CRASH SIMULADO NO EDITOR] {motivo} — Na build WebGL o jogo crasha e exige F5!");
            var aviso = CriarTexto(canvasTransform, "TextoCrashSimulado",
                $"{motivo}\n\n[CRASH SIMULADO NO EDITOR — NA WEB EXIGE F5]", 36,
                TextAnchor.MiddleCenter, Color.red, CarregarFonte(),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            aviso.fontStyle = FontStyle.Bold;
#else
            // Em WebGL / Build real: encerra o runtime com erro fatal, forçando F5 no navegador
            UnityEngine.Diagnostics.Utils.ForceCrash(UnityEngine.Diagnostics.ForcedCrashCategory.FatalError);
#endif
        }

        private static (GameObject, Transform) CriarCanvasOverlay(string nome, int sortingOrder)
        {
            var canvasObj = new GameObject(nome);
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            return (canvasObj, canvasObj.transform);
        }

        private static Font CarregarFonte()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null)
                f = Font.CreateDynamicFontFromOSFont("Arial", 32);
            return f;
        }

        private static GameObject CriarPainel(Transform pai, string nome, Vector2 anchorMin, Vector2 anchorMax,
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

        private static Text CriarTexto(Transform pai, string nome, string conteudo, int tamanhoFonte,
            TextAnchor alinhamento, Color cor, Font fonte, Vector2 anchorMin, Vector2 anchorMax,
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
            txt.font = fonte;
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
