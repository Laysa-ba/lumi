import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AtualizarMaterialPayload,
  AuthResposta,
  Cartao,
  CartaoPayload,
  CartaoPendente,
  CriarMaterialPayload,
  DashboardResumo,
  Disciplina,
  MaterialDetalhe,
  MaterialResumo,
  ProgressoResposta,
  RegenerarMaterialPayload,
  RespostaRevisao,
  ResultadoQuiz,
  TemaApp,
  Usuario
} from '../models/lumi.model';
import { API_URL } from './auth.interceptor';

@Injectable({
  providedIn: 'root'
})
export class LumiService {
  private http = inject(HttpClient);

  // --- Auth & Perfil ---
  login(email: string, senha: string): Observable<AuthResposta> {
    return this.http.post<AuthResposta>(`${API_URL}/auth/login`, { email, senha });
  }

  register(nome: string, email: string, senha: string): Observable<AuthResposta> {
    return this.http.post<AuthResposta>(`${API_URL}/auth/register`, { nome, email, senha });
  }

  entrarDemo(): Observable<AuthResposta> {
    return this.http.post<AuthResposta>(`${API_URL}/auth/demo`, {});
  }

  obterPerfil(): Observable<Usuario> {
    return this.http.get<Usuario>(`${API_URL}/auth/me`);
  }

  atualizarPerfil(payload: {
    nome: string;
    email?: string;
    metaDiariaCartoes: number;
    tema: TemaApp;
  }): Observable<Usuario> {
    return this.http.put<Usuario>(`${API_URL}/auth/me`, payload);
  }

  // --- Dashboard ---
  obterDashboard(): Observable<DashboardResumo> {
    return this.http.get<DashboardResumo>(`${API_URL}/dashboard`);
  }

  // --- Disciplinas ---
  listarDisciplinas(busca = ''): Observable<Disciplina[]> {
    let params = new HttpParams();
    if (busca.trim()) {
      params = params.set('busca', busca.trim());
    }
    return this.http.get<Disciplina[]>(`${API_URL}/disciplinas`, { params });
  }

  criarDisciplina(nome: string, corHex: string): Observable<Disciplina> {
    return this.http.post<Disciplina>(`${API_URL}/disciplinas`, { nome, corHex });
  }

  atualizarDisciplina(id: number, nome: string, corHex: string): Observable<Disciplina> {
    return this.http.put<Disciplina>(`${API_URL}/disciplinas/${id}`, { nome, corHex });
  }

  excluirDisciplina(id: number): Observable<void> {
    return this.http.delete<void>(`${API_URL}/disciplinas/${id}`);
  }

  // --- Materiais ---
  listarMateriais(filtros?: {
    disciplinaId?: number;
    busca?: string;
    favorito?: boolean;
    comPendentes?: boolean;
  }): Observable<MaterialResumo[]> {
    let params = new HttpParams();
    if (filtros?.disciplinaId !== undefined) {
      params = params.set('disciplinaId', String(filtros.disciplinaId));
    }
    if (filtros?.busca?.trim()) {
      params = params.set('busca', filtros.busca.trim());
    }
    if (filtros?.favorito) {
      params = params.set('favorito', 'true');
    }
    if (filtros?.comPendentes) {
      params = params.set('comPendentes', 'true');
    }
    return this.http.get<MaterialResumo[]>(`${API_URL}/materiais`, { params });
  }

  obterMaterial(id: number): Observable<MaterialDetalhe> {
    return this.http.get<MaterialDetalhe>(`${API_URL}/materiais/${id}`);
  }

  criarMaterial(payload: CriarMaterialPayload): Observable<MaterialDetalhe> {
    return this.http.post<MaterialDetalhe>(`${API_URL}/materiais`, payload);
  }

  atualizarMaterial(id: number, payload: AtualizarMaterialPayload): Observable<MaterialDetalhe> {
    return this.http.put<MaterialDetalhe>(`${API_URL}/materiais/${id}`, payload);
  }

  alternarFavoritoMaterial(id: number): Observable<{ id: number; favorito: boolean }> {
    return this.http.patch<{ id: number; favorito: boolean }>(`${API_URL}/materiais/${id}/favorito`, {});
  }

  regenerarMaterial(id: number, payload: RegenerarMaterialPayload): Observable<MaterialDetalhe> {
    return this.http.post<MaterialDetalhe>(`${API_URL}/materiais/${id}/regenerar`, payload);
  }

  excluirMaterial(id: number): Observable<void> {
    return this.http.delete<void>(`${API_URL}/materiais/${id}`);
  }

  // --- Questões A-D revisáveis (cartões) ---
  adicionarCartao(materialId: number, payload: CartaoPayload): Observable<Cartao> {
    return this.http.post<Cartao>(`${API_URL}/materiais/${materialId}/cartoes`, payload);
  }

  editarCartao(cartaoId: number, payload: CartaoPayload): Observable<Cartao> {
    return this.http.put<Cartao>(`${API_URL}/materiais/cartoes/${cartaoId}`, payload);
  }

  excluirCartao(cartaoId: number): Observable<void> {
    return this.http.delete<void>(`${API_URL}/materiais/cartoes/${cartaoId}`);
  }

  // --- Quiz ---
  registrarTentativaQuiz(materialId: number, totalQuestoes: number, acertos: number): Observable<ResultadoQuiz> {
    return this.http.post<ResultadoQuiz>(`${API_URL}/materiais/${materialId}/quiz/tentativas`, {
      totalQuestoes,
      acertos
    });
  }

  converterErrosEmCartoes(materialId: number, questaoIds: number[]): Observable<{ adicionados: number }> {
    return this.http.post<{ adicionados: number }>(
      `${API_URL}/materiais/${materialId}/quiz/erros-para-cartoes`,
      { questaoIds }
    );
  }

  // --- Revisões em foco ---
  obterPendentes(disciplinaId?: number, materialId?: number): Observable<CartaoPendente[]> {
    let params = new HttpParams();
    if (disciplinaId !== undefined) {
      params = params.set('disciplinaId', String(disciplinaId));
    }
    if (materialId !== undefined) {
      params = params.set('materialId', String(materialId));
    }
    return this.http.get<CartaoPendente[]>(`${API_URL}/revisoes/pendentes`, { params });
  }

  responderRevisao(
    cartaoId: number,
    indiceEscolhido: number,
    qualidade?: number
  ): Observable<RespostaRevisao> {
    return this.http.post<RespostaRevisao>(`${API_URL}/revisoes/${cartaoId}/responder`, {
      indiceEscolhido,
      qualidade: qualidade ?? null
    });
  }

  // --- Progresso ---
  obterProgresso(dias: 7 | 30): Observable<ProgressoResposta> {
    const params = new HttpParams().set('dias', String(dias));
    return this.http.get<ProgressoResposta>(`${API_URL}/progresso`, { params });
  }
}
