import { describe, it, expect } from "vitest";

/**
 * Cópia das funções utilitárias da aplicação para teste unitário.
 * Espelha web/src/lib/formatters.ts e web/src/lib/apiUtils.ts
 */

// ── Formatters ────────────────────────────────────────────────────────────────

function formatDate(date?: string | Date | null): string {
  if (!date) return "";
  const d = typeof date === "string" ? new Date(date) : date;
  return new Intl.DateTimeFormat("pt-BR").format(d);
}

function formatDateForInput(date?: string | Date | null): string {
  if (!date) return "";
  const d = typeof date === "string" ? new Date(date) : date;
  const yyyy = d.getFullYear();
  const mm = String(d.getMonth() + 1).padStart(2, "0");
  const dd = String(d.getDate()).padStart(2, "0");
  return `${yyyy}-${mm}-${dd}`;
}

// ── apiUtils ──────────────────────────────────────────────────────────────────

type RawPagedResponse<T> = {
  items?: T[];
  Items?: T[];
  data?: T[];
  total?: number;
  Total?: number;
  page?: number;
  Page?: number;
  pageSize?: number;
  PageSize?: number;
};

function normalizePagedResponse<T>(
  raw: unknown
): { items: T[]; total: number; page: number; pageSize: number } {
  if (Array.isArray(raw)) {
    return { items: raw, total: raw.length, page: 1, pageSize: raw.length };
  }

  if (raw && typeof raw === "object") {
    const obj = raw as RawPagedResponse<T>;
    const maybeItems = obj.items ?? obj.Items ?? obj.data;
    const items = Array.isArray(maybeItems) ? maybeItems : [];
    const total = obj.total ?? obj.Total ?? items.length;
    const page = obj.page ?? obj.Page ?? 1;
    const pageSize = obj.pageSize ?? obj.PageSize ?? items.length || 10;
    return { items, total, page, pageSize };
  }

  return { items: [], total: 0, page: 1, pageSize: 10 };
}

// ──────────────────────────────────────────────────────────────────────────────
// Testes: formatDate
// ──────────────────────────────────────────────────────────────────────────────

describe("formatDate", () => {
  it("retorna string vazia para undefined", () => {
    expect(formatDate(undefined)).toBe("");
  });

  it("retorna string vazia para null", () => {
    expect(formatDate(null)).toBe("");
  });

  it("formata Date no padrão pt-BR", () => {
    const resultado = formatDate(new Date(2025, 2, 10)); // 10 de março de 2025
    expect(resultado).toMatch(/10\/03\/2025/);
  });

  it("aceita string ISO e formata corretamente", () => {
    const resultado = formatDate("2025-06-15");
    expect(resultado).toMatch(/\d{2}\/\d{2}\/2025/);
  });
});

// ──────────────────────────────────────────────────────────────────────────────
// Testes: formatDateForInput
// ──────────────────────────────────────────────────────────────────────────────

describe("formatDateForInput", () => {
  it("retorna string vazia para undefined", () => {
    expect(formatDateForInput(undefined)).toBe("");
  });

  it("retorna string vazia para null", () => {
    expect(formatDateForInput(null)).toBe("");
  });

  it("formata Date no padrão YYYY-MM-DD", () => {
    const resultado = formatDateForInput(new Date(2025, 2, 10));
    expect(resultado).toBe("2025-03-10");
  });

  it("formata meses e dias com zero à esquerda", () => {
    const resultado = formatDateForInput(new Date(2024, 0, 5)); // 5 de janeiro de 2024
    expect(resultado).toBe("2024-01-05");
  });
});

// ──────────────────────────────────────────────────────────────────────────────
// Testes: normalizePagedResponse
// ──────────────────────────────────────────────────────────────────────────────

describe("normalizePagedResponse", () => {
  it("normaliza resposta com array direto", () => {
    const items = [{ id: "1" }, { id: "2" }];
    const resultado = normalizePagedResponse(items);

    expect(resultado.items).toHaveLength(2);
    expect(resultado.total).toBe(2);
    expect(resultado.page).toBe(1);
  });

  it("normaliza resposta em formato camelCase", () => {
    const raw = { items: [{ id: "1" }], total: 10, page: 2, pageSize: 5 };
    const resultado = normalizePagedResponse(raw);

    expect(resultado.items).toHaveLength(1);
    expect(resultado.total).toBe(10);
    expect(resultado.page).toBe(2);
    expect(resultado.pageSize).toBe(5);
  });

  it("normaliza resposta em formato PascalCase", () => {
    const raw = { Items: [{ id: "1" }, { id: "2" }], Total: 20, Page: 3, PageSize: 10 };
    const resultado = normalizePagedResponse(raw);

    expect(resultado.items).toHaveLength(2);
    expect(resultado.total).toBe(20);
    expect(resultado.page).toBe(3);
  });

  it("retorna valores padrão para payload vazio", () => {
    const resultado = normalizePagedResponse({});

    expect(resultado.items).toEqual([]);
    expect(resultado.total).toBe(0);
    expect(resultado.page).toBe(1);
  });

  it("retorna valores padrão para null", () => {
    const resultado = normalizePagedResponse(null);

    expect(resultado.items).toEqual([]);
    expect(resultado.total).toBe(0);
  });

  it("retorna valores padrão para undefined", () => {
    const resultado = normalizePagedResponse(undefined);

    expect(resultado.items).toEqual([]);
    expect(resultado.total).toBe(0);
  });
});
