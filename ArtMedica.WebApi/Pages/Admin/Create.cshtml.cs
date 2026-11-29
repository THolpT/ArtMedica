using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using ArtMedica.WebApi.Abstractions;
using ArtMedica.WebApi.Configuration;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Primitives;

namespace ArtMedica.WebApi.Pages.Admin;

public class CreateModel : PageModel
{
    private readonly IAdminRegistry _registry;
    private readonly IAdminCrudService _crud;

    public CreateModel(IAdminRegistry registry, IAdminCrudService crud)
    {
        _registry = registry;
        _crud = crud;
    }

    public IEntityDefinition Definition { get; private set; } = default!;

    [BindProperty(SupportsGet = true)]
    public string Entity { get; set; } = string.Empty;

    public IReadOnlyCollection<IEntityDefinition> Entities { get; private set; } = [];

    public string EntityRoute => Entity;

    /// <summary>Значения из формы, чтобы вернуть их пользователю после ошибки.</summary>
    public Dictionary<string, object?> SubmittedValues { get; } = new();

    public object? GetSubmittedValue(FieldDefinition field)
        => SubmittedValues.TryGetValue(field.Name, out var v) ? v : null;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!TryLoadDefinition())
            return NotFound();

        Entities = _registry.Entities;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!TryLoadDefinition())
            return NotFound();

        // ВАЖНО: сайдбар должен рисоваться и на POST-ошибке
        Entities = _registry.Entities;

        var form = await Request.ReadFormAsync(cancellationToken);
        var values = new Dictionary<string, object?>();

        foreach (var field in Definition.Fields)
        {
            if (field.ReadOnly)
                continue;

            var raw = form[field.Name];
            object? converted;

            try
            {
                converted = ConvertFormValue(field, raw);
            }
            catch (Exception ex)
            {
                SubmittedValues[field.Name] = raw.ToString();
                ModelState.AddModelError(field.Name, ex.Message);
                continue;
            }

            // сохраняем «как есть» для повторного показа
            SubmittedValues[field.Name] = converted;

            try
            {
                ValidateField(field, converted);
                values[field.Name] = converted;
            }
            catch (FieldValidationException ex)
            {
                ModelState.AddModelError(field.Name, ex.Message);
            }
        }

        if (!ModelState.IsValid)
            return Page();

        try
        {
            await _crud.CreateAsync(
                Definition,
                values,
                HttpContext,
                cancellationToken);

            return RedirectToPage(
                "/Admin/Entity",
                new { entity = EntityRoute });
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, GetDbErrorMessage(ex));
            return Page();
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
    }

    private static string GetDbErrorMessage(DbUpdateException ex)
    {
        var inner = ex.InnerException?.Message ?? ex.Message;

        // PostgreSQL: 23503 = foreign_key_violation, 23505 = unique_violation
        if (inner.Contains("23503", StringComparison.OrdinalIgnoreCase) ||
            inner.Contains("foreign key", StringComparison.OrdinalIgnoreCase) ||
            inner.Contains("FK_", StringComparison.OrdinalIgnoreCase))
        {
            return "Не удалось сохранить: одно из полей ссылается на несуществующую запись.";
        }

        if (inner.Contains("23505", StringComparison.OrdinalIgnoreCase) ||
            inner.Contains("duplicate", StringComparison.OrdinalIgnoreCase) ||
            inner.Contains("unique", StringComparison.OrdinalIgnoreCase))
        {
            return "Не удалось сохранить: запись с такими данными уже существует.";
        }

        return "Не удалось сохранить запись: " + inner;
    }

    private void ValidateField(FieldDefinition field, object? value)
    {
        if (value is null)
        {
            if (IsRequired(field))
                throw new FieldValidationException("Поле обязательно для заполнения");
            return;
        }

        var declared = field.ValueType;
        var targetType = Nullable.GetUnderlyingType(declared) ?? declared;

        if (targetType == typeof(string))
            return;

        if (value is string[] || targetType.IsInstanceOfType(value))
            return;

        var raw = value.ToString()!;

        if (targetType == typeof(Guid))
        {
            if (!Guid.TryParse(raw, out _))
                throw new FieldValidationException("Некорректный идентификатор (GUID)");
            return;
        }

        if (targetType == typeof(DateTime))
        {
            if (!DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                throw new FieldValidationException("Некорректная дата");
            return;
        }

        if (targetType == typeof(DateOnly))
        {
            if (!DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                throw new FieldValidationException("Некорректная дата (формат: yyyy-MM-dd)");
            return;
        }

        if (targetType == typeof(TimeOnly))
        {
            if (!TimeOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                throw new FieldValidationException("Некорректное время");
            return;
        }

        if (targetType.IsEnum)
        {
            if (!Enum.TryParse(targetType, raw, ignoreCase: true, out _))
                throw new FieldValidationException("Некорректное значение");
            return;
        }

        try
        {
            Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
        }
        catch
        {
            throw new FieldValidationException($"Некорректное значение для типа {targetType.Name}");
        }
    }

    private bool IsRequired(FieldDefinition field)
    {
        var vt = field.ValueType;

        // non-nullable value type → обязательно
        if (vt.IsValueType && Nullable.GetUnderlyingType(vt) is null)
            return true;

        // [Required] на самом свойстве сущности
        var prop = Definition.EntityType.GetProperty(field.Name);
        if (prop is not null &&
            prop.GetCustomAttribute<RequiredAttribute>() is not null)
        {
            return true;
        }

        return false;
    }

    private bool TryLoadDefinition()
    {
        if (string.IsNullOrWhiteSpace(Entity))
            return false;

        try
        {
            Definition = _registry.Get(Entity);
            return true;
        }
        catch (KeyNotFoundException)
        {
            return false;
        }
    }

    public string? GetError(FieldDefinition field)
    {
        var error = ModelState[field.Name]?.Errors.FirstOrDefault();
        return error?.ErrorMessage;
    }

    private static object? ConvertFormValue(FieldDefinition field, StringValues value)
    {
        if (value.Count == 0)
            return null;

        if (field.Field is StringCollectionField)
        {
            var array = value
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Select(v => v!)
                .ToArray();

            return array.Length == 0 ? null : array;
        }

        var raw = value.ToString();
        return string.IsNullOrEmpty(raw) ? null : raw;
    }

    private sealed class FieldValidationException : Exception
    {
        public FieldValidationException(string message) : base(message) { }
    }
}