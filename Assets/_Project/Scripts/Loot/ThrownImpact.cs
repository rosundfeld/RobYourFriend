using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Servidor: o voo de um objeto arremessado. Até quando é perigoso, onde tocou e quem acertou.</summary>
    public class ThrownImpact
    {
        private const float SweepSpacing = 0.1f;
        private const float StoppedSeconds = 0.4f;
        // O arremesso sai de perto da própria cabeça: só vale contra quem jogou depois de se afastar.
        private const float ThrowerArmDistance = 1f;

        private readonly Rigidbody body;
        private readonly Collider[] colliders;
        private readonly float radius;
        private readonly Action onHeadHit;

        private bool isFlying; // Desde o arremesso até parar ou acertar uma cabeça, contando ricochetes.
        private bool hasTouched; // Depois do primeiro toque o corpo já não sofre; a cabeça continua valendo.
        private float slowSeconds;
        private PlayerStun thrower;

        public bool WasThrown { get; private set; }
        public ulong ThrowerClientId { get; private set; }
        public Vector3 ThrowOrigin { get; private set; }
        public Vector3? LandingPoint { get; private set; }
        public Player Thrower => thrower != null ? thrower.GetComponent<Player>() : null;

        public ThrownImpact(Rigidbody body, Collider[] colliders, float radius, Action onHeadHit)
        {
            this.body = body;
            this.colliders = colliders;
            this.radius = radius;
            this.onHeadHit = onHeadHit;
        }

        public void Launch(Player by)
        {
            isFlying = true;
            hasTouched = false;
            slowSeconds = 0f;
            WasThrown = true;
            thrower = by.Stun;
            ThrowerClientId = by.OwnerClientId;
            ThrowOrigin = by.transform.position;
            LandingPoint = null;
        }

        /// <summary>Pego de novo: o arremesso anterior deixa de valer.</summary>
        public void Cancel()
        {
            isFlying = false;
            hasTouched = false;
            WasThrown = false;
            thrower = null;
        }

        // Parou: deixa de ser perigoso. Com folga, para o topo de um arremesso para cima não contar.
        public void Tick(float deltaTime)
        {
            slowSeconds = body.linearVelocity.sqrMagnitude < 1f ? slowSeconds + deltaTime : 0f;
            if (isFlying && slowSeconds > StoppedSeconds) isFlying = false;
        }

        // Cabeça: testa o trajeto do próximo passo de física, sem depender de qual ponto de contato a
        // colisão devolve (a face de uma caixa contra a cápsula é uma linha) nem deixar passar objeto rápido.
        public void SweepHeads(IReadOnlyList<NetworkClient> clients)
        {
            if (!isFlying) return;
            float speed = body.linearVelocity.magnitude;
            if (thrower == null || speed < thrower.Settings.headMinSpeed) return;

            bool throwerArmed = hasTouched
                || Vector3.Distance(body.worldCenterOfMass, thrower.HeadCenter) > radius + ThrowerArmDistance;

            Vector3 step = body.linearVelocity * Time.fixedDeltaTime;
            int samples = Mathf.Max(1, Mathf.CeilToInt(step.magnitude / SweepSpacing));
            foreach (NetworkClient client in clients)
            {
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out PlayerStun target)) continue;
                if (target == thrower && !throwerArmed) continue;
                if (target.Condition is PlayerCondition.KnockedOut or PlayerCondition.Carried) continue;
                if (!SweepTouches(target, step, samples)) continue;

                isFlying = false;
                if (!hasTouched) LandingPoint = body.position;
                Hit(target, speed, true);
                return;
            }
        }

        public void Collided(Collision collision)
        {
            if (!isFlying) return;
            float speed = collision.relativeVelocity.magnitude;
            bool first = !hasTouched;
            hasTouched = true;
            if (first) LandingPoint = body.position;

            PlayerStun target = collision.collider.GetComponentInParent<PlayerStun>();
            if (target == null || (first && target == thrower)) return;

            bool head = false;
            for (int i = 0; i < collision.contactCount; i++) head |= target.IsHead(collision.GetContact(i).point);
            // No corpo só o primeiro toque conta: nada de acerto repetido quicando.
            if (head) isFlying = false;
            if (head || first) Hit(target, speed, head);
        }

        private bool SweepTouches(PlayerStun target, Vector3 step, int samples)
        {
            Vector3 head = target.HeadCenter;
            for (int i = 0; i <= samples; i++)
            {
                Vector3 shift = step * (i / (float)samples);
                foreach (Collider part in colliders)
                {
                    Vector3 point = part.ClosestPoint(head - shift) + shift;
                    if (!target.IsHead(point)) continue;
                    // Parede no meio do caminho: quem decide é a colisão.
                    if (!Physics.Linecast(body.worldCenterOfMass, head, out RaycastHit hit, Physics.DefaultRaycastLayers,
                            QueryTriggerInteraction.Ignore)
                        || hit.rigidbody != null || hit.collider.GetComponentInParent<Player>() != null) return true;
                }
            }
            return false;
        }

        // Cabeça: qualquer objeto arremessado derruba, sem olhar a massa. Corpo: só os pesados; os leves empurram.
        private void Hit(PlayerStun target, float speed, bool head)
        {
            if (thrower == null) return;

            CombatSettingsSO settings = thrower.Settings;
            if (speed < (head ? settings.headMinSpeed : settings.impactMinSpeed)) return;

            Player player = target.GetComponent<Player>();
            Vector3 away = Vector3.ProjectOnPlane(player.transform.position - body.position, Vector3.up).normalized;
            float momentum = Mathf.Min(body.mass, settings.impactMassCap) * speed;
            Vector3 push = away * Mathf.Min(momentum * settings.impactPushPerMomentum, settings.impactMaxPush);

            if (!head && body.mass < settings.bodyKnockoutMass)
            {
                player.PushRpc(push);
                return;
            }
            if (!target.ServerKnockOut(push + Vector3.up * 2f, head, thrownAtHead: head)) return;

            if (head) onHeadHit();
            if (target != thrower) thrower.GetComponent<PlayerGrabber>().HitRpc(head);
        }
    }
}
