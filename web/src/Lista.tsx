import { useEffect, useState } from 'react'
import { api, mensagem } from './api'
import { Erro, Prazo, Selos } from './Pecas'
import { nomePrioridade, nomeStatus, opcoes, type Pagina, type Usuario } from './tipos'

const semFiltro = { status: '', prioridade: '', nivel: '', busca: '' }

export function Lista({ usuario }: { usuario: Usuario }) {
  const [filtros, setFiltros] = useState(semFiltro)
  const [numero, setNumero] = useState(1)
  const [pagina, setPagina] = useState<Pagina | null>(null)
  const [erro, setErro] = useState('')

  useEffect(() => {
    // Se o filtro mudar antes da resposta chegar, a resposta antiga é ignorada.
    let atual = true
    const espera = setTimeout(async () => {
      const parametros = new URLSearchParams({ pagina: String(numero) })
      for (const [nome, valor] of Object.entries(filtros)) if (valor) parametros.set(nome, valor)
      try {
        const nova = await api<Pagina>(`/chamados?${parametros}`)
        if (atual) { setPagina(nova); setErro('') }
      } catch (falha) {
        if (atual) setErro(mensagem(falha))
      }
    }, filtros.busca ? 250 : 0)
    return () => { atual = false; clearTimeout(espera) }
  }, [filtros, numero])

  const filtrar = (nome: keyof typeof semFiltro, valor: string) => { setFiltros({ ...filtros, [nome]: valor }); setNumero(1) }
  const filtrando = Object.values(filtros).some(Boolean)
  const paginas = pagina ? Math.max(1, Math.ceil(pagina.total / pagina.tamanho)) : 1

  return (
    <>
      <header className="titulo">
        <div>
          <h1>{usuario.perfil === 'Usuario' ? 'Meus chamados' : 'Fila de chamados'}</h1>
          <p className="apoio">{pagina ? `${pagina.total} ${pagina.total === 1 ? 'chamado' : 'chamados'}, os mais urgentes primeiro` : erro ? '' : 'Carregando…'}</p>
        </div>
        <a className="botao principal" href="#/novo">Abrir chamado</a>
      </header>

      <div className="filtros">
        <input type="search" aria-label="Buscar pelo título" placeholder="Buscar pelo título" value={filtros.busca} onChange={e => filtrar('busca', e.target.value)} />
        <select aria-label="Status" value={filtros.status} onChange={e => filtrar('status', e.target.value)}>
          <option value="">Todos os status</option>
          {opcoes(nomeStatus).map(([v, n]) => <option key={v} value={v}>{n}</option>)}
        </select>
        <select aria-label="Prioridade" value={filtros.prioridade} onChange={e => filtrar('prioridade', e.target.value)}>
          <option value="">Toda prioridade</option>
          {opcoes(nomePrioridade).map(([v, n]) => <option key={v} value={v}>{n}</option>)}
        </select>
        <select aria-label="Nível" value={filtros.nivel} onChange={e => filtrar('nivel', e.target.value)}>
          <option value="">N1 e N2</option>
          <option>N1</option>
          <option>N2</option>
        </select>
      </div>

      <Erro texto={erro} />
      {pagina?.itens.length === 0 && (
        <div className="vazio">
          <p>{filtrando ? 'Nenhum chamado combina com esses filtros.' : 'Nenhum chamado por aqui.'}</p>
          {filtrando && <button onClick={() => { setFiltros(semFiltro); setNumero(1) }}>Limpar filtros</button>}
        </div>
      )}
      <ul className="fila">
        {pagina?.itens.map(c => (
          <li key={c.id}>
            <a href={`#/chamados/${c.id}`}>
              <span className="numero">#{c.id}</span>
              <div className="corpo">
                <strong>{c.titulo}</strong>
                <Selos chamado={c} />
                <small>{c.solicitante}{c.tecnico ? `, com ${c.tecnico}` : ', sem técnico'}</small>
              </div>
              <Prazo chamado={c} />
            </a>
          </li>
        ))}
      </ul>
      {paginas > 1 && (
        <nav className="paginas" aria-label="Páginas">
          <button disabled={numero <= 1} onClick={() => setNumero(numero - 1)}>Anterior</button>
          <span>Página {numero} de {paginas}</span>
          <button disabled={numero >= paginas} onClick={() => setNumero(numero + 1)}>Próxima</button>
        </nav>
      )}
    </>
  )
}
