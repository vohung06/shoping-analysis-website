using ShoppingAnalysisWeb.Options;
using Microsoft.Extensions.Options;
namespace ShoppingAnalysisWeb.Services;

public class WorkspaceService
{
    private readonly string _root;

    public WorkspaceService(IWebHostEnvironment env, IOptions<StorageOptions> opt)
    {
        _root = Path.Combine(env.ContentRootPath, opt.Value.WorkspaceRoot);
        Directory.CreateDirectory(_root);
    }

    public (string Id, string Dir) Create()
    {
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
}
