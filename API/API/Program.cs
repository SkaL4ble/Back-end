
using API.Applications.Autenticacao;
using API.Applications.Http;
using API.Applications.Integrations;
using API.Applications.Services.GameficacaoServices;
using API.Applications.Services.GitHubServices;
using API.Applications.Services.MetricasServices;
using API.Applications.Services.ProjetoService.ProjetoService;
using API.Applications.Services.ProjetoService.ProjetoServices;
using API.Applications.Services.ProjetoServices;
using API.Applications.Services.SonarQubeService;
using API.Applications.Services.TecnologiaServices;
using API.Applications.Services.TicketService.TicketService;
using API.Applications.Services.TicketServices;
using API.Applications.Services.UsuarioServices;
using API.Applications.Services.ValidacaoService;
using API.Applications.Validacoes;
using API.Contexts;
using API.Features.GameficacaoFeature;
using API.Features.SonarQubeFeature;
using API.Interfaces.GameficacaoInterfaces;
using API.Interfaces.IGitHubInterfaces;
using API.Interfaces.MetricaInterfaces;
using API.Interfaces.ProjetoInterfaces;
using API.Interfaces.TecnologiaInterfaces;
using API.Interfaces.TicketInterfaces;
using API.Interfaces.UsuarioInterfaces;
using API.Interfaces.ValidacaoInterfaces;
using API.Repositories.GameficacaoRepositorys;
using API.Repositories.MetricaRepositorys;
using API.Repositories.ProjetoRepositorys;
using API.Repositories.TecnologiaRepositorys;
using API.Repositories.TicketRepositorys;
using API.Repositories.UsuarioRepositorys;
using API.Repositories.ValidacaoRepository;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Claims;
using System.Text;

// CARREGA O .env
DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);

// PEGA A CONNECTION STRING DO .env
string connectionString = Environment.GetEnvironmentVariable("CONNECTION_STRING")
    ?? throw new InvalidOperationException("CONNECTION_STRING não definida no .env");

builder.Services.AddDbContext<SkaL4bleContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddControllers();

string jwtKey = Environment.GetEnvironmentVariable("JWT_KEY")
    ?? throw new InvalidOperationException("JWT_KEY não definida no .env");
string jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER")
    ?? throw new InvalidOperationException("JWT_ISSUER não definida no .env");
string jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE")
    ?? throw new InvalidOperationException("JWT_AUDIENCE não definida no .env");

if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "JWT_KEY precisa ter pelo menos 32 bytes.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();


builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });

    options.AddPolicy("CorsPolicy", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// ======================= SWAGGER =======================
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Digite o token JWT."
    });

    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });

    // Permite adicionar comentários de documentação aos métodos da API,
    // exibindo descrições e respostas no Swagger.
    // Configura o Swagger para ler os comentários XML gerados pelo projeto.
    // No .csproj, GenerateDocumentationFile habilita a geração do XML.
    // NoWarn 1591 desativa avisos sobre métodos sem comentários de documentação.
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);

    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
});

// ======================= VALIDACOES ======================
builder.Services.AddScoped<IValidacoesRepository, ValidacoesRepository>();
builder.Services.AddScoped<ValidacoesGerais>();

// ======================= PROJETOS =======================
builder.Services.AddScoped<IProjetoRepository, ProjetoRepository>();
builder.Services.AddScoped<ProjetoService>();
builder.Services.AddScoped<IDocumentacaoProjetoRepository, DocumentacaoProjetoRepository>();
builder.Services.AddScoped<DocumentacaoService>();

// ======================= CARGOS =======================
builder.Services.AddScoped<ICargoRepository, CargoRepository>();
builder.Services.AddScoped<CargoService>();

// ======================= ATUAÇÕES =======================
builder.Services.AddScoped<IAtuacaoRepository, AtuacaoRepository>();
builder.Services.AddScoped<AtuacaoService>();

// ======================= TECNOLOGIAS =======================
builder.Services.AddScoped<ITecnologiaRepository, TecnologiaRepository>();
builder.Services.AddScoped<TecnologiaService>();

// ======================= TIPOS DE PROJETO =======================
builder.Services.AddScoped<ITipoProjetoRepository, TipoProjetoRepository>();
builder.Services.AddScoped<TipoProjetoService>();

// ======================= STATUS DE PROJETO =======================
builder.Services.AddScoped<IStatusProjetoRepository, StatusProjetoRepository>();
builder.Services.AddScoped<StatusProjetoService>();

// ======================= TIPOS DE TICKET =======================
builder.Services.AddScoped<ITipoTicketRepository, TipoTicketRepository>();
builder.Services.AddScoped<TipoTicketService>();

// ======================= STATUS DE TICKET =======================
builder.Services.AddScoped<IStatusTicketRepository, StatusTicketRepository>();
builder.Services.AddScoped<StatusTicketService>();

// ======================= TICKETS =======================
builder.Services.AddScoped<ITicketRepository, TicketRepository>();
builder.Services.AddScoped<TicketService>();

// ======================= USUÁRIOS =======================
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<UsuarioService>();

// ======================= TIPOS DE USUÁRIO =======================
builder.Services.AddScoped<ITipoUsuarioRepository, TipoUsuarioRepository>();
builder.Services.AddScoped<TipoUsuarioService>();


// ======================= AUTENTICAÇÃO =======================
builder.Services.AddScoped<GeradorTokenJwt>();
builder.Services.AddScoped<GeradorTokenRecuperacaoSenha>();
builder.Services.AddScoped<AutenticacaoService>();
builder.Services.AddScoped<ITokenRedefinicaoSenhaRepository, TokenRedefinicaoSenhaRepository>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddHttpClient();


// ======================= MÉTRICAS =======================
builder.Services.AddScoped<IMetricaRepository, MetricaRepository>();
builder.Services.AddScoped<MetricasService>();

// ======================= GAMIFICAÇÃO =======================
builder.Services.AddScoped<IGameficacaoRepository, GameficacaoRepository>();
builder.Services.AddScoped<GameficacaoService>();
builder.Services.AddScoped<CriarRecomendacaoTreinamento>();

// ======================= SONARQUBE =======================
builder.Services.AddDataProtection();
builder.Services.AddScoped<IProjetoSonarRepository, ProjetoSonarRepository>();
builder.Services.AddScoped<ProjetoSonarService>();
builder.Services.AddScoped<SonarService>();
builder.Services.AddHttpClient<SonarQubeHttpClient>();
builder.Services.AddScoped<CriptografiaService>();

// ====================== GITHUB ===========================
builder.Services.AddScoped<AutenticacaoGitHubService>();
builder.Services.AddHttpClient<GitHubHttpClient>();
builder.Services.AddScoped<GithubService>();
builder.Services.AddHttpClient<IGitHubLanguagesClient, GitHubLanguagesClient>((sp, client) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var token = config["GitHub:Token"];
    var userAgent = config["GitHub:UserAgent"] ?? "SkaL4ble-Backend/1.0";

    client.BaseAddress = new Uri("https://api.github.com/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
    client.DefaultRequestHeaders.Accept.Add(
        new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

    if (!string.IsNullOrWhiteSpace(token))
    {
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }
});



builder.Services.AddOpenApi();



var app = builder.Build();

// ======================= CANCELAMENTO DE CLIENTE =======================
// Quando o navegador fecha/abandona a requisição, o token de cancelamento
// é acionado. Se a consulta ainda não começou, o EF lança
// OperationCanceledException; se já está em execução no SQL Server, o
// SqlClient reporta o cancelamento (Attention) como SqlException com a
// mensagem "Operação cancelada pelo usuário". Nenhum dos dois é erro da API:
// não há mais ninguém para receber a resposta.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
    {
    }
    catch (SqlException) when (context.RequestAborted.IsCancellationRequested)
    {
    }
    catch (DbUpdateException ex) when (context.RequestAborted.IsCancellationRequested && ex.InnerException is SqlException)
    {
    }
});


// ======================= PIPELINE HTTP =======================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}


app.UseCors("CorsPolicy");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
