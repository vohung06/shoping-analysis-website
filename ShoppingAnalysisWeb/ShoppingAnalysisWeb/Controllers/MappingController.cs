using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ShoppingAnalysisWeb.Models;
using ShoppingAnalysisWeb.Services;

namespace ShoppingAnalysisWeb.Controllers;

public class MappingController : Controller
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly WorkspaceService _workspace;
    private readonly PythonRunner _python;

    public MappingController(WorkspaceService workspace, PythonRunner python)
    {
        _workspace = workspace;
        _python = python;
    }

    // Hiển thị tên cột của file vừa tải lên để người dùng chọn
    [HttpGet]
    public async Task<IActionResult> Index(string id, CancellationToken ct)
    {
        var dir = _workspace.GetDir(id);
        if (dir == null) return NotFound();

        var (info, error) = await LoadColumnsAsync(dir, ct);
        return View(BuildModel(id, info, null, error));
    }

    // Lưu cách chọn cột, chạy phân tích rồi chuyển sang dashboard
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(string id, Dictionary<string, string>? map, CancellationToken ct)
    {
        var dir = _workspace.GetDir(id);
        if (dir == null) return NotFound();
        map ??= new Dictionary<string, string>();

        var (info, error) = await LoadColumnsAsync(dir, ct);
        if (info == null) return View(BuildModel(id, null, map, error));

        error = Validate(map, info.Columns);
        if (error != null) return View(BuildModel(id, info, map, error));

        // mapping.json: khóa trường -> tên cột trong file, analyze.py sẽ đọc file này
        var mapping = MappingFields.All.ToDictionary(f => f.Key, f => map[f.Key]);
        await System.IO.File.WriteAllTextAsync(
            Path.Combine(dir, "mapping.json"), JsonSerializer.Serialize(mapping), ct);

        var run = await _python.RunAsync(dir, null, ct);
        if (run.Success && System.IO.File.Exists(Path.Combine(dir, "result.json")))
            return RedirectToAction("Index", "Dashboard", new { id });

        return View(BuildModel(id, info, map, run.Message));
    }

    // Đọc columns.json; chưa có thì nhờ Python tạo ra (đọc cả file .csv lẫn .xlsx)
    private async Task<(ColumnsInfo? Info, string? Error)> LoadColumnsAsync(string dir, CancellationToken ct)
    {
        var path = Path.Combine(dir, "columns.json");
        if (!System.IO.File.Exists(path))
        {
            var run = await _python.RunAsync(dir, "--preview", ct);
            if (!run.Success) return (null, run.Message);
        }
        if (!System.IO.File.Exists(path))
            return (null, "Không đọc được danh sách cột của file.");

        var json = await System.IO.File.ReadAllTextAsync(path, ct);
        var info = JsonSerializer.Deserialize<ColumnsInfo>(json, JsonOptions);
        return info == null ? (null, "Không đọc được danh sách cột của file.") : (info, null);
    }

    private static MappingViewModel BuildModel(string id, ColumnsInfo? info,
                                               Dictionary<string, string>? selected, string? error)
    {
        return new MappingViewModel
        {
            Id = id,
            Columns = info?.Columns ?? new List<string>(),
            Sample = info?.Sample ?? new List<List<string>>(),
            Selected = selected ?? (info != null ? Suggest(info.Columns) : new Dictionary<string, string>()),
            Error = error
        };
    }

    // Kiểm tra đủ trường, cột có tồn tại và không chọn trùng một cột cho hai trường
    private static string? Validate(Dictionary<string, string> map, List<string> columns)
    {
        foreach (var field in MappingFields.All)
        {
            if (!map.TryGetValue(field.Key, out var column) || string.IsNullOrEmpty(column))
                return $"Vui lòng chọn cột cho \"{field.Label}\".";
            if (!columns.Contains(column))
                return $"Cột \"{column}\" không có trong file.";
        }

        var duplicate = MappingFields.All.GroupBy(f => map[f.Key]).FirstOrDefault(g => g.Count() > 1);
        if (duplicate != null)
        {
            var labels = string.Join(", ", duplicate.Select(f => f.Label));
            return $"Cột \"{duplicate.Key}\" đang được chọn cho nhiều thông tin: {labels}.";
        }
        return null;
    }

    // Gợi ý sẵn cột phù hợp dựa trên tên cột thường gặp
    private static Dictionary<string, string> Suggest(List<string> columns)
    {
        var result = new Dictionary<string, string>();
        var used = new HashSet<string>();
        foreach (var field in MappingFields.All)
        {
            var match = columns.FirstOrDefault(c => !used.Contains(c) && field.Synonyms.Contains(Normalize(c)));
            if (match != null)
            {
                result[field.Key] = match;
                used.Add(match);
            }
        }
        return result;
    }

    // "Mã KH" -> "makh": chữ thường, bỏ dấu tiếng Việt, bỏ khoảng trắng và ký tự đặc biệt
    private static string Normalize(string text)
    {
        var decomposed = text.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in decomposed)
        {
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);   // dấu tách riêng không phải chữ nên tự bị bỏ
        }
        return sb.ToString();
    }
}
