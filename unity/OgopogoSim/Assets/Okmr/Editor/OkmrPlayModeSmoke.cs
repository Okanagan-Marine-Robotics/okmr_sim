using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OkmrSim.EditorTools
{
    /// <summary>
    /// Headless play-mode run of the motion test scene, for checking the gRPC bridge without the Editor UI:
    /// -batchmode -executeMethod OkmrSim.EditorTools.OkmrPlayModeSmoke.Run [-okmrSmokeSeconds 40]
    /// </summary>
    [InitializeOnLoad]
    public static class OkmrPlayModeSmoke
    {
        private const string ActiveKey = "OkmrPlayModeSmoke.Active";
        private const string DurationKey = "OkmrPlayModeSmoke.Duration";
        private const string ScenePath = "Assets/Okmr/Scenes/MotionTest.unity";

        private static double endTime;
        private static double nextLogTime;

        static OkmrPlayModeSmoke()
        {
            if (SessionState.GetBool(ActiveKey, false))
            {
                EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            }
        }

        public static void Run()
        {
            float duration = 40.0f;
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-okmrSmokeSeconds")
                {
                    float.TryParse(args[i + 1], out duration);
                }
            }

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetFloat(DurationKey, duration);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                endTime = EditorApplication.timeSinceStartup + SessionState.GetFloat(DurationKey, 40.0f);
                EditorApplication.update += Tick;
                Debug.Log("[OkmrPlayModeSmoke] Entered play mode.");
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(ActiveKey, false);
                EditorApplication.Exit(0);
            }
        }

        private static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now >= nextLogTime)
            {
                nextLogTime = now + 1.0;
                GameObject vehicle = GameObject.FindWithTag("Vehicle");
                if (vehicle != null)
                {
                    Rigidbody body = vehicle.GetComponent<Rigidbody>();
                    Debug.Log($"[OkmrPlayModeSmoke] t={Time.time:F1} pos={vehicle.transform.position:F3} vel={body.linearVelocity:F3}");
                }
            }

            if (now >= endTime)
            {
                EditorApplication.update -= Tick;
                EditorApplication.ExitPlaymode();
            }
        }
    }
}
