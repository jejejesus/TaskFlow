namespace Services.Application.Exceptions;

/// <summary>El correo no se puede entregar a esa dirección, y reintentarlo no sirve.</summary>
public sealed class EmailRejectedException(Exception innerException)
    : Exception(
        "La dirección no es válida o el servidor de correo la rechazó.",
        innerException);
