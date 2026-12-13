using System.Diagnostics;
using Authoring.Bluray;
using Authoring.Dvd;
using Authoring.Media;

namespace Authoring.App;

/// <summary>Builds the disc folder (VIDEO_TS or BDMV) and its ISO image.</summary>
public partial class BuildForm : Form
{
    private readonly ProjectDocument? document;
    private CancellationTokenSource? cancel;

    public BuildForm() => InitializeComponent();

    public BuildForm(ProjectDocument document) : this()
    {
        this.document = document;
        folderBox.Text = document.FilePath is { } file
            ? Path.Combine(Path.GetDirectoryName(file)!, Path.GetFileNameWithoutExtension(file) + " disc")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), document.Project.Name + " disc");
    }

    private void browseButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog { SelectedPath = folderBox.Text };
        if (dialog.ShowDialog(this) == DialogResult.OK) folderBox.Text = dialog.SelectedPath;
    }

    private async void buildButton_Click(object? sender, EventArgs e)
    {
        if (document is null || cancel is not null || folderBox.Text.Trim().Length == 0) return;
        // Work on a copy, so the build is not affected by later edits.
        var project = ProjectFile.FromJson(ProjectFile.ToJson(document.Project));
        var folder = folderBox.Text.Trim();
        cancel = new CancellationTokenSource();
        buildButton.Enabled = browseButton.Enabled = folderBox.Enabled = openButton.Enabled = false;
        cancelButton.Text = "Cancel";
        logBox.Clear();
        var last = "";
        var progress = new Progress<EncodeProgress>(p =>
        {
            if (p.Job != last) Log($"Encoding {p.Number} of {p.Count}: {last = p.Job}");
            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.Value = (int)Math.Clamp(p.Fraction * 100, 0, 100);
            if (p.Number == p.Count && p.Fraction >= 0.999) progressBar.Style = ProgressBarStyle.Marquee;
        });
        progressBar.Style = ProgressBarStyle.Marquee;
        try
        {
            var token = cancel.Token;
            if (project.Settings.IsBluray)
            {
                var bluray = await Task.Run(() => BlurayBuilder.BuildAsync(document.Ffmpeg, project, folder, progress, token), token);
                Log($"Done. Disc folder: {bluray.Folder}");
                Log($"Disc image: {bluray.Iso} ({bluray.IsoBytes / 1e6:0.0} MB)");
            }
            else
            {
                var disc = await Task.Run(() => DiscBuilder.BuildAsync(document.Ffmpeg, project, folder, progress, token), token);
                Log($"Done. Disc folder: {disc.VideoTs}");
                Log($"Disc image: {disc.Iso} ({disc.IsoBytes / 1e6:0.0} MB)");
            }
            openButton.Enabled = true;
            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.Value = 100;
        }
        catch (OperationCanceledException)
        {
            Log("Cancelled.");
        }
        catch (Exception error)
        {
            Log(error.Message);
        }
        finally
        {
            if (progressBar.Style == ProgressBarStyle.Marquee) progressBar.Style = ProgressBarStyle.Continuous;
            cancel.Dispose();
            cancel = null;
            buildButton.Enabled = browseButton.Enabled = folderBox.Enabled = true;
            cancelButton.Text = "Close";
        }
    }

    private void Log(string line) => logBox.AppendText(line.ReplaceLineEndings() + Environment.NewLine);

    private void openButton_Click(object? sender, EventArgs e) =>
        Process.Start(new ProcessStartInfo(folderBox.Text) { UseShellExecute = true });

    private void cancelButton_Click(object? sender, EventArgs e)
    {
        if (cancel is not null) cancel.Cancel();
        else Close();
    }

    private void BuildForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (cancel is null) return;
        cancel.Cancel();
        e.Cancel = true;
    }
}
