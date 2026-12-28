> **If you want to read this page in English, [click here](../../README.md).**

# Ultimate 2C Toolbox

[![Licença: MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-1477cc)](../../LICENSE)
[![Plataforma: Windows 10 e 11](https://img.shields.io/badge/plataforma-Windows%2010%20%7C%2011-1b2838)](#requisitos)
[![.NET 10](https://img.shields.io/badge/.NET-10-512bd4)](#compilar-o-código)
[![Idiomas: inglês e português](https://img.shields.io/badge/idiomas-English%20%7C%20Portugu%C3%AAs-2a475e)](../../README.md)
[![Patch de bateria por Ghermin](https://img.shields.io/badge/patch%20de%20bateria-por%20Ghermin-1c8a4b)](https://github.com/Ghermin/8bitdo-2c-battery-patch)
[![Projeto não oficial](https://img.shields.io/badge/projeto-n%C3%A3o%20oficial-b97a00)](#garantia-e-risco)

Veja a bateria do seu controle **Ultimate 2C Wireless**, fabricado pela 8BitDo, no Windows, em avisos curtos que funcionam também durante o jogo. O controle não informa a bateria pelo dongle de 2.4 GHz; com o patch criado por [Ghermin](https://github.com/Ghermin/8bitdo-2c-battery-patch), ele passa a informar.

A primeira ferramenta daqui é o **Ultimate 2C Battery**, descrito nesta página. Outras ferramentas para o controle podem vir depois, sem data prevista.

[![Assista ao vídeo: como instalar o Ultimate 2C Battery](../media/preview.pt-BR.png)](../media/how-to-install.pt-BR.mp4)

**[Assista ao vídeo em português](../media/how-to-install.pt-BR.mp4)**: instalação, avisos, L4 e R4, e temas (2 min 40 s, com música e texto na tela).

> [!IMPORTANT]
> **Este é um projeto não oficial, sem nenhum vínculo com a 8BitDo.** O programa e o patch não são feitos, autorizados, patrocinados nem apoiados pela empresa. O nome dela aparece aqui só para identificar o controle compatível.

> [!CAUTION]
> **Este processo pode causar a perda da garantia.** Ele grava um firmware não oficial no controle e no dongle. Só continue se você entende e aceita isso. Leia antes [Garantia e risco](#garantia-e-risco).

## Conteúdo

- [O que ele faz](#o-que-ele-faz)
- [Requisitos](#requisitos)
- [Garantia e risco](#garantia-e-risco)
- [Opção 1: instalar com o exe](#opção-1-instalar-com-o-exe)
- [Opção 2: clonar e deixar seu agente de IA fazer](#opção-2-clonar-e-deixar-seu-agente-de-ia-fazer)
- [Usar o programa](#usar-o-programa)
- [L4 e R4](#l4-e-r4)
- [Como funciona](#como-funciona)
- [Versões de firmware e SHA-256](#versões-de-firmware-e-sha-256)
- [Voltar ao firmware original](#voltar-ao-firmware-original)
- [Limites conhecidos](#limites-conhecidos)
- [Compilar o código](#compilar-o-código)
- [Créditos](#créditos)
- [Licença e pedidos de remoção](#licença-e-pedidos-de-remoção)
- [Obrigado](#obrigado)

## O que ele faz

![Avisos de bateria: conectado, 25%, 10% e carregando](../media/notifications.pt-BR.png)

| Momento | Aviso |
|---|---|
| O controle conecta | `Conectado · 82%` |
| A bateria chega a 50% | Azul |
| A bateria chega a 25% e 15% | Amarelo |
| A bateria chega a 10% e 5% | Vermelho |
| O cabo USB é conectado | `Carregando` (pelo cabo não há uma porcentagem confiável) |
| O controle desliga | `Desconectado`, com a última bateria lida |
| O menu da Steam está aberto em um jogo, na área de trabalho ou no Big Picture | A bateria fica na tela até você fechar o menu |

Funciona em 2.4 GHz (com o patch) e em Bluetooth (sem nenhum patch, porque o Windows já sabe a bateria). O programa não injeta nada nos jogos nem na Steam, e não roda como administrador.

## Requisitos

- Windows 10 ou 11, de 64 bits.
- Um **8BitDo Ultimate 2C Wireless** (ID USB `2DC8:310A`) e o dongle de 2.4 GHz que veio com ele.
- Firmware do controle **1.09 ou anterior**, e firmware do dongle **1.00**. Qualquer outro é recusado, e nada é gravado.
- Um cabo USB **de dados**. Alguns cabos só carregam.
- Internet, para baixar o firmware oficial da 8BitDo.

## Garantia e risco

- **Você pode perder a garantia.** O manual da 8BitDo diz que modificações não autorizadas a anulam.
- Este projeto e o patch **não são oficiais**. Não peça suporte deles à 8BitDo.
- Gravar firmware sempre tem risco. O pior caso é faltar energia ou o cabo soltar durante a gravação.
- O patch foi testado em poucos aparelhos. O seu deve se comportar da mesma forma, mas não há garantia.
- O uso é por sua conta e risco. O programa é fornecido "como está", como diz a [licença](../../LICENSE).

**Se você não está totalmente ciente disso, ou não concorda, não instale o patch.** Você ainda pode instalar só os avisos e usar o controle em Bluetooth.

O que o processo faz para proteger você:

- Primeiro vem um backup completo de cada aparelho. Ele é lido duas vezes e comparado.
- Antes da gravação de verdade há uma simulação completa, que não grava nada.
- Cada aparelho só é gravado depois que você permite, um de cada vez.
- Verificações de SHA-256 interrompem o processo se o firmware não for exatamente o esperado.
- Tudo o que é gravado é relido e comparado. Se uma gravação falhar, o assistente tenta de novo e depois restaura o firmware oficial.

## Opção 1: instalar com o exe

Para quem só quer clicar e jogar.

1. Baixe o `Ultimate2CBattery-Setup.exe` na [versão mais recente](../../../../releases/latest).
2. Plugue o **dongle** no PC e ligue o **controle ao mesmo PC com um cabo USB de dados**. Deixe os dois conectados até o fim.
3. Abra o arquivo. Se o Windows mostrar uma tela azul, clique em **Mais informações** e depois em **Executar assim mesmo**. Ela aparece porque o arquivo não tem assinatura digital.
4. Siga o assistente: ele identifica os dois aparelhos, faz os backups e pede sua permissão antes de gravar o controle e de novo antes de gravar o dongle.
5. Tire o cabo, coloque a chave atrás do controle em **2.4G** e aperte **Home**. A bateria aparece no canto da tela.

Leva uns 5 minutos. **Não desconecte nada e não desligue o PC durante a gravação.** O assistente não precisa de mais nada instalado, e o programa passa a abrir com o Windows (dá para desligar isso).

## Opção 2: clonar e deixar seu agente de IA fazer

Para quem prefere que um agente de IA (Claude Code, Codex, Cursor e outros) confira tudo no computador antes de mexer no firmware.

```powershell
git clone https://github.com/Wesley-Sousa-Dev/Ultimate-2C-Toolbox.git
cd Ultimate-2C-Toolbox
```

Abra a pasta no seu agente e cole isto:

```text
Leia o AGENTS.md inteiro e siga-o para instalar o patch de bateria no meu 8BitDo Ultimate 2C Wireless.
Verifique a compatibilidade primeiro, faça os backups e rode as simulações.
Explique os riscos e espere meu SIM explícito antes de gravar o controle, e de novo antes de gravar o dongle.
Se algo não bater com o AGENTS.md, pare e me explique.
```

O [AGENTS.md](../../AGENTS.md) contém as regras de segurança, os comandos exatos, as respostas esperadas e o que fazer se algo falhar. O agente nunca deve gravar firmware sem a sua confirmação explícita, uma para cada aparelho.

## Usar o programa

O programa fica na bandeja, perto do relógio. Clique com o botão direito no ícone para:

- ver a bateria ou testar o aviso;
- configurar o L4 e o R4;
- [customizar a interface](#temas): cores, imagens, posição e tamanho;
- ligar ou desligar a bateria no menu da Steam e o início com o Windows.

O controle precisa estar no modo **X-input** (segure X + Home ao ligar) para a bateria aparecer em 2.4 GHz.

Em jogos em tela cheia exclusiva o aviso pode não aparecer. Use o modo janela sem bordas.

## Temas

No menu da bandeja, abra **Customizar interface**. Tudo o que você muda aparece na hora, e nada é salvo até você clicar em **Salvar e usar**.

- **Cores:** qualquer cor, pelo código, no quadro de cores ou com um conta-gotas que pega a cor de qualquer coisa na tela. Cada situação tem a sua: conectado, carregando, carga completa, bateria baixa e assim por diante.
- **Três imagens:** de fundo, intermediária e superior, cada uma com sua transparência, efeito fosco, vivacidade, tamanho e posição. Nas de cima, use PNG com fundo transparente. **GIF, WebP e SVG animados** também funcionam.
- **Um visual ou vários:** use o mesmo visual em todas as notificações ou dê um próprio a algumas delas.
- **Programa:** a janela que configura o L4 e o R4 tem cores, imagens, transparência e cantos próprios, e o menu da bandeja tem as cores dele.
- **Testar na tela:** mantém na tela a notificação que você está editando até você clicar em **Remover da tela**.

O programa vem com quatro temas: Steam, Oceano, Noite Vermelha e Rosa Choque. Mudar um deles cria uma cópia, então o original continua sempre lá.

Para compartilhar um tema, use **Exportar** e **Importar**. O arquivo exportado é um `.zip` com:

```text
theme.json     cores, transparência de cada imagem e em qual camada ela fica
assets/        as imagens
```

Seus temas ficam em `%LOCALAPPDATA%\Ultimate2CBattery\themes`, nesse mesmo formato, e desinstalar o programa não os apaga. Só compartilhe imagens que você tem o direito de compartilhar.

> [!WARNING]
> **Cuidado com temas baixados da internet.** Só use temas de pessoas e sites em que você confia. Um tema é sempre um `.zip` que você abre no programa, em **Importar**. Se vier como programa (`.exe`, `.msi`, `.bat`) ou pedir para instalar algo, não abra. Se o programa recusar um tema, não descompacte para tentar de outro jeito.

O programa verifica todo tema antes de importar e mostra o que encontrou:

- **Zip bombs:** arquivos que descompactam muito mais do que um tema precisa são recusados, pelo que é lido de verdade e não pelo tamanho que eles declaram. Também há limites de arquivos, pixels, quadros e memória.
- **Programas:** um tema só tem o `theme.json` e imagens. Se houver qualquer outra coisa dentro, uma senha ou um caminho que sai da pasta, o tema inteiro é recusado. O tipo de uma imagem vem do conteúdo dela, não do nome.
- **SVG:** pode carregar programas e acessar a internet, então um tema com um SVG dentro é recusado. Quando você adiciona o seu próprio SVG, ele é limpo, desenhado em um navegador isolado, com programas e rede desligados, e só as imagens prontas entram no tema. O programa avisa se precisou remover algo. Animações feitas com script não se movem.

Essas verificações diminuem o risco, mas nenhuma substitui o cuidado com a origem do arquivo.

## L4 e R4

**Por enquanto, o mapeamento do L4 e do R4 não é feito por software.** Ele é feito no próprio controle, com os botões dele, e fica gravado lá. O programa mostra os passos e depois testa se o botão certo chegou ao PC.

Estamos analisando como fazer isso diretamente pelo programa, assim como outras facilidades. **Ainda não há data prevista.**

## Como funciona

A instalação:

```mermaid
flowchart TD
    A[Conecte o dongle e o controle por cabo] --> B{Versões compatíveis?}
    B -- Não --> X[Para: nada é gravado]
    B -- Sim --> C[Backup, lido duas vezes e comparado]
    C --> D[Simulação, sem gravar]
    D --> E{Você permite gravar o controle?}
    E -- Não --> X
    E -- Sim --> F[Grava, relê e compara]
    F --> G{Você permite gravar o dongle?}
    G -- Não --> Y[Para: o controle funciona, sem a bateria em 2.4 GHz]
    G -- Sim --> H[Grava, relê e compara]
    H --> I[Instala o programa de avisos]
    F -. falhou .-> R[Tenta de novo e depois restaura o firmware oficial]
    H -. falhou .-> R
```

O caminho da bateria, depois do patch:

```mermaid
flowchart LR
    P[Controle<br>1.09 + patch] -- 2.4 GHz --> D[Dongle<br>1.00 + patch]
    D -- USB --> W[Programa de avisos]
    P -- Bluetooth --> O[Windows] --> W
    S[Logs da Steam] -- menu aberto ou fechado --> W
    W --> N[Aviso na tela]
```

De onde o assistente pega a ferramenta de patch e o firmware:

```mermaid
flowchart LR
    I[Assistente] --> G{GitHub do Ghermin<br>disponível?}
    G -- Sim --> V{SHA-256<br>esperado?}
    G -- Não --> K[Cópia de segurança neste projeto]
    V -- Não --> K
    V -- Sim --> T[Ferramenta de patch v1.0.0]
    K --> T
    T --> B[Firmware oficial 1.09<br>baixado da 8BitDo e conferido]
```

O assistente sempre tenta primeiro o repositório do Ghermin. A cópia de segurança existe para o caso de ele estar fora do ar ou deixar de existir. As duas são o mesmo arquivo, conferido pelo mesmo SHA-256. Os detalhes técnicos do patch estão na [documentação original](../../third_party/8bitdo-2c-battery-patch/source/docs/how-it-works.md), em inglês.

## Versões de firmware e SHA-256

O SHA-256 é a impressão digital de um arquivo: se um único byte muda, a impressão digital muda. O patch altera 9 bytes no controle e 34 no dongle, então **o firmware com o patch não tem mais o mesmo SHA-256 do oficial**. Isso é esperado.

| Área do firmware | SHA-256 |
|---|---|
| Controle, 1.09 oficial (conteúdo do arquivo) | `dfd443c77f831008aa453ee2c1c9cb6871c36f8947c548e61d4387fba0a9da70` |
| Controle, 1.09 com o patch | `01b2f36c92799c381b6b1c7ddb7d3f4f48813d43500f8fa993bfd4586c19bfe2` |
| Dongle, 1.00 de fábrica | `311768ba6c29453bf7ecc8bfb9b9f3d6810d65cd9f0992ff1d201566b441a792` |
| Dongle, 1.00 com o patch | `e106d8b50c5541bca0e9f00d76b2db00f520a99b3ef56af15af318381772deb4` |

O que isso significa na prática:

- **O patch só funciona nestas versões exatas.** Ele edita bytes em endereços fixos, e esses endereços podem mudar em qualquer outra versão. Se a 8BitDo lançar um firmware mais novo, a ferramenta o recusa.
- **Para funcionar em outra versão, é preciso revisar o código-fonte.** Alguém tem que analisar o novo firmware, encontrar os novos endereços e atualizar as edições e os valores de SHA-256 em [`Firmware.cs`](../../third_party/8bitdo-2c-battery-patch/source/src/Firmware.cs). Trocar só o SHA-256 para pular a verificação pode estragar o aparelho.
- **Outras modificações de firmware não se somam a esta.** No dongle, qualquer conteúdo diferente do 1.00 de fábrica é recusado. No controle, toda a área do firmware é substituída pela 1.09 oficial com o patch, então outra modificação se perde. Ferramentas feitas para o firmware original também podem recusar ou sobrescrever o firmware com o patch.
- **Atualizar pelo programa da 8BitDo remove o patch.** O controle continua funcionando, mas a bateria deixa de aparecer em 2.4 GHz.

## Voltar ao firmware original

Abra o `Ultimate2CBattery-Setup.exe`, escolha **Restaurar firmware original** e siga o assistente, com o controle no cabo e o dongle plugado.

- O controle volta para a **1.09** oficial, mesmo que antes tivesse uma versão mais antiga.
- O dongle volta para a **1.00** de fábrica.

Os backups ficam em `%LOCALAPPDATA%\Ultimate2CBattery-Firmware\backups`. **Não os compartilhe**: eles contêm o endereço Bluetooth, os pareamentos e o número de série dos seus aparelhos.

Para remover só o programa, use **Aplicativos instalados**, no Windows. Isso não altera o firmware.

## Limites conhecidos

- O patch e o programa foram testados em um conjunto de controle e dongle, no Windows 11.
- A ferramenta de patch foi testada em aparelhos reais. O assistente usa essa mesma ferramenta, mas a repetição e a restauração automáticas só foram testadas em simulação.
- O menu da Steam é detectado pelos logs que a Steam grava. Não é uma interface oficial, então uma atualização da Steam pode fazer isso parar.
- O firmware oficial 1.09 não está incluído aqui, porque pertence à 8BitDo. Se o servidor da 8BitDo deixar de oferecê-lo, o controle só poderá ser gravado ou restaurado com a sua própria cópia do arquivo `.dat` oficial, colocada em `%LOCALAPPDATA%\Ultimate2CBattery-Firmware`.
- A porcentagem é estimada pelo controle a partir da tensão da bateria. Logo depois da carga, ela pode cair alguns pontos rapidamente.

## Compilar o código

Você precisa do [SDK do .NET 10](https://dotnet.microsoft.com/download) no Windows.

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build.ps1
```

O script roda os testes e cria o programa e o assistente em `artifacts`. Para ver as telas do assistente sem tocar em nenhum aparelho, abra-o com `--demo=ok`, `--demo=fail` ou `--demo=incompatible`.

| Pasta | Conteúdo |
|---|---|
| [`src/Ultimate2CBattery`](../../src/Ultimate2CBattery) | O programa de avisos e o assistente de instalação (C#, WPF) |
| [`tests`](../../tests) | Testes automáticos |
| [`third_party`](../../third_party/8bitdo-2c-battery-patch) | Patch do Ghermin: cópia de segurança do programa, código-fonte e licença |
| [`scripts`](../../scripts) | Compilação e desinstalação |
| [`video`](../../video) | Código-fonte do vídeo em 3D |
| [`docs`](..) | Esta página em português, imagens e vídeos |

## Créditos

**O patch de bateria foi criado por [Ghermin](https://github.com/Ghermin).** Sem esse trabalho, este projeto não existiria: Ghermin descobriu como o firmware funciona, escreveu o patch e fez a ferramenta que o grava com segurança.

**Por favor, visite [Ghermin/8bitdo-2c-battery-patch](https://github.com/Ghermin/8bitdo-2c-battery-patch) e deixe uma estrela.** Leva um segundo e reconhece quem resolveu a parte difícil.

O processo de atualização usado pela ferramenta vem de [arithon-f/8bitdo-ultimate-2c-toolkit](https://github.com/arithon-f/8bitdo-ultimate-2c-toolkit), como o próprio projeto do Ghermin credita.

Este repositório acrescenta o programa de avisos, o assistente de instalação, o assistente do L4 e R4 e a documentação.

## Licença e pedidos de remoção

Este projeto **não tem fins lucrativos**. Ele é gratuito e foi feito para ajudar outros jogadores.

- O código deste repositório está sob a [licença MIT](../../LICENSE).
- O patch do Ghermin também está sob a licença MIT. A [licença e o aviso de direitos autorais](../../third_party/8bitdo-2c-battery-patch/LICENSE) são mantidos no repositório e dentro do assistente. Os outros componentes estão em [THIRD-PARTY-NOTICES.md](../../THIRD-PARTY-NOTICES.md).
- **Se o autor original do patch pedir que ele seja removido deste projeto, ele será removido.** Basta abrir uma issue neste repositório.
- 8BitDo, Ultimate 2C, Steam e Windows são marcas ou nomes de produtos de seus donos. Eles são usados aqui só para descrever a compatibilidade. Este projeto não usa os logos deles e não é afiliado a nenhum deles, nem tem o apoio deles.

## Obrigado

Se este projeto ajudou você, uma estrela é muito bem-vinda, e obrigado a todos que deixarem uma. Mas [dê uma ao Ghermin](https://github.com/Ghermin/8bitdo-2c-battery-patch) primeiro.

Boa jogatina, e que a sua bateria nunca acabe no meio de um chefão.
