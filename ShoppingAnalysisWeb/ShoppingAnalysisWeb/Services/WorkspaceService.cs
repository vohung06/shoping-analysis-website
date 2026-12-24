using Microsoft.Extensions.Options;
using ShoppingAnalysisWeb.Options;

namespace ShoppingAnalysisWeb.Services;

public class WorkspaceService
{
    private readonly string _root;
    private readonly int _ttlHours;

    public WorkspaceService(IWebHostEnvironment env, IOptions<StorageOptions> opt)
    {
        _root = Path.Combine(env.ContentRootPath, opt.Value.WorkspaceRoot);
        _ttlHours = opt.Value.TtlHours;
        Directory.CreateDirectory(_root);
    }

    public (string Id, string Dir) Create()
    {
        DeleteExpired();   // mỗi lần có file mới tải lên thì dọn các workspace đã hết hạn

        var id = Guid.NewGuid().ToString("N");
        var dir = Path.Combine(_root, id);
        Directory.CreateDirectory(dir);
        return (id, dir);
    }

    // Trả về null nếu id sai định dạng hoặc thư mục không tồn tại
    public string? GetDir(string id)
    {
        if (!Guid.TryParseExact(id, "N", out _)) return null; // chặn path traversal
        var dir = Path.Combine(_root, id);
        return Directory.Exists(dir) ? dir : null;
    }

    // Xóa các workspace không có hoạt động trong TtlHours giờ
    private void DeleteExpired()
    {
        var cutoff = DateTime.UtcNow.AddHours(-_ttlHours);
        foreach (var dir in Directory.GetDirectories(_root))
        {
            // Chỉ xóa thư mục có tên là mã workspace, phòng khi cấu hình trỏ nhầm thư mục khác
            if (!Guid.TryParseExact(Path.GetFileName(dir), "N", out _)) continue;
            try
            {
                if (Directory.GetLastWriteTimeUtc(dir) < cutoff)
                    Directory.Delete(dir, recursive: true);
            }
            catch (IOException) { }                    // đang bị khóa thì bỏ qua, lần sau xóa
            catch (UnauthorizedAccessException) { }
        }
    }
}