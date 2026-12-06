using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ShoppingAnalysisWeb.Options;
using ShoppingAnalysisWeb.Services;
using System.Data;
using System.Text.Json;

namespace ShoppingAnalysisWeb.Controllers;

public class UploadController : Controller
{
    private readonly WorkspaceService _workspace;
    private readonly StorageOptions _storage;

    public UploadController(WorkspaceService workspace, IOptions<StorageOptions> storage)
    {
        _workspace = workspace;
        _storage = storage.Value;
    }

    [HttpGet]
    public IActionResult Index() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(100_100_100)]
    [RequestFormLimits(MultipartBodyLengthLimit = 100_100_100)]
    public async Task<IActionResult> Index(IFormFile? file)
    {
        //1. Kiểm tra có file hay không
        if (file == null || file.Length  == 0)
        {
            ModelState.AddModelError("", "Vui lòng chọn một file dữ liệu!");
            return View();
        }

        //2. Kiểm tra dung lượng file
        if (file.Length > _storage.MaxUploadMB * 1024L * 1024)
        {
            ModelState.AddModelError("", $"File vượt quá {_storage.MaxUploadMB}MB.");
            return View();
        }

        //3. Kiểm tra đuôi file
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".csv" && ext != ".xlsx")
        {
            ModelState.AddModelError("", "Chỉ hỗ trợ file .csv hoặc .xlsx");
            return View();
        }

        //4. Với .xlsx kiểm tra nội dung file nén
        if (ext == ".xlsx" && !await LooksLikeXlsx(file))
        {
            ModelState.AddModelError("", "File .xlsx không hợp lệ hoặc đã bị hỏng.");
            return View();
        }

        //5. Tạo workspace và lưu tên file 
        var (id, dir) = _workspace.Create();
        var rawPath = Path.Combine(dir, "raw" + ext);
        await using (var fs = new FileStream(rawPath, FileMode.Create))
        {
            await file.CopyToAsync(fs);
        }

        //6. Ghi lại các thông tin mô tả
        var meta = new
        {
            originalName = Path.GetFileName(file.FileName),
            extension = ext,
            sizeBytes = file.Length,
            uploadAt = DateTime.Now
        };
        await System.IO.File.WriteAllTextAsync(
            Path.Combine(dir, "meta.json"),
            JsonSerializer.Serialize(meta));
        return RedirectToAction("Index", "Mapping", new { id });
    }

    private static async Task<bool> LooksLikeXlsx(IFormFile file)
    {
        var buffer = new byte[2];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(buffer, 0, 2);
        return read == 2 && buffer[0] == 0x50 && buffer[1] == 0x4B;
    }
}