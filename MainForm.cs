using System.Drawing;
using System.Windows.Forms;

namespace Ma2VersionManager;

internal sealed class MainForm : Form
{
    private const string EmptyDropText = "Перетащите сюда шоу-файл\n(.show.gz или .show)\nили нажмите, чтобы выбрать";

    private readonly Label _dropLabel;
    private readonly Label _currentVersionLabel;
    private readonly TextBox _newVersionTextBox;
    private readonly Button _saveButton;

    private string? _sourcePath;
    private ShowFileInfo? _showFile;

    public MainForm()
    {
        Text = "МА2 Version Manager";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = true;
        ClientSize = new Size(480, 300);
        Font = new Font("Segoe UI", 10F);
        AllowDrop = true;

        _dropLabel = new Label
        {
            Text = EmptyDropText,
            TextAlign = ContentAlignment.MiddleCenter,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(245, 248, 252),
            Location = new Point(20, 20),
            Size = new Size(440, 100),
            AllowDrop = true,
            Cursor = Cursors.Hand,
        };
        _dropLabel.DragEnter += DragEnterHandler;
        _dropLabel.DragDrop += DragDropHandler;
        _dropLabel.Click += (_, _) => ChooseSourceFile();

        _currentVersionLabel = new Label
        {
            Text = "Текущая версия: —",
            AutoSize = true,
            Location = new Point(20, 140),
        };

        var newVersionTitle = new Label
        {
            Text = "Новая версия:",
            AutoSize = true,
            Location = new Point(20, 180),
        };

        _newVersionTextBox = new TextBox
        {
            Location = new Point(155, 176),
            Size = new Size(180, 30),
            PlaceholderText = "например, 3.9.61.5",
            MaxLength = 20,
        };

        _saveButton = new Button
        {
            Text = "Сохранить...",
            Location = new Point(20, 235),
            Size = new Size(160, 38),
            Enabled = false,
        };
        _saveButton.Click += (_, _) => SaveWithDialog();

        Controls.AddRange(new Control[]
        {
            _dropLabel,
            _currentVersionLabel,
            newVersionTitle,
            _newVersionTextBox,
            _saveButton,
        });

        AcceptButton = _saveButton;

        DragEnter += DragEnterHandler;
        DragDrop += DragDropHandler;
    }

    private void DragEnterHandler(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
        {
            e.Effect = DragDropEffects.Copy;
        }
        else
        {
            e.Effect = DragDropEffects.None;
        }
    }

    private void DragDropHandler(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0)
        {
            return;
        }

        LoadShowFile(files[0]);
    }

    private void ChooseSourceFile()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Выберите шоу-файл grandMA2",
            Filter = "grandMA2 show (*.show.gz;*.show)|*.show.gz;*.show|All files (*.*)|*.*",
            CheckFileExists = true,
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadShowFile(dialog.FileName);
        }
    }

    private void LoadShowFile(string path)
    {
        try
        {
            ShowFileInfo info = ShowFileConverter.Load(path);
            _sourcePath = path;
            _showFile = info;

            _dropLabel.Text = Path.GetFileName(path) +
                              "\n\nПеретащите другой файл или нажмите для выбора";
            _currentVersionLabel.Text = "Текущая версия: " + info.OldVersion;
            _saveButton.Enabled = true;
        }
        catch (Exception ex)
        {
            ResetState();
            MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ResetState()
    {
        _sourcePath = null;
        _showFile = null;
        _dropLabel.Text = EmptyDropText;
        _currentVersionLabel.Text = "Текущая версия: —";
        _saveButton.Enabled = false;
    }

    private void SaveWithDialog()
    {
        if (_sourcePath == null || _showFile == null)
        {
            return;
        }

        if (!ShowFileConverter.TryParseVersion(_newVersionTextBox.Text, out byte[] newVersionBytes, out string normalizedVersion))
        {
            MessageBox.Show(
                this,
                "Версия должна состоять из 4 чисел от 0 до 255, разделённых точками.\nПример: 3.9.61.5",
                "Неверная версия",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            _newVersionTextBox.Focus();
            _newVersionTextBox.SelectAll();
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Сохранить шоу-файл",
            InitialDirectory = Path.GetDirectoryName(_sourcePath) ?? string.Empty,
            FileName = ShowFileConverter.BuildDefaultFileName(_sourcePath, normalizedVersion),
            Filter = "grandMA2 show (*.show.gz;*.show)|*.show.gz;*.show|All files (*.*)|*.*",
            OverwritePrompt = true,
            AddExtension = false,
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        string outputPath = ShowFileConverter.EnsureShowExtension(dialog.FileName, _sourcePath);

        try
        {
            byte[] outputBytes = ShowFileConverter.Convert(_showFile, newVersionBytes, out int replacedCount);
            ShowFileConverter.Save(outputPath, outputBytes);

            MessageBox.Show(
                this,
                $"Версия изменена: {_showFile.OldVersion} -> {normalizedVersion}.\n" +
                $"Заменено вхождений версии: {replacedCount}.\n\n" +
                $"Файл сохранён:\n{outputPath}",
                "Готово",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка сохранения", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
