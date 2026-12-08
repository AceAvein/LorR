using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Calls Cloudflare Worker for welcome + schedule sync emails (SendGrid).
/// No SendGrid key in the app — only Worker URL + shared hook secret.
/// Fill WorkerBaseUrl + HookSecret after: cloudflare-email/README.md
/// </summary>
public static class ScheduleEmailClient
{
    /// <summary>Cloudflare Worker URL (no trailing slash).</summary>
    public static string WorkerBaseUrl =
        "https://lorr-schedule-email.buenaventura-aristotle-cortez-b7e.workers.dev";

    /// <summary>Must match Cloudflare secret HOOK_SECRET.</summary>
    public static string HookSecret = "Yamqhou23!$";

    static readonly string[] ModuleOrder =
    {
        ProgressionConfig.ReactionLight,
        ProgressionConfig.BallDrop,
        ProgressionConfig.ObjectPlacement,
        ProgressionConfig.PenTrace
    };

    public static bool IsConfigured()
    {
        return !string.IsNullOrWhiteSpace(WorkerBaseUrl) && !string.IsNullOrWhiteSpace(HookSecret);
    }

    public static void SendWelcome(UserProfile profile)
    {
        if (profile == null || string.IsNullOrEmpty(profile.id))
            return;
        if (string.IsNullOrEmpty(ProfileManager.NormalizeEmail(profile.email)))
            return;
        if (!profile.notifyEmail)
            return;

        EnsureRunner().StartCoroutine(PostWelcomeCoroutine(profile));
    }

    public static void SyncSchedule(UserProfile profile)
    {
        if (profile == null || string.IsNullOrEmpty(profile.id))
            return;
        if (string.IsNullOrEmpty(ProfileManager.NormalizeEmail(profile.email)))
            return;
        if (!profile.notifyEmail)
            return;
        if (!IsConfigured())
            return;

        EnsureRunner().StartCoroutine(PostSyncCoroutine(profile));
    }

    static IEnumerator PostWelcomeCoroutine(UserProfile profile)
    {
        if (!IsConfigured())
        {
            Debug.LogWarning(
                "[ScheduleEmail] Skipped welcome — set ScheduleEmailClient.WorkerBaseUrl + HookSecret " +
                "(see cloudflare-email/README.md).");
            yield break;
        }

        // Local schedule must exist before we read today's lines.
        ClinicScheduleService.EnsureSchedule(profile.id);
        yield return null;

        string json = BuildPayloadJson(profile);
        string url = WorkerBaseUrl.TrimEnd('/') + "/v1/welcome";
        yield return PostJson(url, json, "welcome");
    }

    static IEnumerator PostSyncCoroutine(UserProfile profile)
    {
        ClinicScheduleService.EnsureSchedule(profile.id);
        yield return null;

        string json = BuildPayloadJson(profile);
        string url = WorkerBaseUrl.TrimEnd('/') + "/v1/sync";
        yield return PostJson(url, json, "sync");
    }

    static string BuildPayloadJson(UserProfile profile)
    {
        string today = ProgressionConfig.TodayManila();
        BuildTodayLines(profile.id, today, out List<string> lines, out int sessionCount);

        var sb = new StringBuilder(512);
        sb.Append('{');
        AppendJsonString(sb, "userId", profile.id);
        sb.Append(',');
        AppendJsonString(sb, "email", ProfileManager.NormalizeEmail(profile.email));
        sb.Append(',');
        AppendJsonString(sb, "displayName", profile.name ?? "Player");
        sb.Append(',');
        AppendJsonString(sb, "date", today);
        sb.Append(",\"notifyEmail\":true");
        sb.Append(",\"sessionCount\":").Append(sessionCount);
        sb.Append(",\"lines\":[");
        for (int i = 0; i < lines.Count; i++)
        {
            if (i > 0) sb.Append(',');
            AppendJsonStringValue(sb, lines[i]);
        }
        sb.Append("]}");
        return sb.ToString();
    }

    static void BuildTodayLines(string profileId, string today, out List<string> lines, out int sessionCount)
    {
        lines = new List<string>(4);
        sessionCount = 0;

        for (int i = 0; i < ModuleOrder.Length; i++)
        {
            string moduleId = ModuleOrder[i];
            ClinicDayPlan plan = ClinicScheduleService.GetModuleDayPlan(profileId, moduleId, today);
            string name = ModuleDisplayName(moduleId);

            if (plan == null)
            {
                lines.Add(name + " · —");
                continue;
            }

            int phase = ProgressionConfig.ClampPhase(plan.phase > 0 ? plan.phase : 1);
            if (plan.type == (int)ClinicDayPlanType.Rest)
            {
                lines.Add(name + " · Rest Day");
                continue;
            }

            int session = plan.slot > 0 ? plan.slot : 1;
            lines.Add(name + " · Phase " + phase + " · Session " + session);
            if (plan.slot > 0)
                sessionCount++;
        }
    }

    static string ModuleDisplayName(string moduleId)
    {
        if (moduleId == ProgressionConfig.ReactionLight) return "Reaction Light";
        if (moduleId == ProgressionConfig.BallDrop) return "Ball Drop";
        if (moduleId == ProgressionConfig.ObjectPlacement) return "Object Placement";
        if (moduleId == ProgressionConfig.PenTrace) return "Pen Trace";
        return moduleId;
    }

    static IEnumerator PostJson(string url, string json, string label)
    {
        byte[] body = Encoding.UTF8.GetBytes(json);
        using (UnityWebRequest req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("X-LorR-Mail-Secret", HookSecret);
            req.timeout = 30;

            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("[ScheduleEmail] " + label + " failed: " + req.error + " " + req.downloadHandler.text);
                yield break;
            }

            Debug.Log("[ScheduleEmail] " + label + " ok: " + req.downloadHandler.text);
        }
    }

    static void AppendJsonString(StringBuilder sb, string key, string value)
    {
        sb.Append('"').Append(key).Append("\":");
        AppendJsonStringValue(sb, value);
    }

    static void AppendJsonStringValue(StringBuilder sb, string value)
    {
        sb.Append('"');
        if (!string.IsNullOrEmpty(value))
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
        }
        sb.Append('"');
    }

    static ScheduleEmailRunner EnsureRunner()
    {
        ScheduleEmailRunner runner = UnityEngine.Object.FindFirstObjectByType<ScheduleEmailRunner>();
        if (runner != null)
            return runner;

        GameObject go = new GameObject("ScheduleEmailRunner");
        UnityEngine.Object.DontDestroyOnLoad(go);
        return go.AddComponent<ScheduleEmailRunner>();
    }
}

public class ScheduleEmailRunner : MonoBehaviour
{
}
