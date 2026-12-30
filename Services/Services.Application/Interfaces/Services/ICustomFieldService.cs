using Services.Application.DTOs.CustomFields;

namespace Services.Application.Interfaces.Services;

/// <summary>Campos personalizados de un proyecto.</summary>
public interface ICustomFieldService
{
    Task<IReadOnlyList<CustomFieldResponse>> GetAllAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<CustomFieldResponse> CreateAsync(
        Guid userId,
        Guid projectId,
        CreateCustomFieldRequest request,
        CancellationToken cancellationToken = default);

    Task<CustomFieldResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        Guid fieldId,
        UpdateCustomFieldRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Elimina el campo y los valores que tenía en las tareas.</summary>
    Task DeleteAsync(
        Guid userId,
        Guid projectId,
        Guid fieldId,
        CancellationToken cancellationToken = default);
}
