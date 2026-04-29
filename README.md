# MinhasFinanças — Repositório de Testes

Repositório dedicado exclusivamente aos testes automatizados do sistema **MinhasFinanças** (controle de gastos residenciais).

> ⚠️ **Este repositório não contém o código da aplicação.** Apenas os testes.  
> O código-fonte da aplicação deve ser obtido separadamente e referenciado via `ProjectReference` nos `.csproj`.

---

## 📁 Estrutura do Repositório

```
minhasfinancas-tests/
├── .github/
│   └── workflows/
│       └── ci.yml                          # CI com GitHub Actions
│
├── backend/
│   ├── MinhasFinancas.UnitTests/           # Testes unitários (xUnit + Moq)
│   │   ├── Domain/
│   │   │   ├── PessoaTests.cs              # Cálculo de idade e maioridade
│   │   │   ├── CategoriaTests.cs           # PermiteTipo por finalidade
│   │   │   └── TransacaoTests.cs           # Regras de negócio do domínio
│   │   └── Application/
│   │       ├── TransacaoServiceTests.cs    # Service + documentação de bugs
│   │       ├── PessoaServiceTests.cs       # CRUD de pessoas + BUG-003
│   │       └── CategoriaServiceTests.cs    # CRUD de categorias
│   │
│   └── MinhasFinancas.IntegrationTests/    # Testes de integração (WebApplicationFactory)
│       ├── Fixtures/
│       │   └── MinhasFinancasWebApplicationFactory.cs
│       └── Controllers/
│           ├── PessoasControllerTests.cs   # HTTP CRUD + BUG-003
│           └── TransacoesControllerTests.cs# Regras via HTTP + BUG-001/002/004
│
├── frontend/
│   ├── src/
│   │   ├── unit/                           # Testes unitários (Vitest)
│   │   │   ├── setup.ts
│   │   │   ├── types/domain.ts
│   │   │   ├── lib/
│   │   │   │   ├── schemas.test.ts         # Validações Zod
│   │   │   │   └── utils.test.ts           # Formatters + normalizePagedResponse
│   │   │   └── hooks/
│   │   │       └── transacoes.test.ts      # Mapeamento de respostas da API
│   │   └── e2e/                            # Testes E2E (Playwright)
│   │       ├── pessoas.spec.ts             # CRUD de pessoas na UI
│   │       └── transacoes-regras.spec.ts   # Regras de negócio ponta a ponta
│   ├── vitest.config.ts
│   ├── playwright.config.ts
│   └── package.json
│
└── docs/
    ├── BUG-001-controller-invalido-operation-exception.md
    └── BUG-002-003-004-outros-bugs.md
```

---

## 🚀 Como Rodar os Testes

### Pré-requisitos

| Ferramenta | Versão mínima |
|-----------|--------------|
| .NET SDK  | 9.0          |
| Node.js   | 22.x         |
| npm       | 10.x         |

### 1. Configurar as referências ao código da aplicação

Nos arquivos `.csproj` dos projetos de teste, descomente e ajuste os `ProjectReference` apontando para onde você extraiu o código da aplicação:

```xml
<!-- backend/MinhasFinancas.UnitTests/MinhasFinancas.UnitTests.csproj -->
<ItemGroup>
  <ProjectReference Include="..\..\app\api\MinhasFinancas.Domain\MinhasFinancas.Domain.csproj" />
  <ProjectReference Include="..\..\app\api\MinhasFinancas.Application\MinhasFinancas.Application.csproj" />
  <ProjectReference Include="..\..\app\api\MinhasFinancas.API\MinhasFinancas.API.csproj" />
</ItemGroup>
```

### 2. Testes Unitários (Backend)

```bash
cd backend/MinhasFinancas.UnitTests
dotnet restore
dotnet test --logger "console;verbosity=normal"
```

### 3. Testes de Integração (Backend)

```bash
cd backend/MinhasFinancas.IntegrationTests
dotnet restore
dotnet test --logger "console;verbosity=normal"
```

> Os testes de integração usam banco **InMemory** — não precisam de banco externo.

### 4. Testes Unitários (Frontend)

```bash
cd frontend
npm install
npm run test:unit
```

Com cobertura:
```bash
npm run test:unit:coverage
```

### 5. Testes E2E (Playwright)

Primeiro, suba a aplicação completa:
```bash
# Terminal 1 — API
cd <caminho-da-aplicacao>/api
dotnet run --project MinhasFinancas.API

# Terminal 2 — Web
cd <caminho-da-aplicacao>/web
npm run dev
```

Depois, execute os testes:
```bash
cd frontend
npm install
npx playwright install chromium
npm run test:e2e
```

Para modo UI interativo:
```bash
npm run test:e2e:ui
```

---

## 🔺 Pirâmide de Testes

```
         /\
        /  \
       / E2E \         ← 2 arquivos Playwright
      /  (UI)  \         Testa fluxos completos e regras de negócio na UI
     /──────────\
    /            \
   / Integração   \    ← 2 arquivos xUnit (WebApplicationFactory + InMemory)
  /  (HTTP + BD)   \     Testa endpoints HTTP e comportamento real do stack
 /──────────────────\
/                    \
/     Unitários       \ ← 6 arquivos (3 domínio + 3 serviços) + 3 frontend
/  (Domínio/Serviços)  \  Testa regras de negócio isoladas, rápido e preciso
/──────────────────────────\
```

| Nível         | Tecnologia               | Quantidade | Velocidade |
|---------------|--------------------------|------------|------------|
| Unitário BE   | xUnit + Moq + FluentAssertions | ~30 testes | < 2s  |
| Unitário FE   | Vitest                   | ~25 testes  | < 3s  |
| Integração    | xUnit + WebApplicationFactory | ~15 testes | < 10s |
| E2E           | Playwright               | ~7 testes   | ~60s  |

---

## 🐛 Bugs Encontrados

### BUG-001 — `InvalidOperationException` retorna HTTP 500 em vez de 400
**Arquivo:** `docs/BUG-001-controller-invalido-operation-exception.md`

O `TransacoesController` captura apenas `ArgumentException`. Violações de regra de negócio
(menor com receita, categoria incompatível) lançam `InvalidOperationException`, que o
`ExceptionMiddleware` converte em 500.

**Impacto:** Alto. Afeta 3 regras de negócio críticas.  
**Testes:** `TransacaoServiceTests`, `TransacoesControllerTests`, `transacoes-regras.spec.ts`

---

### BUG-002 — Campo `Data` ausente no response do `POST /transacoes`
**Arquivo:** `docs/BUG-002-003-004-outros-bugs.md`

`TransacaoService.CreateAsync` não mapeia o campo `Data` no `TransacaoDto` de retorno.
O campo sempre retorna `DateTime.MinValue`.

**Impacto:** Médio. UI exibe data errada após criar transação.  
**Testes:** `TransacaoServiceTests.CreateAsync_DeveRetornarDataCorretaNoDto`

---

### BUG-003 — `DELETE /pessoas/{id}` retorna 204 para IDs inexistentes
**Arquivo:** `docs/BUG-002-003-004-outros-bugs.md`

`RepositoryBase.DeleteAsync(Guid)` faz noop silencioso quando a entidade não existe
em vez de lançar `KeyNotFoundException`. O controller nunca chega ao bloco `NotFound()`.

**Impacto:** Médio. Comportamento REST incorreto (204 vs 404).  
**Testes:** `PessoaServiceTests`, `PessoasControllerTests.Delete_ComIdInexistente_DeveRetornarNotFound_BUG003`

---

### BUG-004 — Exclusão em cascata sem configuração explícita no DbContext
**Arquivo:** `docs/BUG-002-003-004-outros-bugs.md`

`OnDelete(DeleteBehavior.Cascade)` não está configurado explicitamente. Em SQLite,
excluir uma Pessoa com Transações associadas pode lançar erro de FK constraint.

**Impacto:** Alto em produção. Pode impedir exclusão de pessoas.  
**Testes:** `TransacoesControllerTests.Delete_PessoaComTransacoes_DeveExcluirEmCascata_BUG004`

---

## 🧠 Justificativa das Escolhas

### Por que xUnit?
Padrão da comunidade .NET, excelente integração com CI, suporte nativo a `IClassFixture` para compartilhar contexto entre testes de integração.

### Por que Moq + FluentAssertions?
- **Moq:** biblioteca de mock mais usada no ecossistema .NET, API intuitiva para verificação de chamadas.
- **FluentAssertions:** assertions legíveis que geram mensagens de erro descritivas, facilitando diagnóstico de falhas.

### Por que WebApplicationFactory com InMemory?
Testa o stack real (controllers → services → repositórios → banco) sem depender de infraestrutura externa. Cada teste cria seu próprio banco isolado (`Guid.NewGuid()` como nome), garantindo paralelismo seguro.

### Por que Vitest e não Jest?
O projeto usa Vite como bundler. Vitest compartilha a mesma configuração e é significativamente mais rápido para projetos Vite/React.

### Por que Playwright e não Cypress?
Playwright tem suporte nativo a múltiplos browsers, melhor performance em CI, e a API `locator` com seletores resilientes reduz flakiness em testes de UI.

### Estratégia da pirâmide
- **Base larga (unitários):** testam as regras de negócio puras sem I/O. São os mais confiáveis e rápidos.
- **Meio (integração):** validam que as camadas se comunicam corretamente via HTTP. Detectam bugs de controller como o BUG-001.
- **Topo (E2E):** verificam que o usuário consegue (ou não consegue) realizar operações completas. Custosos, mas insubstituíveis para validar a experiência real.
