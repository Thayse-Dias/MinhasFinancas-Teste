import { describe, it, expect } from "vitest";
import { z } from "zod";
import { TipoTransacao, Finalidade } from "../types/domain";

/**
 * Recriação dos schemas Zod da aplicação para testes unitários.
 * Copia fiel de web/src/lib/schemas.ts.
 */
const pessoaSchema = z.object({
  nome: z
    .string()
    .min(1, "Nome é obrigatório")
    .max(200, "Nome deve ter no máximo 200 caracteres"),
  dataNascimento: z.date({ required_error: "Data de nascimento é obrigatória" }),
});

const categoriaSchema = z.object({
  descricao: z
    .string()
    .min(1, "Descrição é obrigatória")
    .max(200, "Descrição deve ter no máximo 200 caracteres"),
  finalidade: z.nativeEnum(Finalidade),
});

const transacaoSchema = z.object({
  descricao: z
    .string()
    .min(1, "Descrição é obrigatória")
    .max(200, "Descrição deve ter no máximo 200 caracteres"),
  valor: z.number().positive("Valor deve ser positivo"),
  tipo: z.nativeEnum(TipoTransacao),
  categoriaId: z.string().min(1, "Categoria é obrigatória"),
  pessoaId: z.string().min(1, "Pessoa é obrigatória"),
  data: z.date({ required_error: "Data da transação é obrigatória" }),
});

// ──────────────────────────────────────────────────────────────────────────────
// pessoaSchema
// ──────────────────────────────────────────────────────────────────────────────

describe("pessoaSchema", () => {
  it("valida dados corretos", () => {
    const resultado = pessoaSchema.safeParse({
      nome: "Ana Silva",
      dataNascimento: new Date("1990-05-20"),
    });
    expect(resultado.success).toBe(true);
  });

  it("rejeita nome vazio", () => {
    const resultado = pessoaSchema.safeParse({
      nome: "",
      dataNascimento: new Date("1990-05-20"),
    });
    expect(resultado.success).toBe(false);
    if (!resultado.success) {
      expect(resultado.error.issues[0].message).toBe("Nome é obrigatório");
    }
  });

  it("rejeita nome com mais de 200 caracteres", () => {
    const resultado = pessoaSchema.safeParse({
      nome: "A".repeat(201),
      dataNascimento: new Date("1990-05-20"),
    });
    expect(resultado.success).toBe(false);
  });

  it("rejeita quando dataNascimento está ausente", () => {
    const resultado = pessoaSchema.safeParse({ nome: "João" });
    expect(resultado.success).toBe(false);
  });

  it("rejeita dataNascimento que não é um Date", () => {
    const resultado = pessoaSchema.safeParse({
      nome: "Maria",
      dataNascimento: "1990-05-20", // string em vez de Date
    });
    expect(resultado.success).toBe(false);
  });
});

// ──────────────────────────────────────────────────────────────────────────────
// categoriaSchema
// ──────────────────────────────────────────────────────────────────────────────

describe("categoriaSchema", () => {
  it("valida categoria de despesa", () => {
    const resultado = categoriaSchema.safeParse({
      descricao: "Alimentação",
      finalidade: Finalidade.Despesa,
    });
    expect(resultado.success).toBe(true);
  });

  it("valida categoria de receita", () => {
    const resultado = categoriaSchema.safeParse({
      descricao: "Salário",
      finalidade: Finalidade.Receita,
    });
    expect(resultado.success).toBe(true);
  });

  it("valida categoria com finalidade ambas", () => {
    const resultado = categoriaSchema.safeParse({
      descricao: "Geral",
      finalidade: Finalidade.Ambas,
    });
    expect(resultado.success).toBe(true);
  });

  it("rejeita descrição vazia", () => {
    const resultado = categoriaSchema.safeParse({
      descricao: "",
      finalidade: Finalidade.Despesa,
    });
    expect(resultado.success).toBe(false);
  });

  it("rejeita finalidade inválida", () => {
    const resultado = categoriaSchema.safeParse({
      descricao: "Categoria",
      finalidade: "invalida",
    });
    expect(resultado.success).toBe(false);
  });
});

// ──────────────────────────────────────────────────────────────────────────────
// transacaoSchema
// ──────────────────────────────────────────────────────────────────────────────

describe("transacaoSchema", () => {
  const dadosValidos = {
    descricao: "Almoço",
    valor: 35.5,
    tipo: TipoTransacao.Despesa,
    categoriaId: "cat-uuid-001",
    pessoaId: "pessoa-uuid-001",
    data: new Date("2025-03-10"),
  };

  it("valida transação de despesa correta", () => {
    const resultado = transacaoSchema.safeParse(dadosValidos);
    expect(resultado.success).toBe(true);
  });

  it("valida transação de receita correta", () => {
    const resultado = transacaoSchema.safeParse({
      ...dadosValidos,
      tipo: TipoTransacao.Receita,
    });
    expect(resultado.success).toBe(true);
  });

  it("rejeita valor zero", () => {
    const resultado = transacaoSchema.safeParse({ ...dadosValidos, valor: 0 });
    expect(resultado.success).toBe(false);
    if (!resultado.success) {
      expect(resultado.error.issues[0].message).toBe("Valor deve ser positivo");
    }
  });

  it("rejeita valor negativo", () => {
    const resultado = transacaoSchema.safeParse({ ...dadosValidos, valor: -10 });
    expect(resultado.success).toBe(false);
  });

  it("rejeita descrição vazia", () => {
    const resultado = transacaoSchema.safeParse({ ...dadosValidos, descricao: "" });
    expect(resultado.success).toBe(false);
  });

  it("rejeita categoriaId vazio", () => {
    const resultado = transacaoSchema.safeParse({ ...dadosValidos, categoriaId: "" });
    expect(resultado.success).toBe(false);
  });

  it("rejeita pessoaId vazio", () => {
    const resultado = transacaoSchema.safeParse({ ...dadosValidos, pessoaId: "" });
    expect(resultado.success).toBe(false);
  });

  it("rejeita tipo inválido", () => {
    const resultado = transacaoSchema.safeParse({
      ...dadosValidos,
      tipo: "parcelamento",
    });
    expect(resultado.success).toBe(false);
  });

  it("rejeita data ausente", () => {
    const { data: _, ...semData } = dadosValidos;
    const resultado = transacaoSchema.safeParse(semData);
    expect(resultado.success).toBe(false);
  });

  it("rejeita descrição com mais de 200 caracteres", () => {
    const resultado = transacaoSchema.safeParse({
      ...dadosValidos,
      descricao: "A".repeat(201),
    });
    expect(resultado.success).toBe(false);
  });
});
