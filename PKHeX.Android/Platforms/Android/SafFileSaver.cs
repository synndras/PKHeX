using Android.Content;
using Android.App;
using AndroidX.Core.Content;
using Microsoft.Maui.ApplicationModel;

namespace PKHeX.Android;

internal static class SafFileSaver
{
    private const int RequestCode = 7112;
    private static TaskCompletionSource<string?>? _pending;
    private static byte[]? _pendingBytes;

    public static Task<string?> SaveAsync(string fileName, byte[] bytes)
    {
        var activity = Platform.CurrentActivity ?? throw new InvalidOperationException("No hay una actividad Android activa.");
        if (_pending is not null) throw new InvalidOperationException("Ya hay una exportación abierta.");

        _pendingBytes = bytes;
        _pending = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var intent = new Intent(Intent.ActionCreateDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("application/octet-stream");
        intent.PutExtra(Intent.ExtraTitle, fileName);
        intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.GrantWriteUriPermission);
        activity.StartActivityForResult(intent, RequestCode);
        return _pending.Task;
    }

    public static async Task HandleResultAsync(int requestCode, Result resultCode, Intent? data)
    {
        if (requestCode != RequestCode || _pending is null) return;
        var completion = _pending;
        var bytes = _pendingBytes;
        _pending = null;
        _pendingBytes = null;
        try
        {
            if (resultCode != Result.Ok || data?.Data is null || bytes is null)
            {
                completion.TrySetResult(null);
                return;
            }
            await using var output = Platform.CurrentActivity!.ContentResolver!.OpenOutputStream(data.Data, "w");
            if (output is null) throw new IOException("Android no pudo crear el archivo de destino.");
            await output.WriteAsync(bytes);
            await output.FlushAsync();
            completion.TrySetResult(data.Data.ToString());
        }
        catch (Exception ex) { completion.TrySetException(ex); }
    }
}
