using SimRacingController.Core.Engine;
using SimRacingController.Core.Model;
using SimRacingController.Core.Profiles;
using SimRacingController.Devices;

namespace SimRacingController.App;

public sealed class MainForm : Form
{
    private static readonly string[] AxisNames = { "X", "Y", "Z", "Rx", "Ry", "Rz", "S0", "S1" };

    private readonly System.Windows.Forms.Timer _uiTimer;
    private readonly ToolStripStatusLabel _rateLabel;
    private readonly ToolStripStatusLabel _errorLabel;
    private readonly Dictionary<PedalRole, PedalEditor> _editors = new();
    private readonly NotifyIcon _notifyIcon;

    // Assigned by the builder helpers called from the constructor.
    private ComboBox _pedalCombo = null!;
    private ComboBox _padCombo = null!;
    private RadioButton _triggersRadio = null!;
    private RadioButton _sticksRadio = null!;
    private ComboBox _profileCombo = null!;
    private Button _refreshButton = null!;
    private Button _saveProfileButton = null!;
    private Button _startButton = null!;
    private Button _stopButton = null!;

    private Profile _profile;
    private MergeLoop? _loop;
    private DirectInputPedalSource? _uiPedalSource;
    private string _startupInfo = "";
    private bool _applyingProfile;
    private bool _exiting;
    private bool _trayHintShown;

    public MainForm()
    {
        Text = "SimRacing Controller";
        MinimumSize = new Size(900, 720);
        StartPosition = FormStartPosition.CenterScreen;

        _profile = ProfileStore.CreateDefault();

        var statusStrip = new StatusStrip();
        _rateLabel = new ToolStripStatusLabel("Stopped");
        _errorLabel = new ToolStripStatusLabel("") { ForeColor = Color.Firebrick };
        statusStrip.Items.Add(_rateLabel);
        statusStrip.Items.Add(new ToolStripStatusLabel("  "));
        statusStrip.Items.Add(_errorLabel);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            Padding = new Padding(10),
            AutoScroll = true,
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(BuildDevicesGroup(), 0, 0);

        int row = 1;
        foreach (PedalRole role in new[] { PedalRole.Throttle, PedalRole.Brake, PedalRole.Clutch })
        {
            var editor = new PedalEditor(role, OnSettingsChanged, () => OnCalibrateClicked(role));
            _editors[role] = editor;
            root.Controls.Add(editor.Group, 0, row++);
        }

        root.Controls.Add(BuildOutputGroup(), 0, row++);
        root.Controls.Add(BuildBottomRow(), 0, row);

        Controls.Add(root);
        Controls.Add(statusStrip);

        _uiTimer = new System.Windows.Forms.Timer { Interval = 100 };
        _uiTimer.Tick += OnUiTimerTick;

        var trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("Show", null, (_, _) => ShowFromTray());
        trayMenu.Items.Add("Exit", null, (_, _) => ExitApplication());

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "SimRacing Controller",
            Visible = true,
            ContextMenuStrip = trayMenu,
        };
        _notifyIcon.DoubleClick += (_, _) => ShowFromTray();

        Load += OnFormLoaded;
        FormClosing += OnFormClosing;
        FormClosed += (_, _) => Cleanup();
    }

    // ------------------------------------------------------------------
    // UI construction
    // ------------------------------------------------------------------

    private GroupBox BuildDevicesGroup()
    {
        var group = new GroupBox
        {
            Text = "1. Devices",
            Dock = DockStyle.Fill,
            AutoSize = true,
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 2,
            Padding = new Padding(10),
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));

        _pedalCombo = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };

        _refreshButton = new Button { Text = "Refresh", AutoSize = true };
        _refreshButton.Click += (_, _) =>
        {
            LoadPedalDevices();
            LoadXboxPadOptions();
        };

        _padCombo = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };

        layout.Controls.Add(new Label { Text = "Pedal device:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 0);
        layout.Controls.Add(_pedalCombo, 1, 0);
        layout.Controls.Add(_refreshButton, 2, 0);
        layout.Controls.Add(new Label
        {
            Text = "If unsure, leave the pre-selected device.",
            AutoSize = true,
            ForeColor = Color.Gray,
            Anchor = AnchorStyles.Left,
        }, 3, 0);

        layout.Controls.Add(new Label { Text = "Xbox pad:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 1);
        layout.Controls.Add(_padCombo, 1, 1);

        group.Controls.Add(layout);
        return group;
    }

    private GroupBox BuildOutputGroup()
    {
        var group = new GroupBox
        {
            Text = "3. Virtual pad output",
            Dock = DockStyle.Fill,
            AutoSize = true,
        };

        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(10),
        };

        _triggersRadio = new RadioButton
        {
            Text = "Pedals → triggers (recommended: GTA V, most games)",
            AutoSize = true,
            Checked = true,
        };
        _sticksRadio = new RadioButton
        {
            Text = "Pedals → stick Y axes (16-bit precision: Assetto Corsa)",
            AutoSize = true,
        };
        _triggersRadio.CheckedChanged += (_, _) => OnSettingsChanged();

        layout.Controls.Add(_triggersRadio);
        layout.Controls.Add(_sticksRadio);
        group.Controls.Add(layout);
        return group;
    }

    private Control BuildBottomRow()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            AutoSize = true,
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

        // Profiles.
        var profileGroup = new GroupBox
        {
            Text = "Profiles",
            Dock = DockStyle.Fill,
            AutoSize = true,
        };
        var profileLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(10),
        };

        _profileCombo = new ComboBox
        {
            Width = 180,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        var loadButton = new Button { Text = "Load", AutoSize = true };
        loadButton.Click += async (_, _) => await LoadSelectedProfileAsync();
        _saveProfileButton = new Button { Text = "Save", AutoSize = true };
        _saveProfileButton.Click += async (_, _) => await SaveCurrentProfileAsync();

        profileLayout.Controls.Add(_profileCombo);
        profileLayout.Controls.Add(loadButton);
        profileLayout.Controls.Add(_saveProfileButton);
        profileGroup.Controls.Add(profileLayout);

        // Start/Stop.
        var runGroup = new GroupBox
        {
            Text = "Run",
            Dock = DockStyle.Fill,
            AutoSize = true,
        };
        var runLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(10),
        };

        _startButton = new Button
        {
            Text = "▶  Start",
            AutoSize = true,
            BackColor = Color.ForestGreen,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
        };
        _startButton.Click += (_, _) => StartLoop();

        _stopButton = new Button
        {
            Text = "■  Stop",
            AutoSize = true,
            Enabled = false,
            BackColor = Color.Firebrick,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
        };
        _stopButton.Click += (_, _) => StopLoop();

        runLayout.Controls.Add(_startButton);
        runLayout.Controls.Add(_stopButton);
        runGroup.Controls.Add(runLayout);

        panel.Controls.Add(profileGroup, 0, 0);
        panel.Controls.Add(runGroup, 1, 0);
        return panel;
    }

    // ------------------------------------------------------------------
    // Device lists
    // ------------------------------------------------------------------

    private void LoadPedalDevices()
    {
        Guid? current = (_pedalCombo.SelectedItem as PedalDeviceInfo)?.InstanceGuid;

        _pedalCombo.Items.Clear();
        try
        {
            IReadOnlyList<PedalDeviceInfo> devices = DirectInputPedalSource.EnumerateDevices();
            foreach (PedalDeviceInfo device in devices)
            {
                _pedalCombo.Items.Add(device);
            }

            PedalDeviceInfo? select = null;
            if (current is { } guid)
            {
                select = devices.FirstOrDefault(d => d.InstanceGuid == guid);
            }

            select ??= devices.FirstOrDefault(d => d.LooksLikePedals) ?? devices.FirstOrDefault();
            if (select is not null)
            {
                _pedalCombo.SelectedItem = select;
            }
        }
        catch (Exception ex)
        {
            _errorLabel.Text = $"Device enumeration failed: {ex.Message}";
        }

        _pedalCombo.DisplayMember = nameof(PedalDeviceInfo.Name);
    }

    private void LoadXboxPadOptions()
    {
        int? current = _padCombo.SelectedIndex > 0 ? _padCombo.SelectedIndex - 1 : null;

        _padCombo.Items.Clear();
        _padCombo.Items.Add("Auto (first connected)");
        for (int i = 0; i < 4; i++)
        {
            string suffix = XInputPadSource.IsConnected(i) ? " (connected)" : " (not found)";
            _padCombo.Items.Add($"Player {i + 1}{suffix}");
        }

        _padCombo.SelectedIndex = current is { } index ? index + 1 : 0;
    }

    // ------------------------------------------------------------------
    // Profile <-> UI
    // ------------------------------------------------------------------

    private Profile CollectProfile()
    {
        Profile profile = ProfileStore.Clone(_profile);

        if (_pedalCombo.SelectedItem is PedalDeviceInfo device)
        {
            profile.PedalDeviceGuid = device.InstanceGuid.ToString();
            profile.PedalDeviceName = device.Name;
        }

        profile.XboxPadIndex = _padCombo.SelectedIndex > 0 ? _padCombo.SelectedIndex - 1 : null;
        profile.OutputMode = _sticksRadio.Checked ? PedalOutputMode.Sticks : PedalOutputMode.Triggers;

        foreach ((PedalRole role, PedalEditor editor) in _editors)
        {
            editor.ApplyTo(profile.For(role));
        }

        profile.Sanitize();
        return profile;
    }

    private void ApplyProfile(Profile profile)
    {
        _applyingProfile = true;
        try
        {
            _profile = profile;

            if (Guid.TryParse(profile.PedalDeviceGuid, out Guid guid))
            {
                for (int i = 0; i < _pedalCombo.Items.Count; i++)
                {
                    if (_pedalCombo.Items[i] is PedalDeviceInfo device && device.InstanceGuid == guid)
                    {
                        _pedalCombo.SelectedIndex = i;
                        break;
                    }
                }
            }

            _padCombo.SelectedIndex = profile.XboxPadIndex is { } padIndex ? padIndex + 1 : 0;
            _triggersRadio.Checked = profile.OutputMode == PedalOutputMode.Triggers;
            _sticksRadio.Checked = profile.OutputMode == PedalOutputMode.Sticks;

            foreach ((PedalRole role, PedalEditor editor) in _editors)
            {
                editor.LoadFrom(profile.For(role));
            }
        }
        finally
        {
            _applyingProfile = false;
        }
    }

    private async Task LoadSelectedProfileAsync()
    {
        if (_loop is not null)
        {
            return;
        }

        if (_profileCombo.SelectedItem is not string path)
        {
            return;
        }

        Profile? profile = await ProfileStore.LoadAsync(path);
        if (profile is null)
        {
            MessageBox.Show(this, "Could not load this profile.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        ApplyProfile(profile);
        RefreshProfileList();
    }

    private async Task SaveCurrentProfileAsync()
    {
        Profile profile = CollectProfile();
        string path = ProfileStore.GetProfilePath(profile.Name);

        try
        {
            await ProfileStore.SaveAsync(profile, path);
            _profile = profile;
            RefreshProfileList();
            _errorLabel.Text = $"Saved {Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not save profile: {ex.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RefreshProfileList()
    {
        string? current = _profileCombo.SelectedItem as string;

        _profileCombo.Items.Clear();
        foreach (string path in ProfileStore.ListProfileFiles())
        {
            _profileCombo.Items.Add(path);
        }

        if (current is not null && _profileCombo.Items.Contains(current))
        {
            _profileCombo.SelectedItem = current;
        }
        else if (_profileCombo.Items.Count > 0)
        {
            _profileCombo.SelectedIndex = 0;
        }
    }

    // ------------------------------------------------------------------
    // Start / stop
    // ------------------------------------------------------------------

    private void StartLoop()
    {
        if (_loop is not null)
        {
            return;
        }

        Profile profile = CollectProfile();
        _profile = profile;

        DirectInputPedalSource? pedals = null;
        CloseUiPedalSource();

        if (_pedalCombo.SelectedItem is PedalDeviceInfo device)
        {
            try
            {
                pedals = DirectInputPedalSource.Open(device.InstanceGuid);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Could not open the pedal device:\n{ex.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }
        else
        {
            pedals = DirectInputPedalSource.OpenAuto(null);
            if (pedals is null)
            {
                MessageBox.Show(this, "No pedal device found. Plug in the pedals and press Refresh.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }

        XInputPadSource? pad = XInputPadSource.OpenAuto(profile.XboxPadIndex);
        if (pad is null)
        {
            MessageBox.Show(
                this,
                "No Xbox controller found. The virtual pad will still be created, but steering/buttons won't be forwarded.",
                Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        ViGEmPadSink sink;
        try
        {
            sink = new ViGEmPadSink();
        }
        catch (Exception ex)
        {
            pedals.Dispose();
            pad?.Dispose();
            MessageBox.Show(
                this,
                $"Could not create the virtual Xbox pad:\n{ex.Message}\n\nInstall the ViGEmBus driver (see docs/SETUP.md).",
                Text,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        _loop = new MergeLoop(pedals, pad, sink, profile);
        _loop.Start();

        _uiTimer.Start();
        UpdateRunningState();
        _startupInfo = $"Virtual pad active — pedals: {pedals.Description}" + (pad is null ? "" : $", pad: {pad.Description}");
        _errorLabel.Text = _startupInfo;
    }

    private void StopLoop()
    {
        if (_loop is null)
        {
            return;
        }

        _loop.Stop();
        _loop.Dispose();
        _loop = null;

        _uiTimer.Stop();
        _rateLabel.Text = "Stopped";
        _startupInfo = "";
        _errorLabel.Text = "";
        UpdateRunningState();
    }

    private void UpdateRunningState()
    {
        bool running = _loop is not null;

        _startButton.Enabled = !running;
        _stopButton.Enabled = running;
        _pedalCombo.Enabled = !running;
        _padCombo.Enabled = !running;
        _refreshButton.Enabled = !running;
        _triggersRadio.Enabled = !running;
        _sticksRadio.Enabled = !running;
        _profileCombo.Enabled = !running;
        _saveProfileButton.Enabled = !running;

        foreach (PedalEditor editor in _editors.Values)
        {
            editor.SetRunning(running);
        }
    }

    // ------------------------------------------------------------------
    // Calibration
    // ------------------------------------------------------------------

    private void OnCalibrateClicked(PedalRole role)
    {
        if (_loop is not null)
        {
            return;
        }

        if (EnsureUiPedalSource() is not { } source)
        {
            MessageBox.Show(this, "Select a pedal device first (or press Refresh).", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var wizard = new CalibrationWizard(source, role);
        if (wizard.ShowDialog(this) == DialogResult.OK && wizard.Result is { } result)
        {
            PedalAxisConfig config = _profile.For(role);
            config.AxisIndex = result.AxisIndex;
            config.RawMin = result.RawMin;
            config.RawMax = result.RawMax;
            _editors[role].LoadFrom(config);
            OnSettingsChanged();
        }
    }

    private DirectInputPedalSource? EnsureUiPedalSource()
    {
        Guid? selected = (_pedalCombo.SelectedItem as PedalDeviceInfo)?.InstanceGuid;

        if (_uiPedalSource is not null && selected is null)
        {
            return _uiPedalSource;
        }

        CloseUiPedalSource();

        try
        {
            _uiPedalSource = DirectInputPedalSource.OpenAuto(selected);
        }
        catch
        {
            _uiPedalSource = null;
        }

        return _uiPedalSource;
    }

    private void CloseUiPedalSource()
    {
        _uiPedalSource?.Dispose();
        _uiPedalSource = null;
    }

    // ------------------------------------------------------------------
    // Live updates
    // ------------------------------------------------------------------

    private void OnUiTimerTick(object? sender, EventArgs e)
    {
        if (_loop is not { } loop)
        {
            return;
        }

        MergeLoopStats stats = loop.Stats;
        _rateLabel.Text = $"Running — {stats.RateHz:F0} Hz";
        _errorLabel.Text = stats.LastError is { } error ? $"Device error: {error}" : _startupInfo;

        _editors[PedalRole.Throttle].SetLive(stats.Pedals.Throttle);
        _editors[PedalRole.Brake].SetLive(stats.Pedals.Brake);
        _editors[PedalRole.Clutch].SetLive(stats.Pedals.Clutch);
    }

    private void OnSettingsChanged()
    {
        if (_applyingProfile || _loop is null)
        {
            return;
        }

        _loop.UpdateProfile(CollectProfile());
    }

    // ------------------------------------------------------------------
    // Tray / lifecycle
    // ------------------------------------------------------------------

    private void ShowFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _exiting = true;
        Close();
    }

    private async void OnFormLoaded(object? sender, EventArgs e)
    {
        await ProfileStore.EnsureBuiltInProfilesAsync();

        LoadPedalDevices();
        LoadXboxPadOptions();
        RefreshProfileList();

        string defaultPath = ProfileStore.GetProfilePath("Default");
        if (File.Exists(defaultPath))
        {
            Profile? profile = await ProfileStore.LoadAsync(defaultPath);
            if (profile is not null)
            {
                ApplyProfile(profile);
            }
        }
        else
        {
            ApplyProfile(_profile);
        }
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_exiting)
        {
            e.Cancel = true;
            Hide();

            if (!_trayHintShown)
            {
                _trayHintShown = true;
                _notifyIcon.BalloonTipTitle = "SimRacing Controller";
                _notifyIcon.BalloonTipText = "Still running in the tray. Right-click the icon to exit.";
                _notifyIcon.ShowBalloonTip(3000);
            }
        }
    }

    private void Cleanup()
    {
        _uiTimer.Dispose();
        StopLoop();
        CloseUiPedalSource();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }

    // ------------------------------------------------------------------
    // Per-pedal editor row
    // ------------------------------------------------------------------

    private sealed class PedalEditor
    {
        private readonly Label _axisInfo;
        private readonly CheckBox _invert;
        private readonly Button _calibrate;
        private readonly TrackBar _deadzone;
        private readonly TrackBar _curve;
        private readonly TrackBar _smoothing;
        private readonly Label _deadzoneValue;
        private readonly Label _curveValue;
        private readonly Label _smoothingValue;
        private readonly ProgressBar _live;
        private readonly Action _settingsChanged;

        public GroupBox Group { get; }

        public PedalEditor(PedalRole role, Action settingsChanged, Action calibrate)
        {
            _settingsChanged = settingsChanged;

            Group = new GroupBox
            {
                Text = $"2. {role} pedal",
                Dock = DockStyle.Fill,
                AutoSize = true,
            };

            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                Padding = new Padding(10, 6, 10, 6),
                WrapContents = true,
            };

            _axisInfo = new Label
            {
                Text = "Not calibrated",
                AutoSize = true,
                MinimumSize = new Size(170, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.Gray,
                Anchor = AnchorStyles.Left,
            };

            _invert = new CheckBox { Text = "Invert", AutoSize = true, Anchor = AnchorStyles.Left };
            _invert.CheckedChanged += (_, _) => _settingsChanged();

            _calibrate = new Button { Text = "Calibrate…", AutoSize = true, Anchor = AnchorStyles.Left };
            _calibrate.Click += (_, _) => calibrate();

            _deadzone = CreateTrackBar(0, 50);
            _deadzoneValue = CreateValueLabel("DZ 0.00");
            _deadzone.ValueChanged += (_, _) =>
            {
                _deadzoneValue.Text = $"DZ {_deadzone.Value / 100.0:0.00}";
                _settingsChanged();
            };

            _curve = CreateTrackBar(1, 50);
            _curveValue = CreateValueLabel("Curve 1.0");
            _curve.ValueChanged += (_, _) =>
            {
                _curveValue.Text = $"Curve {_curve.Value / 10.0:0.0}";
                _settingsChanged();
            };

            _smoothing = CreateTrackBar(0, 200);
            _smoothingValue = CreateValueLabel("Smooth 0ms");
            _smoothing.ValueChanged += (_, _) =>
            {
                _smoothingValue.Text = $"Smooth {_smoothing.Value}ms";
                _settingsChanged();
            };

            _live = new ProgressBar
            {
                Minimum = 0,
                Maximum = 100,
                Size = new Size(140, 22),
                Anchor = AnchorStyles.Left,
            };

            layout.Controls.Add(_axisInfo);
            layout.Controls.Add(_invert);
            layout.Controls.Add(_calibrate);
            layout.Controls.Add(_deadzoneValue);
            layout.Controls.Add(_deadzone);
            layout.Controls.Add(_curveValue);
            layout.Controls.Add(_curve);
            layout.Controls.Add(_smoothingValue);
            layout.Controls.Add(_smoothing);
            layout.Controls.Add(_live);

            Group.Controls.Add(layout);
        }

        public void LoadFrom(PedalAxisConfig config)
        {
            _axisInfo.Text = config.AxisIndex is { } axis
                ? $"Axis {AxisNames[axis]}  ({config.RawMin} – {config.RawMax})"
                : "Not calibrated";
            _axisInfo.ForeColor = config.AxisIndex is null ? Color.Gray : SystemColors.ControlText;

            _invert.Checked = config.Invert;
            _deadzone.Value = (int)Math.Clamp(config.Deadzone * 100, 0, 50);
            _curve.Value = (int)Math.Clamp(config.CurveExponent * 10, 1, 50);
            _smoothing.Value = (int)Math.Clamp(config.SmoothingMs, 0, 200);

            _deadzoneValue.Text = $"DZ {_deadzone.Value / 100.0:0.00}";
            _curveValue.Text = $"Curve {_curve.Value / 10.0:0.0}";
            _smoothingValue.Text = $"Smooth {_smoothing.Value}ms";
        }

        public void ApplyTo(PedalAxisConfig config)
        {
            config.Invert = _invert.Checked;
            config.Deadzone = _deadzone.Value / 100.0;
            config.CurveExponent = _curve.Value / 10.0;
            config.SmoothingMs = _smoothing.Value;
        }

        public void SetLive(double value)
        {
            _live.Value = (int)Math.Clamp(value * 100, 0, 100);
        }

        public void SetRunning(bool running)
        {
            _invert.Enabled = !running;
            _calibrate.Enabled = !running;
            _deadzone.Enabled = !running;
            _curve.Enabled = !running;
            _smoothing.Enabled = !running;
        }

        private static TrackBar CreateTrackBar(int min, int max) => new()
        {
            Minimum = min,
            Maximum = max,
            TickFrequency = Math.Max(1, (max - min) / 10),
            Size = new Size(130, 45),
            Anchor = AnchorStyles.Left,
        };

        private static Label CreateValueLabel(string text) => new()
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(86, 0),
            TextAlign = ContentAlignment.MiddleLeft,
            Anchor = AnchorStyles.Left,
        };
    }
}
