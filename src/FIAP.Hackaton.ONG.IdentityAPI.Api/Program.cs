using System.Text.Json.Serialization;
using FIAP.Hackaton.ONG.IdentityAPI.Api.Configurations;
using FIAP.Hackaton.ONG.IdentityAPI.Api.Handlers;
using FIAP.Hackaton.ONG.IdentityAPI.Api.Security;
using FIAP.Hackaton.ONG.IdentityAPI.Application.Extensions;
using FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Extensions;
using Prometheus;

const string Servico = "identity-api";

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddSwaggerDocumentation(
    "Conexão Solidária — IdentityAPI",
    "Cadastro público de doadores e autenticação JWT via Keycloak, com as roles GestorONG e Doador.");

builder.Services.AddKeycloakAuthentication(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks().AddInfrastructureChecks().ForwardToPrometheus();

var app = builder.Build();

app.UseExceptionHandler();
app.UseHttpMetrics();
app.UseSwaggerDocumentation();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthEndpoints(Servico);
app.MapMetrics();

app.Run();

public partial class Program;
