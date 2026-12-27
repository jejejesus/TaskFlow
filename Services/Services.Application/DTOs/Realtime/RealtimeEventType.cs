using System.Text.Json.Serialization;

namespace Services.Application.DTOs.Realtime;

[JsonConverter(typeof(JsonStringEnumConverter<RealtimeEventType>))]
public enum RealtimeEventType
{
    /// <summary>La conexión ya recibe avisos. Es siempre el primero.</summary>
    [JsonStringEnumMemberName("ready")]
    Ready,

    /// <summary>Mantiene viva una conexión sin avisos.</summary>
    [JsonStringEnumMemberName("ping")]
    Ping,

    /// <summary>Una tarea se creó, cambió o se eliminó. Sin identificadores, pudieron ser varias.</summary>
    [JsonStringEnumMemberName("task")]
    Task,

    [JsonStringEnumMemberName("comments")]
    Comments,

    [JsonStringEnumMemberName("attachments")]
    Attachments,

    [JsonStringEnumMemberName("followers")]
    Followers,

    /// <summary>Cambió un proyecto, sus estatus o sus listas.</summary>
    [JsonStringEnumMemberName("project")]
    Project,

    /// <summary>Cambiaron las notificaciones de la persona.</summary>
    [JsonStringEnumMemberName("notifications")]
    Notifications,

    /// <summary>La persona entró a un equipo, salió de él o cambió de rol.</summary>
    [JsonStringEnumMemberName("access")]
    Access
}
