// The disc model has its own Button and Menu; these names keep them apart from the window controls.
global using Authoring.Core;
global using Button = System.Windows.Forms.Button;
global using Graphics = System.Drawing.Graphics;
global using DiscButton = Authoring.Core.Button;
global using DiscMenu = Authoring.Core.Menu;

namespace Authoring.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(args.FirstOrDefault()));
    }
}
