using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Base de todos os poderes. O poder NÃO pergunta à torre se ela atirou:
    /// ele escuta a CentralDeAvisos e reage. Cada personagem tem a sua subclasse
    /// (PoderKratos, PoderJotaro...) e sobrescreve só os eventos que importam para ele.
    /// </summary>
    [RequireComponent(typeof(Torre))]
    public abstract class PoderPersonagem : MonoBehaviour
    {
        [SerializeField] protected string nomePoder = "Poder";
        [SerializeField, TextArea] protected string descricao = "";

        protected Torre torre;
        protected bool jogoAtivo = true;
        protected int disparos;
        protected int abates;

        // Inimigos que esta torre já acertou: serve para saber quem abateu quem.
        private readonly HashSet<Inimigo> _atingidos = new HashSet<Inimigo>();

        public string NomePoder => nomePoder;
        public string Descricao => descricao;

        protected virtual void Awake()
        {
            torre = GetComponent<Torre>();
        }

        protected virtual void OnEnable()
        {
            CentralDeAvisos.OnTorreDisparou += AoTorreDisparou;
            CentralDeAvisos.OnInimigoMorreu += AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase += AoInimigoChegouNaBase;
            CentralDeAvisos.OnInimigoRemovidoSemDano += AoInimigoRemovidoSemDano;
            CentralDeAvisos.OnInimigoEntrouNoAlcance += AoEntrouNoAlcance;
            CentralDeAvisos.OnInimigoSpawnado += AoSpawn;
            CentralDeAvisos.OnInimigoRecebeuDano += AoDano;
            CentralDeAvisos.OnOndaIniciada += AoOnda;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        protected virtual void OnDisable()
        {
            CentralDeAvisos.OnTorreDisparou -= AoTorreDisparou;
            CentralDeAvisos.OnInimigoMorreu -= AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase -= AoInimigoChegouNaBase;
            CentralDeAvisos.OnInimigoRemovidoSemDano -= AoInimigoRemovidoSemDano;
            CentralDeAvisos.OnInimigoEntrouNoAlcance -= AoEntrouNoAlcance;
            CentralDeAvisos.OnInimigoSpawnado -= AoSpawn;
            CentralDeAvisos.OnInimigoRecebeuDano -= AoDano;
            CentralDeAvisos.OnOndaIniciada -= AoOnda;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            StopAllCoroutines();
        }

        // --- Reações aos eventos da central ---

        private void AoTorreDisparou(Torre quemDisparou, Inimigo alvo)
        {
            if (quemDisparou != torre || !jogoAtivo || alvo == null)
                return;

            _atingidos.Add(alvo);
            disparos++;
            AoDisparar(alvo);
        }

        private void AoInimigoMorreu(Inimigo inimigo, int recompensaOuro)
        {
            if (!_atingidos.Remove(inimigo) || !jogoAtivo)
                return;

            abates++;
            AoAbaterInimigo(inimigo, recompensaOuro);
        }

        private void AoInimigoChegouNaBase(Inimigo inimigo, int danoNaBase)
        {
            _atingidos.Remove(inimigo);
            if (jogoAtivo)
                AoBaseAtingida(danoNaBase);
        }

        private void AoInimigoRemovidoSemDano(Inimigo inimigo)
        {
            _atingidos.Remove(inimigo);
        }

        private void AoEntrouNoAlcance(Torre dona, Inimigo inimigo)
        {
            if (dona == torre && jogoAtivo && inimigo != null)
                AoInimigoEntrouNoAlcance(inimigo);
        }

        private void AoSpawn(Inimigo inimigo)
        {
            if (jogoAtivo && inimigo != null)
                AoInimigoSpawnado(inimigo);
        }

        private void AoDano(Inimigo inimigo, int dano, int vidaRestante)
        {
            if (jogoAtivo && inimigo != null)
                AoQualquerDano(inimigo, dano, vidaRestante);
        }

        private void AoOnda(int numero, int total)
        {
            if (jogoAtivo)
                AoOndaIniciada(numero, total);
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            jogoAtivo = false;
            _atingidos.Clear();
            StopAllCoroutines();
        }

        // --- Pontos de extensão: cada personagem sobrescreve o que precisa ---

        protected virtual void AoDisparar(Inimigo alvo) { }
        protected virtual void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro) { }
        protected virtual void AoBaseAtingida(int dano) { }
        protected virtual void AoInimigoEntrouNoAlcance(Inimigo inimigo) { }
        protected virtual void AoInimigoSpawnado(Inimigo inimigo) { }
        protected virtual void AoQualquerDano(Inimigo inimigo, int dano, int vidaRestante) { }
        protected virtual void AoOndaIniciada(int numero, int total) { }

        // --- Utilidades ---

        protected bool CadaN(int contador, int n) => n > 0 && contador > 0 && contador % n == 0;

        protected void Anunciar() => CentralDeAvisos.AvisarPoderAtivado(torre, nomePoder);

        protected int Dano(float multiplicador) => Mathf.Max(1, Mathf.RoundToInt(torre.DanoPorTiro * multiplicador));

        protected void Ferir(Inimigo inimigo, int dano)
        {
            if (inimigo != null && inimigo.EstaVivo && dano > 0)
            {
                _atingidos.Add(inimigo);
                inimigo.ReceberDano(dano, torre.Elemento);
            }
        }

        protected void Executar(Inimigo inimigo)
        {
            if (inimigo != null && inimigo.EstaVivo)
                Ferir(inimigo, inimigo.VidaAtual * 10 + 1);
        }

        protected void Lentidao(Inimigo inimigo, float fator, float duracao)
        {
            if (inimigo != null && inimigo.EstaVivo)
                inimigo.AplicarLentidao(fator, duracao);
        }

        protected void Parar(Inimigo inimigo, float duracao) => Lentidao(inimigo, 0f, duracao);

        // Ouro e cura passam pela central: economia e base escutam os eventos.
        protected void GanharOuro(int quantidade)
        {
            if (quantidade > 0) CentralDeAvisos.AvisarOuroBonus(torre, quantidade);
        }

        protected void CurarBase(int quantidade)
        {
            if (quantidade > 0) CentralDeAvisos.AvisarBaseCurada(quantidade);
        }

        /// <summary>Boss e criaturas fortes resistem a poderes de morte instantânea.</summary>
        protected static bool Resistente(Inimigo inimigo) => inimigo.EhBoss || inimigo.EhCriaturaForte;

        protected static float FracaoVida(Inimigo inimigo)
        {
            return inimigo.VidaMaximaEfetiva > 0 ? (float)inimigo.VidaAtual / inimigo.VidaMaximaEfetiva : 1f;
        }

        /// <summary>Cópia dos inimigos vivos no alcance (a lista original muda quando alguém morre).</summary>
        protected List<Inimigo> InimigosNoAlcance()
        {
            var lista = new List<Inimigo>();
            var alvos = torre.AlvosNoAlcance;
            for (int i = 0; i < alvos.Count; i++)
            {
                if (alvos[i] != null && alvos[i].EstaVivo)
                    lista.Add(alvos[i]);
            }
            return lista;
        }

        protected List<Inimigo> Perto(Vector3 centro, float raio)
        {
            var lista = InimigosNoAlcance();
            lista.RemoveAll(x => Vector2.Distance(x.transform.position, centro) > raio);
            return lista;
        }

        protected static Inimigo Aleatorio(List<Inimigo> lista)
        {
            return lista.Count == 0 ? null : lista[Random.Range(0, lista.Count)];
        }

        protected static Inimigo MaisAvancado(List<Inimigo> lista)
        {
            Inimigo melhor = null;
            foreach (var x in lista)
                if (melhor == null || x.ProgressoNoCaminho > melhor.ProgressoNoCaminho) melhor = x;
            return melhor;
        }

        protected static Inimigo MaisForte(List<Inimigo> lista)
        {
            Inimigo melhor = null;
            foreach (var x in lista)
                if (melhor == null || x.VidaAtual > melhor.VidaAtual) melhor = x;
            return melhor;
        }

        protected static Inimigo MaisFraco(List<Inimigo> lista)
        {
            Inimigo melhor = null;
            foreach (var x in lista)
                if (melhor == null || x.VidaAtual < melhor.VidaAtual) melhor = x;
            return melhor;
        }
    }
}
