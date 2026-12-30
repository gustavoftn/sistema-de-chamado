import { situacaoPrazo } from './tempo'
import { nomePrioridade, nomeStatus, type Resumo } from './tipos'

export function Prazo({ chamado }: { chamado: Resumo }) {
  const { usado, tom, texto } = situacaoPrazo(chamado)
  return (
    <div className={`prazo ${tom}`}>
      <span>{texto}</span>
      <div className="trilho" aria-hidden="true"><i style={{ width: `${usado}%` }} /></div>
    </div>
  )
}

export function Selos({ chamado: c }: { chamado: Resumo }) {
  return (
    <div className="selos">
      <span className={`selo ${c.status}`}>{nomeStatus[c.status]}</span>
      <span className={`selo ${c.prioridade}`}>{nomePrioridade[c.prioridade]}</span>
      <span className="selo">{c.nivel}</span>
      <span className="selo">{c.categoria}</span>
    </div>
  )
}

export const Erro = ({ texto }: { texto: string }) => (texto ? <p className="erro" role="alert">{texto}</p> : null)
