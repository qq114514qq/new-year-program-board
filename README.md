# 元旦节目表（WinUI 3 大屏版）

面向教室希沃白板 Windows 大屏的免安装节目表应用。常驻右上角胶囊显示当前节目，点击右上角透明热区可唤出节目单与设置窗口。

- 目标框架：`net8.0-windows10.0.19041.0`，最低系统 Windows 10 1809 (17763)，兼容 Windows 11
- 依赖：Windows App SDK 1.5，`.NET 8`
- 发布形态：**免安装单文件 exe**（`WindowsPackageType=None` + 自包含 + `PublishSingleFile`），无需 MSIX、无需签名证书、大屏无需安装运行时

---

## 一、三步上线（手机即可完成）

1. **建仓库**：在 GitHub 新建空仓库（例如 `new-year-program-board`），把本目录所有文件（含 `.github` 隐藏目录）上传到仓库根目录，确认分支名为 `main`。
2. **push**：以后在手机上改完 `programs.txt` 或代码，提交并 push 到 `main`，GitHub Actions 会自动构建并产出 exe。
3. **手机下载 artifact**：打开仓库 → **Actions** → 点击最新一次绿色成功的工作流 → 页面底部 **Artifacts** 区域 → 点击 `NewYearProgramBoard-win-x64` 下载 zip → 手机或电脑上解压得到 `NewYearProgramBoard.exe` → 拷到希沃白板（U 盘/微信/局域网均可）→ **双击运行**即可，无需安装。

> 如果 `workflow_dispatch` 手动触发：进入 Actions → 左侧选择「构建元旦节目表（免安装单文件 exe）」→ 右侧 **Run workflow** → 选 `main` → 运行，完成后同样在 Artifacts 下载。

---

## 二、手机改节目表，不用重编译

**方式 A（推荐，改仓库文件）**：在 GitHub 手机 App / 网页直接编辑仓库根目录的 `programs.txt`，提交到 `main`。该文件被内嵌进 exe，CI 出包后下载新 exe 拷到大屏覆盖旧 exe 即可生效。

**方式 B（现场改，连 CI 都不用等）**：把 `programs.txt` 放在大屏 exe **同一目录**，改完保存后重启 exe。启动时若同目录 `programs.txt` 的修改时间比本地配置新，会自动重新导入并覆盖本地 json。

**方式 C（大屏上导入）**：点击右上角热区 → 「节目设置」→「导入 .txt 文件」→ 选择文件 →「导入确认」，配置写入 `ApplicationData.Current.LocalFolder\programs.json`，下次启动直接沿用（手动导入优先于默认文件）。

### 文件格式

每行一个节目：`[节目总时间][节目名]`

```
[00:03:30][开场舞《盛世新年》]
[00:04:00][主持人开场致辞]
```

- `[时间]` 同时作为 `[节目总时间]` 使用，支持 `mm:ss` 或 `hh:mm:ss`
- `#` 开头为注释行，空行忽略；节目名中请勿包含 `]` 字符

---

## 三、显示节奏与布局微调

所有时长常量都在 `NewYearProgramBoard/Views/CapsuleWindow.xaml.cs` **文件顶部**，带中文注释，手机上改数字即可：

| 常量 | 默认 | 说明 |
| --- | --- | --- |
| `CycleSeconds` | `60` | 节奏周期；`60` = 对齐每分钟，改 `15` 即为「显示 10 秒 → 收起 5 秒」连续循环 |
| `ShowSeconds` | `10` | 每个周期内胶囊显示秒数 |
| `CollapseSeconds` | `5` | 收起后停留秒数（此期间只保留右上角透明热区） |
| `ArrowSeconds` | `5` | 显示段内前 N 秒显示「当前节目名 + 时间」，之后显示「当前节目 → 下一个节目」 |

窗口尺寸与右上角边距常量在 `NewYearProgramBoard/Helpers/WindowManager.cs` 文件顶部。

---

## 四、界面组成

| 窗口 | 说明 |
| --- | --- |
| 胶囊 A（`CapsuleWindow`） | 独立 AppWindow，无边框、Win32 `SetWindowPos` 置顶并钉在右上角，DispatcherTimer 驱动节奏 |
| 直角热区 C（`HotspotWindow`） | 右上角近全透明矩形热区，常驻可点，点击唤出/收起节目表面板 |
| 节目表面板（`ProgramListWindow`） | `ListView` 绑定 `ObservableCollection<ProgramItem>`，底部「设置 / 下一个节目 / 节目设置」全部由 `ICommand` 实现 |
| 设置窗口（`SettingsWindow`） | 独立 AppWindow + `NavigationView`，左栏「节目 / 其它 / 关于」；节目页含内容预览区、导入按钮与导入确认按钮，`FileOpenPicker` 通过 `InitializeWithWindow` 绑定所属窗口句柄 |

所有多窗口、置顶、右上角定位、文件选择器绑定均封装在 `Helpers/` 下，XAML 里不写 Win32 逻辑。

---

## 五、本地构建（可选）

仓库根目录的 `global.json` 固定 .NET 8 SDK，避免较新 SDK 不接受 Windows App SDK 1.5 的旧 RID。

需要 Windows 10/11 + Visual Studio 2022/2026（含 .NET 8 与 Windows App SDK 工作负载）。推荐使用与 CI 一致的官方未打包 MSBuild 方案（走 VS 进程内 XAML 编译器，避免 1.5 版 `dotnet publish` 下 `XamlCompiler.exe` 静默退出的问题）：

```powershell
msbuild NewYearProgramBoard.sln /t:Restore /p:Configuration=Release /p:Platform=x64 /p:RuntimeIdentifier=win-x64 /p:WindowsPackageType=None /p:SelfContained=true /p:WindowsAppSDKSelfContained=true /p:PublishSingleFile=true
msbuild NewYearProgramBoard.sln /t:Publish /p:Configuration=Release /p:Platform=x64 /p:RuntimeIdentifier=win-x64 /p:WindowsPackageType=None /p:SelfContained=true /p:WindowsAppSDKSelfContained=true /p:PublishSingleFile=true /p:PublishDir=publish\
```

产物：`publish\NewYearProgramBoard.exe`（单文件约 154 MB，内嵌 .NET 8、Windows App SDK 运行时与默认 `programs.txt`）。

若后续工具链升级后 `dotnet publish` 可用，也可使用（CI 文件里附了备用步骤）：

```powershell
dotnet publish NewYearProgramBoard/NewYearProgramBoard.csproj -c Release -r win-x64 --self-contained true -p:Platform=x64 -p:WindowsPackageType=None -p:PublishSingleFile=true -o publish
```
