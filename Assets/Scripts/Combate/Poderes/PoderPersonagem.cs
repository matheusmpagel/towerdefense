using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Base de todos os poderes. O poder NÃO pergunta à torre se ela atirou:
    /// ele escuta a CentralDeAvisos (OnTorreDisparou, OnInimigoMorreu, OnInimigoChegouNaBase)
    /// e reage. Cada personagem usa uma subclasse com a sua regra (polimorfismo).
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
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        protected virtual void OnDisable()
        {
            CentralDeAvisos.OnTorreDisparou -= AoTorreDisparou;
            CentralDeAvisos.OnInimigoMorreu -= AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase -= AoInimigoChegouNaBase;
            CentralDeAvisos.OnInimigoRemovidoSemDano -= AoInimigoRemovidoSemDano;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            StopAllCoroutines();
        }

        // --- Reações aos eventos ---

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

        private void AoJogoEncerrado(bool vitoria)
        {
            jogoAtivo = false;
            _atingidos.Clear();
            StopAllCoroutines();
        }

        // --- Pontos de extensão ---

        protected virtual void AoDisparar(Inimigo alvo) { }
        protected virtual void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro) { }
        protected virtual void AoBaseAtingida(int dano) { }

        // --- Utilidades ---

        protected bool CadaN(int contador, int n) => n > 0 && contador > 0 && contador % n == 0;

        protected void Anunciar()
        {
            CentralDeAvisos.AvisarPoderAtivado(torre, nomePoder);
        }

        protected int Dano(float multiplicador)
        {
            return Mathf.Max(1, Mathf.RoundToInt(torre.DanoPorTiro * multiplicador));
        }

        protected void Ferir(Inimigo inimigo, int dano)
        {
            if (inimigo != null && inimigo.EstaVivo && dano > 0)
            {
                _atingidos.Add(inimigo);
                inimigo.ReceberDano(dano, torre.Elemento);
            }
        }

        /// <summary>Cópia dos inimigos no alcance (a lista original muda quando alguém morre).</summary>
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
    }
}
