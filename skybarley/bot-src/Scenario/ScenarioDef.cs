using System.Text.Json;
using System.Text.Json.Serialization;

namespace SkybarleyBot.Scenario;

/// <summary>
/// 시나리오 = 단계 그래프(설계도 5장). 단계마다 행동 클래스, 제한 시간, 시작 지연, 성공·실패 때 다음 단계.
/// 예약 이름: EndScenario(정상 끝), Failed(실패 끝). 다음 단계 목록이 비면 EndScenario 입니다.
/// LoadGen 과 달리 모르는 단계 이름이나 클래스가 있으면 기동을 멈춥니다(5장의 "틀려도 멈추지 않음"을 옮기지 않음).
/// </summary>
public sealed class ScenarioDef
{
    public const string EndScenario = "EndScenario";
    public const string Failed = "Failed";

    public string InitialTask { get; set; } = "";
    public DefaultsDef Defaults { get; set; } = new();
    public List<TaskDef> Tasks { get; set; } = [];
    public List<PeriodicDef> PeriodicTasks { get; set; } = [];

    [JsonIgnore] public Dictionary<string, TaskDef> ByName { get; private set; } = new(StringComparer.OrdinalIgnoreCase);

    public static ScenarioDef Load(string path, Func<string, bool> classExists)
    {
        var opts = new JsonSerializerOptions(JsonSerializerDefaults.Web) { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var def = JsonSerializer.Deserialize<ScenarioDef>(File.ReadAllText(path), opts)
                  ?? throw new InvalidDataException($"시나리오 {path} 를 읽지 못했습니다");
        def.ByName = def.Tasks.ToDictionary(t => t.TaskName, StringComparer.OrdinalIgnoreCase);

        var errors = new List<string>();
        if (!def.ByName.ContainsKey(def.InitialTask)) errors.Add($"initialTask {def.InitialTask} 가 tasks 에 없음");
        foreach (var t in def.Tasks)
        {
            if (!classExists(t.ClassName)) errors.Add($"{t.TaskName}: 클래스 {t.ClassName} 없음");
            foreach (var n in t.SuccessSequence.Concat(t.FailureSequence))
                if (n.TaskName != EndScenario && n.TaskName != Failed && !def.ByName.ContainsKey(n.TaskName))
                    errors.Add($"{t.TaskName}: 다음 단계 {n.TaskName} 없음");
            t.TimeoutMs ??= def.Defaults.TimeoutMs;
            t.DelayMs ??= def.Defaults.DelayMs;
            if (t.TimeoutMs <= 0) errors.Add($"{t.TaskName}: timeoutMs 가 0 이하");
        }
        foreach (var p in def.PeriodicTasks)
        {
            if (!classExists(p.ClassName)) errors.Add($"주기 {p.TaskName}: 클래스 {p.ClassName} 없음");
            if (p.IntervalMs <= 0) errors.Add($"주기 {p.TaskName}: intervalMs 가 0 이하");
        }
        if (errors.Count > 0) throw new InvalidDataException("시나리오 오류: " + string.Join("; ", errors));
        return def;
    }
}

public sealed class DefaultsDef
{
    public int TimeoutMs { get; set; } = 60000;
    public int DelayMs { get; set; }
}

public sealed class TaskDef
{
    public string TaskName { get; set; } = "";
    public string? TaskClass { get; set; }
    public int? TimeoutMs { get; set; }
    public int? DelayMs { get; set; }
    public Dictionary<string, string> Params { get; set; } = new();
    public List<NextDef> SuccessSequence { get; set; } = [];
    public List<NextDef> FailureSequence { get; set; } = [];

    [JsonIgnore] public string ClassName => string.IsNullOrEmpty(TaskClass) ? TaskName : TaskClass;

    public string PickNext(bool success)
    {
        var list = success ? SuccessSequence : FailureSequence;
        if (list.Count == 0) return success ? ScenarioDef.EndScenario : ScenarioDef.Failed;
        int total = list.Sum(n => Math.Max(0, n.Weight));
        if (total <= 0) return list[0].TaskName;
        int r = Random.Shared.Next(total);
        foreach (var n in list)
        {
            r -= Math.Max(0, n.Weight);
            if (r < 0) return n.TaskName;
        }
        return list[^1].TaskName;
    }

    public T Param<T>(string key, T fallback)
    {
        if (!Params.TryGetValue(key, out var s) || string.IsNullOrWhiteSpace(s)) return fallback;
        return (T)Convert.ChangeType(s, typeof(T), System.Globalization.CultureInfo.InvariantCulture);
    }
}

public sealed class NextDef
{
    public string TaskName { get; set; } = "";
    public int Weight { get; set; } = 1;
}

public sealed class PeriodicDef
{
    public string TaskName { get; set; } = "";
    public string? TaskClass { get; set; }
    [JsonPropertyName("intervalMS")] public int IntervalMs { get; set; }

    [JsonIgnore] public string ClassName => string.IsNullOrEmpty(TaskClass) ? TaskName : TaskClass;
}
