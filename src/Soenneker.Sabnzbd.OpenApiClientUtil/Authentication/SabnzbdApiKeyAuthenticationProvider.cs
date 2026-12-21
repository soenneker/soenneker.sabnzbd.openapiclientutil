using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Authentication;

namespace Soenneker.Sabnzbd.OpenApiClientUtil.Authentication;

/// <summary>
/// Adds a SABnzbd API key to Kiota requests as the <c>apikey</c> query parameter.
/// </summary>
public sealed class SabnzbdApiKeyAuthenticationProvider : IAuthenticationProvider
{
    private readonly string _apiKeyParameter;
    private readonly string _allowedScheme;
    private readonly string _allowedAuthority;

    public SabnzbdApiKeyAuthenticationProvider(string apiKey, Uri baseAddress)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        ArgumentNullException.ThrowIfNull(baseAddress);

        _apiKeyParameter = $"apikey={Uri.EscapeDataString(apiKey)}";
        _allowedScheme = baseAddress.Scheme;
        _allowedAuthority = baseAddress.Authority;
    }

    /// <summary>
    /// Authenticates request Async for the Sabnzbd API Key Authentication Provider.
    /// </summary>
    /// <param name="request">request that defines the request to send.</param>
    /// <param name="additionalAuthenticationContext">additional Authentication Context to process.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>A task that completes when the authenticate request async operation is complete.</returns>
    public Task AuthenticateRequestAsync(RequestInformation request, Dictionary<string, object>? additionalAuthenticationContext = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Uri uri = request.URI;

        if (!string.Equals(uri.Scheme, _allowedScheme, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(uri.Authority, _allowedAuthority, StringComparison.OrdinalIgnoreCase))
            return Task.CompletedTask;

        if ((uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && uri.UserInfo.Length == 0)
        {
            ReadOnlySpan<char> absolute = uri.AbsoluteUri;
            int fragment = absolute.IndexOf('#');
            ReadOnlySpan<char> address = fragment < 0 ? absolute : absolute[..fragment];
            int queryStart = address.IndexOf('?');
            if (queryStart < 0 || queryStart == address.Length - 1 || address[queryStart + 1] != '?')
            {
                bool hasQuery = queryStart >= 0 && queryStart < address.Length - 1;
                ReadOnlySpan<char> prefix = hasQuery ? address : address.TrimEnd('?');
                request.URI = new Uri(string.Concat(prefix, hasQuery ? "&" : "?", _apiKeyParameter, absolute[address.Length..]));
                return Task.CompletedTask;
            }
        }

        var builder = new UriBuilder(uri);
        string query = uri.Query.TrimStart('?');

        builder.Query = string.IsNullOrEmpty(query) ? _apiKeyParameter : $"{query}&{_apiKeyParameter}";
        request.URI = builder.Uri;

        return Task.CompletedTask;
    }
}
