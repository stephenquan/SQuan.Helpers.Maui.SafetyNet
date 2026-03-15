// MainApplication.cs

using Android.App;
using Android.Runtime;

namespace SQuan.Helpers.Maui.SafetyNet.Sample;

[Application]
public class MainApplication : MauiApplication
{
	public MainApplication(IntPtr handle, JniHandleOwnership ownership)
		: base(handle, ownership)
	{
	}

	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
