using System.Net.Http.Json;
using System.Text.Json.Serialization;
using APIVideoJuegos.Features.Juegos.DTOS;

namespace APIVideoJuegos.Features.Juegos.Service;

public interface IRawgService
{
    Task<IEnumerable<RawgSearchResultDto>> SearchGamesAsync(string query, CancellationToken ct = default);
    Task<RawgDetailDto?> GetGameDetailsAsync(int rawgId, CancellationToken ct = default);
}

public class RawgService(HttpClient httpClient, IConfiguration configuration) : IRawgService
{
    private const int DefaultPageSize = 6;

    private string GetApiKey()
    {
        var apiKey = configuration["Rawg:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("RAWG API key no configurada en el servidor.");
        }
        return apiKey;
    }

    public async Task<IEnumerable<RawgSearchResultDto>> SearchGamesAsync(string query, CancellationToken ct = default)
    {
        var apiKey = GetApiKey();
        var url = $"games?key={Uri.EscapeDataString(apiKey)}&search={Uri.EscapeDataString(query)}&page_size={DefaultPageSize}";
        var response = await httpClient.GetFromJsonAsync<RawgSearchResponse>(url, ct);

        if (response?.Results is null)
        {
            return [];
        }

        return response.Results.Select(r => new RawgSearchResultDto(
            r.Id,
            r.Name,
            r.Slug,
            r.BackgroundImage,
            r.Released,
            r.Genres?.Select(g => g.Name) ?? []
        ));
    }

    public async Task<RawgDetailDto?> GetGameDetailsAsync(int rawgId, CancellationToken ct = default)
    {
        var apiKey = GetApiKey();
        var url = $"games/{rawgId}?key={Uri.EscapeDataString(apiKey)}";
        var detail = await httpClient.GetFromJsonAsync<RawgDetailResponse>(url, ct);

        if (detail is null)
        {
            return null;
        }

        return new RawgDetailDto(
            detail.Id,
            detail.Name,
            detail.Slug,
            detail.DescriptionRaw,
            detail.BackgroundImage,
            detail.Released,
            detail.Genres?.Select(g => g.Name) ?? []
        );
    }

    private sealed class RawgSearchResponse
    {
        [JsonPropertyName("results")]
        public List<RawgGameItem>? Results { get; set; }
    }

    private sealed class RawgGameItem
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("slug")]
        public string Slug { get; set; } = string.Empty;

        [JsonPropertyName("background_image")]
        public string? BackgroundImage { get; set; }

        [JsonPropertyName("released")]
        public string? Released { get; set; }

        [JsonPropertyName("genres")]
        public List<RawgGenreItem>? Genres { get; set; }
    }

    private sealed class RawgDetailResponse
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("slug")]
        public string Slug { get; set; } = string.Empty;

        [JsonPropertyName("description_raw")]
        public string? DescriptionRaw { get; set; }

        [JsonPropertyName("background_image")]
        public string? BackgroundImage { get; set; }

        [JsonPropertyName("released")]
        public string? Released { get; set; }

        [JsonPropertyName("genres")]
        public List<RawgGenreItem>? Genres { get; set; }
    }

    private sealed class RawgGenreItem
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}
