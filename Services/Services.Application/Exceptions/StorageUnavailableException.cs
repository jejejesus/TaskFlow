namespace Services.Application.Exceptions;

/// <summary>El disco o el bucket no respondió; la persona puede reintentar.</summary>
public sealed class StorageUnavailableException(Exception innerException)
    : Exception(
        "El almacenamiento de archivos no está disponible. Inténtalo más tarde.",
        innerException);
