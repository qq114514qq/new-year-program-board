using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NewYearProgramBoard.Models;
using Windows.Storage;

namespace NewYearProgramBoard.Helpers;

/// <summary>
/// 节目数据存取：本地配置保存在 ApplicationData.Current.LocalFolder\programs.json；
/// 首次启动或同目录 programs.txt 更新时，自动读取内嵌默认节目表或同目录文件。
/// </summary>
public sealed class ProgramStore
{
    private const string JsonFileName = "programs.json";
    private const string SidecarTxtName = "programs.txt";
    private const string EmbeddedResourceName = "NewYearProgramBoard.programs.txt";
    private static readonly Regex LineRegex = new(@"^\[(?<time>[^\]]+)\]\[(?<name>[^\]]+)\]$", RegexOptions.Compiled);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>写入 LocalFolder 的配置结构。</summary>
    private sealed class ProgramConfig
    {
        public int Version { get; set; } = 1;
        public string RawText { get; set; } = string.Empty;
        public List<ProgramItem> Items { get; set; } = new();
        /// <summary>同目录 programs.txt 上次同步时间；手动导入后为 null。</summary>
        public DateTimeOffset? SidecarWriteTimeUtc { get; set; }
        /// <summary>设置窗口手动导入时间，用于判断同目录 txt 是否更新。</summary>
        public DateTimeOffset? ManualImportUtc { get; set; }
    }

    /// <summary>加载结果。</summary>
    public sealed record LoadResult(List<ProgramItem> Items, string RawText, string SourceDescription);

    /// <summary>
    /// 应用启动时加载：优先本地 json；若同目录 programs.txt 被改动则重新导入。
    /// </summary>
    public async Task<LoadResult> LoadAsync()
    {
        string sidecarPath = Path.Combine(AppContext.BaseDirectory, SidecarTxtName);
        bool hasSidecar = File.Exists(sidecarPath);
        DateTimeOffset sidecarWriteUtc = hasSidecar ? File.GetLastWriteTimeUtc(sidecarPath) : DateTimeOffset.MinValue;

        string configPath = GetConfigPath();
        ProgramConfig? config = File.Exists(configPath) ? SafeDeserialize(await File.ReadAllTextAsync(configPath, Encoding.UTF8)) : null;
        if (config is not null)
        {
            // 若 exe 同目录的 programs.txt 比上次同步/手动导入更新，则重新读取它
            DateTimeOffset baseline = config.ManualImportUtc ?? config.SidecarWriteTimeUtc ?? DateTimeOffset.MinValue;
            if (hasSidecar && sidecarWriteUtc > baseline)
            {
                string text = await File.ReadAllTextAsync(sidecarPath, Encoding.UTF8);
                return await ImportAsync(text, manualImport: false, sidecarWriteUtc, "同目录 programs.txt");
            }

            return new LoadResult(config.Items, config.RawText, "本地 json 配置");
        }

        // 本地无配置：先读 exe 同目录 programs.txt，再退回内嵌的默认节目表
        if (hasSidecar)
        {
            string text = await File.ReadAllTextAsync(sidecarPath, Encoding.UTF8);
            return await ImportAsync(text, manualImport: false, sidecarWriteUtc, "同目录 programs.txt");
        }

        string embedded = ReadEmbeddedDefault();
        return await ImportAsync(embedded, manualImport: false, null, "内嵌默认 programs.txt");
    }

    /// <summary>
    /// 从文本导入并写入 LocalFolder/programs.json。
    /// manualImport 为 true 时记录手动导入时间，避免被旧默认文件覆盖。
    /// </summary>
    public async Task<LoadResult> ImportAsync(
        string rawText, bool manualImport, DateTimeOffset? sidecarWriteUtc, string sourceDescription)
    {
        (List<ProgramItem> items, _) = Parse(rawText);
        var config = new ProgramConfig
        {
            RawText = rawText,
            Items = items,
            SidecarWriteTimeUtc = manualImport ? null : sidecarWriteUtc,
            ManualImportUtc = manualImport ? DateTimeOffset.UtcNow : null
        };

        string configPath = GetConfigPath();
        await File.WriteAllTextAsync(configPath, JsonSerializer.Serialize(config, JsonOptions), Encoding.UTF8);

        return new LoadResult(items, rawText, sourceDescription);
    }

    /// <summary>解析 [时间][节目] 格式的文本，返回节目列表与错误行提示。</summary>
    public static (List<ProgramItem> Items, List<string> Errors) Parse(string rawText)
    {
        var items = new List<ProgramItem>();
        var errors = new List<string>();
        int lineNo = 0;

        foreach (string rawLine in rawText.Replace("\r\n", "\n").Split('\n'))
        {
            lineNo++;
            string line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            Match match = LineRegex.Match(line);
            if (!match.Success)
            {
                errors.Add($"第 {lineNo} 行格式不正确（应为 [时间][节目]）：{line}");
                continue;
            }

            string timeText = match.Groups["time"].Value.Trim();
            string name = match.Groups["name"].Value.Trim();
            if (!TryParseDuration(timeText, out TimeSpan duration))
            {
                errors.Add($"第 {lineNo} 行时间无法识别：{timeText}");
                continue;
            }

            items.Add(new ProgramItem
            {
                Index = items.Count + 1,
                Name = name,
                TotalTimeText = timeText,
                TotalTime = duration
            });
        }

        return (items, errors);
    }

    /// <summary>把节目列表还原成 programs.txt 文本。</summary>
    public static string ToRawText(IEnumerable<ProgramItem> items)
    {
        var sb = new StringBuilder();
        foreach (ProgramItem item in items)
        {
            sb.AppendLine($"[{item.TotalTimeText}][{item.Name}]");
        }
        return sb.ToString();
    }

    private static bool TryParseDuration(string text, out TimeSpan result)
    {
        string[] parts = text.Split(':');
        if (parts.Length is 2 or 3 && parts.All(p => int.TryParse(p, out _)))
        {
            int[] values = parts.Select(int.Parse).ToArray();
            if (values.Length == 2)
            {
                result = new TimeSpan(0, values[0], values[1]);
                return true;
            }
            result = new TimeSpan(values[0], values[1], values[2]);
            return true;
        }

        if (int.TryParse(text, out int seconds))
        {
            result = TimeSpan.FromSeconds(seconds);
            return true;
        }

        result = TimeSpan.Zero;
        return false;
    }

    private static string ReadEmbeddedDefault()
    {
        using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedResourceName);
        if (stream is null)
        {
            return string.Empty;
        }
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>优先使用 ApplicationData.Current.LocalFolder；1809 等环境不可用时回退到本地 AppData。</summary>
    private static string GetConfigPath()
    {
        try
        {
            return Path.Combine(ApplicationData.Current.LocalFolder.Path, JsonFileName);
        }
        catch (Exception)
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "NewYearProgramBoard");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, JsonFileName);
        }
    }

    private static ProgramConfig? SafeDeserialize(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<ProgramConfig>(json, JsonOptions);
        }
        catch (JsonException)
        {
            // 配置损坏时回退到默认节目表
            return null;
        }
    }
}
