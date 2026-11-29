using ArtMedica.WebApi.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ArtMedica.WebApi.Pages.Admin;
public class ListModel : PageModel
{
    private readonly IAdminRegistry _registry;
    private readonly IAdminCrudService _crud;

    public ListModel(
        IAdminRegistry registry,
        IAdminCrudService crud)
    {
        _registry = registry;
        _crud = crud;
    }

    public IEntityDefinition Definition { get; private set; } = default!;

    public IReadOnlyList<object> Items { get; private set; } = [];

    [BindProperty(SupportsGet = true)]
    public string Entity { get; set; } = string.Empty;

    public string EntityRoute => Entity;

    public IReadOnlyCollection<IEntityDefinition> Entities { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            Definition = _registry.Get(Entity);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }

        Items = await _crud.GetListAsync(
            Definition,
            cancellationToken);
        
        Entities = _registry.Entities;

        return Page();
    }

    public object? GetPropertyValue(
        object entity,
        string propertyName)
    {
        return entity
            .GetType()
            .GetProperty(propertyName)?
            .GetValue(entity);
    }

    public object? GetId(object entity)
    {
        var property = Definition.EntityType
            .GetProperties()
            .FirstOrDefault(x =>
                string.Equals(
                    x.Name,
                    "Id",
                    StringComparison.OrdinalIgnoreCase));

        return property?.GetValue(entity);
    }

public async Task<IActionResult> OnPostDeleteAsync(
    string id,
    CancellationToken cancellationToken)
{
    try
    {
        Definition = _registry.Get(Entity);

        await _crud.DeleteAsync(
            Definition,
            id,
            cancellationToken);

        TempData["SuccessMessage"] = "Запись удалена.";

        return RedirectToPage(
            "/Admin/Entity",
            new { entity = EntityRoute });
    }
    catch (KeyNotFoundException)
    {
        TempData["ErrorMessage"] = "Запись не найдена.";
        return RedirectToPage(
            "/Admin/Entity",
            new { entity = Entity });
    }
    catch (DbUpdateException ex)
    {
        var inner = ex.InnerException?.Message ?? ex.Message;

        // 23503 — foreign_key_violation (PostgreSQL)
        if (inner.Contains("23503", StringComparison.OrdinalIgnoreCase) ||
            inner.Contains("foreign key", StringComparison.OrdinalIgnoreCase) ||
            inner.Contains("FK_", StringComparison.OrdinalIgnoreCase) ||
            inner.Contains("constraint", StringComparison.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] =
                "Не удалось удалить запись: на неё ссылаются другие записи. " +
                "Сначала удалите или измените связанные записи.";
        }
        else
        {
            TempData["ErrorMessage"] = "Не удалось удалить запись: " + inner;
        }

        return RedirectToPage(
            "/Admin/Entity",
            new { entity = Entity });
    }
    catch (Exception ex)
    {
        TempData["ErrorMessage"] = "Ошибка при удалении: " + ex.Message;
        return RedirectToPage(
            "/Admin/Entity",
            new { entity = Entity });
    }
}
}