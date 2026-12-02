using UnityEngine;

namespace OkmrSim.Utilities
{
    /// <summary>
    /// Conversion helpers between ROS forward-left-up body coordinates and Unity body coordinates.
    /// Unity body coordinates are x right, y up, z forward.
    /// </summary>
    public static class UnityFrameConversions
    {
        public static Vector3 RosBodyToUnityVector(Vector3 rosBody)
        {
            return new Vector3(-rosBody.y, rosBody.z, rosBody.x);
        }

        public static Vector3 RosBodyToUnityVector(float forward, float left, float up)
        {
            return new Vector3(-left, up, forward);
        }

        public static Vector3 UnityToRosBodyVector(Vector3 unityBody)
        {
            return new Vector3(unityBody.z, -unityBody.x, unityBody.y);
        }
    }
}
