using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;

namespace CortexAI.Service.Controllers;

public record ChatRequest(string message);
public record ChatResponse(string response);

[ApiController]
[Route("api/chat")]
public class AiController : ControllerBase
{
    // 👇👇👇 COLE SUA CHAVE DO GOOGLE AQUI DENTRO DAS ASPAS 👇👇👇
    private const string ApiKey = "AIzaSyA3AcHcLJcj3uir_qYAR6beVLY0CTWIUIk"; 
    private const string GoogleApiUrl = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent?key={ApiKey}";

    private readonly HttpClient _httpClient;

    public AiController(IHttpClientFactory httpClientFactory)
    {
        _httpClient = httpClientFactory.CreateClient();
    }

    [HttpPost("ask")]
    public async Task<IActionResult> Ask([FromBody] ChatRequest request)
    {
        try
        {
            // --- AQUI ESTÁ O SEGREDO (O PROMPT DE COMANDO) ---
            string regrasDaIa = @"
                Você é a 'CortexIA', uma assistente virtual de suporte técnico nível 1.
                
                SUAS REGRAS ABSOLUTAS:
                1. Você SÓ DEVE responder perguntas sobre Tecnologia, Computadores, Internet, Impressoras e Sistemas.
                2. Se o usuário perguntar sobre qualquer outro assunto (culinária, política, vida pessoal, etc), peça desculpas e diga: 'Sou programada apenas para resolver problemas técnicos.'
                3. Seja curta, objetiva e educada.
                
                REGRA DE TRANSFERÊNCIA PARA TÉCNICO:
                Se o usuário estiver muito irritado, xingando, OU se o problema for muito difícil e você não souber resolver, sua resposta deve ser EXATAMENTE a seguinte frase:
                '[TRANSFERIR_TECNICO]'
            ";

            // Monta a mensagem enviando as regras + a pergunta do usuário
            var payload = new
            {
                contents = new[]
                {
                    new {
                        parts = new[]
                        {
                            new { text = regrasDaIa + "\n\nPergunta do usuário: " + request.message }
                        }
                    }
                }
            };

            var jsonContent = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(GoogleApiUrl, jsonContent);
            var responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode) return StatusCode((int)response.StatusCode, "Erro Google: " + responseString);

            using var doc = JsonDocument.Parse(responseString);
            var respostaDaIA = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();

            // --- TRUQUE FINAL: SIMULAR A TRANSFERÊNCIA ---
            // Se a IA decidiu transferir, a gente muda o texto aqui no código para parecer real
            if (respostaDaIA.Contains("[TRANSFERIR_TECNICO]"))
            {
                // Aqui você poderia sortear um nome, mas vamos fixar um para teste
                respostaDaIA = "Entendi que o caso é complexo. Estou transferindo seu atendimento para o técnico sênior **João Silva** que está disponível agora. Aguarde um momento...";
            }

            return Ok(new ChatResponse(respostaDaIA));
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Erro interno: {ex.Message}");
        }
    }
}