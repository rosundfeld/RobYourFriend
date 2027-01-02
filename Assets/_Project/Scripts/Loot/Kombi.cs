using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Zona de entrega: saque inteiro dentro e solto por um tempo é depositado e some.
    /// Só o servidor soma. O dono não entra na zona.
    /// </summary>
    public class Kombi : NetworkBehaviour
    {
        /// <summary>Em todas as telas: valor, bônus, faixa (-1 sem cesta) e quem arremessou.</summary>
        public static event Action<int, int, int, ulong> OnDeposit;

        [Header("Configuração")]
        [SerializeField] private MatchSettingsSO settings;

        [Header("Ajuste")]
        [Tooltip("Raio da zona, em metros, a partir deste objeto.")]
        [SerializeField] private float radius = 2.5f;
        [Tooltip("Distância mínima do dono até a zona. Some quando a fuga abre.")]
        [SerializeField] private float ownerKeepOut = 8f;
        [Tooltip("Onde o saque entregue aparece arrumado. Vazio: não aparece.")]
        [SerializeField] private VanCargo cargo;

        private readonly NetworkVariable<int> total = new();
        private readonly NetworkVariable<int> goal = new(); // Zero: a meta cheia.
        private readonly NetworkList<int> delivered = new(); // Valor de cada saque entregue na partida.
        private readonly NetworkVariable<int> stolenTonight = new();
        private readonly Collider[] found = new Collider[64];
        // Tempo de cada saque dentro da zona; o segundo é o rascunho do quadro atual.
        private Dictionary<GrabbableObject, float> inside = new();
        private Dictionary<GrabbableObject, float> next = new();

        public int Total => total.Value;
        public int Delivered => delivered.Count;
        /// <summary>Valor do saque entregue nesta noite, sem bônus. Libera a fuga.</summary>
        public int StolenTonight => stolenTonight.Value;
        public int Goal => goal.Value > 0 ? goal.Value : settings.lootGoal;
        public bool IsGoalReached => total.Value >= Goal;
        /// <summary>Raio em que o dono não entra nem arma nada.</summary>
        public float OwnerKeepOut => ownerKeepOut;
        public string TierName(int tier) => settings.basketTiers[tier].name;

        public override void OnNetworkSpawn() => ServerReset();

        private void Update()
        {
            if (!IsSpawned) return;
            SyncCargo();

            // O dono só chega à Kombi numa fuga em andamento: liberar cedo não abre a entrega para ele.
            bool fleeing = MatchManager.Instance != null && MatchManager.Instance.EscapeOpen
                           && Van.Instance != null && Van.Instance.IsSpawned && Van.Instance.EngineOn;
            if (!fleeing) KeepOwnerOut();
            if (IsServer && (MatchManager.Instance == null || MatchManager.Instance.IsPlaying)) ServerDeposit();
        }

        public bool Contains(Vector3 point) =>
            Vector3.ProjectOnPlane(point - transform.position, Vector3.up).magnitude <= radius;

        public void ServerReset()
        {
            if (!IsServer) return;

            total.Value = 0;
            goal.Value = 0;
            delivered.Clear();
            stolenTonight.Value = 0;
            inside.Clear();
        }

        public void ServerStartNight() => stolenTonight.Value = 0;

        /// <summary>Servidor, no começo da noite: -20% na meta por ladrão ausente (GDD 15).</summary>
        public void ServerScaleGoal(int thieves)
        {
            if (IsServer) goal.Value = GoalFor(thieves);
        }

        /// <summary>Quem volta no meio da noite traz a meta de volta; ela nunca baixa até a próxima.</summary>
        public void ServerRaiseGoal(int thieves)
        {
            if (IsServer && GoalFor(thieves) > goal.Value) goal.Value = GoalFor(thieves);
        }

        private int GoalFor(int thieves) =>
            Mathf.RoundToInt(settings.lootGoal * (1f - 0.2f * Mathf.Clamp(4 - thieves, 0, 3)));

        public void ServerAddBonus(int amount)
        {
            if (IsServer) total.Value += amount;
        }

        private void ServerDeposit()
        {
            // Objeto segurado está com os colisores desligados: a busca já o ignora.
            int count = Physics.OverlapSphereNonAlloc(transform.position, radius, found,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            next.Clear();
            for (int i = 0; i < count; i++)
            {
                if (found[i].attachedRigidbody == null) continue;
                if (!found[i].attachedRigidbody.TryGetComponent(out GrabbableObject loot)) continue;
                if (next.ContainsKey(loot) || !loot.IsSpawned || !loot.IsServer || loot.IsHeld || loot.Value <= 0) continue;
                // A caçamba segura a cesta: sem isto o arremesso longo quica e escorrega para fora.
                if (loot.TryStopBasket(this)) continue;
                if (!IsFullyInside(found[i].bounds)) continue;

                inside.TryGetValue(loot, out float seconds);
                seconds += Time.deltaTime;
                if (seconds < settings.depositSeconds)
                {
                    next.Add(loot, seconds);
                    continue;
                }

                int tier = BasketTierOf(loot);
                int bonus = tier < 0 ? 0 : Mathf.RoundToInt(loot.Value * settings.basketTiers[tier].bonus);
                total.Value += loot.Value + bonus;
                stolenTonight.Value += loot.Value;
                delivered.Add(loot.Value);
                DepositRpc(loot.Value, bonus, tier, loot.ThrowerClientId);
                loot.NetworkObject.Despawn(); // Sumiu: não há como contar duas vezes nem recuperar.
            }
            (inside, next) = (next, inside);
        }

        // Vale também para quem entrou depois: a lista chega inteira.
        private void SyncCargo()
        {
            if (cargo == null) return;
            if (cargo.Count > delivered.Count) cargo.Clear();
            while (cargo.Count < delivered.Count) cargo.Add(delivered[cargo.Count]);
        }

        // Cesta: foi arremessado e o primeiro toque já foi dentro da zona (bater fora e rolar não vale).
        private int BasketTierOf(GrabbableObject loot)
        {
            if (!loot.WasThrown || loot.LandingPoint is not { } landing || !Contains(landing)) return -1;

            return settings.TierFor(Vector3.ProjectOnPlane(loot.ThrowOrigin - transform.position, Vector3.up).magnitude);
        }

        [Rpc(SendTo.Everyone)]
        private void DepositRpc(int value, int bonus, int tier, ulong throwerClientId)
        {
            Sfx.Play(tier < 0 ? SfxKind.Horn : SfxKind.Basket, transform.position, 1f);
            OnDeposit?.Invoke(value, bonus, tier, throwerClientId);
        }

        private bool IsFullyInside(Bounds bounds)
        {
            Vector3 offset = bounds.center - transform.position;
            float reach = new Vector2(offset.x, offset.z).magnitude
                          + Mathf.Max(bounds.extents.x, bounds.extents.z);
            return reach <= radius;
        }

        // Quem move o personagem é o dono dele: cada tela só empurra o próprio jogador.
        private void KeepOwnerOut()
        {
            NetworkObject playerObject = NetworkManager.LocalClient?.PlayerObject;
            if (playerObject == null || !playerObject.TryGetComponent(out Player player)) return;
            if (player.Role != PlayerRole.Owner || !player.Controller.enabled) return;

            Vector3 offset = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
            float overlap = ownerKeepOut + player.Controller.radius - offset.magnitude;
            if (overlap <= 0f) return;

            Vector3 outward = offset.sqrMagnitude > 0.01f ? offset.normalized : Vector3.forward;
            player.Controller.Move(outward * overlap);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, radius);
            Gizmos.DrawWireSphere(transform.position, ownerKeepOut);
        }
    }
}
