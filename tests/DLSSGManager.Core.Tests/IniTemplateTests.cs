namespace DLSSGManager.Tests;

public class IniTemplateTests
{
    private const string Template041 = """
        ; dlssg_sm86 0.4.1
        [General]
        Enabled=1
        [FrameGeneration]
        Engine=DLSS
        MaxGeneratedFrames=3
        [DLSSG]
        Optimized=1
        Preset=A
        [XeSSFG]
        FlowResolution=Middle
        UseHudless=Auto
        [Runtime]
        Mode=Bundled
        [SuperResolution]
        ; Off, M-INT8, L-INT8, M-FP16, L-FP16
        Mode=Off
        [Logging]
        Level=1
        """;

    /// <summary>
    /// The 0.4.2 template: same sections as 0.4.1 plus <c>[Logging] Directory</c>, and advanced keys
    /// (<c>FrameTiming</c> is one) that are not in the shipped file at all.
    /// </summary>
    internal const string Template042 = """
        ; DLSSG SM86 - frame generation for Ampere (RTX 30) and newer.
        [General]
        ; 1 = frame generation on
        Enabled=1
        [FrameGeneration]
        Engine=DLSS
        MaxGeneratedFrames=3
        [DLSSG]
        Optimized=1
        Preset=A
        [XeSSFG]
        FlowResolution=Middle
        ; Auto = same as 0 (default)
        UseHudless=Auto
        [Logging]
        Level=1
        Directory=dlssg_sm86\logs
        [Runtime]
        Mode=Bundled
        [SuperResolution]
        ; Off, M-INT8, L-INT8, M-FP16, L-FP16
        Mode=Off
        """;

    private static Dictionary<string, string> Parse(string ini)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var section = "";
        foreach (var raw in ini.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith('[')) { section = line.Trim('[', ']'); continue; }
            var eq = line.IndexOf('=');
            if (eq <= 0 || line.StartsWith(';')) continue;
            result[$"{section}.{line[..eq]}"] = line[(eq + 1)..];
        }
        return result;
    }

    [Fact]
    public void Writes_each_key_into_its_own_section()
    {
        var profile = new GameProfile
        {
            Enabled = false, MaxGeneratedFrames = 4, OptimizedTier = 2, Preset = "C",
            SuperResolutionMode = "L-INT8", LogLevel = 3, FrameTiming = true,
        };

        var ini = Parse(IniTemplate.Render(Template041, profile));

        Assert.Equal("0", ini["General.Enabled"]);
        Assert.Equal("4", ini["FrameGeneration.MaxGeneratedFrames"]);
        Assert.Equal("2", ini["DLSSG.Optimized"]);
        Assert.Equal("C", ini["DLSSG.Preset"]);
        Assert.Equal("Bundled", ini["Runtime.Mode"]);          // upstream value kept
        Assert.Equal("L-INT8", ini["SuperResolution.Mode"]);
        Assert.Equal("3", ini["Logging.Level"]);
        Assert.Equal("1", ini["Logging.FrameTiming"]);
    }

    [Fact]
    public void Legacy_auto_preset_is_written_as_A_on_041()
    {
        var ini = Parse(IniTemplate.Render(Template041, new GameProfile { Preset = "Auto" }));
        Assert.Equal("A", ini["DLSSG.Preset"]);
    }

    [Fact]
    public void Xess_uses_its_own_frame_count()
    {
        var profile = new GameProfile { Engine = "XeSS", MaxGeneratedFrames = 5, XeSSMaxGeneratedFrames = 3 };
        var ini = Parse(IniTemplate.Render(Template041, profile));
        Assert.Equal("3", ini["FrameGeneration.MaxGeneratedFrames"]);
    }

    [Fact]
    public void Legacy_super_resolution_on_must_be_resolved_before_041()
    {
        Assert.Throws<InvalidOperationException>(() =>
            IniTemplate.Render(Template041, new GameProfile { SuperResolutionMode = "On" }));
    }

    [Fact]
    public void Keys_absent_from_the_template_are_not_added()
    {
        var text = IniTemplate.Render(Template041, new GameProfile());
        Assert.DoesNotContain("Router=", text);
        Assert.DoesNotContain("KernelImage=", text);
    }

    [Fact]
    public void The_042_log_directory_key_is_kept_and_the_advanced_timing_key_added()
    {
        var ini = Parse(IniTemplate.Render(Template042, new GameProfile { FrameTiming = true }));

        // New in 0.4.2: the log folder. The manager never chooses it, so upstream's value stays.
        Assert.Equal(@"dlssg_sm86\logs", ini["Logging.Directory"]);
        // FrameTiming is an advanced key the shipped INI leaves out; the manager adds it to [Logging].
        Assert.Equal("1", ini["Logging.FrameTiming"]);
        Assert.Equal("1", ini["Logging.Level"]);
    }

    [Fact]
    public void Hudless_values_are_written_verbatim_on_042()
    {
        // 0.4.2 made Auto behave like 0; all three still round-trip, and nothing rewrites Auto to 1.
        foreach (var mode in new[] { "Auto", "1", "0" })
        {
            var ini = Parse(IniTemplate.Render(Template042, new GameProfile { Engine = "XeSS", HudlessMode = mode }));
            Assert.Equal(mode, ini["XeSSFG.UseHudless"]);
        }
    }

    [Fact]
    public void Unlisted_advanced_keys_the_user_added_survive_a_render()
    {
        var edited = Template042.Replace("Preset=A", "Preset=A\nMvecJittered=1");

        var text = IniTemplate.Render(edited, new GameProfile { Preset = "B" });

        Assert.Contains("MvecJittered=1", text);
        Assert.Contains("Preset=B", text);
    }

    [Theory]
    [InlineData("Auto-PERF", "Performance", "Quality")]
    [InlineData("Auto-INT8", "Quality", "Performance")]
    [InlineData("M-PERF", "Performance", "Quality")]
    [InlineData("L-PERF", "Quality", "Performance")]
    public void The_043_modes_are_written_only_in_their_own_sections(string sr, string dlssg, string xess)
    {
        var template = DeploymentFixture.Ini043.Replace("Mode=Bundled", "Mode=Custom");
        var profile = new GameProfile
        {
            DlssgMode = dlssg, XeSSMode = xess,
            SuperResolutionMode = sr, RayReconstructionMode = "Mixed",
        };

        var ini = Parse(IniTemplate.Render(template, profile));

        Assert.Equal(dlssg, ini["DLSSG.Mode"]);
        Assert.Equal(xess, ini["XeSSFG.Mode"]);
        Assert.Equal(sr, ini["SuperResolution.Mode"]);
        Assert.Equal("Mixed", ini["RayReconstruction.Mode"]);
        Assert.Equal("Custom", ini["Runtime.Mode"]);
    }

    [Fact]
    public void Fallback_template_renders_043_defaults()
    {
        var ini = Parse(IniTemplate.Render("", new GameProfile()));

        Assert.Equal("Quality", ini["DLSSG.Mode"]);
        Assert.Equal("Quality", ini["XeSSFG.Mode"]);
        Assert.Equal("Off", ini["SuperResolution.Mode"]);
        Assert.Equal("Off", ini["RayReconstruction.Mode"]);
        Assert.Equal("Bundled", ini["Runtime.Mode"]);
        Assert.Equal(@"dlssg_sm86\logs", ini["Logging.Directory"]);
    }

    [Theory]
    [InlineData(false, "", "")]
    [InlineData(true, "", "[Debug]\r\nDebugHud=1\r\n")]
    [InlineData(false, "F9", "[Debug]\r\nToggleOfficialKey=F9\r\n")]
    [InlineData(true, " F9 ", "[Debug]\r\nDebugHud=1\r\nToggleOfficialKey=F9\r\n")]
    [InlineData(false, "254", "[Debug]\r\nToggleOfficialKey=254\r\n")]
    [InlineData(false, "0xFE", "[Debug]\r\nToggleOfficialKey=0xFE\r\n")]
    public void Debug_section_is_added_only_for_enabled_options(bool hud, string key, string expected)
    {
        var profile = new GameProfile { DebugHud = hud, ToggleOfficialKey = key };
        var rendered = IniTemplate.Render(DeploymentFixture.Ini043, profile);

        Assert.EndsWith("Directory=dlssg_sm86\\logs\r\n" + (expected.Length > 0 ? "\r\n" + expected : ""), rendered);
        if (expected.Length == 0) Assert.DoesNotContain("[Debug]", rendered);
    }

    [Fact]
    public void Existing_debug_keys_are_updated_in_place_and_section_is_preserved()
    {
        var template = DeploymentFixture.Ini043.Replace("[Runtime]",
            "[Debug] ; User settings\nDebugHud = 1\nMarkerScale=3\nToggleOfficialKey = F9\n[Runtime]");
        var rendered = IniTemplate.Render(template, new GameProfile { ToggleOfficialKey = "F10" });

        Assert.Contains("[Debug] ; User settings\r\nDebugHud=0\r\nMarkerScale=3\r\nToggleOfficialKey=F10\r\n[Runtime]", rendered);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Clearing_the_official_toggle_key_removes_its_line(string key)
    {
        var template = DeploymentFixture.Ini043.Replace("[Runtime]",
            "[Debug]\nToggleOfficialKey=F9\nDebugHud=1\n[Runtime]");
        var rendered = IniTemplate.Render(template, new GameProfile { ToggleOfficialKey = key });

        Assert.Contains("[Debug]\r\nDebugHud=0\r\n[Runtime]", rendered);
        Assert.DoesNotContain("ToggleOfficialKey=", rendered);
    }

    [Fact]
    public void DebugExtra_is_preserved_as_a_separate_section()
    {
        var template = DeploymentFixture.Ini043.Replace("[Runtime]",
            "[DebugExtra]\nDebugHud=0\nToggleOfficialKey=F8\n[Runtime]");
        var rendered = IniTemplate.Render(template, new GameProfile { DebugHud = true, ToggleOfficialKey = "F9" });

        Assert.Contains("[DebugExtra]\r\nDebugHud=0\r\nToggleOfficialKey=F8\r\n[Runtime]", rendered);
        Assert.EndsWith("[Debug]\r\nDebugHud=1\r\nToggleOfficialKey=F9\r\n", rendered);
    }

    [Fact]
    public void Missing_debug_key_is_inserted_into_the_existing_section_only()
    {
        var template = DeploymentFixture.Ini043.Replace("[Runtime]", "[Debug]\nMarkerScale=3\n[Runtime]\nDebugHud=0");
        var rendered = IniTemplate.Render(template, new GameProfile { DebugHud = true });

        Assert.Contains("[Debug]\r\nDebugHud=1\r\nMarkerScale=3\r\n[Runtime]\r\nDebugHud=0", rendered);
    }

    [Theory]
    [InlineData("F9\n[Runtime]\nMode=Custom")]
    [InlineData("F9\n")]
    [InlineData("\n")]
    [InlineData("Page Up")]
    [InlineData("999")]
    [InlineData("255")]
    [InlineData("0x00")]
    [InlineData("0xFF")]
    public void Invalid_official_toggle_keys_are_rejected_by_configuration_and_rendering(string key)
    {
        using var fixture = new DeploymentFixture(ini: DeploymentFixture.Ini043);
        var profile = new GameProfile { ToggleOfficialKey = key };

        Assert.Equal(Loc.T("Manage.InvalidToggleKey"), fixture.Source.ConfigurationError(profile));
        var error = Assert.Throws<InvalidOperationException>(() =>
            IniTemplate.Render(DeploymentFixture.Ini043, profile));
        Assert.Equal(Loc.T("Manage.InvalidToggleKey"), error.Message);
    }

    [Fact]
    public void Debug_keys_are_only_written_on_the_043_schema()
    {
        var profile = new GameProfile { DebugHud = true };
        Assert.DoesNotContain("[Debug]", IniTemplate.Render(Template042, profile));
        Assert.Contains("[Debug]\r\nDebugHud=1\r\n", IniTemplate.Render(Template042, profile, true, true));
    }

    [Fact]
    public void Pre_043_applied_configuration_inherits_defaults_for_new_settings()
    {
        var game = new GameEntry
        {
            RenderDir = "C:/Games/Test",
            PreferredProxy = "version.dll",
            Deployment = new DeploymentInfo
            {
                AppliedConfiguration = """
                    {"RenderDir":"C:/Games/Test","PreferredProxy":"version.dll","Profile":{"Engine":"DLSS","OptimizedTier":1,"Preset":"A","SuperResolutionMode":"Off"}}
                    """,
            },
        };

        Assert.False(ConfigurationState.NeedsApply(game));
        game.Profile.DebugHud = true;
        Assert.True(ConfigurationState.NeedsApply(game));
    }
}
