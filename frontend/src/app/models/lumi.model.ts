export const CORES_DISCIPLINA: string[] = [
  '#4A7C68', // Verde musgo suave
  '#5282A6', // Azul ardósia
  '#A67D52', // Ocre quente
  '#8C6A9A', // Ameixa suave
  '#B87366', // Terracota
  '#7B8C4F', // Oliva
  '#6B7BA6'  // Índigo discreto
];

export type TemaApp = 'claro' | 'escuro';
export type NivelDetalhe = 'enxuto' | 'equilibrado' | 'detalhado';
export type StatusCartao = 'novo' | 'aprendizagem' | 'dominado';

export interface Usuario {
  id: number;
  nome: string;
  email: string;
  metaDiariaCartoes: number;
  tema: TemaApp;
}

export interface AuthResposta {
  token: string;
  usuario: Usuario;
}

export interface Disciplina {
  id: number;
  nome: string;
  corHex: string;
  criadoEm: string;
  totalMateriais: number;
  totalCartoes: number;
  pendentes: number;
}

export interface RevisaoPorDisciplina {
  disciplinaId: number;
  nome: string;
  corHex: string;
  pendentes: number;
}

export interface MaterialRecente {
  id: number;
  titulo: string;
  disciplinaId: number;
  disciplinaNome: string;
  disciplinaCor: string;
  tipoOrigem: 'texto' | 'pdf';
  status: 'processando' | 'pronto' | 'erro';
  favorito: boolean;
  criadoEm: string;
  totalCartoes: number;
}

export interface DashboardResumo {
  cartoesPendentes: number;
  tempoEstimadoMin: number;
  revisadosHoje: number;
  metaDiariaCartoes: number;
  sequenciaDias: number;
  mediaAcertosQuiz: number;
  revisoesPorDisciplina: RevisaoPorDisciplina[];
  materiaisRecentes: MaterialRecente[];
}

export interface MaterialResumo {
  id: number;
  titulo: string;
  disciplinaId: number;
  disciplinaNome: string;
  disciplinaCor: string;
  tipoOrigem: 'texto' | 'pdf';
  nivelDetalhe: NivelDetalhe;
  status: 'processando' | 'pronto' | 'erro';
  favorito: boolean;
  criadoEm: string;
  totalCartoes: number;
  pendentes: number;
  totalQuestoesQuiz: number;
  ultimoQuizPct: number | null;
}

export interface Cartao {
  id: number;
  materialId: number;
  enunciado: string;
  alternativas: string[];
  indiceCorreto: number;
  explicacao: string;
  status: StatusCartao;
  repeticoes: number;
  intervaloDias: number;
  proximaRevisaoEm: string;
}

export interface QuestaoQuiz {
  id: number;
  enunciado: string;
  alternativas: string[];
  indiceCorreto: number;
  explicacao: string;
}

export interface UltimaTentativaQuiz {
  totalQuestoes: number;
  acertos: number;
  realizadoEm: string;
}

export interface MaterialDetalhe {
  id: number;
  titulo: string;
  disciplinaId: number;
  disciplinaNome: string;
  disciplinaCor: string;
  tipoOrigem: 'texto' | 'pdf';
  nomeArquivoOriginal: string | null;
  conteudoOriginal: string;
  resumoEstruturado: string | null;
  nivelDetalhe: NivelDetalhe;
  status: 'processando' | 'pronto' | 'erro';
  favorito: boolean;
  criadoEm: string;
  cartoes: Cartao[];
  questoesQuiz: QuestaoQuiz[];
  ultimaTentativa: UltimaTentativaQuiz | null;
}

export interface CriarMaterialPayload {
  titulo: string;
  disciplinaId: number;
  conteudoOriginal: string;
  nivelDetalhe: NivelDetalhe;
  gerarResumo: boolean;
  gerarCartoes: boolean;
  gerarQuiz: boolean;
}

export interface AtualizarMaterialPayload {
  titulo: string;
  disciplinaId?: number;
  resumoEstruturado?: string | null;
  favorito?: boolean;
}

export interface RegenerarMaterialPayload {
  nivelDetalhe?: NivelDetalhe;
  gerarResumo: boolean;
  gerarCartoes: boolean;
  gerarQuiz: boolean;
}

export interface CartaoPayload {
  enunciado: string;
  alternativas: string[];
  indiceCorreto: number;
  explicacao?: string;
}

export interface CartaoPendente {
  id: number;
  materialId: number;
  materialTitulo: string;
  disciplinaId: number;
  disciplinaNome: string;
  disciplinaCor: string;
  enunciado: string;
  alternativas: string[];
  indiceCorreto: number;
  explicacao: string;
  status: StatusCartao;
  repeticoes: number;
  intervaloDias: number;
}

export interface RespostaRevisao {
  cartaoId: number;
  acertou: boolean;
  indiceCorreto: number;
  explicacao: string;
  qualidadeUsada: number;
  novoStatus: StatusCartao;
  novoIntervaloDias: number;
  proximaRevisaoEm: string;
}

export interface ResultadoQuiz {
  id: number;
  totalQuestoes: number;
  acertos: number;
  percentual: number;
  realizadoEm: string;
}

export interface DiaProgresso {
  data: string;
  quantidade: number;
  ehHoje: boolean;
}

export interface PrevisaoDia {
  data: string;
  quantidade: number;
}

export interface DominioDisciplina {
  disciplinaId: number;
  nome: string;
  corHex: string;
  dominados: number;
  emRevisao: number;
  total: number;
  mediaQuizPct: number | null;
}

export interface MaterialDificuldade {
  materialId: number;
  titulo: string;
  disciplinaNome: string;
  disciplinaCor: string;
  taxaAcertoPct: number | null;
  errosRecentes: number;
}

export interface ProgressoResposta {
  metaDiariaCartoes: number;
  totalRevisadoPeriodo: number;
  diasHistorico: DiaProgresso[];
  proximos7Dias: PrevisaoDia[];
  dominioPorDisciplina: DominioDisciplina[];
  materiaisDificuldade: MaterialDificuldade[];
}
