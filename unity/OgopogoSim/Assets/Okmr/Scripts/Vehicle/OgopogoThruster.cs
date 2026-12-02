using System;
using UnityEngine;

namespace OkmrSim.Vehicle
{
    /// <summary>
    /// One Newton-commanded thruster with saturation and a simple first-order response.
    /// The direction is expressed in Unity body axes: x right, y up, z forward.
    /// </summary>
    public class OgopogoThruster : MonoBehaviour
    {
        public string motorName = "motor";
        public Rigidbody vehicleBody;
        public Vector3 thrustDirectionBody = Vector3.up;

        [Header("T200 at approximately 16 V, converted from kgf to N")]
        public float maxForwardThrustN = 51.5f;
        public float maxReverseThrustN = 39.9f;

        [Header("Response")]
        public float responseTimeConstantS = 0.08f;
        public float commandTimeoutS = 0.5f;

        [NonSerialized] public float desiredForceN;
        [NonSerialized] public float appliedForceN;

        private double lastCommandTime = double.NegativeInfinity;

        private void Awake()
        {
            if (vehicleBody == null)
            {
                vehicleBody = GetComponentInParent<Rigidbody>();
            }
        }

        public void SetDesiredForce(float forceN)
        {
            if (float.IsNaN(forceN) || float.IsInfinity(forceN))
            {
                forceN = 0.0f;
            }

            desiredForceN = forceN >= 0.0f
                ? Mathf.Min(forceN, maxForwardThrustN)
                : Mathf.Max(forceN, -maxReverseThrustN);
            lastCommandTime = Time.fixedTimeAsDouble;
        }

        public void ClearCommand()
        {
            desiredForceN = 0.0f;
            lastCommandTime = double.NegativeInfinity;
        }

        private void FixedUpdate()
        {
            if (vehicleBody == null)
            {
                vehicleBody = GetComponentInParent<Rigidbody>();
                if (vehicleBody == null)
                {
                    return;
                }
            }

            if (Time.fixedTimeAsDouble - lastCommandTime > commandTimeoutS)
            {
                desiredForceN = 0.0f;
            }

            float dt = Time.fixedDeltaTime;
            float alpha = responseTimeConstantS <= 0.0f
                ? 1.0f
                : dt / (responseTimeConstantS + dt);
            appliedForceN += (desiredForceN - appliedForceN) * alpha;

            Vector3 directionLocal = thrustDirectionBody.normalized;
            if (directionLocal.sqrMagnitude < 0.0001f || Mathf.Abs(appliedForceN) < 0.0001f)
            {
                return;
            }

            Vector3 directionWorld = vehicleBody.transform.TransformDirection(directionLocal);
            vehicleBody.AddForceAtPosition(directionWorld * appliedForceN, transform.position, ForceMode.Force);
        }
    }
}
