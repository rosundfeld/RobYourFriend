using System;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Zonzeira e condição do jogador. Só o servidor escreve; todos apenas reagem.
    /// </summary>
    [RequireComponent(typeof(Player))]
    public class PlayerStun : NetworkBehaviour
    {
        public event Action<PlayerCondition> OnConditionChanged;

        [Header("Configuração")]
        [SerializeField] private CombatSettingsSO settings;

        // Declarado antes da condição para chegar junto e já estar certo quando o corpo cair.
        private readonly NetworkVariable<Vector3> impact = new();
        private readonly NetworkVariable<PlayerCondition> condition = new();
        private readonly NetworkVariable<float> dizziness = new();

        private readonly NetworkVariable<bool> imprisoned = new();

        private Player player;
        private float timer; // Tempo restante de nocaute ou de levantar (servidor).
        private float lastHitTime;
        private float immuneUntil;

        public PlayerCondition Condition => condition.Value;
        public bool IsNormal => condition.Value == PlayerCondition.Normal;
        public float DizzinessNormalized => dizziness.Value / settings.maxDizziness;
        public Vector3 Impact => impact.Value;
        public bool IsImprisoned => imprisoned.Value;
        /// <summary>Só no servidor.</summary>
        public float LastHitTime => lastHitTime;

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

            switch (condition.Value)
            {
                case PlayerCondition.Normal:
                    Decay();
                    break;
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

        /// <summary>Servidor. Só ladrões acumulam Zonzeira.</summary>
        public void ServerAddDizziness(float amount, Vector3 hitImpulse)
        {
            if (!IsServer || player.Role != PlayerRole.Thief) return;
            if (MatchManager.Instance != null && !MatchManager.Instance.IsPlaying) return;
            if (imprisoned.Value) return; // O dono não golpeia através da grade.

            lastHitTime = Time.time; // Mesmo imune, o golpe interrompe um resgate.
            if (!IsNormal || Time.time < immuneUntil) return;

            dizziness.Value = Mathf.Min(dizziness.Value + amount, settings.maxDizziness);
            if (dizziness.Value < settings.maxDizziness) return;

            impact.Value = hitImpulse;
            timer = settings.knockOutDuration;
            condition.Value = PlayerCondition.KnockedOut;
        }

        public void ServerImprison()
        {
            if (!IsServer) return;

            imprisoned.Value = true;
            dizziness.Value = 0f;
            ServerGetUp();
        }

        public void ServerFree()
        {
            if (!IsServer) return;

            imprisoned.Value = false;
            immuneUntil = Time.time + settings.releaseImmunity;
        }

        /// <summary>Recomeço: em pé, sem Zonzeira, sem prisão e sem imunidade.</summary>
        public void ServerReset()
        {
            if (!IsServer) return;

            imprisoned.Value = false;
            dizziness.Value = 0f;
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
            condition.Value = PlayerCondition.KnockedOut;
        }

        public void ServerGetUp()
        {
            if (!IsServer || IsNormal || condition.Value == PlayerCondition.GettingUp) return;

            dizziness.Value = 0f;
            timer = settings.gettingUpDuration;
            condition.Value = PlayerCondition.GettingUp;
        }

        private void Decay()
        {
            if (dizziness.Value <= 0f || Time.time < lastHitTime + settings.decayDelay) return;

            dizziness.Value = Mathf.Max(0f, dizziness.Value - settings.decayPerSecond * Time.deltaTime);
        }

        private void Condition_OnValueChanged(PlayerCondition _, PlayerCondition current) => OnConditionChanged?.Invoke(current);

        /// <summary>Atalho para o Game Designer testar o Ragdoll sozinho (menu do componente, em Play).</summary>
        [ContextMenu("Testar nocaute (host)")]
        private void DebugKnockOut()
        {
            immuneUntil = 0f;
            ServerAddDizziness(settings.maxDizziness, -transform.forward * 3f);
        }
    }
}
