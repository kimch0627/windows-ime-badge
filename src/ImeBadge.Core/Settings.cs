using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ImeBadge;

public enum BadgeStyle { Box, Pill, Dot, Underline, DotFlash }

/// <summary>
/// caret 기준 배지 자리. <see cref="Above"/>/<see cref="Below"/> 는 caret 바로 위·아래 가운데.
/// 이 둘은 설정 파일의 "Placement" 에 그대로 쓰지 않는다(<see cref="Settings.Placement"/>): 구버전(1.11.0 까지)은
/// 모르는 enum 이름을 읽으면 설정 파일 전체를 버린다.
/// </summary>
public enum BadgePlacement { AboveRight, BelowRight, AboveLeft, BelowLeft, Above, Below }

/// <summary>
/// 사용자 설정. JSON 으로 저장된다(<see cref="SettingsStore"/>).
/// 새 항목을 더할 때는 기본값을 반드시 주어야 예전 설정 파일도 그대로 읽힌다.
/// </summary>
public sealed class Settings
{
    // ── 모양 ──
    [JsonConverter(typeof(LenientEnumConverter<BadgeStyle>))]
    public BadgeStyle Style { get; set; } = BadgeStyle.Pill;

    /// <summary>
    /// 배지 자리. 설정 파일에는 <see cref="StoredPlacement"/>("Placement", 구버전도 아는 네 값)와
    /// <see cref="PlacementCenter"/>(가운데 위치면 "above"/"below")로 나눠 저장한다. 구버전은 PlacementCenter 를 모르는 항목으로 무시하므로,
    /// 되돌리면 "위"는 오른쪽 위, "아래"는 오른쪽 아래로 보이고 나머지 설정은 그대로 남는다(<see cref="Character"/> 와 같은 방식).
    /// </summary>
    [JsonIgnore]
    public BadgePlacement Placement
    {
        get => PlacementCenter switch
        {
            CenterAbove => BadgePlacement.Above,
            CenterBelow => BadgePlacement.Below,
            _ => StoredPlacement,
        };
        set
        {
            PlacementCenter = value switch { BadgePlacement.Above => CenterAbove, BadgePlacement.Below => CenterBelow, _ => null };
            StoredPlacement = value switch { BadgePlacement.Above => BadgePlacement.AboveRight, BadgePlacement.Below => BadgePlacement.BelowRight, _ => value };
        }
    }

    /// <summary>설정 파일의 "Placement". 코드에서는 <see cref="Placement"/> 를 쓴다.</summary>
    [JsonPropertyName("Placement"), JsonConverter(typeof(LenientEnumConverter<BadgePlacement>))]
    public BadgePlacement StoredPlacement { get; set; } = BadgePlacement.AboveRight;

    /// <summary>설정 파일의 "PlacementCenter": 커서 가운데 위치면 "above"/"below", 아니면 없음. 코드에서는 <see cref="Placement"/> 를 쓴다.</summary>
    public string? PlacementCenter { get; set; }

    const string CenterAbove = "above", CenterBelow = "below";

    public int SizePercent { get; set; } = 100;
    /// <summary>
    /// 배지 몸통의 가로 길이(%, <see cref="BadgeStretch"/>). <see cref="SizePercent"/> 가 배지 전체를 키운다면 이것은 가로만 늘이거나 줄인다.
    /// 기본값은 권장값(<see cref="BadgeStretch.Recommended"/>). 구버전은 모르는 항목으로 무시한다.
    /// </summary>
    public int BadgeWidthPercent { get; set; } = BadgeStretch.Recommended;
    /// <summary>배지 몸통의 세로 길이(%, <see cref="BadgeStretch"/>). 기본값은 권장값. 구버전은 모르는 항목으로 무시한다.</summary>
    public int BadgeHeightPercent { get; set; } = BadgeStretch.Recommended;
    public int OpacityPercent { get; set; } = 100;
    /// <summary>한글 상태 배지 색. "#RRGGBB".</summary>
    public string HangulColor { get; set; } = DefaultHangulColor;
    /// <summary>영문 상태 배지 색. "#RRGGBB".</summary>
    public string EnglishColor { get; set; } = DefaultEnglishColor;
    /// <summary>나타날 때 페이드인, 한/영이 바뀔 때 잠깐 커졌다 작아지는 효과. Windows 의 "애니메이션 효과" 가 꺼져 있으면 무시된다.</summary>
    public bool Animate { get; set; } = true;
    /// <summary>
    /// Caps Lock 상태를 배지 글자로 구별한다: 한글 "한"/"꺆", 영문 "a"/"A", 켜져 있으면 글자 아래 밑줄(<see cref="BadgeText"/>).
    /// 점·밑줄 모양은 글자가 없으므로 그 아래에 같은 밑줄을 긋는다. 끄면 항상 "한"/"A". 트레이 아이콘은 이 설정과 상관없이 항상 "한"/"A".
    /// </summary>
    public bool ShowCapsLock { get; set; } = true;
    /// <summary>
    /// Shift 를 잠깐(<see cref="ShiftHold.ThresholdMs"/>) 이상 누르고 있으면 지금 입력될 대소문자로 글자를 바꾸고 배지 왼쪽 아래에 ▲ 를 그린다.
    /// <see cref="ShowCapsLock"/> 이 꺼져 있으면 무시된다.
    /// </summary>
    public bool ShowShiftHold { get; set; } = true;
    /// <summary>
    /// <see cref="ShowShiftHold"/> 의 하위 옵션: <see cref="ShiftHold.ThresholdMs"/> 를 기다리지 않고 Shift 를 누르는 즉시 보여 준다.
    /// 대문자 한 글자를 칠 때도 배지가 잠깐 바뀌므로 기본은 꺼짐. 구버전은 모르는 항목으로 무시한다.
    /// </summary>
    public bool ShowShiftImmediately { get; set; }
    /// <summary>
    /// Insert 로 겹쳐 쓰기를 켠 창에서는 배지에 작은 네모(■)를 그린다(<see cref="InsertToggle"/>). Caps Lock 표시와 따로 켜고 끈다.
    /// 구버전은 모르는 항목으로 무시하므로 되돌려도 다른 설정은 그대로 남는다.
    /// </summary>
    public bool ShowInsert { get; set; } = true;
    /// <summary>디자인 테마 id(<see cref="DesignThemes"/>). 문자열이라 구버전이 읽어도 무시될 뿐 설정이 초기화되지 않는다.</summary>
    public string Theme { get; set; } = DesignThemes.ClassicId;
    /// <summary>캐릭터 배지 모양(<see cref="BadgeCharacters"/>). 빈 문자열이면 <see cref="Style"/> 를 따른다. 고르면 Style 은 Pill 로 둔다(구버전 호환).</summary>
    public string Character { get; set; } = BadgeCharacters.None;
    /// <summary>표시 방식(<see cref="BadgeVisibility"/>): 늘 / 타이핑 중 옅게 / 바뀔 때만. 문자열이라 구버전이 읽어도 무시될 뿐이다.</summary>
    public string Visibility { get; set; } = BadgeVisibility.Always;

    // ── 실험 기능 (설정 창 → 실험 기능) ──
    // 모두 기본 꺼짐. 구버전은 모르는 항목으로 무시하므로 되돌려도 다른 설정은 그대로 남는다.
    /// <summary>
    /// 커서 소나: 단축키(<see cref="CaretSonarHotkey"/>)를 누르면 원이 커서 자리로 좁혀 들며 커서가 어디 있는지 알려 준다(<see cref="Sonar"/>).
    /// </summary>
    public bool CaretSonar { get; set; }
    /// <summary>커서 소나 단축키. "Ctrl+Alt+J" 형식(<see cref="HotkeySpec"/>). 읽을 수 없으면 <see cref="HotkeySpec.SonarDefault"/>.</summary>
    public string CaretSonarHotkey { get; set; } = HotkeySpec.SonarDefault.ToString();
    /// <summary><see cref="CaretSonar"/> 의 하위 옵션: 키보드(Alt+Tab 등)로 다른 창에 오면 단축키 없이도 한 번 보여 준다.</summary>
    public bool CaretSonarOnSwitch { get; set; } = true;
    /// <summary>포커스 뺏김 경고: 글자를 치는 도중 다른 창이 앞으로 나와 입력이 그 창으로 가기 시작하면 쓰던 자리에 알린다(<see cref="FocusStealGuard"/>).</summary>
    public bool FocusStealWarning { get; set; }
    /// <summary>선택 영역 덮어쓰기 표시: 선택한 글이 있으면(다음 글자가 그 글을 지운다) 배지 테두리를 점선으로 바꾼다(<see cref="BadgeMark.Selection"/>).</summary>
    public bool ShowSelection { get; set; }
    /// <summary>비밀번호 칸 경고: 비밀번호 칸에서 한글 입력이거나 Caps Lock 이 켜져 있으면 커서 옆에 알린다(<see cref="PasswordGuard"/>).</summary>
    public bool PasswordWarning { get; set; }
    /// <summary>
    /// 모든 프로그램에서 한/영 유지: 한/영 키로 고른 모드를 기억했다가 다른 프로그램으로 가도 같은 모드로 맞춘다(<see cref="ImeModeKeeper"/>).
    /// 다른 프로그램의 한/영을 이 프로그램이 직접 바꾸는 유일한 기능이다.
    /// </summary>
    public bool KeepImeMode { get; set; }
    /// <summary>
    /// herdr 커서를 화면에서 찾기: 커서 위치를 Windows 에 알려 주지 않는 herdr-app 에서 창을 캡처해 그려진 블록 커서를 찾고 배지를 그 옆에 둔다
    /// (<see cref="BlockCursor"/>). 끄면 herdr 창 안쪽 왼쪽 아래에 둔다. 캡처한 화면은 메모리에서만 보고 저장하지 않는다.
    /// </summary>
    public bool HerdrScreenCaret { get; set; }
    /// <summary>
    /// 경고·안내 말풍선 크기(%). 0 이면 자동(배지 크기와 Windows 텍스트 크기를 따른다, <see cref="CalloutStyle.Scale"/>).
    /// 구버전은 모르는 항목으로 무시한다.
    /// </summary>
    public int CalloutSizePercent { get; set; } = CalloutStyle.AutoSize;

    // ── 동작 ──
    /// <summary>활성 창이 모니터 전체를 덮는(게임·전체 화면 동영상) 경우 배지를 숨긴다.</summary>
    public bool HideOnFullscreen { get; set; } = true;
    /// <summary>배지를 띄우지 않을 프로세스 이름 목록. 확장자 없이("mstsc"), 끝에 * 허용("Unreal*").</summary>
    public List<string> ExcludedProcesses { get; set; } = new();
    /// <summary>
    /// 배지가 안 뜬 앱 찾기: 입력하는 중(스페이스·백스페이스를 누르고 있거나 한/영이 바뀜)인데 배지가 안 보이면 그 앱과 까닭을 적어 둔다
    /// (<see cref="MissedAppTracker"/>). 목록은 메모리에만 둔다.
    /// </summary>
    public bool TrackMissedApps { get; set; } = true;
    /// <summary>단축키로 일시 중지를 켜고 끈다.</summary>
    public bool HotkeyEnabled { get; set; } = true;
    /// <summary>일시 중지 단축키. "Ctrl+Alt+H" 형식(<see cref="HotkeySpec"/>). 읽을 수 없으면 기본값으로 돌아간다.</summary>
    public string Hotkey { get; set; } = HotkeySpec.Default.ToString();
    /// <summary>폴링 주기(ms). 50~1000.</summary>
    public int PollIntervalMs { get; set; } = 100;
    /// <summary>트레이 아이콘에 현재 한/영 상태를 보여 준다("한"/"A"). 끄면 항상 기본 아이콘.</summary>
    public bool TrayShowsState { get; set; } = true;
    /// <summary>설정 창·트레이 메뉴·알림의 언어. Auto 면 Windows 표시 언어를 따른다(<see cref="Strings"/>).</summary>
    [JsonConverter(typeof(LenientEnumConverter<UiLanguage>))]
    public UiLanguage Language { get; set; } = UiLanguage.Auto;

    // ── 업데이트 ──
    public bool CheckForUpdates { get; set; } = true;
    public DateTime? LastUpdateCheckUtc { get; set; }
    /// <summary>"이 버전 건너뛰기"를 누른 릴리스 태그("v1.2.3"). 이 버전은 자동 알림을 띄우지 않는다.</summary>
    public string? SkippedUpdateTag { get; set; }

    // ── 안내 ──
    /// <summary>
    /// 설정 창 모양 페이지 맨 위의 "시작하기" 안내 카드를 보여 준다. 처음 실행(설정 파일이 없던 실행)에 켜지고 카드의 [안내 닫기]로 꺼진다.
    /// 기본값이 false 라 이 항목이 없는 예전 설정 파일로 업그레이드한 사용자에게는 보이지 않는다(정보 페이지에서 다시 볼 수 있다).
    /// 업데이트 확인 기록처럼 이 PC 의 상태라 내보내지 않고, 설정 창의 [되돌리기]도 건드리지 않는다. 구버전은 모르는 항목으로 무시한다.
    /// </summary>
    public bool ShowOnboarding { get; set; }

    /// <summary>Windows 11 기본 강조색. 흰 글자와의 대비가 5.7:1 로 WCAG AA(4.5:1)를 여유 있게 넘는다.</summary>
    public const string DefaultHangulColor = "#0067C0";
    /// <summary>
    /// 진회색. 어두운 편집기(#1E1E1E) 위에서는 몸통 대비가 1.5:1 뿐이라 바깥 흰 림(<see cref="ColorHex.OuterRimAlpha"/>)이 윤곽을 맡는다.
    /// 더 밝은 회색(#5C5C5C 등)은 한글 기본색과 밝기 차이가 1.5 아래로 떨어져 흑백·색약에서 한/영이 구별되지 않아 쓰지 않는다.
    /// </summary>
    public const string DefaultEnglishColor = "#3C3C3C";

    /// <summary>범위를 벗어난 값을 안전한 값으로 되돌린다. 손으로 고친 설정 파일을 방어한다.</summary>
    public void Normalize()
    {
        SizePercent = Math.Clamp(SizePercent, 50, 300);
        BadgeWidthPercent = BadgeStretch.Clamp(BadgeWidthPercent);
        BadgeHeightPercent = BadgeStretch.Clamp(BadgeHeightPercent);
        OpacityPercent = Math.Clamp(OpacityPercent, 30, 100);
        PollIntervalMs = Math.Clamp(PollIntervalMs, 50, 1000);
        CalloutSizePercent = CalloutSizePercent <= CalloutStyle.AutoSize
            ? CalloutStyle.AutoSize
            : Math.Clamp(CalloutSizePercent, CalloutStyle.MinSizePercent, CalloutStyle.MaxSizePercent);
        if (!Enum.IsDefined(Style)) Style = BadgeStyle.Pill;
        var center = PlacementCenter?.Trim().ToLowerInvariant();
        PlacementCenter = center is CenterAbove or CenterBelow ? center : null;
        var placement = Placement;
        Placement = Enum.IsDefined(placement) ? placement : BadgePlacement.AboveRight;   // 다시 넣어 저장 형식(Placement + PlacementCenter)을 맞춘다
        if (!Enum.IsDefined(Language)) Language = UiLanguage.Auto;
        if (!ColorHex.TryParse(HangulColor, out _)) HangulColor = DefaultHangulColor;
        if (!ColorHex.TryParse(EnglishColor, out _)) EnglishColor = DefaultEnglishColor;
        Theme = DesignThemes.Get(Theme).Id;
        Character = BadgeCharacters.Normalize(Character);
        Visibility = BadgeVisibility.Normalize(Visibility);
        Hotkey = HotkeySpec.TryParse(Hotkey, out var hk) ? hk.ToString() : HotkeySpec.Default.ToString();
        CaretSonarHotkey = HotkeySpec.TryParse(CaretSonarHotkey, out var sonar) ? sonar.ToString() : HotkeySpec.SonarDefault.ToString();
        ExcludedProcesses ??= new();
        ExcludedProcesses.RemoveAll(string.IsNullOrWhiteSpace);
    }

    public Settings Clone()
    {
        var c = (Settings)MemberwiseClone();
        c.ExcludedProcesses = new List<string>(ExcludedProcesses);
        return c;
    }

    public void CopyFrom(Settings other)
    {
        Style = other.Style; Placement = other.Placement;
        SizePercent = other.SizePercent; OpacityPercent = other.OpacityPercent;
        BadgeWidthPercent = other.BadgeWidthPercent; BadgeHeightPercent = other.BadgeHeightPercent;
        HangulColor = other.HangulColor; EnglishColor = other.EnglishColor; Animate = other.Animate; ShowCapsLock = other.ShowCapsLock;
        ShowShiftHold = other.ShowShiftHold; ShowShiftImmediately = other.ShowShiftImmediately; ShowInsert = other.ShowInsert;
        Theme = other.Theme; Character = other.Character; Visibility = other.Visibility;
        CaretSonar = other.CaretSonar; CaretSonarHotkey = other.CaretSonarHotkey; CaretSonarOnSwitch = other.CaretSonarOnSwitch;
        FocusStealWarning = other.FocusStealWarning;
        CalloutSizePercent = other.CalloutSizePercent;
        ShowSelection = other.ShowSelection;
        PasswordWarning = other.PasswordWarning;
        KeepImeMode = other.KeepImeMode;
        HerdrScreenCaret = other.HerdrScreenCaret;
        HideOnFullscreen = other.HideOnFullscreen;
        ExcludedProcesses = new List<string>(other.ExcludedProcesses);
        TrackMissedApps = other.TrackMissedApps;
        HotkeyEnabled = other.HotkeyEnabled; Hotkey = other.Hotkey; PollIntervalMs = other.PollIntervalMs; TrayShowsState = other.TrayShowsState;
        Language = other.Language;
        CheckForUpdates = other.CheckForUpdates; LastUpdateCheckUtc = other.LastUpdateCheckUtc;
        SkippedUpdateTag = other.SkippedUpdateTag;
        ShowOnboarding = other.ShowOnboarding;
    }
}

/// <summary>
/// JSON 직렬화 코드를 컴파일 시점에 생성(source generator)한다. 리플렉션 기반 직렬화는 트리밍(trimming)하면
/// 프로퍼티가 잘려 나가거나 아예 꺼지므로(IsReflectionEnabledByDefault=false) 쓰면 안 된다.
/// 열거형(enum)은 예전 설정 파일과 호환되도록 계속 이름 문자열("Pill")로 저장한다.
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(Settings))]
public sealed partial class SettingsJsonContext : JsonSerializerContext { }

/// <summary>
/// 열거형 설정을 이름 문자열로 읽고 쓴다. 모르는 이름(나중 버전이 더한 값, 손으로 고친 오타)을 만나도 예외를 내지 않고
/// 정의되지 않은 값(-1)으로 읽는다. 그러면 <see cref="Settings.Normalize"/> 가 그 항목만 기본값으로 되돌린다.
/// 기본 변환기는 예외를 내고, 그러면 설정 파일 전체가 버려져 크기·색·제외 앱까지 모두 초기화된다.
/// </summary>
public sealed class LenientEnumConverter<T> : JsonConverter<T> where T : struct, Enum
{
    /// <summary>모르는 값. 설정 열거형에는 음수 값이 없다.</summary>
    static readonly T Unknown = (T)Enum.ToObject(typeof(T), -1);

    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return Enum.TryParse(reader.GetString(), ignoreCase: true, out T named) && Enum.IsDefined(named) ? named : Unknown;
            case JsonTokenType.Number:
                return reader.TryGetInt32(out int n) && Enum.IsDefined(typeof(T), n) ? (T)Enum.ToObject(typeof(T), n) : Unknown;
            default:
                reader.Skip();   // 객체·배열이면 끝까지 건너뛴다
                return Unknown;
        }
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
}

/// <summary>설정 파일을 읽고 쓴다. 예전 위치(exe 옆)의 파일이 있으면 첫 실행 때 새 위치로 옮겨 온다.</summary>
public sealed class SettingsStore
{
    public string FilePath { get; }
    public string? LegacyFilePath { get; }

    public SettingsStore(string filePath, string? legacyFilePath = null)
    {
        FilePath = filePath;
        LegacyFilePath = legacyFilePath;
    }

    public SettingsStore(AppPaths paths) : this(paths.SettingsFile, paths.LegacySettingsFile) { }

    public Settings Load()
    {
        var s = TryRead(FilePath);
        if (s is null && LegacyFilePath is not null && File.Exists(LegacyFilePath))
        {
            s = TryRead(LegacyFilePath);
            if (s is not null)
            {
                Log.Write($"settings migrated from {LegacyFilePath}");
                Save(s);   // 새 위치에 복사해 둔다. 예전 파일은 지우지 않는다(Program Files 는 지울 권한이 없을 수 있음).
            }
        }
        s ??= new Settings();
        s.Normalize();
        return s;
    }

    public bool Save(Settings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(settings, SettingsJsonContext.Default.Settings));
            File.Move(tmp, FilePath, overwrite: true);   // 쓰다 말고 꺼져도 반쪽짜리 파일이 남지 않게
            return true;
        }
        catch (Exception ex)
        {
            Log.Error("settings save failed", ex);
            return false;
        }
    }

    /// <summary>
    /// 설정을 다른 파일로 내보낸다(다른 PC 로 옮기기용). 이 PC 에만 의미 있는 값(마지막 업데이트 확인 시각, 건너뛴 버전)은 뺀다.
    /// 실패하면 예외를 그대로 던진다: 사용자가 고른 경로라 이유(권한·경로 없음)를 보여 줘야 한다.
    /// </summary>
    public static void Export(Settings settings, string path)
    {
        var copy = settings.Clone();
        copy.LastUpdateCheckUtc = null;
        copy.SkippedUpdateTag = null;
        copy.ShowOnboarding = false;
        File.WriteAllText(path, JsonSerializer.Serialize(copy, SettingsJsonContext.Default.Settings));
    }

    /// <summary>
    /// 내보낸 파일을 읽는다. 빠진 항목은 기본값, 범위를 벗어난 값은 <see cref="Settings.Normalize"/> 가 고친다.
    /// JSON 이 아니거나 설정 파일이 아니면(객체가 아님) <see cref="InvalidDataException"/>. 파일 오류는 그대로 던진다.
    /// </summary>
    public static Settings Import(string path)
    {
        Settings? s;
        try { s = JsonSerializer.Deserialize(File.ReadAllText(path), SettingsJsonContext.Default.Settings); }
        catch (JsonException ex) { throw new InvalidDataException(ex.Message, ex); }
        if (s is null) throw new InvalidDataException("empty settings file");
        s.Normalize();
        return s;
    }

    static Settings? TryRead(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            return JsonSerializer.Deserialize(File.ReadAllText(path), SettingsJsonContext.Default.Settings);
        }
        catch (Exception ex)
        {
            Log.Error($"settings load failed ({path})", ex);
            return null;
        }
    }
}

/// <summary>"#RRGGBB" / "#AARRGGBB" 문자열과 ARGB 정수 사이 변환. System.Drawing 없이 쓰려고 따로 둔다.</summary>
public static class ColorHex
{
    public static bool TryParse(string? text, out int argb)
    {
        argb = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var span = text.AsSpan().Trim();
        if (span.Length > 0 && span[0] == '#') span = span[1..];
        if (span.Length != 6 && span.Length != 8) return false;
        if (!uint.TryParse(span, System.Globalization.NumberStyles.HexNumber, null, out uint v)) return false;
        if (span.Length == 6) v |= 0xFF000000;
        argb = unchecked((int)v);
        return true;
    }

    public static string ToHex(int argb) => "#" + (argb & 0xFFFFFF).ToString("X6");

    /// <summary>
    /// WCAG 상대 휘도(relative luminance). 0(검정)~1(흰색). 사람 눈이 느끼는 밝기라서 단순 RGB 평균과 다르다.
    /// 예: 순수 파랑 #0000FF 는 0.07 로 아주 어둡고, 순수 초록 #00FF00 은 0.72 로 밝다.
    /// </summary>
    public static double RelativeLuminance(int argb)
    {
        static double Channel(int v)
        {
            double c = v / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel((argb >> 16) & 0xFF) + 0.7152 * Channel((argb >> 8) & 0xFF) + 0.0722 * Channel(argb & 0xFF);
    }

    /// <summary>WCAG 대비율(contrast ratio). 1(같음)~21(흰/검). 본문 글자는 4.5 이상이 권장(AA).</summary>
    public static double ContrastRatio(int a, int b)
    {
        double la = RelativeLuminance(a), lb = RelativeLuminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    /// <summary>
    /// 이 배경색 위에 글자를 놓을 때 흰 글자가 나으면 true, 검은 글자가 나으면 false. 사용자가 고른 어떤 색에도 글자가 보이게 한다.
    /// 대비율을 단순 비교하면 중간 톤 파랑(#0078D7)에서 검은 글자가 아주 근소하게 이기지만 실제로는 흰 글자가 더 잘 읽힌다.
    /// 그래서 휘도 임계값을 쓴다. 0.36 은 Windows 강조색 규칙과 맞는 값이다(파랑·빨강·청록 → 흰 글자, 노랑·금색 → 검은 글자).
    /// </summary>
    public static bool PrefersWhiteText(int argb) => RelativeLuminance(argb) < 0.36;

    /// <summary>두 색을 섞는다. t=0 이면 a, t=1 이면 b. 알파는 a 의 것을 쓴다.</summary>
    public static int Mix(int a, int b, double t)
    {
        static int Ch(int c, int shift) => (c >> shift) & 0xFF;
        int M(int shift) => (int)Math.Round(Ch(a, shift) + (Ch(b, shift) - Ch(a, shift)) * t);
        return unchecked((int)((uint)a & 0xFF000000)) | (M(16) << 16) | (M(8) << 8) | M(0);
    }

    /// <summary>RGB 를 f 배 한다(0~1: 어둡게). 색상(hue)은 그대로 두고 명도만 낮춘다.</summary>
    public static int Darken(int argb, double f) => Mix(unchecked((int)((uint)argb & 0xFF000000)), argb, Math.Clamp(f, 0, 1));

    /// <summary>
    /// 진한 색조 글자가 배지색과 이루어야 하는 대비. 4.5(WCAG AA 최소)에 딱 맞추면 파스텔 위 글자가 흐려 보여서(캔디 한글 4.53)
    /// 여유를 둔다. 흰 글자는 4.5 이상이면 그대로 쓴다(중간 톤 파랑은 진한 글자로 바꿔도 4.5 에 못 미친다).
    /// </summary>
    public const double SoftInkContrast = 6.0;

    /// <summary>
    /// 부드러운 테마의 글자색. 흰 글자가 4.5:1(WCAG AA) 이상이면 흰색, 아니면 배지 색을 진하게 만든 색 중에서
    /// <see cref="SoftInkContrast"/> 를 넘는 가장 밝은 것(색감이 가장 많이 남는 것). 파스텔 핑크 위 검정 대신 딥 플럼 글자가 된다.
    /// </summary>
    public static int SoftTextOn(int argb)
    {
        const int White = unchecked((int)0xFFFFFFFF);
        if (ContrastRatio(argb, White) >= 4.5) return White;
        for (int step = 31; step >= 0; step--)   // f = 0.62, 0.60, ... 0
        {
            int c = Darken(argb, step * 0.02);
            if (ContrastRatio(argb, c) >= SoftInkContrast) return unchecked((int)0xFF000000) | (c & 0xFFFFFF);
        }
        return unchecked((int)0xFF000000);
    }

    /// <summary>글자와 헤일로(글자 둘레의 짙은 채움)가 어떤 배경 위에서도 이루어야 하는 대비(WCAG AA).</summary>
    public const double HaloContrast = 4.5;

    /// <summary>색 <paramref name="argb"/> 를 알파 <paramref name="alpha"/>(0~255)로 <paramref name="background"/> 위에 겹친 색.</summary>
    public static int Over(int argb, int alpha, int background) =>
        unchecked((int)0xFF000000) | (Mix(background, argb, Math.Clamp(alpha, 0, 255) / 255.0) & 0xFFFFFF);

    /// <summary>
    /// 반투명 배지의 글자 둘레(헤일로)에 쓸 알파. 불투명도를 낮추면 뒤 문서가 비쳐서, 파스텔 배지는 어두운 편집기 위에서 어두워져
    /// 진한 글자가 묻히고, 진한 배지는 흰 문서 위에서 밝아져 흰 글자가 묻힌다. 뒤가 무슨 색일지 모르므로 가장 밝은(흰) 배경과
    /// 가장 어두운(검정) 배경 둘 다에서 글자 <paramref name="ink"/> 와의 대비가 <see cref="HaloContrast"/> 이상이 되는
    /// 가장 낮은 알파를 고른다(배지 알파 <paramref name="alpha"/> 보다 낮지는 않다). 대비가 넉넉한 색은 헤일로가 옅게 남아
    /// 둘레에 덩어리가 보이지 않고, 모자란 색만 불투명에 가까워진다. 어느 알파로도 안 되면 255(배지 불투명과 같음).
    /// </summary>
    public static int HaloAlpha(int fill, int ink, int alpha)
    {
        const int White = unchecked((int)0xFFFFFFFF), Black = unchecked((int)0xFF000000);
        for (int a = Math.Clamp(alpha, 0, 255); a < 255; a++)
            if (ContrastRatio(ink, Over(fill, a, White)) >= HaloContrast && ContrastRatio(ink, Over(fill, a, Black)) >= HaloContrast)
                return a;
        return 255;
    }

    /// <summary>
    /// 배지 테두리색. 흰/검 반투명 대신 배지색을 같은 색조로 어둡게 해서, 밝은 배경에서도 윤곽이 보이고
    /// 어두운 배지에 흰 테두리가 둘러진 스티커 같은 느낌이 없다. 배지색과의 대비가 목표(Flat 1.6, Soft 1.4)에 닿을 때까지 조금씩 어둡게 한다.
    /// 아주 어두운 색(휘도 0.06 미만)은 더 어둡게 해도 티가 나지 않으므로 반대로 흰색 쪽으로 섞는다(어두운 회색 배지의 옅은 윤곽).
    /// </summary>
    public static int EdgeOn(int argb, bool soft)
    {
        const int White = unchecked((int)0xFFFFFFFF);
        int c = argb | unchecked((int)0xFF000000);
        double target = soft ? 1.4 : 1.6;
        if (RelativeLuminance(c) < 0.06)
        {
            for (int step = 5; step <= 30; step++)   // t = 0.10, 0.12, ... 0.60
            {
                int e = Mix(c, White, step * 0.02);
                if (ContrastRatio(c, e) >= target) return e;
            }
            return Mix(c, White, 0.6);
        }
        for (int step = soft ? 41 : 35; step >= 15; step--)   // f = 0.82(Soft) / 0.70(Flat), ... 0.30
        {
            int e = Darken(c, step * 0.02);
            if (ContrastRatio(c, e) >= target) return e;
        }
        return Darken(c, 0.3);
    }

    /// <summary>어두운 편집기 바탕(VS Code 기본 테마 #1E1E1E). 배지 윤곽이 이 위에서도 보여야 한다.</summary>
    public const int DarkEditorBackground = unchecked((int)0xFF1E1E1E);

    /// <summary>배지 윤곽(그래픽 요소)이 바탕과 이루어야 하는 대비. WCAG 1.4.11(비텍스트 대비)의 3:1.</summary>
    public const double OutlineContrast = 3.0;

    /// <summary>
    /// 배지 바깥 흰 림의 알파(0 = 림 없음). 배지색이 어두운 편집기 바탕(<see cref="DarkEditorBackground"/>)과 <see cref="OutlineContrast"/> 에
    /// 못 미치면(진회색·네이비·초콜릿 배지) 윤곽 바깥에 옅은 흰 선을 둘러 어두운 바탕에서도 모양이 보이게 한다. 마우스 포인터가 흰·검 이중
    /// 윤곽으로 어느 바탕에서나 보이는 것과 같은 원리다. 알파는 그 흰 선이 어두운 바탕 위에서 3:1 이 되는 가장 낮은 값이라, 흰 문서 위에서는
    /// 보이지 않고 배지가 스티커처럼 두꺼워 보이지 않는다. 배지 불투명도와는 상관없다(옅게 해도 자리는 보여야 한다).
    /// </summary>
    public static int OuterRimAlpha(int fill)
    {
        const int White = unchecked((int)0xFFFFFFFF);
        if (ContrastRatio(fill | unchecked((int)0xFF000000), DarkEditorBackground) >= OutlineContrast) return 0;
        for (int a = 1; a < 255; a++)
            if (ContrastRatio(Over(White, a, DarkEditorBackground), DarkEditorBackground) >= OutlineContrast) return a;
        return 255;
    }

    /// <summary>밝은 문서 바탕(흰 문서·웹 페이지). 배지 윤곽이 이 위에서도 보여야 한다.</summary>
    public const int LightDocumentBackground = unchecked((int)0xFFFFFFFF);

    /// <summary>
    /// 배지 바깥 어두운 림의 색: 배지색을 같은 색조로 진하게 한 색(금색 → 짙은 갈색, 민트 → 짙은 청록). 검정 선보다 배지와 어울린다.
    /// </summary>
    public static int OuterShadeColor(int fill) => Darken(fill | unchecked((int)0xFF000000), 0.35);

    /// <summary>
    /// 배지 바깥 어두운 림의 알파(0 = 림 없음, VW-07). <see cref="OuterRimAlpha"/>(UX-01)의 거울상이다: 배지색이 흰 문서
    /// (<see cref="LightDocumentBackground"/>)와 <see cref="OutlineContrast"/> 에 못 미치면(금색·민트·파스텔 배지) 윤곽 바깥에
    /// <see cref="OuterShadeColor"/> 선을 둘러 흰 바탕에서도 모양이 보이게 한다. 알파는 그 선이 흰 바탕 위에서 3:1 이 되는 가장 낮은 값이라
    /// 어두운 편집기 위에서는 거의 보이지 않는다. 흰 림과 어두운 림이 함께 필요한 색은 없다(흰 바탕과 3:1 이 안 되는 밝은 색은
    /// 어두운 편집기와는 3:1 이 넘는다).
    /// </summary>
    public static int OuterShadeAlpha(int fill)
    {
        int c = fill | unchecked((int)0xFF000000);
        if (ContrastRatio(c, LightDocumentBackground) >= OutlineContrast) return 0;
        int ink = OuterShadeColor(c);
        for (int a = 1; a < 255; a++)
            if (ContrastRatio(Over(ink, a, LightDocumentBackground), LightDocumentBackground) >= OutlineContrast) return a;
        return 255;
    }
}
