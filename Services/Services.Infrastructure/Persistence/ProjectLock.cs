using Microsoft.EntityFrameworkCore;

namespace Services.Infrastructure.Persistence;

public static class ProjectLock
{
    /// <summary>
    /// Ejecuta la acción en una transacción que bloquea el proyecto, para que nadie más cambie su
    /// configuración mientras tanto. Si la acción falla, no se guarda nada.
    /// </summary>
    public static async Task<T> RunExclusiveAsync<T>(
        this AppDbContext dbContext,
        Guid projectId,
        Func<Task<T>> action,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Sin KEY, para no detener a quien crea o mueve tareas del proyecto.
        await dbContext.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Projects" WHERE "Id" = {projectId} FOR NO KEY UPDATE""",
            cancellationToken);

        var result = await action();

        await transaction.CommitAsync(cancellationToken);

        return result;
    }
}
