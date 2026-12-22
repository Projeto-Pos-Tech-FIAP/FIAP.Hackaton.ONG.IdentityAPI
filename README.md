# FIAP.Hackaton.ONG.IdentityAPI

Microsserviço de **identidade** da plataforma **Conexão Solidária**: cadastro público de doadores e autenticação JWT com as roles **GestorONG** e **Doador**, usando o **Keycloak** como provedor de identidade.

## Endpoints

| Método | Rota | Acesso | Descrição |
|---|---|---|---|
| `POST` | `/api/doadores` | Público | Cadastro de doador (`201`) |
| `POST` | `/api/auth/login` | Público | `{ "email", "senha" }` → access token, refresh token e usuário com roles |
| `POST` | `/api/auth/refresh` | Público | Renova o access token |
| `GET` | `/api/doadores/me` | Doador | Perfil do doador logado (CPF mascarado) |
| `GET` | `/api/doadores?pagina=&tamanhoPagina=` | GestorONG | Lista paginada de doadores |
| `GET` | `/health`, `/health/live`, `/metrics` | Infra | MongoDB, RabbitMQ e Keycloak; métricas Prometheus |

Swagger: `http://localhost:5101/swagger`.

## Cadastro de doador (requisito 3)

| Campo | Validação |
|---|---|
| Nome completo | Obrigatório, nome e sobrenome, só letras |
| E-mail | Formato válido, normalizado em minúsculas e **único** (índice único `ux_email` no MongoDB e `duplicateEmailsAllowed=false` no realm) |
| CPF | **Formato** (`000.000.000-00` ou 11 dígitos), **dígitos verificadores** e rejeição de sequências repetidas. **Único** (índice `ux_cpf`) |
| Senha | 8 a 64 caracteres, com letras e números. **Nunca é gravada pela API** |

Fluxo:

1. Valida os value objects (`Cpf`, `Email`, `NomeCompleto`, `Senha`) e verifica se e-mail e CPF já existem.
2. Cria o usuário no Keycloak (Admin API, com a conta de serviço do client `conexao-api`).
3. Atribui a role de realm `Doador`.
4. Grava o perfil (nome, e-mail, CPF) no MongoDB `ong_identity.doadores` **junto com o `DoadorCadastradoEvent` no outbox do documento**, numa única inserção atômica.
5. O `OutboxRelay` publica o evento (`doador.cadastrado`) com confirmação do broker e o remove do outbox. Se o RabbitMQ estiver fora, o evento é publicado quando ele voltar.

Se o passo 3 ou 4 falhar, o usuário criado no Keycloak é **removido (compensação)**, para não sobrar conta sem perfil.

### Sobre o hash da senha

O enunciado cita BCrypt como exemplo. Aqui a senha vai direto da requisição para o Keycloak, que guarda **somente o hash**. A política do realm fixa o algoritmo **Argon2** (`hashAlgorithm(argon2)`), vencedor da Password Hashing Competition e primeira recomendação da OWASP para armazenar senhas, acima de BCrypt. A API não tem tabela de senhas, então não há como vazar senha a partir do MongoDB.

## Tokens

O realm `ConexaoSolidaria` emite tokens RS256 com:

- `roles`: roles de realm (mapper do client), usadas em `[Authorize(Roles = ...)]` nas APIs;
- `aud: conexao-api`: audiência validada por todas as APIs;
- `iss: http://keycloak:8080/realms/ConexaoSolidaria`: o mesmo valor que o Kong usa para validar a assinatura na borda.

O gestor inicial (`gestor@esperancasolidaria.org`) é criado pela importação do realm. A senha vem da variável `KEYCLOAK_GESTOR_PASSWORD`.

## Arquitetura

```
src/
├── ...Domain          Doador, value objects (Cpf, Email, NomeCompleto, Senha), evento, exceções
├── ...Application     DoadorService (cadastro + compensação), AuthService, leitura do access token
├── ...Infrastructure  MongoDB, cliente Keycloak (token de serviço em cache, Admin API, password grant), RabbitMQ, métricas
├── ...Api             Controllers, JWT, Swagger, ProblemDetails, /health, /metrics
└── ...Tests           xUnit + Moq + FluentAssertions
```

## Testes

```bash
dotnet test FIAP.Hackaton.ONG.IdentityAPI.slnx
```

- **54 testes unitários:** CPF (formatos, dígitos, máscara), e-mail, nome, senha, cadastro (duplicidades, compensação no Keycloak, evento no outbox), login (roles do token, credenciais inválidas) e autorização dos controllers.
- **5 testes de integração com MongoDB real** (Testcontainers): doador e evento gravados juntos e publicados pelo relay; e-mail e CPF duplicados barrados pelos índices únicos; **4 cadastros concorrentes com o mesmo e-mail resultam em exatamente 1 gravado**; paginação.

Os testes de integração rodam sempre na CI e são ignorados localmente quando não há Docker.

## Métricas próprias

`conexao_doadores_cadastrados_total`, `conexao_cadastros_recusados_total{motivo}`, `conexao_logins_total{resultado}` e `conexao_eventos_publicados_total{evento}`.

## CI/CD

Pipeline reutilizável do Orchestration: build, testes, imagem Docker (`ghcr.io/projeto-pos-tech-fiap/conexao-identity-api`), scan do Trivy e promoção GitOps.
