using System.Net.Http;
using System.Net.Http.Json;

namespace Nibble;

/// <summary>
/// Downloads daily rates from frankfurter.dev, which is free and needs no key.
/// It always asks for the same list, so nothing about the user is sent.
/// </summary>
public static class ExchangeRateService
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(10) };

    private static readonly string Address = "https://api.frankfurter.dev/v2/rates?base=EUR&quotes=" +
        string.Join(",", Currency.All.Select(c => c.Code).Where(code => code != "EUR"));

    private record Row(string Quote, decimal Rate);

    public static async Task<Dictionary<string, decimal>> DownloadAsync()
    {
        var rows = await Client.GetFromJsonAsync<List<Row>>(Address) ?? [];

        // Keeps only sensible rates for currencies Nibble knows.
        var rates = new Dictionary<string, decimal>();
        foreach (var row in rows.Where(r => r.Rate > 0 && Currency.All.Exists(c => c.Code == r.Quote)))
            rates[row.Quote] = row.Rate;

        return rates.Count > 0 ? rates : throw new HttpRequestException("The rate service sent no usable rates.");
    }
}
