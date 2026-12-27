namespace Services.Domain.Enums;

/// <summary>Razones por las que una persona empieza a seguir una tarea de forma automática.</summary>
[Flags]
public enum FollowReasons
{
    None = 0,
    Creator = 1,
    Assignee = 2,
    Commenter = 4
}
