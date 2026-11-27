using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BaroBackend.Domain.Metagame;

public sealed class ProcessedOperation
{
    private ProcessedOperation() { }

    public Guid Id { get; private set; }
    public Guid PlayerId { get; private set; }

    public string RequestHash { get; private set; } = null!;

    public int StatusCode { get; private set; }
    public string ResponseBody { get; private set; } = null!;
    public string? ResponseLocation { get; private set; } = null;
    public DateTimeOffset CreatedAt { get; set; }

    public static ProcessedOperation Create(
        DateTimeOffset now,
        Guid id,
        Guid playerId,
        int statusCode,
        string requestHash,
        object? responseDto,
        string? responseLocation = null)
    {
        var responseBody = JsonSerializer.Serialize(responseDto);
        return new ProcessedOperation
        {
            CreatedAt = now,
            Id = id,
            PlayerId = playerId,
            StatusCode = statusCode,
            RequestHash = requestHash,
            ResponseBody = responseBody,
            ResponseLocation = responseLocation,
        };
    }

    public static string CalculateRequestHash(string operationName, object[]? operationParameters, object? data)
    {
        var canonicalRequest = JsonSerializer.Serialize(new { operationName, operationParameters, data });

        var bytes = SHA256.HashData(
            Encoding.UTF8.GetBytes(canonicalRequest));

        return Convert.ToHexString(bytes);
    }

    public TDto? DeserializeBody<TDto>()
    {
        return JsonSerializer.Deserialize<TDto>(ResponseBody);
    }
}