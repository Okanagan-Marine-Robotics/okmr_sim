using System.Collections.Generic;
using UnityEngine;

namespace OkmrSim.Vehicle
{
    /// <summary>
    /// Applies eight Newton thrust commands in MotorThrust order:
    /// fli, fri, bli, bri, flo, fro, blo, bro.
    /// </summary>
    public class OgopogoThrusterController : MonoBehaviour
    {
        public List<OgopogoThruster> thrusters = new List<OgopogoThruster>();

        public int ThrusterCount => thrusters.Count;

        public void ApplyThrustNewtons(IList<float> forces)
        {
            for (int i = 0; i < thrusters.Count; i++)
            {
                if (thrusters[i] == null)
                {
                    continue;
                }

                if (forces != null && i < forces.Count)
                {
                    thrusters[i].SetDesiredForce(forces[i]);
                }
                else
                {
                    thrusters[i].SetDesiredForce(0.0f);
                }
            }
        }

        public void ClearCommands()
        {
            foreach (OgopogoThruster thruster in thrusters)
            {
                if (thruster != null)
                {
                    thruster.ClearCommand();
                }
            }
        }
    }
}
