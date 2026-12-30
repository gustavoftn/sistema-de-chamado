import { useState, type FormEvent } from 'react'
import { api, mensagem } from './api'
import { Erro } from './Pecas'
import { categorias, nomePrioridade, opcoes, prazoPrioridade, type Detalhe } from './tipos'

export function Novo() {
  const [erro, setErro] = useState('')
  const [enviando, setEnviando] = useState(false)

  async function abrir(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const dados = Object.fromEntries(new FormData(e.currentTarget))
    setEnviando(true)
    setErro('')
    try {
      const novo = await api<Detalhe>('/chamados', dados)
      location.hash = `#/chamados/${novo.resumo.id}`
    } catch (falha) {
      setErro(mensagem(falha))
      setEnviando(false)
    }
  }

  return (
    <>
      <a className="voltar" href="#/">Voltar para os chamados</a>
      <form className="cartao" onSubmit={abrir}>
        <h1>Abrir chamado</h1>
        <label>Título<input name="titulo" required minLength={5} maxLength={120} placeholder="Ex.: Impressora do financeiro não imprime" /></label>
        <label>O que está acontecendo?<textarea name="descricao" required minLength={10} maxLength={4000} rows={5} placeholder="Desde quando acontece, o que aparece na tela e o que você já tentou" /></label>
        <div className="dupla">
          <label>Categoria
            <select name="categoria" required defaultValue="">
              <option value="" disabled>Escolha</option>
              {categorias.map(c => <option key={c}>{c}</option>)}
            </select>
          </label>
          <label>Prioridade
            <select name="prioridade" defaultValue="Media">
              {opcoes(nomePrioridade).map(([v, n]) => <option key={v} value={v}>{n}: solução em até {prazoPrioridade[v]}</option>)}
            </select>
          </label>
        </div>
        <Erro texto={erro} />
        <button className="principal" disabled={enviando}>{enviando ? 'Abrindo…' : 'Abrir chamado'}</button>
      </form>
    </>
  )
}
