using System.ComponentModel;
using Authoring.Media;

namespace SceneSplitter;

public partial class MainForm : Form
{
    private readonly SceneSplitting scenes = new(new Ffmpeg());
    private CancellationTokenSource? running;

    public MainForm()
    {
        InitializeComponent();
        soundKindBox.SelectedIndex = 0;
    }

    // The list is in the same order as the SoundFiles values.
    private SoundFiles SoundKind => (SoundFiles)Math.Max(0, soundKindBox.SelectedIndex);

    private bool MayReplaceSound(string video, string folder) =>
        !Directory.Exists(folder)
        || !Directory.EnumerateFiles(folder, Path.GetFileNameWithoutExtension(video) + " sound*.wav").Any()
        || MessageBox.Show(this, "That folder already has WAV files for this video. Replace them?",
            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    private async Task SaveSoundAsync(string video, string folder, SoundFiles kind, double? seconds,
        IProgress<SceneProgress> progress, CancellationToken cancel)
    {
        var files = await scenes.SaveSoundAsync(video, folder, kind, seconds, progress, cancel);
        if (files.Count == 0) Log("That video has no sound to save.");
        foreach (var file in files) Log($"Saved {Path.GetFileName(file)}");
    }

    private async void soundButton_Click(object? sender, EventArgs e)
    {
        var video = videoBox.Text.Trim();
        var folder = splitFolderBox.Text.Trim();
        if (!File.Exists(video) || folder.Length == 0)
        {
            Log("Choose a video and a folder for its sound.");
            return;
        }
        if (!MayReplaceSound(video, folder)) return;
        var kind = SoundKind;
        await RunAsync((progress, cancel) => SaveSoundAsync(video, folder, kind, null, progress, cancel));
    }

    private void videoButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Filter = "Video files|*.mp4;*.mkv;*.mpg;*.mpeg;*.avi" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        videoBox.Text = dialog.FileName;
        splitFolderBox.Text = Path.Combine(Path.GetDirectoryName(dialog.FileName)!,
            Path.GetFileNameWithoutExtension(dialog.FileName) + " scenes");
    }

    private void splitFolderButton_Click(object? sender, EventArgs e) => ChooseFolder(splitFolderBox);

    private void joinFolderButton_Click(object? sender, EventArgs e)
    {
        if (ChooseFolder(joinFolderBox)) SuggestOutput();
    }

    private bool ChooseFolder(TextBox box)
    {
        using var dialog = new FolderBrowserDialog { InitialDirectory = box.Text, UseDescriptionForTitle = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return false;
        box.Text = dialog.SelectedPath;
        return true;
    }

    // The new video goes beside the original, with the same type.
    private void SuggestOutput()
    {
        try
        {
            var list = SceneList.Load(joinFolderBox.Text);
            outputBox.Text = Path.Combine(Path.GetDirectoryName(list.Source)!,
                Path.GetFileNameWithoutExtension(list.Source) + " cleaned" + list.Extension);
        }
        catch (Exception e) when (Expected(e))
        {
            Log(e.Message);
        }
    }

    private void outputButton_Click(object? sender, EventArgs e)
    {
        var extension = Path.GetExtension(outputBox.Text);
        using var dialog = new SaveFileDialog
        {
            FileName = outputBox.Text,
            Filter = extension.Length > 0 ? $"Same type as the original|*{extension}" : "Video files|*.mp4;*.mkv;*.mpg;*.avi",
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) outputBox.Text = dialog.FileName;
    }

    private async void splitButton_Click(object? sender, EventArgs e)
    {
        var video = videoBox.Text.Trim();
        var folder = splitFolderBox.Text.Trim();
        if (!File.Exists(video) || folder.Length == 0)
        {
            Log("Choose a video and a folder for its scenes.");
            return;
        }
        var sensitivity = (double)sensitivityBox.Value;
        var shortest = (double)shortestBox.Value;
        var kind = SoundKind;
        var withSound = soundCheck.Checked && MayReplaceSound(video, folder);
        await RunAsync(async (progress, cancel) =>
        {
            var list = await scenes.SplitAsync(video, folder, sensitivity, shortest, progress, cancel);
            Log($"Made {list.Scenes.Count} scenes in {folder}");
            joinFolderBox.Text = folder;
            SuggestOutput();
            if (withSound)
                await SaveSoundAsync(video, folder, kind, list.Scenes.Sum(s => s.Frames) / list.Rate, progress, cancel);
        });
    }

    private async void joinButton_Click(object? sender, EventArgs e)
    {
        var folder = joinFolderBox.Text.Trim();
        var output = outputBox.Text.Trim();
        if (!Directory.Exists(folder) || output.Length == 0)
        {
            Log("Choose the scenes folder and a name for the new video.");
            return;
        }
        if (File.Exists(output) && MessageBox.Show(this, $"{Path.GetFileName(output)} already exists. Replace it?",
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await RunAsync(async (progress, cancel) =>
        {
            var result = await scenes.AssembleAsync(folder, output, progress, cancel);
            foreach (var note in result.Notes) Log(note);
            if (result.OriginalSound) Log("The sound was copied unchanged from the original video.");
            Log($"Saved {output}");
        });
    }

    private async Task RunAsync(Func<IProgress<SceneProgress>, CancellationToken, Task> work)
    {
        using var source = running = new CancellationTokenSource();
        Busy(true);
        var progress = new Progress<SceneProgress>(p =>
        {
            if (running is null) return;
            statusLabel.Text = p.Step;
            progressBar.Value = (int)(p.Fraction * 100);
        });
        var finished = "Done.";
        try
        {
            await work(progress, source.Token);
        }
        catch (OperationCanceledException)
        {
            finished = "Cancelled.";
        }
        catch (Exception e) when (Expected(e))
        {
            finished = "Stopped.";
            Log(e.Message);
        }
        running = null;
        statusLabel.Text = finished;
        progressBar.Value = finished == "Done." ? 100 : 0;
        Busy(false);
    }

    private static bool Expected(Exception e) => e is InvalidOperationException or InvalidDataException
        or IOException or UnauthorizedAccessException or Win32Exception or System.Text.Json.JsonException;

    private void Busy(bool busy)
    {
        splitGroup.Enabled = joinGroup.Enabled = !busy;
        cancelButton.Enabled = busy;
    }

    private void Log(string message) => logBox.AppendText(message + Environment.NewLine);

    private void cancelButton_Click(object? sender, EventArgs e) => running?.Cancel();

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (running is null) return;
        e.Cancel = true;
        Log("Press Cancel first, then close the window.");
    }
}
