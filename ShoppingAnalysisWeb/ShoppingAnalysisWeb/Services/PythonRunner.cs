using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ShoppingAnalysisWeb.Options;

namespace ShoppingAnalysisWeb.Services;

public record PythonRunResult(bool Success, string Message);

// Chạy: python analyze.py 
// Thành công: Python ghi result.json
// Thất bại: Python ghi error.json
public class PythonRunner
{
    private readonly PythonOptions _options;
    private readonly IWebHostEnvironment _env;

    public PythonRunner(IOptions<PythonOptions> options, IWebHostEnvironment env)
    {
        _options = options.Value;
        _env = env;
    }

    public async Task<PythonRunResult> RunAsync(string workspaceDir, string? option = null, CancellationToken ct = default)
    {
        var script = ResolvePath(_options.Script);
        if (!File.Exists(script))
            return new PythonRunResult(false, $"Không tìm thấy script Python: {script}");

        var psi = new ProcessStartInfo
        {
            FileName = ResolvePath(_options.Executable),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        // ArgumentList tự xử lý dấu cách và ký tự đặc biệt
        psi.ArgumentList.Add(script);
        psi.ArgumentList.Add(workspaceDir);
        if (option != null) psi.ArgumentList.Add(option);
        psi.Environment["PYTHONIOENCODING"] = "utf-8";

        using var process = new Process { StartInfo = psi };
        var stderr = new StringBuilder();
        process.OutputDataReceived += (_, _) => { };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null) stderr.AppendLine(e.Data);
        };

        try
        {
            process.Start();
        }
        catch (Exception ex)
        {
            return new PythonRunResult(false,
                $"Không chạy được Python ({_options.Executable}): {ex.Message}");
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch { }
            return new PythonRunResult(false,
                $"Phân tích quá {_options.TimeoutSeconds} giây nên đã bị dừng.");
        }

        if (process.ExitCode == 0) return new PythonRunResult(true, "");

        // Ưu tiên thông báo thân thiện trong error.json, nếu không có thì lấy nội dung stderr
        var message = ReadErrorMessage(workspaceDir);
        if (string.IsNullOrWhiteSpace(message))
        {
            message = stderr.ToString().Trim();
            if (message.Length > 500) message = message[..500] + "...";
        }
        return new PythonRunResult(false,
            string.IsNullOrWhiteSpace(message) ? "Phân tích thất bại (không rõ nguyên nhân)." : message);
    }

    private static string? ReadErrorMessage(string workspaceDir)
    {
        var path = Path.Combine(workspaceDir, "error.json");
        if (!File.Exists(path)) return null;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            return doc.RootElement.TryGetProperty("message", out var m) ? m.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Đường dẫn có dấu / hoặc \ được hiểu là tính từ thư mục project;
    // chuỗi trơn như "python" giữ nguyên để hệ điều hành tự tìm trong PATH.
    private string ResolvePath(string path) =>
        path.Contains('/') || path.Contains('\\')
            ? Path.GetFullPath(Path.Combine(_env.ContentRootPath, path))
            : path;
}
