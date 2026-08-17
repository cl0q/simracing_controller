using SimRacingController.Core.Abstractions;
using SimRacingController.Core.Model;

namespace SimRacingController.App;

public sealed record CalibrationResult(int AxisIndex, int RawMin, int RawMax);

/// <summary>
/// Calibration wizard for one pedal: shows all raw axes live, then captures
/// min/max while the user presses the pedal through its full travel.
/// </summary>
public sealed class CalibrationWizard : Form
{
    private const int CaptureRangeMinimum = 2000;
    private const int DisplayMin = 0;
    private const int DisplayMax = 65535;

    private static readonly string[] AxisNames = { "X", "Y", "Z", "Rx", "Ry", "Rz", "S0", "S1" };

    private readonly IPedalAxisSource _source;
    private readonly PedalRole _role;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly ProgressBar[] _axisBars = new ProgressBar[8];
    private readonly Label[] _axisLabels = new Label[8];
    private readonly Label _hint;
    private readonly Button _captureButton;
    private readonly Button _acceptButton;

    private readonly int[] _min = Enumerable.Repeat(int.MaxValue, 8).ToArray();
    private readonly int[] _max = Enumerable.Repeat(int.MinValue, 8).ToArray();
    private bool _capturing;

    public CalibrationResult? Result { get; private set; }

    public CalibrationWizard(IPedalAxisSource source, PedalRole role)
    {
        _source = source;
        _role = role;

        Text = $"Calibrate {role} pedal";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 460);

        _hint = new Label
        {
            Text = $"Press the {_role.ToString().ToLowerInvariant()} pedal slowly all the way down and release it.\nRepeat a few times so the full travel is captured, then press Stop.",
            Dock = DockStyle.Top,
            Height = 52,
            Padding = new Padding(0, 4, 0, 8),
        };

        var axesPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 8,
            Padding = new Padding(8),
        };
        axesPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44));
        axesPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        axesPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));

        for (int i = 0; i < 8; i++)
        {
            var name = new Label
            {
                Text = AxisNames[i],
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font(Font, FontStyle.Bold),
            };
            _axisBars[i] = new ProgressBar
            {
                Dock = DockStyle.Fill,
                Minimum = DisplayMin,
                Maximum = DisplayMax,
            };
            _axisLabels[i] = new Label
            {
                Text = "-",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
            };

            axesPanel.Controls.Add(name, 0, i);
            axesPanel.Controls.Add(_axisBars[i], 1, i);
            axesPanel.Controls.Add(_axisLabels[i], 2, i);
        }

        _captureButton = new Button
        {
            Text = "Start capture",
            AutoSize = true,
        };
        _captureButton.Click += OnCaptureClicked;

        _acceptButton = new Button
        {
            Text = "Accept",
            AutoSize = true,
            Enabled = false,
        };
        _acceptButton.Click += OnAcceptClicked;

        var cancelButton = new Button
        {
            Text = "Cancel",
            AutoSize = true,
            DialogResult = DialogResult.Cancel,
        };

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Padding = new Padding(8),
        };
        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(_acceptButton);
        buttons.Controls.Add(_captureButton);

        Controls.Add(axesPanel);
        Controls.Add(_hint);
        Controls.Add(buttons);
        CancelButton = cancelButton;

        _timer = new System.Windows.Forms.Timer { Interval = 40 };
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (!_source.TryReadAxes(out int[] axes))
        {
            _hint.Text = "Cannot read the pedal device right now…";
            return;
        }

        int count = Math.Min(axes.Length, 8);
        for (int i = 0; i < count; i++)
        {
            int value = axes[i];
            _axisBars[i].Value = Math.Clamp(value, DisplayMin, DisplayMax);
            _axisLabels[i].Text = value.ToString();

            if (_capturing)
            {
                _min[i] = Math.Min(_min[i], value);
                _max[i] = Math.Max(_max[i], value);
            }
        }
    }

    private void OnCaptureClicked(object? sender, EventArgs e)
    {
        _capturing = !_capturing;

        if (_capturing)
        {
            for (int i = 0; i < 8; i++)
            {
                _min[i] = int.MaxValue;
                _max[i] = int.MinValue;
            }

            _captureButton.Text = "Stop capture";
            _acceptButton.Enabled = false;
            _hint.Text = $"Capturing… press the {_role.ToString().ToLowerInvariant()} pedal through its full travel a few times.";
        }
        else
        {
            _captureButton.Text = "Start capture";
            int bestAxis = -1;
            int bestRange = -1;
            for (int i = 0; i < 8; i++)
            {
                if (_max[i] == int.MinValue)
                {
                    continue;
                }

                int range = _max[i] - _min[i];
                if (range > bestRange)
                {
                    bestRange = range;
                    bestAxis = i;
                }
            }

            if (bestAxis >= 0 && bestRange >= CaptureRangeMinimum)
            {
                Result = new CalibrationResult(bestAxis, _min[bestAxis], _max[bestAxis]);
                _acceptButton.Enabled = true;
                _hint.Text = $"Detected the {_role.ToString().ToLowerInvariant()} pedal on axis {AxisNames[bestAxis]} ({_min[bestAxis]} – {_max[bestAxis]}). Press Accept to use it.";
            }
            else
            {
                Result = null;
                _hint.Text = "No axis moved far enough. Make sure only this pedal moves and try again.";
            }
        }
    }

    private void OnAcceptClicked(object? sender, EventArgs e)
    {
        if (Result is null)
        {
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }
}
