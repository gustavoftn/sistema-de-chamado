import { useState, type FormEvent } from 'react'
import { api, mensagem } from './api'
import { Erro } from './Pecas'
import type { Sessao } from './tipos'

export function Login({ aoEntrar }: { aoEntrar: (s: Sessao) => void }) {
  const [erro, setErro] = useState('')
  const [enviando, setEnviando] = useState(false)

  async function entrar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const dados = new FormData(e.currentTarget)
    setEnviando(true)
    setErro('')
    try {
      aoEntrar(await api<Sessao>('/login', { email: dados.get('email'), senha: dados.get('senha') }))
    } catch (falha) {
      setErro(mensagem(falha))
      setEnviando(false)
    }
  }

  return (
    <main className="entrada">
      <form className="cartao" onSubmit={entrar}>
        <h1>Chamados de TI</h1>
        <p className="apoio">Entre para abrir ou atender um chamado.</p>
        <label>E-mail<input name="email" type="email" autoComplete="username" required autoFocus /></label>
        <label>Senha<input name="senha" type="password" autoComplete="current-password" required /></label>
        <Erro texto={erro} />
        <button className="principal" disabled={enviando}>{enviando ? 'Entrando…' : 'Entrar'}</button>
      </form>
    </main>
  )
}
