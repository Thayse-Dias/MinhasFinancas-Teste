# BUG-001 — Regras de negócio retornam HTTP 500 em vez de 400

## Severidade
🔴 **Alta** — impacto direto na experiência do usuário e na integração com o frontend.

## Descrição
Ao tentar criar uma transação que viola uma regra de negócio, a API retorna **HTTP 500 Internal Server Error** em vez de **HTTP 400 Bad Request**.

## Causa Raiz

O `TransacoesController` captura apenas `ArgumentException`:

```csharp
// TransacoesController.cs
catch (ArgumentException ex)
{
    return BadRequest(ex.Message);
}
```

Porém, as regras de negócio no domínio lançam `InvalidOperationException`:

```csharp
// Transacao.cs — ao atribuir Pessoa
if (Tipo == ETipo.Receita && !value.EhMaiorDeIdade())
{
    throw new InvalidOperationException("Menores de 18 anos não podem registrar receitas.");
}

// Transacao.cs — ao atribuir Categoria
if (!value.PermiteTipo(Tipo))
{
    throw new InvalidOperationException("Não é possível registrar receita em categoria de despesa.");
}
```

Como `InvalidOperationException` não é capturada pelo controller, ela sobe até o `ExceptionMiddleware`, que converte **qualquer exceção não tratada em HTTP 500**.

## Cenários Afetados

| Cenário | Comportamento atual | Comportamento esperado |
|---------|--------------------|-----------------------|
| Menor de 18 registra receita | HTTP 500 | HTTP 400 com mensagem clara |
| Categoria de despesa usada para receita | HTTP 500 | HTTP 400 com mensagem clara |
| Categoria de receita usada para despesa | HTTP 500 | HTTP 400 com mensagem clara |

## Testes que Documentam o Bug

- `MinhasFinancas.UnitTests` → `TransacaoServiceTests.CreateAsync_MenorDeIdadeComReceita_DeveLancarInvalidOperationException`
- `MinhasFinancas.UnitTests` → `TransacaoServiceTests.CreateAsync_CategoriaDespesaComReceita_DeveLancarInvalidOperationException`
- `MinhasFinancas.IntegrationTests` → `TransacoesControllerTests.Post_MenorDeIdadeComReceita_DeveRetornar400_BUG001`
- `MinhasFinancas.IntegrationTests` → `TransacoesControllerTests.Post_CategoriaDespesaComReceita_DeveRetornar400_BUG001`
- `MinhasFinancas.IntegrationTests` → `TransacoesControllerTests.Post_CategoriaReceitaComDespesa_DeveRetornar400_BUG001`
- `frontend/src/e2e/transacoes-regras.spec.ts` → `BUG-001: deve exibir erro ao tentar criar receita para menor de idade`

## Correção Sugerida (sem alterar o código)

> ⚠️ Este repositório **não modifica** o código da aplicação. A correção é apenas documentada.

```csharp
// TransacoesController.cs — adicionar catch para InvalidOperationException
catch (InvalidOperationException ex)
{
    return BadRequest(ex.Message);
}
```
