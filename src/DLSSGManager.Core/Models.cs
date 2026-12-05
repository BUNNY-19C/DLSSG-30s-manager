using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace DLSSGManager;

/// <summary>Minimal INotifyPropertyChanged base so the WPF panels can bind straight to the models.</summary>
public abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Raise([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Raise(name);
        return true;
    }
}

public enum GameStatus
{
    /// <summary>Nothing of ours is in the render directory.</summary>
    NotDeployed,
    /// <summary>Proxy DLL and INI are present and match the recorded hashes.</summary>
    Deployed,
    /// <summary>Files are present but no longer match what we wrote.</summary>
    Modified,
    /// <summary>We recorded an installation, but the files are gone.</summary>
    Missing,
    /// <summary>Files are present but the render directory could not be verified.</summary>
    Unknown,
}

/// <summary>The INI keys documented upstream. Everything else in the shipped INI is a comment.</summary>
public sealed class GameProfile : Observable
{
    private string _router = "SM86";
    private string _kernelImage = "PTX";
    private bool _hardwareBilinear;
    private bool _enabled = true;
    private int _optimizedTier = 1;
    private bool? _optimized;
    private string _preset = "A";
    private int _maxGeneratedFrames = 3;
    private int _logLevel = 1;
    private bool _diagnostics;
    private string _runtimeModel = "310.9";
    public string RuntimeModel { get => _runtimeModel; set => Set(ref _runtimeModel, value); }
    private string _engine = "DLSS";
    private string _flowResolution = "Middle";
    private string _hudlessMode = "Auto";
    private string _superResolutionMode = "Off";
    private string _dlssgMode = "Quality";
    private string _xeSSMode = "Quality";
    private string _rayReconstructionMode = "Off";
    private bool _debugHud;
    private string _toggleOfficialKey = "";
    private int _xeSSMaxGeneratedFrames = 1;
    private bool _frameTiming;
    public string Engine
    {
        get => _engine;
        set { if (Set(ref _engine, value)) { Raise(nameof(UsesDlss)); Raise(nameof(UsesXeSS)); } }
    }
    public string FlowResolution { get => _flowResolution; set => Set(ref _flowResolution, value); }
    public string HudlessMode { get => _hudlessMode; set => Set(ref _hudlessMode, value); }
    public string SuperResolutionMode { get => _superResolutionMode; set => Set(ref _superResolutionMode, value); }
    public string DlssgMode { get => _dlssgMode; set => Set(ref _dlssgMode, value); }
    public string XeSSMode { get => _xeSSMode; set => Set(ref _xeSSMode, value); }
    public string RayReconstructionMode { get => _rayReconstructionMode; set => Set(ref _rayReconstructionMode, value); }
    public bool DebugHud { get => _debugHud; set => Set(ref _debugHud, value); }
    public string ToggleOfficialKey { get => _toggleOfficialKey; set => Set(ref _toggleOfficialKey, value); }
    public int XeSSMaxGeneratedFrames { get => _xeSSMaxGeneratedFrames; set => Set(ref _xeSSMaxGeneratedFrames, value); }

    // Read older libraries and applied snapshots without writing the retired boolean fields back.
    // The old true meant "prefer HUD-less when available", which is Auto rather than strict 1.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? UseHudless
    {
        get => null;
        set { if (value.HasValue) HudlessMode = value.Value ? "Auto" : "0"; }
    }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? SuperResolution
    {
        get => null;
        set { if (value.HasValue) SuperResolutionMode = value.Value ? "On" : "Off"; }
    }

    [JsonIgnore] public bool SuperResolutionEnabled => SuperResolutionMode != "Off";
    [JsonIgnore] public bool RayReconstructionEnabled => RayReconstructionMode != "Off";
    public bool FrameTiming { get => _frameTiming; set => Set(ref _frameTiming, value); }
    [JsonIgnore] public bool UsesDlss => Engine != "XeSS";
    [JsonIgnore] public bool UsesXeSS => Engine == "XeSS";

    /// <summary>0.3.0: frame generation on (bundled runtime) or off (the game's own DLSSG loads).</summary>
    public bool Enabled { get => _enabled; set => Set(ref _enabled, value); }

    /// <summary>
    /// 0.3.3: the consistency tier — how far the generated image may move from the official runtime.
    /// 0 stock, 1 bit-identical speedups (0.4.1 default), 2 lossy image kernels,
    /// 3 all lossy (fastest). Replaces the 0.3.0 boolean <see cref="Optimized"/>.
    /// </summary>
    public int OptimizedTier { get => _optimizedTier; set => Set(ref _optimizedTier, value); }

    /// <summary>
    /// The pre-0.3.3 boolean field, kept only so libraries written by older managers load and get
    /// migrated by <c>LibraryStore.Normalize</c>. Never written back out (null is omitted), and not
    /// bound anywhere.
    /// </summary>
    public bool? Optimized { get => _optimized; set => _optimized = value; }

    /// <summary>DLSS-G preset. 0.4.1 pins A/B/C; a retained legacy Auto runs as A on that schema.</summary>
    public string Preset { get => _preset; set => Set(ref _preset, value); }

    /// <summary>0.2.x only: SM86 for RTX 30 series, SM75 for RTX 20 series.</summary>
    public string Router { get => _router; set => Set(ref _router, value); }

    /// <summary>0.2.x only: PTX (driver JIT), Auto, or Cubin (exact match only).</summary>
    public string KernelImage { get => _kernelImage; set => Set(ref _kernelImage, value); }

    /// <summary>0.2.x only: 0 = exact output, 1 = optional approximate sampling (SM86 only).</summary>
    public bool HardwareBilinear { get => _hardwareBilinear; set => Set(ref _hardwareBilinear, value); }

    /// <summary>DLSS generated frames per real frame: 1-5 maps to 2X-6X. 0.4.1 requires the requested
    /// count to be supported; XeSS has its own 1-3 setting so engine switches retain DLSS's count.</summary>
    public int MaxGeneratedFrames { get => _maxGeneratedFrames; set => Set(ref _maxGeneratedFrames, value); }

    /// <summary>0 = off, 1 = errors, 2 = diagnostics, 3 = verbose.</summary>
    public int LogLevel { get => _logLevel; set => Set(ref _logLevel, value); }

    /// <summary>Adds the optional [Diagnostics] section used when profiling the GPU pipeline.</summary>
    public bool Diagnostics { get => _diagnostics; set => Set(ref _diagnostics, value); }

    public GameProfile Clone() => new()
    {
        RuntimeModel = RuntimeModel,
        Router = Router,
        KernelImage = KernelImage,
        HardwareBilinear = HardwareBilinear,
        Enabled = Enabled,
        OptimizedTier = OptimizedTier,
        Preset = Preset,
        MaxGeneratedFrames = MaxGeneratedFrames,
        LogLevel = LogLevel,
        Diagnostics = Diagnostics,
        Engine = Engine,
        FlowResolution = FlowResolution,
        HudlessMode = HudlessMode,
        SuperResolutionMode = SuperResolutionMode,
        DlssgMode = DlssgMode,
        XeSSMode = XeSSMode,
        RayReconstructionMode = RayReconstructionMode,
        DebugHud = DebugHud,
        ToggleOfficialKey = ToggleOfficialKey,
        XeSSMaxGeneratedFrames = XeSSMaxGeneratedFrames,
        FrameTiming = FrameTiming,
    };

    public void CopyFrom(GameProfile other)
    {
        RuntimeModel = other.RuntimeModel;
        Router = other.Router;
        KernelImage = other.KernelImage;
        HardwareBilinear = other.HardwareBilinear;
        Enabled = other.Enabled;
        OptimizedTier = other.OptimizedTier;
        Preset = other.Preset;
        MaxGeneratedFrames = other.MaxGeneratedFrames;
        LogLevel = other.LogLevel;
        Diagnostics = other.Diagnostics;
        Engine = other.Engine;
        FlowResolution = other.FlowResolution;
        HudlessMode = other.HudlessMode;
        SuperResolutionMode = other.SuperResolutionMode;
        DlssgMode = other.DlssgMode;
        XeSSMode = other.XeSSMode;
        RayReconstructionMode = other.RayReconstructionMode;
        DebugHud = other.DebugHud;
        ToggleOfficialKey = other.ToggleOfficialKey;
        XeSSMaxGeneratedFrames = other.XeSSMaxGeneratedFrames;
        FrameTiming = other.FrameTiming;
    }
}

/// <summary>A file we displaced in the game directory, stored under the app's restore root.</summary>
public sealed class BackupItem
{
    public string FileName { get; set; } = "";
    public string StoredPath { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public long Size { get; set; }
}

/// <summary>A file a deployment wrote, with the hash recorded at write time.</summary>
public sealed class DeployedFile
{
    public string FileName { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public long Size { get; set; }
}

/// <summary>Record of what we put into a game directory, so restore can prove it is removing our own files.</summary>
public sealed class DeploymentInfo
{
    public string RuntimeModel { get; set; } = "";
    public string AppliedConfiguration { get; set; } = "";
    public string ProxyName { get; set; } = "";
    public string ModVersion { get; set; } = "";
    public string DeployedAt { get; set; } = "";
    public string ProxySha256 { get; set; } = "";
    public string IniSha256 { get; set; } = "";
    /// <summary>Folder under the restore root holding displaced originals, empty when nothing was displaced.</summary>
    public string RestoreFolder { get; set; } = "";
    public List<BackupItem> Backups { get; set; } = new();

    /// <summary>
    /// Every file this deployment wrote, with its hash.
    ///
    /// The signature check covers the entries this project builds, but a proxy the user added themselves
    /// — a community d3d12.dll, say — has no signature to lean on, so these hashes are what let the
    /// entry-name scan recognise it on later checks. Empty on records written before this field existed;
    /// those deployments used the published entries, which the signature check still covers.
    /// </summary>
    public List<DeployedFile> Files { get; set; } = new();
}

public sealed class GameEntry : Observable
{
    private bool _batchSelected;
    [JsonIgnore] public bool BatchSelected { get => _batchSelected; set => Set(ref _batchSelected, value); }
    /// <summary>
    /// Sentinel preference value meaning "let the manager pick an entry name". Lives on the model
    /// because the default below and <c>DeploymentService</c>'s comparisons must agree on the exact
    /// string; one declaration, no magic copy.
    /// </summary>
    public const string AutoProxy = "自动";

    private string _name = "";
    private string _renderDir = "";
    private string _exePath = "";
    private string _preferredProxy = AutoProxy;
    private string _notes = "";
    private GameStatus _status = GameStatus.Unknown;
    private LocalizedText? _statusDetail;

    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get => _name; set => Set(ref _name, value); }

    /// <summary>Directory holding the real rendering executable; the proxy DLL and INI go here.</summary>
    public string RenderDir { get => _renderDir; set => Set(ref _renderDir, value); }

    /// <summary>Optional executable used by the launch button.</summary>
    public string ExePath { get => _exePath; set => Set(ref _exePath, value); }

    /// <summary>"自动" or one of the five proxy entry names.</summary>
    public string PreferredProxy { get => _preferredProxy; set => Set(ref _preferredProxy, value); }

    public string Notes { get => _notes; set => Set(ref _notes, value); }
    public GameProfile Profile { get; set; } = new();
    public DeploymentInfo? Deployment { get; set; }

    private ProtectionReport? _protection;

    /// <summary>
    /// Anti-cheat scan result, refreshed on every deploy and status check. How it is presented lives
    /// in <c>ProtectionViewModel</c>; the model only carries the facts.
    /// </summary>
    [JsonIgnore]
    public ProtectionReport? Protection
    {
        get => _protection;
        set
        {
            if (!Set(ref _protection, value)) return;
            Raise(nameof(HasKernelAntiCheat));
        }
    }

    [JsonIgnore]
    public bool HasKernelAntiCheat => Protection?.HasKernelAntiCheat == true;

    [JsonIgnore] public GameStatus Status { get => _status; set { if (Set(ref _status, value)) { Raise(nameof(StatusText)); Raise(nameof(StatusColor)); } } }

    /// <summary>
    /// The last check's detail, kept as a message rather than finished text so it is rendered in the
    /// active language each time it is read. A language switch then only re-notifies it — no check
    /// has to run again.
    /// </summary>
    [JsonIgnore]
    public LocalizedText? StatusMessage
    {
        get => _statusDetail;
        set { if (Set(ref _statusDetail, value)) Raise(nameof(StatusDetail)); }
    }

    [JsonIgnore] public string StatusDetail => _statusDetail?.ToString() ?? "";

    [JsonIgnore]
    public string StatusText => Status switch
    {
        GameStatus.Deployed => Loc.T("Status.Deployed"),
        GameStatus.Modified => Loc.T("Status.Modified"),
        GameStatus.Missing => Loc.T("Status.Missing"),
        GameStatus.NotDeployed => Loc.T("Status.NotDeployed"),
        _ => Loc.T("Status.NotChecked"),
    };

    /// <summary>
    /// Theme key for this status, resolved to a brush by <see cref="ThemeBrushConverter"/>.
    ///
    /// A key rather than a colour: the two themes need different values (the dark theme's green is
    /// unreadable on white). The converter resolves through the binding, so a theme switch only
    /// repaints once <see cref="RaiseThemeColors"/> re-notifies this property.
    /// </summary>
    [JsonIgnore]
    public string StatusColor => Status switch
    {
        GameStatus.Deployed => Palette.Ok,
        GameStatus.Modified => Palette.Warn,
        GameStatus.Missing => Palette.Bad,
        _ => Palette.Idle,
    };

    /// <summary>Re-raises the status-colour bindings after a theme dictionary swap.</summary>
    public void RaiseThemeColors() => Raise(nameof(StatusColor));

    [JsonIgnore] public string Subtitle => string.IsNullOrWhiteSpace(RenderDir) ? Loc.T("Detail.NoPath") : RenderDir;

    /// <summary>
    /// Re-raises the change notifications for properties whose text is produced from the string table.
    ///
    /// These are computed properties, so a language change does not reach them: the XAML binding for
    /// <see cref="StatusText"/> watches this object, not <see cref="Loc"/>, and would keep showing the
    /// text from the previous language. Called for every game when the language changes.
    /// </summary>
    public void RaiseLocalizedText()
    {
        Raise(nameof(StatusText));
        Raise(nameof(StatusDetail));
        Raise(nameof(Subtitle));
    }
}

/// <summary>Everything persisted to %APPDATA%\DLSSGManager\library.json.</summary>
public sealed class AppData
{
    public string DownloadBuild { get; set; } = "310.9";
    /// <summary>
    /// The single source of truth for the game list: the UI binds to this very collection, so anything
    /// the user adds is guaranteed to be what <see cref="LibraryStore.Save"/> writes out.
    /// </summary>
    public ObservableCollection<GameEntry> Games { get; set; } = new();

    public string ModSourcePath { get; set; } = "";
    public string LastScanRoot { get; set; } = "";

    /// <summary>Interface language code; see <see cref="Languages"/>.</summary>
    public string InterfaceLanguage { get; set; } = Languages.ChineseSimplified;

    /// <summary>
    /// Colour scheme: "system" (follow the Windows app mode), "dark" or "light". See <see cref="Theme"/>.
    /// Libraries written before "system" existed keep the explicit choice they recorded.
    /// </summary>
    public string InterfaceTheme { get; set; } = ThemeKeys.SystemPreference;
    /// <summary>Detected GPU name, cached so the UI shows something before the probe finishes.</summary>
    public string GpuName { get; set; } = "";
    public string GpuDriver { get; set; } = "";
    public string RecommendedRouter { get; set; } = "SM86";

    /// <summary>
    /// Set when the library on disk could not be read or moved aside: saving is refused for the
    /// session so the unreadable original — the only copy of the deployment records — survives.
    /// </summary>
    [JsonIgnore]
    public string? SaveBlockedReason { get; set; }
}
