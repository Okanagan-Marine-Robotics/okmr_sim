using UnityEngine;

namespace OkmrSim.Vehicle
{
    /// <summary>
    /// Simple fully-submerged underwater dynamics model.
    /// Unity PhysX integrates rigidbody motion and collisions. This component adds the
    /// buoyancy and hydrodynamic damping that Unity does not model itself.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class UnderwaterDynamics : MonoBehaviour
    {
        [Header("Buoyancy")]
        public bool enableGravityAndBuoyancy = true;
        public float waterDensityKgPerM3 = 1000.0f;
        public float displacedVolumeM3 = 0.025f;
        public Vector3 centerOfBuoyancyLocal = Vector3.zero;

        [Header("Waterline")]
        [Tooltip("World-space y of the water surface. Buoyancy and drag fade out as the hull emerges.")]
        public float waterSurfaceY = 0.0f;

        [Header("Linear damping, Unity body axes x right y up z forward")]
        public bool enableHydrodynamicDamping = true;
        public Vector3 linearDampingBody = new Vector3(15.0f, 30.0f, 10.0f);
        public Vector3 quadraticDampingBody = new Vector3(40.0f, 80.0f, 20.0f);

        [Header("Angular damping, Unity body axes")]
        public Vector3 angularDampingBody = new Vector3(2.0f, 2.0f, 2.0f);
        public Vector3 angularQuadraticDampingBody = new Vector3(1.0f, 1.0f, 1.0f);

        [Header("Water current in Unity world coordinates")]
        public Vector3 waterCurrentWorld = Vector3.zero;

        private Rigidbody body;
        private Vector3 hullSizeLocal = new Vector3(0.5f, 0.28f, 0.75f);

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.useGravity = false;
            body.linearDamping = 0.0f;
            body.angularDamping = 0.0f;
            var box = GetComponent<BoxCollider>();
            if (box != null)
            {
                hullSizeLocal = box.size;
            }
        }

        // Fraction of the hull below the waterline, treating the rotated hull as a box.
        // 1 when the top of the hull is at or below the surface, 0 when the bottom clears it.
        private float SubmergedFraction()
        {
            Vector3 right = body.rotation * Vector3.right;
            Vector3 up = body.rotation * Vector3.up;
            Vector3 forward = body.rotation * Vector3.forward;
            float halfExtentY = 0.5f * (Mathf.Abs(right.y) * hullSizeLocal.x
                + Mathf.Abs(up.y) * hullSizeLocal.y
                + Mathf.Abs(forward.y) * hullSizeLocal.z);
            if (halfExtentY <= 0.0f)
            {
                return 1.0f;
            }
            float bottomY = body.worldCenterOfMass.y - halfExtentY;
            return Mathf.Clamp01((waterSurfaceY - bottomY) / (2.0f * halfExtentY));
        }

        private void FixedUpdate()
        {
            if (body == null)
            {
                return;
            }

            float submerged = SubmergedFraction();

            if (enableGravityAndBuoyancy)
            {
                // Unity's normal gravity is disabled so gravity and buoyancy can act at different points.
                body.AddForce(Physics.gravity * body.mass, ForceMode.Force);

                Vector3 buoyancyWorld = -Physics.gravity * waterDensityKgPerM3 * displacedVolumeM3 * submerged;
                Vector3 centerWorld = body.transform.TransformPoint(centerOfBuoyancyLocal);
                body.AddForceAtPosition(buoyancyWorld, centerWorld, ForceMode.Force);
            }

            if (!enableHydrodynamicDamping || submerged <= 0.0f)
            {
                return;
            }

            Quaternion inverseRotation = Quaternion.Inverse(body.rotation);
            Vector3 relativeWorldVelocity = body.linearVelocity - waterCurrentWorld;
            Vector3 localVelocity = inverseRotation * relativeWorldVelocity;
            Vector3 localDragForce = Vector3.zero;
            localDragForce.x = DampedAxisForce(localVelocity.x, linearDampingBody.x, quadraticDampingBody.x);
            localDragForce.y = DampedAxisForce(localVelocity.y, linearDampingBody.y, quadraticDampingBody.y);
            localDragForce.z = DampedAxisForce(localVelocity.z, linearDampingBody.z, quadraticDampingBody.z);
            body.AddForce(body.rotation * localDragForce * submerged, ForceMode.Force);

            Vector3 localAngularVelocity = inverseRotation * body.angularVelocity;
            Vector3 localAngularDragTorque = Vector3.zero;
            localAngularDragTorque.x = DampedAxisForce(localAngularVelocity.x, angularDampingBody.x, angularQuadraticDampingBody.x);
            localAngularDragTorque.y = DampedAxisForce(localAngularVelocity.y, angularDampingBody.y, angularQuadraticDampingBody.y);
            localAngularDragTorque.z = DampedAxisForce(localAngularVelocity.z, angularDampingBody.z, angularQuadraticDampingBody.z);
            body.AddTorque(body.rotation * localAngularDragTorque * submerged, ForceMode.Force);
        }

        private static float DampedAxisForce(float velocity, float linearCoefficient, float quadraticCoefficient)
        {
            return -linearCoefficient * velocity - quadraticCoefficient * velocity * Mathf.Abs(velocity);
        }

        private void OnValidate()
        {
            waterDensityKgPerM3 = Mathf.Max(0.0f, waterDensityKgPerM3);
            displacedVolumeM3 = Mathf.Max(0.0f, displacedVolumeM3);
        }
    }
}
