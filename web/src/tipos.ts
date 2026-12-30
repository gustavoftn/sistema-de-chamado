export type Perfil = 'Usuario' | 'Tecnico' | 'Gestor'
export type Categoria = 'Hardware' | 'Software' | 'Rede' | 'Acesso' | 'Outro'
export type Prioridade = 'Critica' | 'Alta' | 'Media' | 'Baixa'
export type Nivel = 'N1' | 'N2'
export type Status = 'Aberto' | 'EmAtendimento' | 'Resolvido'
export type TipoEvento = 'Abertura' | 'Assumido' | 'Comentario' | 'Escalado' | 'Resolvido' | 'Reaberto'

export interface Usuario { id: number; nome: string; perfil: Perfil }
export interface Sessao { token: string; usuario: Usuario }

export interface Resumo {
  id: number
  titulo: string
  categoria: Categoria
  prioridade: Prioridade
  nivel: Nivel
  status: Status
  solicitante: string
  tecnico: string | null
  abertoEm: string
  prazo: string
  resolvidoEm: string | null
}

export interface Pagina { itens: Resumo[]; total: number; numero: number; tamanho: number }
export interface Evento { id: number; tipo: TipoEvento; autor: string; texto: string; em: string }

export interface Detalhe {
  resumo: Resumo
  descricao: string
  solicitanteId: number
  tecnicoId: number | null
  eventos: Evento[]
}

export interface Relatorio {
  abertos: number
  emAtendimento: number
  resolvidos: number
  pendentesAtrasados: number
  percentualNoPrazo: number | null
  categorias: { categoria: Categoria; total: number }[]
  tecnicos: { tecnico: string; emAtendimento: number; resolvidos: number; mediaHoras: number | null }[]
}

export const nomePerfil: Record<Perfil, string> = { Usuario: 'Usuário', Tecnico: 'Técnico', Gestor: 'Gestor' }
export const nomeStatus: Record<Status, string> = { Aberto: 'Aberto', EmAtendimento: 'Em atendimento', Resolvido: 'Resolvido' }
export const nomePrioridade: Record<Prioridade, string> = { Critica: 'Crítica', Alta: 'Alta', Media: 'Média', Baixa: 'Baixa' }
export const prazoPrioridade: Record<Prioridade, string> = { Critica: '4 horas', Alta: '8 horas', Media: '24 horas', Baixa: '72 horas' }
export const categorias: Categoria[] = ['Hardware', 'Software', 'Rede', 'Acesso', 'Outro']
export const nomeEvento: Record<TipoEvento, string> = {
  Abertura: 'abriu o chamado',
  Assumido: 'assumiu o atendimento',
  Comentario: 'comentou',
  Escalado: 'escalou para o N2',
  Resolvido: 'resolveu',
  Reaberto: 'reabriu',
}

export const opcoes = <K extends string>(nomes: Record<K, string>) => Object.entries(nomes) as [K, string][]
