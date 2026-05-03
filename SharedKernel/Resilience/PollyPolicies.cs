using System;
using System.Net.Http;
using System.Net;
using Polly;
using Polly.Timeout;

namespace SharedKernel.Resilience;

public static class PollyPolicies
{
    /// <summary>
    /// Retry policy: Retries 3 times with exponential backoff (2, 4, 8 seconds).
    /// Handles transient HTTP errors, 408 (Timeout), and 5xx status codes.
    /// </summary>
    public static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return Policy<HttpResponseMessage>
            .Handle<HttpRequestException>()
            .Or<TimeoutRejectedException>()
            .OrResult(msg =>
                msg.StatusCode == HttpStatusCode.RequestTimeout ||
                msg.StatusCode == HttpStatusCode.TooManyRequests ||
                (int)msg.StatusCode >= 500)
            .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
    }

    /// <summary>
    /// Circuit Breaker policy: Breaks the circuit after 5 consecutive failures for 30 seconds.
    /// Prevents cascading failures when a downstream service is struggling.
    /// </summary>
    public static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
    {
        return Policy<HttpResponseMessage>
            .Handle<HttpRequestException>()
            .Or<TimeoutRejectedException>()
            .OrResult(msg =>
                msg.StatusCode == HttpStatusCode.RequestTimeout ||
                msg.StatusCode == HttpStatusCode.TooManyRequests ||
                (int)msg.StatusCode >= 500)
            .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));
    }

    /// <summary>
    /// Timeout policy: Ensures a call doesn't wait indefinitely.
    /// Throws TimeoutRejectedException after the specified duration.
    /// </summary>
    public static IAsyncPolicy<HttpResponseMessage> GetTimeoutPolicy(int seconds = 10)
    {
        return Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(seconds));
    }
}
