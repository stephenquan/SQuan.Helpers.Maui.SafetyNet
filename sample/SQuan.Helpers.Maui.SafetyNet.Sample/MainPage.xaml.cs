// MainPage.xaml.cs

using CommunityToolkit.Mvvm.Messaging;

namespace SQuan.Helpers.Maui.SafetyNet.Sample;

public partial class MainPage : ContentPage, IRecipient<SafetyNetExceptionMessage>
{
	public string? LastException => SafetyNet.GetLastException();

	public MainPage()
	{
		BindingContext = this;
		InitializeComponent();
	}

	void OnUncaughtException(object sender, EventArgs e)
		=> throw new Exception("Uncaught Exception");

	[SafetyNet]
	void OnCaughtException_Safe(object sender, EventArgs e)
		=> throw new Exception("Caught Exception");

	async void OnUncaughtBadRoute(object sender, EventArgs e)
		=> await Shell.Current.GoToAsync("Uncaught Bad Route");

	[SafetyNet]
	async Task OnCaughtBadRoute_SafeAsync(object sender, EventArgs e)
		=> await Shell.Current.GoToAsync("Caught Bad Route");

	void OnUnobservedTaskException(object sender, EventArgs e)
	{
		Task.Run(() => throw new Exception("Unobserved Task Exception"));
	}

	void OnGC(object sender, EventArgs e)
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
	}

	void OnSimulatedCrash(object sender, EventArgs e)
		=> SafetyNet.QueueException(new Exception("Simulated Crash"));

	protected override void OnNavigatedTo(NavigatedToEventArgs args)
	{
		base.OnNavigatedTo(args);
		WeakReferenceMessenger.Default.RegisterAll(this);
	}

	protected override void OnNavigatingFrom(NavigatingFromEventArgs args)
	{
		base.OnNavigatingFrom(args);
		WeakReferenceMessenger.Default.UnregisterAll(this);
	}

	public void Receive(SafetyNetExceptionMessage m)
	{
		OnPropertyChanged(nameof(LastException));
		Dispatcher.Dispatch(async () =>
		{
			bool ok = await DisplayAlertAsync("Application needs to quit", m.exception.ToString(), "Quit", "Ignore");
			if (ok)
			{
				Application.Current?.Quit();
			}
		});
	}
}
