import { describe, it, expect } from "vitest";
import { TipoTransacao } from "../types/domain";

/**
 * Testa a lógica de mapeamento do hook useTransacoes.
 * Extrai as funções puras do hook para teste isolado.
 */

// ── Cópia fiel das funções do hook ────────────────────────────────────────────

function mapTipoTransacao(value: number | undefined): TipoTransacao {
  return value === 1 ? TipoTransacao.Receita : TipoTransacao.Despesa;
}

interface TransacaoApiResponse {
  id?: string;
  Id?: string;
  descricao?: string;
  Descricao?: string;
  valor?: number;
  Valor?: number;
  tipo?: number;
  Tipo?: number;
  categoriaId?: string;
  CategoriaId?: string;
  pessoaId?: string;
  PessoaId?: string;
  data?: string;
  Data?: string;
}

function mapTransacaoResponse(item: TransacaoApiResponse) {
  const id = String(item.id ?? item.Id ?? "");
  const descricao = String(item.descricao ?? item.Descricao ?? "");
  const valor = Number(item.valor ?? item.Valor ?? 0);
  const tipo = mapTipoTransacao(item.tipo ?? item.Tipo);
  const categoriaId = String(item.categoriaId ?? item.CategoriaId ?? "");
  const pessoaId = String(item.pessoaId ?? item.PessoaId ?? "");
  const dataVal = item.data ?? item.Data;
  const data = dataVal ? new Date(dataVal) : new Date();
  return { id, descricao, valor, tipo, categoriaId, pessoaId, data };
}

// ──────────────────────────────────────────────────────────────────────────────
// mapTipoTransacao
// ──────────────────────────────────────────────────────────────────────────────

describe("mapTipoTransacao", () => {
  it("mapeia 0 para Despesa", () => {
    expect(mapTipoTransacao(0)).toBe(TipoTransacao.Despesa);
  });

  it("mapeia 1 para Receita", () => {
    expect(mapTipoTransacao(1)).toBe(TipoTransacao.Receita);
  });

  it("mapeia undefined para Despesa (fallback seguro)", () => {
    expect(mapTipoTransacao(undefined)).toBe(TipoTransacao.Despesa);
  });

  it("mapeia valor desconhecido para Despesa (fallback seguro)", () => {
    expect(mapTipoTransacao(99)).toBe(TipoTransacao.Despesa);
  });
});

// ──────────────────────────────────────────────────────────────────────────────
// mapTransacaoResponse
// ──────────────────────────────────────────────────────────────────────────────

describe("mapTransacaoResponse", () => {
  const apiResponseCamelCase: TransacaoApiResponse = {
    id: "abc-123",
    descricao: "Almoço",
    valor: 35.5,
    tipo: 0,
    categoriaId: "cat-001",
    pessoaId: "pessoa-001",
    data: "2025-03-10T00:00:00Z",
  };

  it("mapeia resposta camelCase corretamente", () => {
    const resultado = mapTransacaoResponse(apiResponseCamelCase);

    expect(resultado.id).toBe("abc-123");
    expect(resultado.descricao).toBe("Almoço");
    expect(resultado.valor).toBe(35.5);
    expect(resultado.tipo).toBe(TipoTransacao.Despesa);
    expect(resultado.categoriaId).toBe("cat-001");
    expect(resultado.pessoaId).toBe("pessoa-001");
    expect(resultado.data).toBeInstanceOf(Date);
  });

  it("mapeia resposta PascalCase corretamente", () => {
    const apiPascal: TransacaoApiResponse = {
      Id: "xyz-456",
      Descricao: "Salário",
      Valor: 5000,
      Tipo: 1,
      CategoriaId: "cat-002",
      PessoaId: "pessoa-002",
      Data: "2025-04-01T00:00:00Z",
    };

    const resultado = mapTransacaoResponse(apiPascal);

    expect(resultado.id).toBe("xyz-456");
    expect(resultado.tipo).toBe(TipoTransacao.Receita);
    expect(resultado.valor).toBe(5000);
  });

  it("usa fallbacks quando campos estão ausentes", () => {
    const resultado = mapTransacaoResponse({});

    expect(resultado.id).toBe("");
    expect(resultado.descricao).toBe("");
    expect(resultado.valor).toBe(0);
    expect(resultado.tipo).toBe(TipoTransacao.Despesa);
  });

  it("usa data atual quando campo data está ausente", () => {
    const antes = new Date();
    const resultado = mapTransacaoResponse({ id: "t-1" });
    const depois = new Date();

    expect(resultado.data.getTime()).toBeGreaterThanOrEqual(antes.getTime());
    expect(resultado.data.getTime()).toBeLessThanOrEqual(depois.getTime());
  });

  it("converte data ISO para objeto Date", () => {
    const resultado = mapTransacaoResponse({
      data: "2025-06-15T00:00:00Z",
    });

    expect(resultado.data).toBeInstanceOf(Date);
    expect(resultado.data.getFullYear()).toBe(2025);
  });
});
