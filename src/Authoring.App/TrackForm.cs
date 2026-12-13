namespace Authoring.App;

public partial class TrackForm : Form
{
    public TrackForm() => InitializeComponent();

    public TrackForm(string name, string language) : this()
    {
        nameBox.Text = name;
        languageBox.Text = language;
    }

    public string TrackName => nameBox.Text.Trim();
    public string Language => languageBox.Text.Trim().ToLowerInvariant();
}
