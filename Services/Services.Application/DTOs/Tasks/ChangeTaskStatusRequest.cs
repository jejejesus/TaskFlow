using Services.Domain.Enums;

namespace Services.Application.DTOs.Tasks;

/// <summary>
/// Lleva solo uno: <paramref name="StatusId"/>, un estatus del proyecto, o
/// <paramref name="Status"/>, un grupo, que usa su primer estatus.
/// </summary>
public sealed record ChangeTaskStatusRequest(
    TaskCurrentStatus? Status = null,
    Guid? StatusId = null);