using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs;
using Services.Application.DTOs.Audit;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Services;

public sealed class AuditLogService(
    IAuditLogRepository auditLogRepository,
    ITeamRepository teamRepository
) : IAuditLogService
{
    public async Task RecordAsync(
        Guid actorUserId,
        AuditAction action,
        string entityType,
        string description,
        Guid? entityId = null,
        Guid? teamId = null,
        string? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var entry = AuditLogEntry.Create(
            actorUserId: actorUserId,
            action: action,
            entityType: entityType,
            description: description,
            entityId: entityId,
            teamId: teamId,
            metadata: metadata);

        await auditLogRepository.AddAsync(entry, cancellationToken);
    }

    public async Task<PagedResponse<AuditLogResponse>> GetTeamAuditAsync(
        Guid userId,
        Guid teamId,
        AuditLogQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        ValidateUserId(userId);

        if (teamId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del equipo no es válido.");
        }

        var membership = await teamRepository.GetMembershipAsync(
            teamId,
            userId,
            cancellationToken);

        if (membership is null)
        {
            throw new NotFoundException("El equipo no existe.");
        }

        if (membership.Role != TeamRole.Admin)
        {
            throw new ForbiddenException(
                "Solo un administrador del equipo puede consultar la auditoría.");
        }

        ValidateQuery(query);

        var (items, totalCount) = await auditLogRepository.GetPagedByTeamAsync(
            teamId,
            query,
            cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)query.PageSize);

        return new PagedResponse<AuditLogResponse>(
            Items: items.Select(MapToResponse).ToList(),
            Page: query.Page,
            PageSize: query.PageSize,
            TotalCount: totalCount,
            TotalPages: totalPages);
    }

    private static void ValidateQuery(AuditLogQuery query)
    {
        if (query.Page < 1)
        {
            throw new ValidationException(
                "La página debe ser mayor o igual a 1.");
        }

        if (query.PageSize < 1 || query.PageSize > 100)
        {
            throw new ValidationException(
                "El tamaño de página debe estar entre 1 y 100.");
        }

        if (query.Action.HasValue && !Enum.IsDefined(query.Action.Value))
        {
            throw new ValidationException(
                "La acción de auditoría no es válida.");
        }

        if (query.ActorUserId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del usuario no es válido.");
        }

        if (query.From.HasValue
            && query.To.HasValue
            && query.From.Value > query.To.Value)
        {
            throw new ValidationException(
                "La fecha inicial no puede ser posterior a la fecha final.");
        }
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del usuario no es válido.");
        }
    }

    private static AuditLogResponse MapToResponse(AuditLogEntry entry)
    {
        var actor = entry.Actor;

        return new AuditLogResponse(
            Id: entry.Id,
            TeamId: entry.TeamId,
            ActorUserId: entry.ActorUserId,
            ActorName: actor?.FullName?.FullName ?? actor?.Email.Value,
            Action: entry.Action,
            EntityType: entry.EntityType,
            EntityId: entry.EntityId,
            Description: entry.Description,
            Metadata: entry.Metadata,
            CreatedAt: entry.CreatedAt);
    }
}
