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
        private float nextShoveTime; // Servidor.
        private float nextSlapTime; // Servidor.
        private float nextPullTime; // Servidor.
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
        public Vector3 HeadCenter => transform.position + Vector3.up * (1.6f - CrouchDrop);

        /// <summary>Cabeça de quem está em pé: o topo da cápsula. Vale igual para tiro e objeto arremessado.</summary>
        public bool IsHead(Vector3 point)
        {
            Vector3 local = point - transform.position;
            return local.y >= settings.headHeight - CrouchDrop && local.y <= 1.95f - CrouchDrop
                && new Vector2(local.x, local.z).magnitude <= player.Controller.radius + 0.05f;
        }

        private float CrouchDrop => player.IsCrouching ? 1.8f - Player.CrouchHeight : 0f;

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

        /// <summary>F olhando para alguém: empurra, dá um tapa no colega caído ou, preso, puxa o pé do dono.</summary>
        public void RequestShove(Player target) => ShoveRpc(target.NetworkObjectId);

        [Rpc(SendTo.Server)]
        private void ShoveRpc(ulong targetId, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || !IsNormal || inPoliceCustody.Value) return;
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetId, out NetworkObject found)) return;
            if (!found.TryGetComponent(out Player other) || other == player) return;
            if (Van.IsSeated(player) || Van.IsSeated(other)) return;
            if (player.Carry.IsCarrying || player.Interaction.HeldObject != null) return;

            Vector3 aim = other.transform.position + Vector3.up * 0.9f;
            if (!player.Interaction.IsWithinReach(aim)) return;
            Vector3 away = Vector3.ProjectOnPlane(other.transform.position - transform.position, Vector3.up).normalized;

            if (IsImprisoned) // Pela grade: só o pé do dono.
            {
                if (other.Role != PlayerRole.Owner || Time.time < nextPullTime) return;
                if (other.Stun.ServerKnockOut(-away * 2f, duration: settings.pullFootSeconds))
                    nextPullTime = Time.time + settings.pullFootCooldown;
                return;
            }

            // Nada de empurrar através de parede ou grade.
            if (Time.time < nextShoveTime || Physics.Linecast(player.Interaction.ViewPoint.position, aim, out RaycastHit hit,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && PlayerInteraction.PlayerOf(hit.collider) == null) return;

            if (player.Role == PlayerRole.Thief && other.Role == PlayerRole.Thief
                && other.Stun.Condition == PlayerCondition.KnockedOut)
            {
                nextShoveTime = Time.time + settings.slapCooldown;
                // A espera é de quem apanha: vários colegas batendo juntos não somam.
                if (Time.time < other.Stun.nextSlapTime) return;
                other.Stun.nextSlapTime = Time.time + settings.slapCooldown;
                other.Stun.timer -= settings.slapSeconds;
            }
            else if (other.Stun.IsNormal && !other.Stun.IsImprisoned)
            {
                nextShoveTime = Time.time + settings.shoveCooldown;
                other.PushRpc(away * settings.shoveSpeed + Vector3.up);
            }
            else return;
            ShoveSoundRpc(aim);
        }

        [Rpc(SendTo.Everyone, Delivery = RpcDelivery.Unreliable)]
        private void ShoveSoundRpc(Vector3 at) => Sfx.Play(SfxKind.Hit, at);

        /// <summary>Atalho para o Game Designer testar o Ragdoll sozinho (menu do componente, em Play).</summary>
        [ContextMenu("Testar nocaute (host)")]
        private void DebugKnockOut()
        {
            immuneUntil = 0f;
            ServerKnockOut(-transform.forward * 3f);
        }
    }
}
