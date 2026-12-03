using System.Text.Json;
using System.Text.Json.Serialization;

namespace Services.Application.DTOs;

/// <summary>
/// Representa un campo que puede estar ausente (no enviado), enviado con
/// valor, o enviado explícitamente como null. Se usa en PATCH para
/// distinguir "no cambiar" de "borrar".
/// </summary>
[JsonConverter(typeof(OptionalJsonConverterFactory))]
public readonly struct Optional<T>
{
    public bool HasValue { get; }

    public T Value { get; }

    public Optional(T value)
    {
        HasValue = true;
        Value = value;
    }

    public static Optional<T> None => default;

    public static Optional<T> Some(T value) => new(value);

    public T GetValueOrDefault(T fallback) => HasValue ? Value : fallback;

    public override string ToString() => HasValue ? $"{Value}" : "<not-set>";
}

public sealed class OptionalJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
    {
        return typeToConvert.IsGenericType
            && typeToConvert.GetGenericTypeDefinition() == typeof(Optional<>);
    }

    public override JsonConverter CreateConverter(
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        var innerType = typeToConvert.GetGenericArguments()[0];

        var converterType = typeof(OptionalJsonConverter<>).MakeGenericType(innerType);

        return (JsonConverter)Activator.CreateInstance(converterType)!;
    }

    private sealed class OptionalJsonConverter<TValue>
        : JsonConverter<Optional<TValue>>
    {
        public override Optional<TValue> Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            // System.Text.Json no invoca al converter si la propiedad está
            // ausente; si llegamos aquí, el campo está presente.
            if (reader.TokenType == JsonTokenType.Null)
            {
                return new Optional<TValue>(default!);
            }

            var value = JsonSerializer.Deserialize<TValue>(ref reader, options);

            return new Optional<TValue>(value!);
        }

        public override void Write(
            Utf8JsonWriter writer,
            Optional<TValue> value,
            JsonSerializerOptions options)
        {
            if (!value.HasValue)
            {
                writer.WriteNullValue();
                return;
            }

            JsonSerializer.Serialize(writer, value.Value, options);
        }
    }
}
