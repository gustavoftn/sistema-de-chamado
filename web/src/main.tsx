import { StrictMode, useEffect, useState } from 'react'
import { createRoot } from 'react-dom/client'
import { guardarSessao, lerSessao, quandoExpirar } from './api'
import { Chamado } from './Chamado'
import './estilo.css'
import { Lista } from './Lista'
import { Login } from './Login'
import { Novo } from './Novo'
import { Painel } from './Painel'
import { nomePerfil, type Sessao, type Usuario } from './tipos'

function useRota() {
  const [rota, setRota] = useState(location.hash.slice(1) || '/')
  useEffect(() => {
    const mudou = () => { setRota(location.hash.slice(1) || '/'); scrollTo(0, 0) }
    addEventListener('hashchange', mudou)
    return () => removeEventListener('hashchange', mudou)
  }, [])
  return rota
}

function Conteudo({ rota, usuario }: { rota: string; usuario: Usuario }) {
  const id = /^\/chamados\/(\d+)$/.exec(rota)?.[1]
  if (id) return <Chamado key={id} id={Number(id)} usuario={usuario} />
  if (rota === '/novo') return <Novo />
  if (rota === '/painel' && usuario.perfil === 'Gestor') return <Painel />
  return <Lista usuario={usuario} />
}

function App() {
  const [sessao, setSessao] = useState(lerSessao)
  const rota = useRota()

  function trocar(nova: Sessao | null) {
    guardarSessao(nova)
    if (!nova) location.hash = '#/'
    setSessao(nova)
  }
  useEffect(() => quandoExpirar(() => trocar(null)), [])

  if (!sessao) return <Login aoEntrar={trocar} />
  const { usuario } = sessao
  return (
    <>
      <nav className="topo">
        <a className="marca" href="#/">Chamados de TI</a>
        {usuario.perfil === 'Gestor' && <a href="#/painel" aria-current={rota === '/painel' ? 'page' : undefined}>Painel</a>}
        <span className="quem">{usuario.nome}<small>{nomePerfil[usuario.perfil]}</small></span>
        <button onClick={() => trocar(null)}>Sair</button>
      </nav>
      <main className="pagina"><Conteudo rota={rota} usuario={usuario} /></main>
    </>
  )
}

createRoot(document.getElementById('root')!).render(<StrictMode><App /></StrictMode>)
