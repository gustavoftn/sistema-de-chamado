import { useEffect, useState } from 'react'
import { api, mensagem } from './api'
import { Erro } from './Pecas'
import type { Relatorio } from './tipos'

const numero = (n: number) => n.toLocaleString('pt-BR')

export function Painel() {
  const [r, setR] = useState<Relatorio | null>(null)
  const [erro, setErro] = useState('')
  useEffect(() => { api<Relatorio>('/relatorio').then(setR, f => setErro(mensagem(f))) }, [])

  if (!r) return erro ? <Erro texto={erro} /> : <p className="apoio">Carregando…</p>
  const maior = Math.max(1, ...r.categorias.map(c => c.total))

  return (
    <>
      <header className="titulo"><div><h1>Painel do gestor</h1><p className="apoio">Todos os chamados registrados até agora</p></div></header>
      <dl className="numeros">
        <div><dt>Abertos</dt><dd>{r.abertos}</dd></div>
        <div><dt>Em atendimento</dt><dd>{r.emAtendimento}</dd></div>
        <div className={r.pendentesAtrasados ? 'alerta' : ''}><dt>Pendentes atrasados</dt><dd>{r.pendentesAtrasados}</dd></div>
        <div><dt>Resolvidos</dt><dd>{r.resolvidos}</dd></div>
        <div><dt>Resolvidos no prazo</dt><dd>{r.percentualNoPrazo === null ? 'Sem dados' : `${numero(r.percentualNoPrazo)}%`}</dd></div>
      </dl>
      <div className="quadros">
        <section className="cartao">
          <h2>Por categoria</h2>
          <ul className="barras">
            {r.categorias.map(c => (
              <li key={c.categoria}><span>{c.categoria}</span><i style={{ width: `${(c.total / maior) * 100}%` }} aria-hidden="true" /><b>{c.total}</b></li>
            ))}
          </ul>
        </section>
        <section className="cartao">
          <h2>Por técnico</h2>
          <table>
            <thead><tr><th>Técnico</th><th>Atendendo</th><th>Resolvidos</th><th>Tempo médio</th></tr></thead>
            <tbody>
              {r.tecnicos.map((t, i) => (
                <tr key={i}><td>{t.tecnico}</td><td>{t.emAtendimento}</td><td>{t.resolvidos}</td><td>{t.mediaHoras === null ? 'Sem dados' : `${numero(t.mediaHoras)} h`}</td></tr>
              ))}
            </tbody>
          </table>
        </section>
      </div>
    </>
  )
}
