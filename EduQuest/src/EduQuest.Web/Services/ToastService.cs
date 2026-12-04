namespace EduQuest.Web.Services;

public enum ToastKind { Info, Success, Warning, Error, Reward }

public sealed record Toast(Guid Id, string Icon, string Message, ToastKind Kind);

/// <summary>Small notification bus rendered by &lt;ToastHost /&gt;.</summary>
public sealed class ToastService
{
    private readonly List<Toast> _toasts = [];

    public IReadOnlyList<Toast> Toasts => _toasts;

    public event Action? Changed;

    public void Show(string message, string icon = "ℹ️", ToastKind kind = ToastKind.Info, int durationMs = 3500)
    {
        var toast = new Toast(Guid.NewGuid(), icon, message, kind);
        _toasts.Add(toast);
        if (_toasts.Count > 4) _toasts.RemoveAt(0);
        Changed?.Invoke();
        _ = DismissLaterAsync(toast.Id, durationMs);
    }

    public void Success(string message, string icon = "✅") => Show(message, icon, ToastKind.Success);
    public void Error(string message) => Show(message, "⚠️", ToastKind.Error, 5000);
    public void Reward(string message, string icon = "🎉") => Show(message, icon, ToastKind.Reward, 4500);

    public void Dismiss(Guid id)
    {
        if (_toasts.RemoveAll(t => t.Id == id) > 0) Changed?.Invoke();
    }

    private async Task DismissLaterAsync(Guid id, int durationMs)
    {
        await Task.Delay(durationMs);
        Dismiss(id);
    }
}
