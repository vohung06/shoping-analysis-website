using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using ShoppingAnalysisWeb.Models;
using ShoppingAnalysisWeb.Services;

namespace ShoppingAnalysisWeb.Controllers;

public class DashboardController : Controller
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly WorkspaceService _workspace;

    public DashboardController(WorkspaceService workspace) => _workspace = workspace;

    public async Task<IActionResult> Index(string id)
    {
        var dir = _workspace.GetDir(id);
        if (dir == null) return NotFound();

        var path = Path.Combine(dir, "result.json");
        if (!System.IO.File.Exists(path))
            return RedirectToAction("Index", "Mapping", new { id });   // chưa phân tích thì quay lại bước chọn cột

        var json = await System.IO.File.ReadAllTextAsync(path);
        var result = JsonSerializer.Deserialize<AnalysisResult>(json, JsonOptions);
        if (result == null) return NotFound();

        ViewBag.Id = id;
        return View(result);
    }

    // Tải danh sách khách hàng kèm phân khúc
    public IActionResult Download(string id)
    {
        var dir = _workspace.GetDir(id);
        if (dir == null) return NotFound();

        var path = Path.Combine(dir, "customers.csv");
        if (!System.IO.File.Exists(path)) return NotFound();

        return PhysicalFile(path, "text/csv", "khach_hang_theo_phan_khuc.csv");
    }
}
