using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SmartMicApplication.Models;

namespace SmartMicApplication.Controllers;

[ApiController]
[Route("api/geo")]
public class GeoController(IHttpClientFactory http) : ControllerBase
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DateTime lastCall = DateTime.MinValue;

    [HttpGet("search")]
    public async Task<ActionResult<List<GeoPlaceDto>>> Search([FromQuery] string? q, [FromQuery] string? city)
    {
        var query = (q ?? "").Trim();
        if (query.Length < 3) return new List<GeoPlaceDto>();

        var cityPart = (city ?? "").Trim();
        var full = string.IsNullOrWhiteSpace(cityPart) ? $"{query}, Azərbaycan" : $"{query}, {cityPart}, Azərbaycan";
        var url = "search?format=jsonv2&addressdetails=1&limit=6&countrycodes=az&accept-language=az&q=" + Uri.EscapeDataString(full);
        var json = await GetJson(url);
        if (json is null) return StatusCode(502, new { message = "Ünvan axtarışı alınmadı" });

        var places = new List<GeoPlaceDto>();
        foreach (var item in json.Value.EnumerateArray())
        {
            var place = ReadPlace(item);
            if (place is not null) places.Add(place);
        }
        return places;
    }

    [HttpGet("reverse")]
    public async Task<ActionResult<GeoPlaceDto>> Reverse([FromQuery] double lat, [FromQuery] double lon)
    {
        if (lat is < -90 or > 90 || lon is < -180 or > 180)
            return BadRequest(new { message = "Koordinat yanlışdır" });

        var url = string.Create(CultureInfo.InvariantCulture,
            $"reverse?format=jsonv2&addressdetails=1&accept-language=az&lat={lat}&lon={lon}");
        var json = await GetJson(url);
        if (json is null) return StatusCode(502, new { message = "Xəritə ünvanı alınmadı" });
        var place = ReadPlace(json.Value);
        if (place is null) return NotFound(new { message = "Bu nöqtə üçün ünvan tapılmadı" });
        return place;
    }

    private async Task<JsonElement?> GetJson(string path)
    {
        await Gate.WaitAsync();
        try
        {
            var wait = TimeSpan.FromMilliseconds(1100) - (DateTime.UtcNow - lastCall);
            if (wait > TimeSpan.Zero) await Task.Delay(wait);
            lastCall = DateTime.UtcNow;

            var client = http.CreateClient("nominatim");
            using var response = await client.GetAsync(path);
            if (!response.IsSuccessStatusCode) return null;
            await using var stream = await response.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);
            return doc.RootElement.Clone();
        }
        catch
        {
            return null;
        }
        finally
        {
            Gate.Release();
        }
    }

    private static GeoPlaceDto? ReadPlace(JsonElement item)
    {
        if (!TryCoord(item, "lat", out var lat) || !TryCoord(item, "lon", out var lon))
            return null;

        var label = Clip(item.TryGetProperty("display_name", out var display) ? display.GetString() : null);
        if (string.IsNullOrWhiteSpace(label)) return null;

        string? city = null;
        if (item.TryGetProperty("address", out var address) && address.ValueKind == JsonValueKind.Object)
        {
            city = First(address, "city", "town", "village", "municipality");
        }

        return new GeoPlaceDto(label, Clip(label), city, lat, lon);
    }

    private static bool TryCoord(JsonElement item, string name, out double value)
    {
        value = 0;
        if (!item.TryGetProperty(name, out var raw)) return false;
        if (raw.ValueKind == JsonValueKind.Number) return raw.TryGetDouble(out value);
        return double.TryParse(raw.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static string? First(JsonElement address, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (address.TryGetProperty(key, out var value))
            {
                var text = value.GetString();
                if (!string.IsNullOrWhiteSpace(text)) return text;
            }
        }
        return null;
    }

    private static string Clip(string? value)
    {
        var text = (value ?? "").Trim();
        return text.Length <= 300 ? text : text[..300];
    }
}
