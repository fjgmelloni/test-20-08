# Flowa Orders

Plataforma de envio e controle de ordens que usa FIX 4.4 para calcular a exposição financeira por ativo em tempo real.

> This is a challenge by [Coodesh](https://coodesh.com/)

## Tecnologias

- C# 14 e .NET 10
- ASP.NET Core Minimal APIs e frontend HTML/CSS/JavaScript
- QuickFIX/n com protocolo FIX 4.4
- Entity Framework Core e SQLite
- Redis com StackExchange.Redis
- Swagger/OpenAPI
- xUnit
- Docker e Docker Compose

## Arquitetura

A solução segue Clean Architecture e separa domínio, casos de uso e infraestrutura:

- `Flowa.Orders.Domain`: entidades, validações e política de exposição, sem dependências externas;
- `Flowa.Orders.Application`: comandos CQRS, handler e contratos de persistência;
- `Flowa.Orders.Fix`: mapeamento entre o domínio e mensagens FIX 4.4;
- `OrderAccumulator`: acceptor FIX, regra de aceite/rejeição, persistência SQLite e consulta de exposições;
- `OrderGenerator`: initiator FIX, correlação assíncrona de respostas e interface web.

O SQLite foi escolhido porque o aceite da ordem e a exposição representam dados relacionais que precisam de consistência. Ordens rejeitadas são registradas para auditoria, mas não entram no cálculo.

O Redis implementa um lock distribuído por símbolo. O lock usa `SET NX` com expiração e um script Lua para garantir que somente o proprietário possa liberá-lo. Dessa forma, duas instâncias do Accumulator não calculam simultaneamente a exposição do mesmo ativo.

## Executar com Docker

Pré-requisito: Docker Desktop com Docker Compose.

```bash
docker compose up --build
```

Após a inicialização:

- Interface do OrderGenerator: http://localhost:8080
- Swagger do OrderGenerator: http://localhost:8080/swagger
- Swagger do OrderAccumulator: http://localhost:8081/swagger
- Consulta de exposições: http://localhost:8081/api/exposures

O banco é mantido no volume `accumulator-data` e os dados do Redis no volume `redis-data`. Para encerrar os serviços, use `docker compose down`.

## Executar localmente

Pré-requisitos: SDK .NET 10 e Redis disponível em `localhost:6379`. A forma mais simples de iniciar apenas o Redis é `docker compose up -d redis`.

Em dois terminais, a partir da raiz do repositório:

```bash
dotnet run --project src/OrderAccumulator/OrderAccumulator.Api
```

```bash
dotnet run --project src/OrderGenerator/OrderGenerator.Web
```

O acceptor FIX escuta a porta `5001`. As URLs HTTP locais são exibidas por cada aplicação no terminal.

## Testes

```bash
dotnet test Flowa.Orders.sln
```

Os testes cobrem validações de entrada, cálculo de compras e vendas, limite absoluto, aceite exatamente no limite e garantia de que uma rejeição não altera a exposição.

## Regras implementadas

- Símbolos permitidos: PETR4, VALE3 e VIIA4;
- Quantidade inteira entre 1 e 99.999;
- Preço entre R$ 0,01 e R$ 999,99, com duas casas decimais;
- Compras aumentam e vendas diminuem a exposição;
- Limite absoluto por símbolo de R$ 100.000.000,00;
- Aceite com `ExecutionReport/ExecType=New`;
- Rejeição com `ExecutionReport/ExecType=Rejected`, sem alteração da exposição.
