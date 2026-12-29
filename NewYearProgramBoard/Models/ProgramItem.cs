using System;
using System.Text.Json.Serialization;

namespace NewYearProgramBoard.Models;

/// <summary>一个节目条目，对应 programs.txt 中的一行 [时间][节目]。</summary>
public class ProgramItem
{
    /// <summary>节目序号，从 1 开始。</summary>
    public int Index { get; set; }

    /// <summary>节目名，即 txt 中的 [节目]。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>txt 中的 [时间]，同时作为 [节目总时间] 处理并原样展示。</summary>
    public string TotalTimeText { get; set; } = string.Empty;

    /// <summary>解析后的节目总时长，便于扩展倒计时等逻辑。</summary>
    public TimeSpan TotalTime { get; set; }

    /// <summary>节目单列表中的一行标题。</summary>
    [JsonIgnore]
    public string DisplayTitle => $"{Index:D2}. {Name}";

    /// <summary>节目单列表中的时长文本。</summary>
    [JsonIgnore]
    public string DisplayTime => string.IsNullOrWhiteSpace(TotalTimeText) ? "--:--" : TotalTimeText;
}
