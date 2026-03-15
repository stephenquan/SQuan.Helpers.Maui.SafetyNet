// App.xaml.cs

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace SQuan.Helpers.Maui.SafetyNet.Sample.WinUI;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : MauiWinUIApplication
{
	/// <summary>
	/// Initializes the singleton application object.  This is the first line of authored code
	/// executed, and as such is the logical equivalent of main() or WinMain().
	/// </summary>
	public App()
	{
		this.InitializeComponent();
	}

	protected override MauiApp CreateMauiApp()
	{
		var builder = MauiProgram.CreateMauiApp();
		/*
#if WINDOWS
		Microsoft.UI.Xaml.Application.Current.UnhandledException += (s, e) =>
		{
			CrashHelper.Report(e.Exception);
			e.Handled = true;
		};
#endif
		*/
		return builder;
	}
}
