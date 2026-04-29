# BUG-002 — Campo `Data` não retornado no response do POST /transacoes

## Severidade
🟡 **Média** — dados incorretos exibidos na UI após criação de transação.

## Descrição
O `TransacaoDto` retornado por `TransacaoService.CreateAsync` não inclui o valor
do campo `Data`. O campo retorna `DateTime.MinValue` (01/01/0001) em vez da data
enviada na requisição.

## Causa Raiz

```csharp
// TransacaoService.cs — CreateAsync (linhas finais)
return new TransacaoDto
{
    Id = transacao.Id,
    Descricao = transacao.Descricao,
    Valor = transacao.Valor,
    Tipo = transacao.Tipo,
    CategoriaId = transacao.CategoriaId,
    CategoriaDescricao = transacao.Categoria?.Descricao ?? string.Empty,
    PessoaId = transacao.PessoaId,
    PessoaNome = transacao.Pessoa?.Nome ?? string.Empty
    // ❌ Data está ausente aqui
};
```

O `GetByIdAsync` mapeia a `Data` corretamente, mas o retorno imediato do `CreateAsync` não.

## Impacto

- A UI mostra data incorreta na transação recém-criada (antes do reload).
- Qualquer lógica que consuma a resposta do POST sem fazer GET posterior exibirá data errada.

## Testes que Documentam o Bug

- `MinhasFinancas.UnitTests` → `TransacaoServiceTests.CreateAsync_DeveRetornarDataCorretaNoDto`
- `MinhasFinancas.IntegrationTests` → `TransacoesControllerTests.Post_DeveRetornarDataCorretaNoResponse_BUG002`

## Correção Sugerida

```csharp
return new TransacaoDto
{
    // ...campos existentes...
    Data = transacao.Data  // ← adicionar esta linha
};
```

---

# BUG-003 — DELETE /pessoas/{id} retorna 204 para IDs inexistentes

## Severidade
🟡 **Média** — comportamento REST incorreto; clientes não conseguem distinguir "excluído" de "não encontrado".

## Descrição
`DELETE /api/v1/pessoas/{id}` retorna **HTTP 204 No Content** mesmo quando o ID
não existe no banco. O esperado é **HTTP 404 Not Found**.

## Causa Raiz

`RepositoryBase.DeleteAsync(Guid id)` não lança exceção quando a entidade não é encontrada:

```csharp
// RepositoryBase.cs
public async Task DeleteAsync(Guid id)
{
    var entity = await GetByIdAsync(id);
    if (entity != null)
    {
        _dbSet.Remove(entity);
    }
    // ❌ Não lança KeyNotFoundException quando entity == null
}
```

O `PessoasController` captura `KeyNotFoundException` para retornar 404, mas
como a exceção nunca é lançada, o fluxo segue normalmente e retorna 204.

```csharp
// PessoasController.cs
catch (KeyNotFoundException)
{
    return NotFound(); // nunca é alcançado
}
```

## Testes que Documentam o Bug

- `MinhasFinancas.UnitTests` → `PessoaServiceTests.DeleteAsync_ComIdInexistente_NaoDeveLancarExcecao_DocumentaBug003`
- `MinhasFinancas.IntegrationTests` → `PessoasControllerTests.Delete_ComIdInexistente_DeveRetornarNotFound_BUG003`

## Correção Sugerida

```csharp
public async Task DeleteAsync(Guid id)
{
    var entity = await GetByIdAsync(id);
    if (entity == null)
        throw new KeyNotFoundException($"Entidade com ID {id} não encontrada.");
    _dbSet.Remove(entity);
}
```

---

# BUG-004 — Exclusão em cascata pode não funcionar com SQLite

## Severidade
🟠 **Alta em produção** — pode impedir a exclusão de pessoas com transações, causando erro 500.

## Descrição
O `DbContext` não configura `DeleteBehavior.Cascade` explicitamente nos relacionamentos
`Transacao → Pessoa` e `Transacao → Categoria`. Em SQLite, o comportamento padrão
do EF Core pode não garantir a exclusão automática de transações ao excluir uma pessoa,
gerando um erro de constraint de FK.

## Causa Raiz

```csharp
// MinhasFinancasDbContext.cs — ausência de DeleteBehavior explícito
modelBuilder.Entity<Transacao>()
    .HasOne(t => t.Pessoa)
    .WithMany()
    .HasForeignKey(t => t.PessoaId);
    // ❌ Sem .OnDelete(DeleteBehavior.Cascade)
```

O EF Core usa `Cascade` como padrão para FKs obrigatórias em muitos provedores,
mas o SQLite requer que `PRAGMA foreign_keys = ON` esteja ativo e o schema esteja
correto. Sem configuração explícita, o comportamento pode variar entre ambientes.

## Testes que Documentam o Bug

- `MinhasFinancas.IntegrationTests` → `TransacoesControllerTests.Delete_PessoaComTransacoes_DeveExcluirEmCascata_BUG004`
- `frontend/src/e2e/transacoes-regras.spec.ts` → `deve excluir pessoa com transações sem erro`

## Correção Sugerida

```csharp
modelBuilder.Entity<Transacao>()
    .HasOne(t => t.Pessoa)
    .WithMany()
    .HasForeignKey(t => t.PessoaId)
    .OnDelete(DeleteBehavior.Cascade); // ← adicionar
```
