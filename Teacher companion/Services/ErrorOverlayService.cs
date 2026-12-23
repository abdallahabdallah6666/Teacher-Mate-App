using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace Teacher_companion.Services;

public enum ErrorSeverity
{
	Notice,
	Blocking
}

public enum ErrorDecision
{
	Dismissed,
	Retry,
	ShutDown
}

public sealed record ErrorPromptRequest(
	ErrorSeverity Severity,
	string Title,
	string Message,
	string? Details,
	TaskCompletionSource<ErrorDecision>? DecisionSource);

public interface IErrorOverlayService
{
	ErrorPromptRequest? CurrentRequest { get; }
	event Action<ErrorPromptRequest?>? ActiveRequestChanged;

	void ShowNotice(string message, string? details = null, string title = "Notice");
	Task<ErrorDecision> ShowBlockingAsync(string message, string? details = null, string title = "Action Required");
	void ResolveCurrent(ErrorDecision decision);
}

public sealed class ErrorOverlayService : IErrorOverlayService
{
	public static ErrorOverlayService Instance { get; } = new();

	private readonly object _gate = new();
	private readonly Queue<ErrorPromptRequest> _queue = new();
	private ErrorPromptRequest? _active;

	public ErrorPromptRequest? CurrentRequest
	{
		get
		{
			lock (_gate)
			{
				return _active;
			}
		}
	}

	public event Action<ErrorPromptRequest?>? ActiveRequestChanged;

	public void ShowNotice(string message, string? details = null, string title = "Notice")
	{
		var request = new ErrorPromptRequest(
			ErrorSeverity.Notice,
			title,
			message,
			details,
			DecisionSource: null);

		Enqueue(request);
	}

	public Task<ErrorDecision> ShowBlockingAsync(
		string message,
		string? details = null,
		string title = "Action Required")
	{
		var tcs = new TaskCompletionSource<ErrorDecision>(
			TaskCreationOptions.RunContinuationsAsynchronously);

		var request = new ErrorPromptRequest(
			ErrorSeverity.Blocking,
			title,
			message,
			details,
			tcs);

		Enqueue(request);
		return tcs.Task;
	}

	public void ResolveCurrent(ErrorDecision decision)
	{
		ErrorPromptRequest? completed;
		ErrorPromptRequest? next;

		lock (_gate)
		{
			completed = _active;
			_active = _queue.Count > 0 ? _queue.Dequeue() : null;
			next = _active;
		}

		completed?.DecisionSource?.TrySetResult(decision);

		Dispatcher.UIThread.Post(() => ActiveRequestChanged?.Invoke(next));
	}

	private void Enqueue(ErrorPromptRequest request)
	{
		ErrorPromptRequest? toPublish = null;

		lock (_gate)
		{
			if (_active is null)
			{
				_active = request;
				toPublish = _active;
			}
			else
			{
				_queue.Enqueue(request);
			}
		}

		if (toPublish is not null)
		{
			Dispatcher.UIThread.Post(() => ActiveRequestChanged?.Invoke(toPublish));
		}
	}
}

public static class ErrorOverlayServiceExtensions
{
	public static async Task<bool> RunWithBlockingRetryAsync(
		this IErrorOverlayService errors,
		Func<Task> operation,
		string userMessage,
		int maxAttempts = 3,
		CancellationToken cancellationToken = default)
	{
		for (var attempt = 1; attempt <= maxAttempts; attempt++)
		{
			cancellationToken.ThrowIfCancellationRequested();

			try
			{
				await operation();
				return true;
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception ex)
			{
				var decision = await errors.ShowBlockingAsync(
					attempt == maxAttempts
						? $"{userMessage} (failed {maxAttempts} times)."
						: userMessage,
					details: $"Attempt {attempt}/{maxAttempts}: {ex.Message}");

				if (decision == ErrorDecision.ShutDown)
					return false;
			}
		}

		return false;
	}
}