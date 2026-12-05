# PayFlow API

API REST para criação, consulta e gerenciamento de pagamentos, desenvolvida como parte do processo seletivo para a vaga de **Desenvolvedor Back-End Jr.**

O projeto tem como objetivo oferecer uma solução para gerenciamento de transações financeiras, integrando uma aplicação ASP.NET Core a um gateway de pagamentos em ambiente Sandbox.

## Tecnologias utilizadas

- **C#** — linguagem de programação.
- **.NET 11 / ASP.NET Core** — desenvolvimento da API REST.
- **Entity Framework Core** — mapeamento objeto-relacional e persistência.
- **SQLite** — banco de dados relacional.
- **Swagger / OpenAPI** — documentação e testes dos endpoints.
- **xUnit** — testes automatizados.
- **Juntos Se Faz** — integração com gateway de pagamentos em ambiente Sandbox.

## Arquitetura

O projeto utiliza uma organização em camadas para separar responsabilidades e facilitar a manutenção e evolução da aplicação.

```text
PayFlow/
│
├── PayFlow.API/
│   ├── Controllers/
│   ├── Middleware/
│   └── Program.cs
│
├── PayFlow.Application/
│   ├── DTOs/
│   ├── Exceptions/
│   ├── Interfaces/
│   └── Services/
│
├── PayFlow.Domain/
│   ├── Entities/
│   └── Enums/
│
├── PayFlow.Infrastructure/
│   ├── Data/
│   ├── Migrations/
│   ├── Repositories/
│   └── Gateways/
│
└── tests/
    ├── Fakes/
    └── Services/
```

### Responsabilidades das camadas

- **API:** disponibiliza os endpoints HTTP, recebe requisições e retorna respostas.
- **Application:** concentra as regras de aplicação, serviços, contratos e DTOs.
- **Domain:** contém as entidades e os conceitos centrais do domínio de pagamentos.
- **Infrastructure:** implementa a persistência de dados e a comunicação com o gateway externo.
- **Tests:** contém os testes automatizados dos serviços.

## Funcionalidades

- Criação de pagamentos.
- Consulta de pagamento por identificador.
- Listagem de pagamentos.
- Filtragem por status e referência do pedido.
- Atualização do status de pagamentos.
- Integração com gateway externo em ambiente Sandbox.
- Persistência das transações no SQLite.
- Validação dos dados recebidos.
- Tratamento centralizado de exceções.
- Controle de idempotência na criação de pagamentos.

### Status de pagamento

A aplicação trabalha com os seguintes estados:

| Status | Descrição |
|---|---|
| Pending | Pagamento pendente de confirmação. |
| Approved | Pagamento aprovado. |
| Declined | Pagamento recusado. |
| Failed | Falha no processamento. |
| Cancelled | Pagamento cancelado. |
| Refunded | Pagamento reembolsado. |

As transições de status são validadas pela aplicação antes de solicitar a atualização ao gateway.

## Requisitos para execução

Antes de executar o projeto, é necessário possuir:

- .NET SDK 11.
- Git.
- Visual Studio, Visual Studio Code ou outra IDE compatível.

## Como executar o projeto

### 1. Clonar o repositório

```bash
git clone https://github.com/leonardosouzaaires4-crypto/PayFlow.git
```

Entre na pasta:

```bash
cd PayFlow
```

### 2. Restaurar as dependências

```bash
dotnet restore
```

### 3. Configurar o token do gateway

O projeto utiliza configuração externa para armazenar a credencial de acesso ao gateway.

Inicialize o User Secrets:

```bash
dotnet user-secrets init --project ./PayFlow.API
```

Configure o token:

```bash
dotnet user-secrets set "Gateway:Token" "SEU_TOKEN_SANDBOX" --project ./PayFlow.API
```

**Importante:** utilize sua própria credencial de Sandbox. Não compartilhe tokens ou credenciais no repositório.

### 4. Aplicar as migrations

Para criar ou atualizar o banco de dados SQLite:

```bash
dotnet ef database update --project PayFlow.Infrastructure --startup-project PayFlow.API
```

Caso o comando `dotnet ef` não esteja disponível, instale a ferramenta:

```bash
dotnet tool install --global dotnet-ef
```

### 5. Executar a API

```bash
dotnet run --project PayFlow.API
```

A aplicação estará disponível no endereço informado pelo terminal.

### 6. Acessar o Swagger

Com a aplicação em execução, acesse:

```text
https://localhost:PORTA/swagger
```

Substitua `PORTA` pela porta HTTPS exibida no terminal.

O Swagger permite visualizar a documentação e executar as requisições disponíveis.

## Endpoints disponíveis

Base: `/api/payments`

| Método | Endpoint | Descrição |
|---|---|---|
| POST | `/api/payments` | Cria um pagamento. |
| GET | `/api/payments` | Lista os pagamentos. |
| GET | `/api/payments/{id}` | Consulta um pagamento. |
| POST | `/api/payments/{id}/approve` | Aprova um pagamento. |
| POST | `/api/payments/{id}/decline` | Recusa um pagamento. |
| POST | `/api/payments/{id}/cancel` | Cancela um pagamento. |
| POST | `/api/payments/{id}/refund` | Solicita reembolso. |

### Filtros disponíveis

O endpoint de listagem permite filtrar os pagamentos por status e referência:

```http
GET /api/payments?status=Pending
```

```http
GET /api/payments?reference=PEDIDO-001
```

Os filtros também podem ser utilizados em conjunto.

## Exemplo de criação de pagamento

**Requisição:**

```http
POST /api/payments
Content-Type: application/json
Idempotency-Key: pedido-001-tentativa-01
```

```json
{
  "amount": 25.90,
  "currency": "BRL",
  "method": "pix",
  "reference": "PEDIDO-001"
}
```

**Resposta esperada — HTTP 201 Created:**

```json
{
  "id": "UUID-DO-PAGAMENTO",
  "amount": 25.90,
  "currency": "BRL",
  "method": "pix",
  "reference": "PEDIDO-001",
  "status": "Pending",
  "gatewayPaymentId": "IDENTIFICADOR-DO-GATEWAY",
  "createdAt": "2026-12-04T22:00:00+00:00"
}
```

Os identificadores e datas acima são ilustrativos.

## Idempotência

A criação de pagamentos utiliza o cabeçalho `Idempotency-Key` para evitar o processamento duplicado de uma mesma solicitação.

O comportamento implementado é:

- **Mesma chave e mesmos dados:** retorna o pagamento já existente, sem solicitar uma nova cobrança ao gateway.
- **Mesma chave e dados diferentes:** retorna HTTP 409 Conflict.
- **Chave não informada:** retorna HTTP 400 Bad Request.
- **Chave inédita:** permite iniciar a criação de um novo pagamento.

A proteção utiliza um hash SHA-256 dos dados da solicitação e um índice único no banco de dados para a chave de idempotência.

## Tratamento de erros

A aplicação possui middleware centralizado para tratamento de exceções e padronização das respostas HTTP.

Entre os códigos utilizados estão:

| Código HTTP | Situação |
|---|---|
| 200 | Operação realizada com sucesso. |
| 201 | Pagamento criado. |
| 400 | Requisição inválida. |
| 404 | Pagamento não encontrado. |
| 409 | Conflito de estado ou chave de idempotência. |
| 422 | Solicitação rejeitada pelo gateway. |
| 502 | Falha de comunicação ou resultado desconhecido. |
| 504 | Timeout na comunicação com o gateway. |
| 500 | Erro interno inesperado. |

## Testes automatizados

O projeto utiliza xUnit para validar as regras de negócio e o comportamento dos serviços.

Para executar os testes:

```bash
dotnet test
```

Os testes contemplam cenários como:

- Criação de pagamentos.
- Falhas e timeouts do gateway.
- Consulta de pagamentos existentes e inexistentes.
- Atualização de status.
- Validação de transições inválidas.
- Reutilização de chaves de idempotência.
- Rejeição de solicitações com dados diferentes utilizando a mesma chave.

## Banco de dados

O PayFlow utiliza SQLite para armazenar os pagamentos.

O Entity Framework Core é responsável pelo mapeamento das entidades e gerenciamento das migrations.

As informações persistidas incluem identificador do pagamento, valor, moeda, método, referência, status, identificador do gateway e dados de idempotência.

## Uso de inteligência artificial

Durante o desenvolvimento, o ChatGPT foi utilizado como ferramenta de apoio para:

- Estudo e discussão de arquitetura e organização em camadas.
- Apoio na implementação de funcionalidades em C# e ASP.NET Core.
- Análise e correção de erros de compilação e execução.
- Apoio na elaboração de testes automatizados.
- Revisão técnica e documentação do projeto.

As implementações foram revisadas e testadas durante o desenvolvimento, com validação do funcionamento da API, dos testes automatizados e da integração com o gateway em ambiente Sandbox.

## Autor

Desenvolvido por **Leonardo Souza Aires** como parte de um desafio técnico para a vaga de Desenvolvedor Back-End Jr.

GitHub: https://github.com/leonardosouzaaires4-crypto

---

**PayFlow API — Gerenciamento de pagamentos com C# e ASP.NET Core.**
