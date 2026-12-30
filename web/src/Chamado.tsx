import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { api, mensagem } from './api'
import { Erro, Prazo, Selos } from './Pecas'
import { dataHora } from './tempo'
import { nomeEvento, type Detalhe, type Usuario } from './tipos'

type Acao = 'comentar' | 'escalar' | 'resolver' | 'reabrir'

const formularios: Record<Acao, { rotulo: string; pergunta: string; botao: string }> = {
  comentar: { rotulo: 'Comentar', pergunta: 'Comentário', botao: 'Enviar comentário' },
  escalar: { rotulo: 'Escalar para o N2', pergunta: 'Por que o N2 precisa assumir?', botao: 'Escalar para o N2' },
  resolver: { rotulo: 'Resolver', pergunta: 'O que resolveu o problema?', botao: 'Marcar como resolvido' },
  reabrir: { rotulo: 'Reabrir', pergunta: 'O que voltou a acontecer?', botao: 'Reabrir chamado' },
}

/** Só mostra o que a pessoa pode fazer agora. Quem decide de verdade é a API. */
function acoesPossiveis(c: Detalhe, eu: Usuario): Acao[] {
  if (c.resumo.status === 'Resolvido') return c.solicitanteId === eu.id ? ['reabrir'] : []
  const acoes: Acao[] = ['comentar']
  if (c.resumo.status === 'EmAtendimento' && c.tecnicoId === eu.id) {
    if (c.resumo.nivel === 'N1') acoes.push('escalar')
    acoes.push('resolver')
  }
  return acoes
}

export function Chamado({ id, usuario }: { id: number; usuario: Usuario }) {
  const [chamado, setChamado] = useState<Detalhe | null>(null)
  const [escolhida, setEscolhida] = useState<Acao | null>(null)
  const [erro, setErro] = useState('')
  const [erroNoForm, setErroNoForm] = useState(false) // Mostra o erro perto do botão usado.
  const [enviando, setEnviando] = useState(false)

  const carregar = useCallback(() => api<Detalhe>(`/chamados/${id}`).then(setChamado, f => setErro(mensagem(f))), [id])
  useEffect(() => { void carregar() }, [carregar])

  async function executar(acao: Acao | 'assumir', corpo: unknown) {
    setEnviando(true)
    setErro('')
    try {
      setChamado(await api<Detalhe>(`/chamados/${id}/${acao}`, corpo))
      setEscolhida(null)
    } catch (falha) {
      setErro(mensagem(falha))
      setErroNoForm(acao !== 'assumir')
      void carregar() // Alguém pode ter mexido antes: mostra a situação atual.
    } finally {
      setEnviando(false)
    }
  }

  if (!chamado) return <><a className="voltar" href="#/">Voltar para os chamados</a>{erro ? <Erro texto={erro} /> : <p className="apoio">Carregando…</p>}</>

  const c = chamado.resumo
  const acoes = acoesPossiveis(chamado, usuario)
  const acao = escolhida && acoes.includes(escolhida) ? escolhida : acoes[0]
  const form = acao && formularios[acao]

  function enviar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    if (acao) void executar(acao, { texto: new FormData(e.currentTarget).get('texto') })
  }

  return (
    <>
      <a className="voltar" href="#/">Voltar para os chamados</a>
      <header className="cabeca">
        <span className="numero">#{c.id}</span>
        <h1>{c.titulo}</h1>
        <Selos chamado={c} />
      </header>
      <div className="detalhe">
        <section>
          <p className="descricao">{chamado.descricao}</p>

          <h2>Histórico</h2>
          <ol className="historico">
            {chamado.eventos.map(e => (
              <li key={e.id} className={e.tipo}>
                <p><strong>{e.autor}</strong> {nomeEvento[e.tipo]} <time dateTime={e.em}>{dataHora(e.em)}</time></p>
                {e.tipo !== 'Abertura' && e.tipo !== 'Assumido' && <p className="fala">{e.texto}</p>}
              </li>
            ))}
          </ol>

          {form && (
            <form key={`${acao}-${chamado.eventos.length}`} className="cartao acao" onSubmit={enviar}>
              {acoes.length > 1 && (
                <div className="abas" role="group" aria-label="Ação">
                  {acoes.map(a => <button key={a} type="button" aria-pressed={a === acao} onClick={() => setEscolhida(a)}>{formularios[a].rotulo}</button>)}
                </div>
              )}
              <label>{form.pergunta}<textarea name="texto" required maxLength={4000} rows={3} /></label>
              {erroNoForm && <Erro texto={erro} />}
              <button className="principal" disabled={enviando}>{enviando ? 'Enviando…' : form.botao}</button>
            </form>
          )}
        </section>

        <aside className="cartao">
          <Prazo chamado={c} />
          <dl>
            <dt>Prazo</dt><dd>{dataHora(c.prazo)}</dd>
            <dt>Aberto em</dt><dd>{dataHora(c.abertoEm)}</dd>
            <dt>Solicitante</dt><dd>{c.solicitante}</dd>
            <dt>Técnico</dt><dd>{c.tecnico ?? 'Ninguém assumiu'}</dd>
          </dl>
          {usuario.perfil === 'Tecnico' && c.status === 'Aberto' && (
            <button className="principal" disabled={enviando} onClick={() => void executar('assumir', {})}>Assumir chamado</button>
          )}
          {!(erroNoForm && form) && <Erro texto={erro} />}
        </aside>
      </div>
    </>
  )
}
