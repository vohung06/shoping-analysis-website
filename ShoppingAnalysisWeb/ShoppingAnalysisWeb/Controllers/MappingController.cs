using Microsoft.AspNetCore.Mvc;
using ShoppingAnalysisWeb.Services;

namespace ShoppingAnalysisWeb.Controllers;
public class MappingController : Controller
{
    private readonly WorkspaceService _workspace;

    public MappingController(WorkspaceService workspace) => _workspace = workspace;

    public IActionResult Index(string id)
    {
        var dir = _workspace.GetDir(id);
        if (dir == null) return NotFound();

        ViewBag.Id = id;
        ViewBag.Meta = System.IO.File.ReadAllText(Path.Combine(dir, "meta.json"));
        return View();
    }
}
