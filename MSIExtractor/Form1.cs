using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MSIExtractor;

public partial class Form1 : Form
{
    private readonly Panel _dropPanel;
    private readonly Label _dropLabel;
    private readonly ProgressBar _progressBar;
    private readonly TextBox _logTextBox;

    public Form1()
    {
        InitializeComponent();

        Text = "MSI Extractor";
        Width = 900;
        Height = 600;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = System.Drawing.Color.FromArgb(244, 246, 249);
        Font = new System.Drawing.Font("Segoe UI", 10F);
        AllowDrop = true;

        _dropPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = System.Drawing.Color.White,
            Padding = new Padding(24),
            Margin = new Padding(24)
        };

        _dropLabel = new Label
        {
            Text = "Drag and Drop MSIs",
            Dock = DockStyle.Fill,
            TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
            Font = new System.Drawing.Font("Segoe UI Semibold", 22F, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.FromArgb(28, 42, 64)
        };

        _logTextBox = new TextBox
        {
            Dock = DockStyle.Bottom,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Height = 220,
            BackColor = System.Drawing.Color.FromArgb(248, 250, 252),
            BorderStyle = BorderStyle.FixedSingle,
            Font = new System.Drawing.Font("Cascadia Code", 9.5F),
            ReadOnly = true
        };

        _progressBar = new ProgressBar
        {
            Dock = DockStyle.Bottom,
            Height = 24,
            Style = ProgressBarStyle.Marquee,
            MarqueeAnimationSpeed = 30,
            ForeColor = System.Drawing.Color.FromArgb(38, 122, 255),
            Visible = false
        };

        _dropPanel.Controls.Add(_dropLabel);

        Controls.Add(_dropPanel);
        Controls.Add(_progressBar);
        Controls.Add(_logTextBox);

        DragEnter += Form1_DragEnter;
        DragDrop += Form1_DragDropAsync;
    }

    private void Form1_DragEnter(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop)!;
            bool isSingleMsi =
                files.Length == 1 &&
                string.Equals(Path.GetExtension(files[0]), ".msi", StringComparison.OrdinalIgnoreCase);

            e.Effect = isSingleMsi ? DragDropEffects.Copy : DragDropEffects.None;
            return;
        }

        e.Effect = DragDropEffects.None;
    }

    private async void Form1_DragDropAsync(object? sender, DragEventArgs e)
    {
        try
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is not string[] files || files.Length != 1)
            {
                AppendLog("Please drop exactly one file.");
                return;
            }

            string droppedFile = files[0];
            if (!File.Exists(droppedFile))
            {
                AppendLog($"Dropped item is not a valid file: {droppedFile}");
                return;
            }

            if (!string.Equals(Path.GetExtension(droppedFile), ".msi", StringComparison.OrdinalIgnoreCase))
            {
                AppendLog("Dropped file is not an MSI. No folder was created.");
                return;
            }

            var userInput = ShowExtractionOptionsDialog(droppedFile);
            if (userInput is null)
            {
                AppendLog("Operation canceled by user.");
                return;
            }

            string baseFolderName = BuildBaseFolderNameWithDate(userInput.Value.BaseName);
            string parentDirectory = userInput.Value.TargetDirectory;
            string uniqueFolderPath = GenerateUniqueFolderPath(parentDirectory, baseFolderName);

            Directory.CreateDirectory(uniqueFolderPath);
            AppendLog($"Created folder: {uniqueFolderPath}");

            await RunMsiExtractionAsync(droppedFile, uniqueFolderPath);
        }
        catch (Exception ex)
        {
            AppendLog($"Unexpected error: {ex}");
        }
    }

    private (string BaseName, string TargetDirectory)? ShowExtractionOptionsDialog(string droppedFile)
    {
        string defaultDirectory = Path.GetDirectoryName(droppedFile) ?? Environment.CurrentDirectory;

        using var dialog = new Form
        {
            Width = 620,
            Height = 260,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            Text = "Extraction Options",
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            BackColor = System.Drawing.Color.White
        };

        var introLabel = new Label
        {
            Left = 12,
            Top = 14,
            Width = 584,
            Text = "Choose a base name and target location. Default location is the MSI folder.",
            ForeColor = System.Drawing.Color.FromArgb(74, 86, 105)
        };

        var baseNameLabel = new Label
        {
            Left = 12,
            Top = 48,
            Width = 120,
            Text = "Base name:"
        };

        var baseNameTextBox = new TextBox
        {
            Left = 12,
            Top = 70,
            Width = 584
        };

        var targetLabel = new Label
        {
            Left = 12,
            Top = 104,
            Width = 120,
            Text = "Destination:"
        };

        var targetTextBox = new TextBox
        {
            Left = 12,
            Top = 126,
            Width = 490,
            Text = defaultDirectory
        };

        var browseButton = new Button
        {
            Text = "Browse...",
            Left = 510,
            Width = 86,
            Top = 124
        };

        browseButton.Click += (_, _) =>
        {
            using var folderDialog = new FolderBrowserDialog
            {
                Description = "Select destination folder for extraction output",
                InitialDirectory = Directory.Exists(targetTextBox.Text) ? targetTextBox.Text : defaultDirectory,
                UseDescriptionForTitle = true
            };

            if (folderDialog.ShowDialog(dialog) == DialogResult.OK)
            {
                targetTextBox.Text = folderDialog.SelectedPath;
            }
        };

        var okButton = new Button
        {
            Text = "OK",
            Left = 440,
            Width = 75,
            Top = 164,
            DialogResult = DialogResult.OK
        };

        var cancelButton = new Button
        {
            Text = "Cancel",
            Left = 521,
            Width = 75,
            Top = 164,
            DialogResult = DialogResult.Cancel
        };

        dialog.FormClosing += (_, e) =>
        {
            if (dialog.DialogResult != DialogResult.OK)
            {
                return;
            }

            string enteredBaseName = baseNameTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(enteredBaseName))
            {
                MessageBox.Show(dialog, "Please enter a base name.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                e.Cancel = true;
                return;
            }

            if (enteredBaseName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                MessageBox.Show(dialog, "Base name contains invalid file name characters.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                e.Cancel = true;
                return;
            }

            string selectedDirectory = targetTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(selectedDirectory))
            {
                MessageBox.Show(dialog, "Please enter a destination folder.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                e.Cancel = true;
                return;
            }
        };

        dialog.Controls.Add(introLabel);
        dialog.Controls.Add(baseNameLabel);
        dialog.Controls.Add(baseNameTextBox);
        dialog.Controls.Add(targetLabel);
        dialog.Controls.Add(targetTextBox);
        dialog.Controls.Add(browseButton);
        dialog.Controls.Add(okButton);
        dialog.Controls.Add(cancelButton);

        dialog.AcceptButton = okButton;
        dialog.CancelButton = cancelButton;

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return null;
        }

        string finalBaseName = baseNameTextBox.Text.Trim();
        string finalDirectory = targetTextBox.Text.Trim();
        return (finalBaseName, finalDirectory);
    }

    private string BuildBaseFolderNameWithDate(string baseName)
    {
        string datePart = DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        return $"{baseName}_{datePart}";
    }

    private string GenerateUniqueFolderPath(string parentDirectory, string baseFolderName)
    {
        if (!Directory.Exists(parentDirectory))
        {
            throw new DirectoryNotFoundException($"Destination directory does not exist: {parentDirectory}");
        }

        string candidate = Path.Combine(parentDirectory, baseFolderName);
        if (!Directory.Exists(candidate))
        {
            return candidate;
        }

        int counter = 1;
        while (true)
        {
            string numberedName = $"{baseFolderName} ({counter})";
            string numberedPath = Path.Combine(parentDirectory, numberedName);
            if (!Directory.Exists(numberedPath))
            {
                return numberedPath;
            }

            counter++;
        }
    }

    private async Task RunMsiExtractionAsync(string filePath, string finalFolder)
    {
        _progressBar.Visible = true;
        _dropPanel.Enabled = false;

        try
        {
            AppendLog($"Starting MSI extraction: {filePath}");
            AppendLog($"Target folder: {finalFolder}");

            string arguments = $"/a \"{filePath}\" /qb TARGETDIR=\"{finalFolder}\"";

            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "msiexec",
                    Arguments = arguments,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                },
                EnableRaisingEvents = true
            };

            process.OutputDataReceived += (_, eventArgs) =>
            {
                if (!string.IsNullOrWhiteSpace(eventArgs.Data))
                {
                    AppendLog(eventArgs.Data);
                }
            };

            process.ErrorDataReceived += (_, eventArgs) =>
            {
                if (!string.IsNullOrWhiteSpace(eventArgs.Data))
                {
                    AppendLog("ERR: " + eventArgs.Data);
                }
            };

            if (!process.Start())
            {
                AppendLog("Failed to start msiexec process.");
                return;
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();

            AppendLog($"msiexec exited with code {process.ExitCode}.");
            if (process.ExitCode == 0)
            {
                AppendLog("MSI extraction completed successfully.");
            }
            else
            {
                AppendLog("MSI extraction completed with errors.");
            }
        }
        catch (Exception ex)
        {
            AppendLog($"Extraction error: {ex}");
        }
        finally
        {
            _progressBar.Visible = false;
            _dropPanel.Enabled = true;
        }
    }

    private void AppendLog(string message)
    {
        if (_logTextBox.InvokeRequired)
        {
            _logTextBox.BeginInvoke(new Action(() => AppendLog(message)));
            return;
        }

        _logTextBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }
}
