import type { Sessao } from './tipos'

const CHAVE = 'helpdesk.sessao'

export function lerSessao(): Sessao | null {
  try {
    return JSON.parse(sessionStorage.getItem(CHAVE) ?? 'null') as Sessao | null
  } catch {
    return null
  }
}

export function guardarSessao(sessao: Sessao | null) {
  if (sessao) sessionStorage.setItem(CHAVE, JSON.stringify(sessao))
  else sessionStorage.removeItem(CHAVE)
}

let aoExpirar = () => {}
export const quandoExpirar = (fn: () => void) => { aoExpirar = fn }

/** Chama a API e devolve o JSON, ou lança um erro com texto pronto para mostrar. */
export async function api<T>(caminho: string, corpo?: unknown): Promise<T> {
  const token = lerSessao()?.token
  let resposta: Response
  try {
    resposta = await fetch(`/api${caminho}`, {
      method: corpo === undefined ? 'GET' : 'POST',
      headers: {
        ...(corpo !== undefined && { 'Content-Type': 'application/json' }),
        ...(token && { Authorization: `Bearer ${token}` }),
      },
      body: corpo === undefined ? undefined : JSON.stringify(corpo),
    })
  } catch {
    throw new Error('Não foi possível falar com o servidor. Verifique a conexão.')
  }

  if (resposta.ok) return (await resposta.json()) as T
  if (resposta.status === 401 && token) {
    aoExpirar()
    throw new Error('Sua sessão terminou. Entre de novo.')
  }
  if (resposta.status === 429) throw new Error('Muitas tentativas. Espere um minuto e tente de novo.')

  const problema = (await resposta.json().catch(() => null)) as { detail?: string; errors?: Record<string, string[]> } | null
  const validacao = Object.values(problema?.errors ?? {}).flat().join(' ')
  throw new Error(validacao || problema?.detail || 'Algo deu errado no servidor. Tente de novo.')
}

export const mensagem = (erro: unknown) => (erro instanceof Error ? erro.message : 'Algo deu errado.')
