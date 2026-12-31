using UnityEngine;

namespace RobYourFriend
{
    /// <summary>
    /// Controlador PD que leva um Rigidbody até um ponto e uma rotação.
    /// A rigidez é a mesma para todos e a força tem teto: quem decide a sensação de peso é a massa.
    /// </summary>
    public static class PhysicsHold
    {
        public static void Drive(Rigidbody body, Vector3 centerTarget, Quaternion rotationTarget, PlayerSettingsSO settings, int hands = 1)
        {
            float frequency = Mathf.Min(settings.holdMaxFrequency, Mathf.Sqrt(settings.holdStiffness * hands / body.mass));
            Vector3 acceleration = (centerTarget - body.worldCenterOfMass) * (frequency * frequency)
                                   - body.linearVelocity * (2f * settings.holdDamping * frequency);
            // A gravidade entra antes do teto: objeto pesado demais não sai do chão.
            if (body.useGravity) acceleration -= Physics.gravity;
            body.AddForce(Vector3.ClampMagnitude(acceleration, settings.holdMaxForce * hands / body.mass), ForceMode.Acceleration);
            body.linearVelocity = Vector3.ClampMagnitude(body.linearVelocity, settings.holdMaxSpeed);

            Quaternion delta = rotationTarget * Quaternion.Inverse(body.rotation);
            if (delta.w < 0f) delta = new Quaternion(-delta.x, -delta.y, -delta.z, -delta.w); // Caminho mais curto.
            delta.ToAngleAxis(out float degrees, out Vector3 axis);
            if (float.IsInfinity(axis.x)) return;

            Vector3 tensor = body.inertiaTensor;
            float inertia = Mathf.Max(0.001f, (tensor.x + tensor.y + tensor.z) / 3f);
            float spin = Mathf.Min(settings.holdMaxFrequency, Mathf.Sqrt(settings.holdAngularStiffness / inertia));
            Vector3 angular = axis * (degrees * Mathf.Deg2Rad * spin * spin)
                              - body.angularVelocity * (2f * settings.holdDamping * spin);
            body.AddTorque(Vector3.ClampMagnitude(angular, settings.holdMaxTorque / inertia), ForceMode.Acceleration);
        }
    }
}
