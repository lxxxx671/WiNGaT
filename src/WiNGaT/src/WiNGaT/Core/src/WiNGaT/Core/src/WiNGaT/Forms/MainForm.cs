using WiNGaT.Core;

namespace WiNGaT.Forms;

public sealed class MainForm : Form
{
    private readonly ArchiveEngine _engine = new();
    private CancellationTokenSource? _cts;

    private readonly TextBox _archivePathBox = new() { Dock = DockStyle.Fill };
    private readonly ComboBox _levelBox = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _passwordBox = new() { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
    private readonly ProgressBar _progress = new() { Dock = DockStyle.Fill };
    private readonly Label _status = new() { Dock = DockStyle.Fill, Text = "Готово" };
    private readonly Button _packBtn = new() { Text = "Упаковать", Dock = DockStyle.Fill };
    private readonly Button _extractBtn = new() { Text = "Распаковать", Dock = DockStyle.Fill };
    private readonly Button _genBtn = new() { Text = "Сгенерировать пароль", Dock = DockStyle.Fill };
    private readonly Button _cancelBtn = new() { Text = "Отмена", Dock = DockStyle.Fill, Enabled = false };
    private readonly CheckBox _darkBox = new() { Text = "Тёмная тема", Dock = DockStyle.Fill };

    public MainForm()
    {
        Text = "WiNGaT — архиватор";
        Width = 720;
        Height = 420;
        StartPosition = FormStartPosition.CenterScreen;

        _levelBox.Items.AddRange(new object[] { "None", "Fast", "Optimal", "Maximum" });
        _levelBox.SelectedIndex = 2;

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 8,
            Padding = new Padding(12)
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));

        grid.Controls.Add(new Label { Text = "Архив:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        grid.Controls.Add(_archivePathBox, 1, 0);
        grid.Controls.Add(new Button { Text = "Обзор...", Dock = DockStyle.Fill }, 2, 0);

        grid.Controls.Add(new Label { Text = "Сжатие:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        grid.Controls.Add(_levelBox, 1, 1);

        grid.Controls.Add(new Label { Text = "Пароль:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        grid.Controls.Add(_passwordBox, 1, 2);
        grid.Controls.Add(_genBtn, 2, 2);

        grid.Controls.Add(_packBtn, 0, 3);
        grid.Controls.Add(_extractBtn, 1, 3);
        grid.Controls.Add(_cancelBtn, 2, 3);

        grid.Controls.Add(_progress, 0, 4);
        grid.SetColumnSpan(_progress, 3);

        grid.Controls.Add(_status, 0, 5);
        grid.SetColumnSpan(_status, 3);

        grid.Controls.Add(_darkBox, 0, 6);
        grid.SetColumnSpan(_darkBox, 3);

        Controls.Add(grid);

        ((Button)grid.GetControlFromPosition(2, 0)!).Click += (_, _) => BrowseArchive();
        _packBtn.Click += async (_, _) => await RunAsync(PackAsync);
        _extractBtn.Click += async (_, _) => await RunAsync(ExtractAsync);
        _genBtn.Click += (_, _) => _passwordBox.Text = SecurityTools.GeneratePassword(16);
        _cancelBtn.Click += (_, _) => _cts?.Cancel();
        _darkBox.CheckedChanged += (_, _) => ApplyTheme();
    }

    private void BrowseArchive()
    {
        using var dlg = new SaveFileDialog
        {
            Filter = "ZIP-архив (*.zip)|*.zip",
            FileName = "archive.zip"
        };
        if (dlg.ShowDialog(this) == DialogResult.OK)
            _archivePathBox.Text = dlg.FileName;
    }

    private async Task RunAsync(Func<Task> action)
    {
        _cts = new CancellationTokenSource();
        SetBusy(true);
        try
        {
            await action();
            _status.Text = "Готово";
        }
        catch (OperationCanceledException)
        {
            _status.Text = "Отменено";
        }
        catch (Exception ex)
        {
            _status.Text = "Ошибка";
            MessageBox.Show(this, ex.Message, "WiNGaT", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
            _cts?.Dispose();
            _cts = null;
        }
    }

    private async Task PackAsync()
    {
        if (string.IsNullOrWhiteSpace(_archivePathBox.Text))
            throw new InvalidOperationException("Укажите путь к архиву.");

        using var dlg = new OpenFileDialog { Multiselect = true, Title = "Выберите файлы для упаковки" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var level = ArchiveEngine.ParseLevel(_levelBox.SelectedItem?.ToString());
        var progress = new Progress<double>(p => _progress.Value = (int)p);

        await _engine.CreateArchiveAsync(
            _archivePathBox.Text,
            dlg.FileNames,
            level,
            string.IsNullOrEmpty(_passwordBox.Text) ? null : _passwordBox.Text,
            progress,
            _cts!.Token);
    }

    private async Task ExtractAsync()
    {
        using var dlg = new OpenFileDialog { Filter = "ZIP-архив (*.zip)|*.zip", Title = "Выберите архив" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        using var folder = new FolderBrowserDialog { Description = "Куда распаковать?" };
        if (folder.ShowDialog(this) != DialogResult.OK) return;

        var progress = new Progress<double>(p => _progress.Value = (int)p);
        await _engine.ExtractArchiveAsync(
            dlg.FileName,
            folder.SelectedPath,
            string.IsNullOrEmpty(_passwordBox.Text) ? null : _passwordBox.Text,
            progress,
            _cts!.Token);
    }

    private void SetBusy(bool busy)
    {
        _packBtn.Enabled = !busy;
        _extractBtn.Enabled = !busy;
        _genBtn.Enabled = !busy;
        _cancelBtn.Enabled = busy;
        _progress.Value = 0;
    }

    private void ApplyTheme()
    {
        var dark = _darkBox.Checked;
        BackColor = dark ? Color.FromArgb(32, 32, 32) : SystemColors.Control;
        ForeColor = dark ? Color.White : SystemColors.ControlText;
        foreach (Control c in Controls)
            ApplyThemeRecursive(c, dark);
    }

    private static void ApplyThemeRecursive(Control control, bool dark)
    {
        control.BackColor = dark ? Color.FromArgb(32, 32, 32) : SystemColors.Control;
        control.ForeColor = dark ? Color.White : SystemColors.ControlText;
        foreach (Control child in control.Controls)
            ApplyThemeRecursive(child, dark);
    }
}
