using PaymentSystem.Application.Interfaces;
using PaymentSystem.Application.Models.Provider;
using System.Net;
using System.Net.Http.Json;

namespace PaymentSystem.Infrastructure.ProviderClient;

// Typed HttpClient for Service B. Base address, API key, timeouts and retries are
// set up once at registration, nothing is changed per request.
public class FakeProviderService : IPaymentProviderClient
{
    private readonly HttpClient httpClient;

    public FakeProviderService(HttpClient httpClient)
    {
        this.httpClient = httpClient;
    }

    public async Task<ProviderChargeResult> ChargeAsync(ProviderChargeRequest request, CancellationToken cancellationToken = default)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "charges")
        {
            Content = JsonContent.Create(new ChargeRequest
            {
                Reference = request.IdempotencyKey,
                ProviderCode = request.ProviderCode,
                Amount = request.Amount,
                Currency = request.Currency
            })
        };
        // Same key on every retry, so the provider can't charge twice.
        httpRequest.Headers.Add("Idempotency-Key", request.IdempotencyKey);

        using var httpResponse = await httpClient.SendAsync(httpRequest, cancellationToken);

        // A 4xx (other than 408/429) will never work however often we try, so treat it as a decline.
        var statusCode = (int)httpResponse.StatusCode;
        if (statusCode is >= 400 and < 500
            && httpResponse.StatusCode != HttpStatusCode.RequestTimeout
            && httpResponse.StatusCode != HttpStatusCode.TooManyRequests)
        {
            return ProviderChargeResult.Declined($"Provider rejected the request ({statusCode}).");
        }

        // Anything else that isn't a success already went through the retries, so give up here.
        httpResponse.EnsureSuccessStatusCode();

        var response = await httpResponse.Content.ReadFromJsonAsync<ChargeResponse>(cancellationToken)
            ?? throw new InvalidOperationException("Provider returned an empty response.");

        return response.Status == "succeeded"
            ? ProviderChargeResult.Succeeded(response.ChargeId)
            : ProviderChargeResult.Declined(response.FailureReason ?? "Declined by provider", response.ChargeId);
    }
}
