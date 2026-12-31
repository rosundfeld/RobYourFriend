using System;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Nocaute de um golpe só e condição do jogador, para ladrões e dono. Todo ataque passa por aqui.
    /// Só o servidor escreve; todos apenas reagem.
    /// </summary>
    [RequireComponent(typeof(Player))]
    public class PlayerStun : NetworkBehaviour
    {
        public event Action<PlayerCondition> OnConditionChanged;

        [Header("Configuração")]
        [SerializeField] private CombatSettingsSO settings;

        // Declarados antes da condição para chegarem juntos e já estarem certos quando o corpo cair.
        private readonly NetworkVariable<Vector3> impact = new();
        private readonly NetworkVariable<bool> headHit = new();
        private readonly NetworkVariable<PlayerCondition> condition = new();

        private readonly NetworkVariable<bool> imprisoned = new();
        private readonly NetworkVariable<double> policeArrival = new(); // Hora do servidor; zero: sem contagem.
        private readonly NetworkVariable<bool> inPoliceCustody = new();

        private float timer; // Tempo restante de nocaute ou de levantar (servidor).
        private float lastHitTime;
        private float immuneUntil;
        private Player player;

        public CombatSettingsSO Settings => settings;
        public PlayerCondition Condition => condition.Value;
        public bool IsNormal => condition.Value == PlayerCondition.Normal;
        public Vector3 Impact => impact.Value;
        public bool HeadHit => headHit.Value;
        public bool IsImprisoned => imprisoned.Value;
        /// <summary>O prazo acabou: não há mais resgate nem fuga nesta noite.</summary>
        public bool IsInPoliceCustody => inPoliceCustody.Value;
        /// <summary>Segundos até a polícia chegar, em qualquer tela. Negativo: sem contagem.</summary>
        public float PoliceSecondsLeft => policeArrival.Value <= 0d ? -1f
            : Mathf.Max(0f, (float)(policeArrival.Value - NetworkManager.ServerTime.Time));
        /// <summary>Só no servidor.</summary>
        public float LastHitTime => lastHitTime;

        /// <summary>Centro da cabeça de quem está em pé (o olho da câmera).</summary>
        public Vector3 HeadCenter => transform.position + Vector3.up * 1.6f;

        /// <summary>Cabeça de quem está em pé: o topo da cápsula. Vale igual para tiro e objeto arremessado.</summary>
        public bool IsHead(Vector3 point)
        {
            Vector3 local = point - transform.position;
            return local.y >= settings.headHeight && local.y <= 1.95f
                && new Vector2(local.x, local.z).magnitude <= player.Controller.radius + 0.05f;
        }

        private void Awake() => player = GetComponent<Player>();

        public override void OnNetworkSpawn()
        {
            condition.OnValueChanged += Condition_OnValueChanged;
            // Quem entra no meio de um nocaute também vê o corpo caído.
            if (!IsNormal) OnConditionChanged?.Invoke(condition.Value);
        }

        public override void OnNetworkDespawn() => condition.OnValueChanged -= Condition_OnValueChanged;

        private void Update()
        {
            if (!IsSpawned || !IsServer) return;

            if (policeArrival.Value > 0d && NetworkManager.ServerTime.Time >= policeArrival.Value)
            {
                policeArrival.Value = 0d;
                inPoliceCustody.Value = true;
            }

            switch (condition.Value)
            {
                case PlayerCondition.KnockedOut:
                    timer -= Time.deltaTime;
                    if (timer <= 0f) ServerGetUp();
                    break;
                case PlayerCondition.GettingUp:
                    timer -= Time.deltaTime;
                    if (timer > 0f) break;
                    immuneUntil = Mathf.Max(immuneUntil, Time.time + settings.immunityDuration);
                    condition.Value = PlayerCondition.Normal;
                    break;
                // Carried: o relógio do nocaute fica parado.
            }
        }

        /// <summary>
        /// Servidor. Devolve se o golpe derrubou. Objeto arremessado na cabeça derruba sempre:
        /// ignora imunidade, grade e fase da partida.
        /// </summary>
        public bool ServerKnockOut(Vector3 velocity, bool head = false, bool thrownAtHead = false, float duration = 0f)
        {
            if (!IsServer) return false;
            if (!thrownAtHead && MatchManager.Instance != null && !MatchManager.Instance.IsPlaying) return false;
            if (!thrownAtHead && imprisoned.Value) return false; // Ninguém golpeia através da grade.

            lastHitTime = Time.time; // Mesmo imune, o golpe interrompe um resgate.
            if (condition.Value is PlayerCondition.KnockedOut or PlayerCondition.Carried) return false;
            if (!thrownAtHead && (!IsNormal || Time.time < immuneUntil)) return false;

            impact.Value = velocity;
            headHit.Value = head;
            timer = duration > 0f ? duration : settings.knockOutDuration;
            condition.Value = PlayerCondition.KnockedOut;
            return true;
        }

        public void ServerImprison()
        {
            if (!IsServer) return;

            imprisoned.Value = true;
            ServerGetUp();
        }

        /// <summary>Servidor: hora em que a polícia leva o preso; zero cancela.</summary>
        public void ServerSetPoliceArrival(double serverTime)
        {
            if (IsServer && !inPoliceCustody.Value) policeArrival.Value = serverTime;
        }

        public void ServerFree()
        {
            if (!IsServer || inPoliceCustody.Value) return;

            imprisoned.Value = false;
            policeArrival.Value = 0d;
            immuneUntil = Time.time + settings.releaseImmunity;
        }

        /// <summary>Recomeço: em pé, sem prisão e sem imunidade.</summary>
        public void ServerReset()
        {
            if (!IsServer) return;

            imprisoned.Value = false;
            inPoliceCustody.Value = false;
            policeArrival.Value = 0d;
            immuneUntil = 0f;
            condition.Value = PlayerCondition.Normal;
        }

        public void ServerSetCarried()
        {
            if (IsServer && condition.Value == PlayerCondition.KnockedOut) condition.Value = PlayerCondition.Carried;
        }

        public void ServerSetDropped()
        {
            if (!IsServer || condition.Value != PlayerCondition.Carried) return;

            timer = Mathf.Max(timer, settings.minimumAfterDropped);
            impact.Value = Vector3.zero;
            headHit.Value = false;
            condition.Value = PlayerCondition.KnockedOut;
        }

        public void ServerGetUp()
        {
            if (!IsServer || IsNormal || condition.Value == PlayerCondition.GettingUp) return;

            timer = settings.gettingUpDuration;
            condition.Value = PlayerCondition.GettingUp;
        }

        private void Condition_OnValueChanged(PlayerCondition _, PlayerCondition current) => OnConditionChanged?.Invoke(current);

        /// <summary>Atalho para o Game Designer testar o Ragdoll sozinho (menu do componente, em Play).</summary>
        [ContextMenu("Testar nocaute (host)")]
        private void DebugKnockOut()
        {
            immuneUntil = 0f;
            ServerKnockOut(-transform.forward * 3f);
        }
    }
}
