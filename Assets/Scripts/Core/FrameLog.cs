using System.Collections.Generic;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace OfficeSupply
{
    /// <summary>
    /// In the editor and development builds, writes where the time goes to the log every ten seconds, so that slowness can
    /// be tracked down from real figures.
    /// </summary>
    public class FrameLog : MonoBehaviour
    {
        const float Every = 10f;
        const ProfilerRecorderOptions Summed = ProfilerRecorderOptions.Default | ProfilerRecorderOptions.SumAllSamplesInFrame;

        readonly List<(string name, bool time, ProfilerRecorder recorder)> watched = new List<(string, bool, ProfilerRecorder)>();
        readonly StringBuilder line = new StringBuilder();
        float since, worst;
        int frames;

        void OnEnable()
        {
            void Time(ProfilerCategory c, string n) => watched.Add((n, true, ProfilerRecorder.StartNew(c, n, 120, Summed)));
            void Count(ProfilerCategory c, string n) => watched.Add((n, false, ProfilerRecorder.StartNew(c, n, 120)));
            Time(ProfilerCategory.Internal, "Main Thread");
            Time(ProfilerCategory.Internal, "Render Thread");
            Time(ProfilerCategory.Render, "Gfx.WaitForPresentOnGfxThread");
            Time(ProfilerCategory.Render, "Camera.Render");
            Time(ProfilerCategory.Render, "Shadows.RenderShadowMap");
            Time(ProfilerCategory.Scripts, "BehaviourUpdate");
            Time(ProfilerCategory.Scripts, "LateBehaviourUpdate");
            Time(ProfilerCategory.Scripts, "FixedBehaviourUpdate");
            Time(ProfilerCategory.Physics, "Physics.Simulate");
            Count(ProfilerCategory.Render, "Batches Count");
            Count(ProfilerCategory.Render, "SetPass Calls Count");
            Count(ProfilerCategory.Render, "Shadow Casters Count");
            Count(ProfilerCategory.Render, "Triangles Count");
            Count(ProfilerCategory.Memory, "GC Allocated In Frame");
        }

        void OnDisable()
        {
            foreach (var w in watched) w.recorder.Dispose();
            watched.Clear();
        }

        void Update()
        {
            frames++;
            since += Time.unscaledDeltaTime;
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (since < Every) return;
            line.Clear();
            line.Append("[Office Supply] ").Append((frames / since).ToString("0")).Append(" fps, worst ").Append((worst * 1000f).ToString("0")).Append(" ms");
            if (Camera.main != null) line.Append(" at ").Append(Camera.main.transform.position.ToString("0"));
            foreach (var (name, time, recorder) in watched)
            {
                if (!recorder.Valid || recorder.Count == 0) continue;
                double sum = 0;
                for (int i = 0; i < recorder.Count; i++) sum += recorder.GetSample(i).Value;
                sum /= recorder.Count;
                line.Append(" | ").Append(name).Append(' ').Append(time ? (sum * 1e-6).ToString("0.0") + " ms" : sum.ToString("0"));
            }
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", line);
            since = worst = 0f;
            frames = 0;
        }
    }
}
