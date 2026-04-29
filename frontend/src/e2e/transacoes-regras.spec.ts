import { test, expect } from "@playwright/test";

/**
 * Testes E2E para as regras de negócio críticas:
 *   1. Menor de 18 anos não pode ter receita
 *   2. Categoria só pode ser usada conforme sua finalidade
 *   3. Exclusão em cascata de transações ao excluir pessoa
 *
 * Bugs documentados:
 *   BUG-001: Ao tentar criar transação violando regra de negócio, a API retorna
 *            HTTP 500 em vez de 400 — o frontend pode não exibir mensagem amigável.
 */

const hoje = new Date();
const menosQuinzeAnos = new Date(
  hoje.getFullYear() - 15,
  hoje.getMonth(),
  hoje.getDate()
)
  .toISOString()
  .slice(0, 10);

const maisTrintaAnos = new Date(
  hoje.getFullYear() - 30,
  hoje.getMonth(),
  hoje.getDate()
)
  .toISOString()
  .slice(0, 10);

test.describe("Regras de Negócio — Transações", () => {
  // ──────────────────────────────────────────────────────────────────────────
  // Regra 1: Menor de idade não pode ter receita
  // ──────────────────────────────────────────────────────────────────────────

  test("BUG-001: deve exibir erro ao tentar criar receita para menor de idade", async ({
    page,
  }) => {
    // Cria pessoa menor de idade
    await page.goto("/pessoas");
    await page.waitForLoadState("networkidle");

    const nomeMenor = `Menor ${Date.now()}`;
    await page.getByRole("button", { name: /nova pessoa|adicionar|novo/i }).click();
    await page.getByLabel(/nome/i).fill(nomeMenor);
    await page.getByLabel(/data.*nascimento|nascimento/i).fill(menosQuinzeAnos);
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();
    await expect(page.getByText(nomeMenor)).toBeVisible({ timeout: 5000 });

    // Cria categoria de receita
    await page.goto("/categorias");
    await page.waitForLoadState("networkidle");

    const nomeCategoria = `Receita Cat ${Date.now()}`;
    await page.getByRole("button", { name: /nova categoria|adicionar|novo/i }).click();
    await page.getByLabel(/descrição|descricao/i).fill(nomeCategoria);
    // Seleciona finalidade Receita
    await page
      .getByLabel(/finalidade/i)
      .selectOption({ label: "Receita" })
      .catch(() => page.getByRole("combobox").selectOption({ label: "Receita" }));
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();

    // Tenta criar transação de receita para o menor
    await page.goto("/transacoes");
    await page.waitForLoadState("networkidle");

    await page.getByRole("button", { name: /nova transacao|nova transação|adicionar|novo/i }).click();

    await page.getByLabel(/descrição|descricao/i).fill("Receita proibida");
    await page.getByLabel(/valor/i).fill("100");

    // Seleciona tipo Receita
    await page
      .getByLabel(/tipo/i)
      .selectOption({ label: "Receita" })
      .catch(() =>
        page.getByRole("combobox", { name: /tipo/i }).selectOption({ label: "Receita" })
      );

    // Seleciona pessoa menor de idade
    await page
      .getByLabel(/pessoa/i)
      .selectOption({ label: nomeMenor })
      .catch(() =>
        page.getByRole("combobox", { name: /pessoa/i }).selectOption({ label: nomeMenor })
      );

    // Seleciona categoria de receita
    await page
      .getByLabel(/categoria/i)
      .selectOption({ label: nomeCategoria })
      .catch(() =>
        page.getByRole("combobox", { name: /categoria/i }).selectOption({ label: nomeCategoria })
      );

    await page.getByLabel(/data/i).fill(new Date().toISOString().slice(0, 10));
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();

    // BUG-001: A API retorna 500 em vez de 400. O frontend deve exibir uma mensagem
    // de erro amigável de qualquer forma, mas pode ser uma mensagem genérica de erro.
    // Este teste verifica que ALGUM feedback de erro é apresentado ao usuário.
    const erroExibido = page
      .getByText(/menor|18|proibido|erro|error|inválido|não permitido/i)
      .or(page.getByRole("alert"))
      .or(page.locator("[data-testid='error-message']"));

    await expect(erroExibido.first()).toBeVisible({ timeout: 5000 });
  });

  // ──────────────────────────────────────────────────────────────────────────
  // Regra 2: Categoria só pode ser usada conforme sua finalidade
  // ──────────────────────────────────────────────────────────────────────────

  test("BUG-001: deve exibir erro ao usar categoria de despesa para receita", async ({
    page,
  }) => {
    // Cria pessoa adulta
    await page.goto("/pessoas");
    await page.waitForLoadState("networkidle");

    const nomeAdulto = `Adulto ${Date.now()}`;
    await page.getByRole("button", { name: /nova pessoa|adicionar|novo/i }).click();
    await page.getByLabel(/nome/i).fill(nomeAdulto);
    await page.getByLabel(/data.*nascimento|nascimento/i).fill(maisTrintaAnos);
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();
    await expect(page.getByText(nomeAdulto)).toBeVisible({ timeout: 5000 });

    // Cria categoria de DESPESA
    await page.goto("/categorias");
    await page.waitForLoadState("networkidle");

    const nomeCatDespesa = `Cat Despesa ${Date.now()}`;
    await page.getByRole("button", { name: /nova categoria|adicionar|novo/i }).click();
    await page.getByLabel(/descrição|descricao/i).fill(nomeCatDespesa);
    await page
      .getByLabel(/finalidade/i)
      .selectOption({ label: "Despesa" })
      .catch(() => page.getByRole("combobox").selectOption({ label: "Despesa" }));
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();

    // Tenta criar RECEITA com categoria de DESPESA
    await page.goto("/transacoes");
    await page.waitForLoadState("networkidle");

    await page.getByRole("button", { name: /nova transacao|nova transação|adicionar|novo/i }).click();

    await page.getByLabel(/descrição|descricao/i).fill("Receita com categoria errada");
    await page.getByLabel(/valor/i).fill("500");

    await page
      .getByLabel(/tipo/i)
      .selectOption({ label: "Receita" })
      .catch(() =>
        page.getByRole("combobox", { name: /tipo/i }).selectOption({ label: "Receita" })
      );

    await page
      .getByLabel(/pessoa/i)
      .selectOption({ label: nomeAdulto })
      .catch(() =>
        page.getByRole("combobox", { name: /pessoa/i }).selectOption({ label: nomeAdulto })
      );

    await page
      .getByLabel(/categoria/i)
      .selectOption({ label: nomeCatDespesa })
      .catch(() =>
        page.getByRole("combobox", { name: /categoria/i }).selectOption({ label: nomeCatDespesa })
      );

    await page.getByLabel(/data/i).fill(new Date().toISOString().slice(0, 10));
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();

    // BUG-001: Deve exibir erro amigável ao usuário
    const erroExibido = page
      .getByText(/despesa|categoria|inválido|error|erro|não permitido/i)
      .or(page.getByRole("alert"))
      .or(page.locator("[data-testid='error-message']"));

    await expect(erroExibido.first()).toBeVisible({ timeout: 5000 });
  });

  // ──────────────────────────────────────────────────────────────────────────
  // Fluxo feliz: adulto com despesa e categoria correta
  // ──────────────────────────────────────────────────────────────────────────

  test("deve criar transação de despesa válida para adulto", async ({ page }) => {
    // Cria pessoa adulta
    await page.goto("/pessoas");
    await page.waitForLoadState("networkidle");

    const nomeAdulto = `Adulto Valido ${Date.now()}`;
    await page.getByRole("button", { name: /nova pessoa|adicionar|novo/i }).click();
    await page.getByLabel(/nome/i).fill(nomeAdulto);
    await page.getByLabel(/data.*nascimento|nascimento/i).fill(maisTrintaAnos);
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();
    await expect(page.getByText(nomeAdulto)).toBeVisible({ timeout: 5000 });

    // Cria categoria de despesa
    await page.goto("/categorias");
    await page.waitForLoadState("networkidle");

    const nomeCat = `Cat Despesa Valida ${Date.now()}`;
    await page.getByRole("button", { name: /nova categoria|adicionar|novo/i }).click();
    await page.getByLabel(/descrição|descricao/i).fill(nomeCat);
    await page
      .getByLabel(/finalidade/i)
      .selectOption({ label: "Despesa" })
      .catch(() => page.getByRole("combobox").selectOption({ label: "Despesa" }));
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();

    // Cria transação
    await page.goto("/transacoes");
    await page.waitForLoadState("networkidle");

    await page.getByRole("button", { name: /nova transacao|nova transação|adicionar|novo/i }).click();

    await page.getByLabel(/descrição|descricao/i).fill("Mercado");
    await page.getByLabel(/valor/i).fill("120.50");

    await page
      .getByLabel(/tipo/i)
      .selectOption({ label: "Despesa" })
      .catch(() =>
        page.getByRole("combobox", { name: /tipo/i }).selectOption({ label: "Despesa" })
      );

    await page
      .getByLabel(/pessoa/i)
      .selectOption({ label: nomeAdulto })
      .catch(() =>
        page.getByRole("combobox", { name: /pessoa/i }).selectOption({ label: nomeAdulto })
      );

    await page
      .getByLabel(/categoria/i)
      .selectOption({ label: nomeCat })
      .catch(() =>
        page.getByRole("combobox", { name: /categoria/i }).selectOption({ label: nomeCat })
      );

    await page.getByLabel(/data/i).fill(new Date().toISOString().slice(0, 10));
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();

    // Transação deve aparecer na lista
    await expect(page.getByText("Mercado")).toBeVisible({ timeout: 5000 });
  });
});

// ──────────────────────────────────────────────────────────────────────────────
// Regra 3: Exclusão em cascata
// ──────────────────────────────────────────────────────────────────────────────

test.describe("Regras de Negócio — Exclusão em Cascata (BUG-004)", () => {
  test("deve excluir pessoa com transações sem erro", async ({ page }) => {
    // Cria pessoa adulta
    await page.goto("/pessoas");
    await page.waitForLoadState("networkidle");

    const nome = `Cascata ${Date.now()}`;
    await page.getByRole("button", { name: /nova pessoa|adicionar|novo/i }).click();
    await page.getByLabel(/nome/i).fill(nome);
    await page.getByLabel(/data.*nascimento|nascimento/i).fill(maisTrintaAnos);
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();
    await expect(page.getByText(nome)).toBeVisible({ timeout: 5000 });

    // Cria categoria
    await page.goto("/categorias");
    await page.waitForLoadState("networkidle");

    const nomeCat = `Cat Cascata ${Date.now()}`;
    await page.getByRole("button", { name: /nova categoria|adicionar|novo/i }).click();
    await page.getByLabel(/descrição|descricao/i).fill(nomeCat);
    await page.getByRole("combobox").selectOption({ label: "Despesa" }).catch(() => {});
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();

    // Cria transação para a pessoa
    await page.goto("/transacoes");
    await page.waitForLoadState("networkidle");

    await page.getByRole("button", { name: /nova transacao|nova transação|adicionar|novo/i }).click();
    await page.getByLabel(/descrição|descricao/i).fill("Despesa Cascata");
    await page.getByLabel(/valor/i).fill("100");
    await page.getByRole("combobox", { name: /tipo/i }).selectOption({ label: "Despesa" }).catch(() => {});
    await page.getByRole("combobox", { name: /pessoa/i }).selectOption({ label: nome }).catch(() => {});
    await page.getByRole("combobox", { name: /categoria/i }).selectOption({ label: nomeCat }).catch(() => {});
    await page.getByLabel(/data/i).fill(new Date().toISOString().slice(0, 10));
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();

    // Exclui a pessoa — BUG-004: pode retornar 500 se cascata não estiver configurada
    await page.goto("/pessoas");
    await page.waitForLoadState("networkidle");

    const linha = page.locator("tr, [data-testid='pessoa-item']").filter({ hasText: nome });
    await linha.getByRole("button", { name: /excluir|deletar|remover|delete/i }).click();

    const confirmBtn = page.getByRole("button", { name: /confirmar|sim|yes|excluir/i });
    if (await confirmBtn.isVisible({ timeout: 1000 }).catch(() => false)) {
      await confirmBtn.click();
    }

    // Não deve exibir erro 500
    const erro500 = page.getByText(/500|erro interno|internal server error/i);
    await expect(erro500).not.toBeVisible({ timeout: 3000 });

    // Pessoa deve sumir da lista
    await expect(page.getByText(nome)).not.toBeVisible({ timeout: 5000 });
  });
});
