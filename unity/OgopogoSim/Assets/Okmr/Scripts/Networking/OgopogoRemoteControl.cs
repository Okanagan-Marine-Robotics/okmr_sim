using System;
using System.Linq;
using Marus.Networking;
using OkmrSim.Vehicle;
using Remotecontrol;
using UnityEngine;
using static Remotecontrol.RemoteControl;

namespace OkmrSim.Networking
{
    /// <summary>
    /// Receives the eight-force command stream from the ROS-side gRPC server.
    /// MARUS calls the field pwm for historical reasons. In this simulator it carries Newtons.
    /// </summary>
    [RequireComponent(typeof(OgopogoThrusterController))]
    public class OgopogoRemoteControl : MonoBehaviour
    {
        public string commandAddress = "ogopogo/thruster_force";
        public float reconnectDelayS = 1.0f;

        private OgopogoThrusterController thrusterController;
        private ServerStreamer<ForceResponse> streamer;
        private float nextConnectAttemptTime;

        private void Awake()
        {
            thrusterController = GetComponent<OgopogoThrusterController>();
        }

        private void Update()
        {
            streamer?.HandleNewMessages();

            bool streamActive = streamer != null && streamer.IsStreaming;
            if (!streamActive && Time.unscaledTime >= nextConnectAttemptTime)
            {
                TryStartStream();
                nextConnectAttemptTime = Time.unscaledTime + reconnectDelayS;
            }
        }

        private void TryStartStream()
        {
            if (!RosConnection.HasInstance)
            {
                return;
            }

            RosConnection ros = RosConnection.Instance;
            if (ros == null || !ros.IsConnected)
            {
                return;
            }

            try
            {
                RemoteControlClient client = ros.GetClient<RemoteControlClient>();
                if (client == null)
                {
                    return;
                }

                streamer?.StopStream();
                streamer = new ServerStreamer<ForceResponse>(OnCommand);
                var call = client.ApplyForce(
                    new ForceRequest { Address = commandAddress },
                    cancellationToken: ros.CancellationToken);
                streamer.StartStream(call);
                Debug.Log($"[OgopogoRemoteControl] Listening for force commands at '{commandAddress}'.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OgopogoRemoteControl] Could not start command stream: {ex.Message}");
            }
        }

        private void OnCommand(ForceResponse response)
        {
            if (thrusterController == null)
            {
                return;
            }

            if (!response.Success || response.Pwm == null)
            {
                thrusterController.ClearCommands();
                return;
            }

            thrusterController.ApplyThrustNewtons(response.Pwm.Data.ToArray());
        }

        private void OnDisable()
        {
            streamer?.StopStream();
            if (thrusterController != null)
            {
                thrusterController.ClearCommands();
            }
        }
    }
}
