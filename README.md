# Chamados de TI (help desk)

Sistema para abrir, atender e acompanhar chamados de suporte. Feito com **C# (ASP.NET Core 10)**, **Entity Framework Core com SQLite** e **React com TypeScript**.

## O que ele faz

| Perfil | Pode |
| --- | --- |
| Usuário | Abrir chamados, ver só os próprios, comentar e reabrir o que foi resolvido |
| Técnico | Ver a fila toda, assumir, comentar, escalar do N1 para o N2 e resolver |
| Gestor | Ver a fila toda, comentar e consultar o painel de resultados |

O caminho de um chamado:

```
Aberto (N1) -> Em atendimento -> Resolvido -> (reabrir) -> Aberto
                     |
                     +-> escalar -> Aberto (N2) -> Em atendimento -> Resolvido
```

O prazo (SLA) depende da prioridade: crítica 4 h, alta 8 h, média 24 h, baixa 72 h. São horas corridas. Escalar não muda o prazo; reabrir começa um novo.

## Como rodar

Você precisa do [.NET SDK 10](https://dotnet.microsoft.com/download) e do [Node.js 24](https://nodejs.org).

Em um terminal, na pasta do projeto, ligue a API:

```powershell
dotnet run --project api
```

Em outro terminal, instale as dependências da tela (só na primeira vez) e ligue-a:

```powershell
npm --prefix web ci
npm --prefix web run dev
```

Abra <http://localhost:5173>. O banco e os dados de exemplo são criados sozinhos na primeira vez.

| Entrar como | E-mail |
| --- | --- |
| Usuário | `ana@demo.test` ou `bruno@demo.test` |
| Técnico | `carla@demo.test` ou `diego@demo.test` |
| Gestor | `elisa@demo.test` |

A senha de teste está em `api/appsettings.Development.json`, no campo `Demo:Senha`. Esses usuários só existem em desenvolvimento.

Para recomeçar do zero, pare a API e apague os arquivos `api/helpdesk.db*`.

## Testes

```powershell
dotnet test
```

São 30 testes. Uns conferem as regras do chamado; outros sobem a API inteira com um banco temporário e conferem login, permissões, prazo, validação, relatório e o conflito entre dois técnicos.

## Como está organizado

```
api/Dominio     Regras do chamado, sem depender de banco nem de web
api/Dados       Banco, migrations e dados de demonstração
api/Endpoints   Endereços da API e formatos de entrada e saída
api/Servicos    Token de login e tratamento de erros
tests/          Testes automáticos
web/src/        Tela em React
```

## Decisões

- **As regras ficam na classe `Chamado`.** Só dá para mudar o status por métodos como `Assumir` e `Resolver`, que checam a regra e gravam o histórico juntos. Nenhum endpoint consegue pular isso.
- **Dois técnicos no mesmo chamado.** Cada chamado tem um código de versão que muda a cada gravação. Se os dois leram a mesma versão, o segundo a gravar recebe `409 Conflict`, e a tela mostra a situação atual.
- **Permissão é conferida na API.** A tela esconde o que a pessoa não pode fazer, mas é só conforto. Chamado de outra pessoa responde `404`, para não revelar que existe.
- **Login.** A senha é guardada como hash. O acesso usa um token JWT de 8 horas. Há limite de tentativas por minuto.
- **Chave do JWT.** Em desenvolvimento, é sorteada a cada execução (reiniciar a API encerra as sessões). Em produção, vem da variável `Jwt__Chave`; sem ela a API não sobe.
- **SQLite.** Roda sem instalar servidor de banco. Como o acesso é pelo EF Core, trocar de banco exige mudar o provedor e gerar novas migrations.

## Docker

**Ainda não testado:** o `Dockerfile` e o `compose.yaml` foram escritos em uma máquina sem Docker. A publicação da API com a tela junto, que é o que a imagem faz, foi testada fora dele.

Crie um arquivo `.env` com `JWT_CHAVE=` seguido de pelo menos 32 caracteres aleatórios, rode o comando e abra <http://localhost:8080>:

```powershell
docker compose up --build
```

O compose é uma demonstração local, com os usuários de teste. Não use essa configuração na internet.

## Limites e próximos passos

- **Cadastro de usuários.** Ainda não existe. Por isso, em produção o sistema sobe sem ninguém para entrar. É o primeiro passo antes de um uso real.
- Contar o prazo em horário comercial.
- Calcular o relatório no banco. Hoje a API carrega todos os chamados para somar, o que só serve para volumes pequenos.
- Avisos por e-mail e anexos.
- Trocar para MySQL ou SQL Server quando houver muitos acessos ao mesmo tempo.
- Atrás de um proxy, configurar o endereço real de quem acessa. Sem isso, o limite de login vale para todos juntos.
