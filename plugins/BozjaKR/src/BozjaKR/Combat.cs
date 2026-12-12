namespace BozjaKR;

internal static class Yamatsumi
{
    public const uint Boss = 10182;
    public static bool Encounter(uint zone, ushort selected)
        => zone == 975 && selected is 1720 or 1728 or 1736;
    public static bool Koja(uint name) => name is 10239 or 6529;
    public static bool Linked(ushort selected, ushort bossFate, ushort addFate, bool fromBoss, bool fromAdd)
        => (bossFate == selected || bossFate == 0) && (addFate == selected || addFate == 0) &&
            (fromBoss || fromAdd);
    public static int Priority(uint name, bool linked) => linked ? 0 : name == Boss ? 1 : 2;
}

internal sealed class Defense
{
    public const byte DefenseSingle = 4;
    long next;
    public string Status { get; private set; } = "대기";
    public void Update(bool enabled, bool combat, uint hp, uint max, int threshold, long now, Func<bool> trigger)
    {
        if (!enabled || !combat || hp == 0 || max == 0) { Status = enabled ? "대기" : "꺼짐"; return; }
        if (now < next) return;
        if (hp * 100L > max * (long)threshold) { Status = "대기"; return; }
        next = now + 15000;
        try { Status = trigger() ? "단일 방어 요청 전송" : "RSR 요청 기능 없음"; }
        catch { Status = "RSR 요청 실패"; }
    }
}

internal interface IPresets
{
    bool Available { get; }
    string? Active { get; }
    bool Disabled { get; }
    bool Ensure(string name, string json);
    bool Activate(string name);
    bool Clear();
}

// Only movement. Never give BMR a second targeting or damage rotation.
internal sealed class Dodge(IPresets ipc)
{
    public const string Name = "BozjaKR · Skirmish";
    public const string Json = """
    {
      "Name": "BozjaKR · Skirmish",
      "Modules": {
        "BossMod.Autorotation.MiscAI.StayCloseToTarget": [
          {"Track":"range","Option":"OnHitbox"}
        ],
        "BossMod.Autorotation.MiscAI.NormalMovement": [
          {"Track":"Destination","Option":"Pathfind"},
          {"Track":"ForbiddenZoneCushion","Option":"Small"},
          {"Track":"Range","Option":"Any"},
          {"Track":"Cast","Option":"Leeway"}
        ]
      }
    }
    """;
    public const string Evade = "BozjaKR · Evade";
    public const string AvoidJson = """
    {
      "Name": "BozjaKR · Evade",
      "Modules": {
        "BossMod.Autorotation.MiscAI.NormalMovement": [
          {"Track":"Destination","Option":"Pathfind"},
          {"Track":"ForbiddenZoneCushion","Option":"Small"},
          {"Track":"Range","Option":"Any"},
          {"Track":"Cast","Option":"DropMove"}
        ]
      }
    }
    """;
    bool owned, paused;
    string? previous, current;
    long next, holdUntil, retryAt;
    public string Status { get; private set; } = "대기";
    public bool Avoiding { get; private set; }
    // Return true while vnavmesh must yield, including short breaks between overlapping casts.
    public bool Update(bool enabled, float gap, bool danger, long now)
    {
        if (!enabled) { Release(); return false; }
        if (danger) holdUntil = now + 1200;
        Avoiding = now < holdUntil;
        // The no-target preset stays armed while travelling, waiting and in CEs.
        bool follow = !Avoiding && gap <= (current == Name ? 25 : 18);
        string desired = follow ? Name : Evade;
        bool yieldMovement = Avoiding || current == Name;
        if (paused) return Avoiding;
        if (now < retryAt || (now < next && (desired == current || current == null))) return yieldMovement;
        next = now + 1000;
        try
        {
            if (!ipc.Available) { Status = "보모리 미연결"; return Avoiding; }
            var active = ipc.Active;
            if (current != null && active != current && !string.IsNullOrEmpty(active))
            {
                paused = true; owned = false; Status = "외부 변경 · 연동 일시 정지"; return Avoiding;
            }
            if (active != desired)
            {
                if (ipc.Disabled) { Status = "보모리 강제 중지"; return Avoiding; }
                if (!ipc.Ensure(desired, follow ? Json : AvoidJson)) { retryAt = now + 2000; Status = "프리셋 확인 실패"; return yieldMovement; }
                if (!owned) previous = active;
                if (!ipc.Activate(desired)) { retryAt = now + 2000; Status = "프리셋 전환 실패"; return yieldMovement; }
                owned = true;
                current = desired;
                if (ipc.Active != desired) { Status = "프리셋 확인 실패"; return true; }
            }
            current = desired;
            Status = Avoiding ? "회피 우선 · 추적 중지" : follow ? "전투 이동 활성" : "상시 회피 활성";
            return Avoiding || follow;
        }
        catch { retryAt = now + 2000; Status = "보모리 연동 실패"; return yieldMovement; }
    }
    public void Release()
    {
        if (owned)
        {
            try
            {
                if (ipc.Active == current && !(string.IsNullOrEmpty(previous) ? ipc.Clear() : ipc.Activate(previous)))
                { Status = "기존 프리셋 복구 실패"; return; }
            }
            catch { Status = "기존 프리셋 복구 실패"; return; }
        }
        owned = paused = Avoiding = false; previous = current = null; next = holdUntil = retryAt = 0; Status = "대기";
    }
}

internal sealed class InterruptPlan
{
    public const uint Interject = 7538, LowBlow = 7540;
    ulong lastTarget;
    uint lastAction;
    long lastStart, next;
    // Rock and Stone familiars share the encounter. Trust the KR name when present.
    public static bool Familiar(ushort fate, uint name, string label)
        => fate == 1738 && name is 10242 or 10250 &&
            (label.Any(c => c is >= '가' and <= '힣') ? label.Replace(" ", "") == "바위사역마" : name == 10242);
    public static uint Pick(bool ready, bool onCooldown, bool stunReady)
        => ready ? Interject : onCooldown && stunReady ? LowBlow : 0;
    public bool Ready(ulong id, uint action, float elapsed, long now)
        => now >= next && (id != lastTarget || action != lastAction ||
            Math.Abs(now - (long)(elapsed * 1000) - lastStart) > 500);
    public void Sent(ulong id, uint action, float elapsed, long now)
    {
        lastTarget = id;
        lastAction = action;
        lastStart = now - (long)(elapsed * 1000);
        next = now + 800;
    }
}
