using API.Exceptions;
using System.Net.Http.Headers;
using System.Text.Json;

namespace API.Applications.Integrations
{
    public abstract class ClienteHttpBase
    {
        protected readonly HttpClient Http;

        // Nome usado nas mensagens de erro (ex.: "SonarQube", "GitHub")
        protected abstract string NomeSistema { get; }

        protected ClienteHttpBase(HttpClient http) => Http = http;

        protected Task<JsonDocument> GetAsync(string caminho, string? token = null) =>
            EnviarAsync(new HttpRequestMessage(HttpMethod.Get, caminho), token);

        protected Task<JsonDocument> PostAsync(string caminho, Dictionary<string, string> campos, string? token = null) =>
            EnviarAsync(new HttpRequestMessage(HttpMethod.Post, caminho)
            {
                Content = new FormUrlEncodedContent(campos)
            }, token);

        private async Task<JsonDocument> EnviarAsync(HttpRequestMessage requisicao, string? token)
        {
            if (!string.IsNullOrWhiteSpace(token))
                requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            try
            {
                var resposta = await Http.SendAsync(requisicao);
                return await LerRespostaAsync(resposta);
            }
            catch (HttpRequestException)
            {
                throw new DomainException($"Não foi possível conectar ao {NomeSistema}");
            }
        }

        private async Task<JsonDocument> LerRespostaAsync(HttpResponseMessage resposta)
        {
            var corpo = await resposta.Content.ReadAsStringAsync();

            if (!resposta.IsSuccessStatusCode)
                throw new DomainException($"{NomeSistema}: {ExtrairErro(corpo)}");

            return JsonDocument.Parse(string.IsNullOrWhiteSpace(corpo) ? "{}" : corpo);
        }

        // Cada sistema devolve o erro num formato diferente
        protected abstract string ExtrairErro(string corpo);
    }
}
