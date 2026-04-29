import { test, expect } from "@playwright/test";

/**
 * Testes E2E para o gerenciamento de Pessoas.
 *
 * Pré-condições:
 *   - API rodando em http://localhost:5000
 *   - Web rodando em http://localhost:5173
 */

test.describe("Pessoas — CRUD", () => {
  test.beforeEach(async ({ page }) => {
    await page.goto("/pessoas");
    await page.waitForLoadState("networkidle");
  });

  // ──────────────────────────────────────────────────────────────────────────
  // Listagem
  // ──────────────────────────────────────────────────────────────────────────

  test("deve exibir a lista de pessoas", async ({ page }) => {
    await expect(page).toHaveTitle(/Minhas Finanças|pessoas/i);
    // Verifica que a tabela ou lista de pessoas está presente
    await expect(page.locator("table, [data-testid='pessoas-list']").first()).toBeVisible();
  });

  // ──────────────────────────────────────────────────────────────────────────
  // Criação
  // ──────────────────────────────────────────────────────────────────────────

  test("deve criar uma nova pessoa válida", async ({ page }) => {
    const nome = `Tester E2E ${Date.now()}`;

    // Abre o formulário
    await page.getByRole("button", { name: /nova pessoa|adicionar|novo/i }).click();

    // Preenche o formulário
    await page.getByLabel(/nome/i).fill(nome);
    await page.getByLabel(/data.*nascimento|nascimento/i).fill("1990-05-15");

    // Submete
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();

    // Verifica que a pessoa aparece na lista
    await expect(page.getByText(nome)).toBeVisible({ timeout: 5000 });
  });

  test("não deve criar pessoa com nome vazio", async ({ page }) => {
    await page.getByRole("button", { name: /nova pessoa|adicionar|novo/i }).click();

    // Deixa o nome vazio e tenta submeter
    await page.getByLabel(/data.*nascimento|nascimento/i).fill("1990-05-15");
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();

    // Deve mostrar mensagem de erro de validação
    await expect(page.getByText(/nome.*obrigatório|obrigatório/i)).toBeVisible({ timeout: 3000 });
  });

  test("não deve criar pessoa com data de nascimento no futuro", async ({ page }) => {
    const dataFutura = new Date();
    dataFutura.setFullYear(dataFutura.getFullYear() + 1);
    const dataStr = dataFutura.toISOString().slice(0, 10);

    await page.getByRole("button", { name: /nova pessoa|adicionar|novo/i }).click();
    await page.getByLabel(/nome/i).fill("Futuro Inválido");
    await page.getByLabel(/data.*nascimento|nascimento/i).fill(dataStr);
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();

    // Deve exibir erro ou manter o formulário aberto com validação
    const erroOuFormAberto = page.getByText(/futuro|inválida|invalid/i).or(
      page.getByRole("dialog")
    );
    await expect(erroOuFormAberto.first()).toBeVisible({ timeout: 3000 });
  });

  // ──────────────────────────────────────────────────────────────────────────
  // Edição
  // ──────────────────────────────────────────────────────────────────────────

  test("deve editar o nome de uma pessoa existente", async ({ page }) => {
    const nomeOriginal = `Original ${Date.now()}`;
    const nomeNovo = `Editado ${Date.now()}`;

    // Cria pessoa primeiro
    await page.getByRole("button", { name: /nova pessoa|adicionar|novo/i }).click();
    await page.getByLabel(/nome/i).fill(nomeOriginal);
    await page.getByLabel(/data.*nascimento|nascimento/i).fill("1985-08-20");
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();
    await expect(page.getByText(nomeOriginal)).toBeVisible({ timeout: 5000 });

    // Edita a pessoa
    const linha = page.locator("tr, [data-testid='pessoa-item']").filter({ hasText: nomeOriginal });
    await linha.getByRole("button", { name: /editar|edit/i }).click();

    await page.getByLabel(/nome/i).fill(nomeNovo);
    await page.getByRole("button", { name: /salvar|confirmar|atualizar/i }).click();

    await expect(page.getByText(nomeNovo)).toBeVisible({ timeout: 5000 });
    await expect(page.getByText(nomeOriginal)).not.toBeVisible();
  });

  // ──────────────────────────────────────────────────────────────────────────
  // Exclusão
  // ──────────────────────────────────────────────────────────────────────────

  test("deve excluir uma pessoa", async ({ page }) => {
    const nome = `Excluir ${Date.now()}`;

    // Cria pessoa
    await page.getByRole("button", { name: /nova pessoa|adicionar|novo/i }).click();
    await page.getByLabel(/nome/i).fill(nome);
    await page.getByLabel(/data.*nascimento|nascimento/i).fill("1975-03-10");
    await page.getByRole("button", { name: /salvar|confirmar|criar/i }).click();
    await expect(page.getByText(nome)).toBeVisible({ timeout: 5000 });

    // Exclui
    const linha = page.locator("tr, [data-testid='pessoa-item']").filter({ hasText: nome });
    await linha.getByRole("button", { name: /excluir|deletar|remover|delete/i }).click();

    // Confirma exclusão se houver diálogo
    const confirmBtn = page.getByRole("button", { name: /confirmar|sim|yes|excluir/i });
    if (await confirmBtn.isVisible({ timeout: 1000 }).catch(() => false)) {
      await confirmBtn.click();
    }

    await expect(page.getByText(nome)).not.toBeVisible({ timeout: 5000 });
  });
});
