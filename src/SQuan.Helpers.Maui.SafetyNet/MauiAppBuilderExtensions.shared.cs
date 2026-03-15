// MauiAppBuilderExtensions.shared.cs

namespace SQuan.Helpers.Maui.SafetyNet;

/*
public static class MauiAppBuilderExtensions
{
#if IOS || MACCATALYST
	static bool iosHandlersAttached = false;
#endif

	public static MauiAppBuilder UsxeSafetyNet(this MauiAppBuilder builder)
	{
		return builder;
	}


#if WINDOWS
	static void ConfigureWindows(ILifecycleBuilder events)
	{
		events.AddWindows(windows =>
		{
			windows.OnLaunched((app, args) =>
			{
				Microsoft.UI.Xaml.Application.Current.UnhandledException += HandleWindowsUiUnhandledException;
			});
			AppDomain.CurrentDomain.UnhandledException += HandleNonFatalUnhandledException;
			TaskScheduler.UnobservedTaskException += HandleUnobservedTaskException;
		});
	}
#endif

#if ANDROID
	static void ConfigureAndroid(ILifecycleBuilder events)
	{
		events.AddAndroid(android =>
		{
			android.OnCreate((activity, bundle) =>
			{
				AppDomain.CurrentDomain.UnhandledException += HandleFatalUnhandledException;
				TaskScheduler.UnobservedTaskException += HandleUnobservedTaskException;
			});
		});
	}
#endif

#if IOS || MACCATALYST
	static void ConfigureApple(ILifecycleBuilder events)
	{
		AppDomain.CurrentDomain.UnhandledException += HandleFatalUnhandledException;
		TaskScheduler.UnobservedTaskException += HandleUnobservedTaskException;

		events.AddiOS(ios =>
		{
			ios.FinishedLaunching((app, options) =>
			{
				if (!iosHandlersAttached)
				{
					iosHandlersAttached = true;
					ObjCRuntime.Runtime.MarshalManagedException += (s, e) => SaveException(e.Exception);
					ObjCRuntime.Runtime.MarshalObjectiveCException += (s, e) => SaveException(new Exception($"Objective‑C exception: {e.Exception.Name}"));
				}

				return true;
			});
		});
	}
#endif

#if WINDOWS
	static void HandleWindowsUiUnhandledException(object? sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
	{
		QueueException(e.Exception);
		e.Handled = true;
	}
#endif

	static void HandleNonFatalUnhandledException(object? sender, UnhandledExceptionEventArgs e)
	{
		QueueException(NormalizeException(e.ExceptionObject));
	}

	static void HandleFatalUnhandledException(object? sender, UnhandledExceptionEventArgs e)
	{
		SaveException(NormalizeException(e.ExceptionObject));
	}

	static void HandleUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
	{
		QueueException(e.Exception);
		e.SetObserved();
	}

	static void StartExceptionProcessingLoop(CancellationToken ct)
	{
		_ = Task.Run(() =>
		{
			System.Diagnostics.Trace.WriteLine("[UnhandledExceptionMonitor] Telemetry started.");

			while (!ct.IsCancellationRequested)
			{
				if (ExceptionQueue.TryTake(out var ex, Timeout.Infinite, ct))
				{
					SaveException(ex);
					//WeakReferenceMessenger.Default.Send(new UnhandledExceptionMessage(ex));
				}
			}

			System.Diagnostics.Trace.WriteLine("[UnhandledExceptionMonitor] Telemetry stopped.");
		}, ct);
	}

	public static Exception NormalizeException(object exceptionObject)
		=> exceptionObject switch
		{
			Exception ex => ex,
			_ => new Exception($"Non-Exception unhandled error: {exceptionObject}")
		};
}
*/
