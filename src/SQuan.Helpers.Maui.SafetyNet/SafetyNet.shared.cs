// SafetyNet.shared.cs

using System.Collections.Concurrent;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Maui.LifecycleEvents;

namespace SQuan.Helpers.Maui.SafetyNet;

public static class SafetyNet
{
	public const string LastExceptionKey = nameof(LastExceptionKey);

	public static void SaveException(Exception ex) => Preferences.Set(LastExceptionKey, ex.ToString());
	public static string? GetLastException() => Preferences.Get(LastExceptionKey, null);
	public static void ClearLastException() => Preferences.Remove(LastExceptionKey);

	public static BlockingCollection<Exception> ExceptionQueue { get; } = new();
	public static void QueueException(Exception ex) => ExceptionQueue.Add(ex);



#if IOS || MACCATALYST
	static bool iosHandlersAttached = false;
#endif

	public static MauiAppBuilder UseSafetyNet(this MauiAppBuilder builder)
	{
		if (GetLastException() is string lastException && !string.IsNullOrEmpty(lastException))
		{
			System.Diagnostics.Trace.WriteLine($"[SafetyNet] Recovered exception info\n");
			System.Diagnostics.Trace.WriteLine(lastException);
		}

#if ANDROID
		Android.Runtime.AndroidEnvironment.UnhandledExceptionRaiser += (s, e) => SaveException(NormalizeException(e.Exception));
#endif

		builder.ConfigureLifecycleEvents(events =>
				{
#if WINDOWS
			ConfigureWindows(events);
#endif
#if ANDROID
					ConfigureAndroid(events);
#endif
#if IOS || MACCATALYST
			ConfigureApple(events);
#endif
				});

		StartExceptionProcessingLoop();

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

	static void StartExceptionProcessingLoop()
	{
		_ = Task.Run(() =>
		{
			System.Diagnostics.Trace.WriteLine("[SafetyNet] Telemetry started.");

			while (true)
			{
				if (ExceptionQueue.TryTake(out var ex, Timeout.Infinite))
				{
					SaveException(ex);
					WeakReferenceMessenger.Default.Send(new SafetyNetExceptionMessage(ex));
				}
			}

			System.Diagnostics.Trace.WriteLine("[SafetyNet] Telemetry stopped.");
		});
	}

	public static Exception NormalizeException(object exceptionObject)
		=> exceptionObject switch
		{
			Exception ex => ex,
			_ => new Exception($"Non-Exception unhandled error: {exceptionObject}")
		};
}

public record SafetyNetExceptionMessage(Exception exception);

