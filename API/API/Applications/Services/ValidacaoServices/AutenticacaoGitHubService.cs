using API.Exceptions;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace API.Applications.Services.ValidacaoServices
{
    public class AutenticacaoGitHubService
    {
        private readonly IConfiguration _config;
        private readonly HttpClient _httpClient;

        public AutenticacaoGitHubService(IConfiguration config, HttpClient httpClient)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config)); ;
            _httpClient = httpClient;
        }

        public async Task<string> ObterEmailVerificadoAsync(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("O código do GitHub é obrigatório.");
        }

        var clientId = ObterConfiguracao("GitHub:ClientId");
        var clientSecret = ObterConfiguracao("GitHub:ClientSecret");

        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
        {
            throw new InvalidOperationException(
                "O login com GitHub não está configurado no backend.");
        }

        var tokenRequest = new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["client_secret"] = clientSecret,
            ["code"] = code
        };

        var redirectUri = ObterConfiguracao("GitHub:RedirectUri");
        if (!string.IsNullOrWhiteSpace(redirectUri))
        {
            tokenRequest["redirect_uri"] = redirectUri;
        }

        using var tokenHttpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "https://github.com/login/oauth/access_token")
        {
            Content = new FormUrlEncodedContent(tokenRequest)
        };

        tokenHttpRequest.Headers.Accept.ParseAdd("application/json");

        using var tokenResponse = await _httpClient.SendAsync(tokenHttpRequest);

        if (!tokenResponse.IsSuccessStatusCode)
        {
            throw new DomainException("Não foi possível validar o código do GitHub.");
        }

        var tokenBody = await tokenResponse.Content.ReadAsStringAsync();
        var tokenPayload = LerRespostaDoToken(tokenBody);

        if (string.IsNullOrWhiteSpace(tokenPayload?.AccessToken))
        {
            throw new DomainException("O código do GitHub é inválido ou expirou.");
        }

        var email = await ObterEmailVerificadoDaContaAsync(tokenPayload.AccessToken);
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainException(
                "Sua conta do GitHub não possui um e-mail público ou verificado disponível.");
        }

        return email;
    }

    private static GitHubTokenResponse? LerRespostaDoToken(string responseBody)
    {
        try
        {
            var jsonResponse = JsonSerializer.Deserialize<GitHubTokenResponse>(responseBody);
            if (!string.IsNullOrWhiteSpace(jsonResponse?.AccessToken))
            {
                return jsonResponse;
            }
        }
        catch (JsonException)
        {
            // Algumas configurações do GitHub retornam form-urlencoded.
        }

        var accessToken = responseBody
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .Where(parts => parts.Length == 2)
            .Where(parts => Uri.UnescapeDataString(parts[0]) == "access_token")
            .Select(parts => Uri.UnescapeDataString(parts[1]))
            .FirstOrDefault();

        return string.IsNullOrWhiteSpace(accessToken)
            ? null
            : new GitHubTokenResponse(accessToken);
    }

    private async Task<string?> ObterEmailVerificadoDaContaAsync(string accessToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "https://api.github.com/user/emails");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.UserAgent.ParseAdd("SkaL4ble");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");

        using var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var emails = await response.Content
            .ReadFromJsonAsync<List<GitHubEmailResponse>>();

        return emails?
            .Where(item => item.Verified && !string.IsNullOrWhiteSpace(item.Email))
            .OrderByDescending(item => item.Primary)
            .Select(item => item.Email.Trim().ToLowerInvariant())
            .FirstOrDefault();
    }

    private string? ObterConfiguracao(string configKey)
    {
        return _config[configKey];
    }

    private sealed record GitHubTokenResponse(
        [property: JsonPropertyName("access_token")] string? AccessToken);

    private sealed record GitHubEmailResponse(
        [property: JsonPropertyName("email")] string Email,
        [property: JsonPropertyName("primary")] bool Primary,
        [property: JsonPropertyName("verified")] bool Verified);
    }
}
