# Retro Runner

Jogo idle para PC: um carro anda sozinho por uma estrada infinita e acelera conforme você digita no computador, em qualquer programa. Os quilômetros viram pontos, e os pontos compram carros, cores, luzes, acessórios e cenários.

**Estado atual:** fases 0 a 3 prontas (núcleo, progressão, tutorial, menu, personalização e mundo). Arte provisória em low-poly feita por código.

## Decisões

| Tema | Decisão |
|---|---|
| Plataforma | Windows, distribuído pelo **itch.io** |
| Arte | 3D low-poly. Os modelos serão refinados no Blender depois; por enquanto o foco é deixar o jogo 100% funcional com peças provisórias |
| Multiplayer (aba Sala) | Fora da primeira versão, a definir depois |
| Empresa | Suricatus Games (save em `%USERPROFILE%\AppData\LocalLow\Suricatus Games\Retro Runner`) |
| Ganhos offline | Não há: o carro só anda com o jogo aberto |
| Acessórios | Só visuais, sem efeito na velocidade |
| Idiomas | Português (Brasil) e inglês desde o início |

## Como rodar

1. Abra a pasta `Retro Runner/` no Unity **6000.3.5f2**.
2. Abra qualquer cena (ex.: `Assets/Scenes/SampleScene`) e aperte **Play**. O jogo se monta sozinho (`GameBootstrap`).
3. Na primeira vez aparece o tutorial "Escolha seu 1º carro!". Depois disso, digite em qualquer janela e veja o carro acelerar.

Teclas, com a janela do jogo em foco:

| Tecla | Ação |
|---|---|
| Esc | Fecha o menu |
| F4 | Mostra ou esconde o painel de depuração (só no Editor e em builds de desenvolvimento) |
| F5 | Troca o idioma (idem) |
| F6 | +10.000 pontos, para testar compras (idem) |

Menus do Editor:

- **Retro Runner > Aplicar configurações do projeto**: rodar em segundo plano, janela 640×400 redimensionável, instância única.
- **Retro Runner > Save > Abrir pasta do save** e **Apagar save (volta ao tutorial)**. O Editor e o jogo compilado usam o mesmo save.

## Como funciona

```
teclas (hook global do Windows) → ritmo em teclas/s → velocidade-alvo → velocidade → distância → pontos na carteira
```

- **Captura** (`Scripts/Typing`): um hook de teclado de baixo nível, numa thread própria, só **conta** teclas. Não guarda nem envia quais teclas foram pressionadas. Ignora tecla segurada, modificadores (Shift, Ctrl, Alt, Win) e teclas injetadas por software (macros). O hook é renovado a cada 60 s, porque o Windows pode removê-lo sem avisar. Fora do Windows, ou se o hook falhar, o jogo conta só com a janela em foco.
- **Ritmo** (`TypingRateMeter`): média móvel exponencial (τ = 1,5 s), com teto de 15 teclas/s.
- **Velocidade** (`SpeedModel`): `cruzeiro + (máxima − cruzeiro) × (ritmo / ritmoMáximo)^expoente`. O carro nunca fica abaixo do cruzeiro. Digitar acima de 4 teclas/s por 10 s ativa o **turbo** (+20% da máxima por 6 s).
- **Pontos** = km percorridos × pontos por km do carro. Só contam depois de escolher o primeiro carro.
- **Estrada** (`EndlessRoad`): o carro fica parado na origem e os trechos da estrada são reciclados, para as coordenadas não crescerem em sessões longas.

### Carros

Três tipos, cada um rende mais num estilo de digitação, com três níveis cada. Os de nível 1 são os iniciais do tutorial. Em cada nível os três tipos ficam a menos de 10% um do outro na média dos estilos, e subir de nível sempre rende mais (garantido em `BalanceTests`).

| Nível | Esportivo (rajadas) | Potente (digitação contínua) | Grande porte (digitação esporádica) | Preço | Pontos/km |
|---|---|---|---|---|---|
| 1 | Faísca | Trovão | Búfalo | 5.000 | 10 |
| 2 | Corisco | Rugido | Mamute | 20.000 | 12 |
| 3 | Meteoro | Vulcão | Colosso | 60.000 | 15 |

Velocidade média simulada em 10 minutos (km/h):

| | Rajadas | Contínuo | Esporádico | Parado |
|---|---|---|---|---|
| Faísca / Corisco / Meteoro | **140** / **163** / **186** | 216 / 243 / 271 | 89 / 103 / 118 | 50 / 55 / 60 |
| Trovão / Rugido / Vulcão | 110 / 139 / 167 | **258** / **292** / **327** | 69 / 81 / 94 | 40 / 44 / 48 |
| Búfalo / Mamute / Colosso | 130 / 148 / 165 | 186 / 210 / 234 | **110** / **131** / **152** | **80** / **88** / **96** |

Um carro inicial rende uns 1.450 pontos por hora de digitação variada. Os valores ficam em `CarCatalog` e são provisórios, para ajustar jogando.

### Cores

12 cores, de 500 a 10.000 pontos. Cada carro já vem com uma **cor de fábrica**, liberada sem comprar. Uma cor comprada vai para o carro em uso e fica liberada para todos os carros; cada carro lembra a sua cor.

### Luz e acessórios

Peças só visuais, sem efeito na velocidade. Cada grupo tem uma opção de fábrica, grátis. Uma peça comprada fica liberada para todos os carros, e cada carro lembra as suas peças (a cor continua à parte).

| Aba | Grupo | Opções (pontos) |
|---|---|---|
| Luz | Neon embaixo | Nenhum · Ciano, Rosa 3.000 · Roxo, Verde, Vermelho 3.500 · Branco 4.000 · Arco-íris 12.000 |
| Luz | Lanternas | Vermelho · Âmbar 1.500 · Rosa, Roxo 2.000 · Ciano, Verde 2.500 |
| Acessórios | Aerofólio | Original · Rabo de pato 2.000 · Asa 4.000 · Asa GT 8.000 |
| Acessórios | Faróis | Original · Redondos 2.000 · LED 3.000 · Xenônio 4.000 · Escamoteáveis 6.000 |
| Acessórios | Rodas | Original · Faixa branca 2.500 · Cromadas 4.000 · Douradas 6.000 · Neon 9.000 |
| Acessórios | Grade | Original · Colmeia 1.500 · Cromada 3.000 · Neon 5.000 |
| Acessórios | Escapamento | Original · Duplo 2.000 · Central 3.000 · Quádruplo 5.000 |

Os valores ficam em `ItemCatalog` e são provisórios.

### Mundo: horário e cenários

- **Horário** (grátis): Automático, Dia, Entardecer ou Noite. O automático segue o relógio do PC: amanhece entre 5h e 8h, entardece entre 17h e 20h, e a troca é gradual. À noite acendem os faróis, as lanternas, o neon, os postes e as janelas, e aparecem a lua e as estrelas.
- **Cenários**: Cidade (grátis), Serra 15.000, Litoral 20.000, Deserto 25.000 e Grade neon 40.000. Valem para todos os carros. Cada um tem estrada, beira de estrada, montanhas e cores próprias.
- O céu é um shader próprio (`Resources/Shaders/RetroSky.shader`), com degradê, sol, lua, estrelas e duas camadas de montanhas low-poly.

### Menu

O botão no canto superior esquerdo abre o painel de personalização, com as abas **Carros**, **Luz**, **Cores**, **Acessórios** e **Mundo** numa grade de 3 colunas. Clicar num cartão mostra o carro, a cor, a peça, o horário ou o cenário na estrada, sem comprar. Comprar pede dois cliques (Comprar → Confirmar compra?). Os botões nunca recebem foco do teclado, então digitar com o jogo em foco não aperta nada sem querer. O botão PT/EN no topo troca o idioma.

Com o menu aberto, a câmera vira vitrine e gira em volta do carro conforme a peça escolhida: de três quartos por trás (cor, lanternas, aerofólio, escapamento, neon), de lado (rodas) ou de frente (faróis e grade). Na aba Mundo ela volta para trás do carro, para mostrar a estrada.

### Save

- Arquivo `save.json` (JSON legível) na pasta acima. Guarda só totais e escolhas: carteira, carros, cores e itens comprados, carro em uso, cor e peças de cada carro, horário, cenário, idioma, recorde, km, número de teclas e tempo de jogo.
- Salva na hora ao comprar ou trocar algo, a cada 30 s enquanto joga, ao perder o foco e ao fechar.
- O save tem versão (hoje 2). Um save da versão 1 abre normalmente: os campos novos ficam com os valores de fábrica.
- A gravação passa por um arquivo temporário e mantém o save anterior em `save.bak.json`. Se o principal estiver corrompido, o jogo usa a cópia e guarda o arquivo ruim como `save.corrupt.json`.

### Idiomas

Os textos ficam em `Assets/RetroRunner/Resources/Localization/strings.csv`, uma coluna por idioma. Na primeira vez o jogo segue o idioma do Windows (português ou, nos demais, inglês). Para traduzir para outro idioma, basta acrescentar uma coluna. Os testes conferem se todas as chaves têm texto em todos os idiomas.

### Modelos definitivos (Blender)

Cada carro tem uma vaga para o modelo final: um prefab em `Assets/RetroRunner/Resources/Cars/<id>.prefab` (ex.: `Cars/spark.prefab`) substitui o carro provisório automaticamente. O prefab deve ter a frente para +Z e o chão em Y = 0. Materiais com "Paint" no nome recebem a cor escolhida, e um filho chamado `FlameAnchor` marca onde sai o fogo do turbo. Os ids estão em `CarCatalog`.

Com um prefab, por enquanto só a cor, o neon embaixo e a luz dos faróis aparecem. As outras peças (aerofólio, rodas, grade, escapamento, faróis e lanternas) só existem no carro provisório. Os pontos de encaixe delas serão definidos junto com os modelos no Blender.

## Testes

**Window > General > Test Runner > EditMode**: 91 testes de ritmo, velocidade, turbo, equilíbrio do catálogo, progresso e compras de carros, cores e itens, save (inclusive arquivo corrompido e migração da versão 1), ciclo de dia e noite, e textos dos dois idiomas.

## Limitações conhecidas

- Teclas digitadas em programas rodando **como administrador** não são contadas (proteção do Windows).
- Só Windows por enquanto. No macOS seria preciso outro código e a permissão de Monitoramento de Entrada.
- No Editor, com "Recompile And Continue Playing", recompilar durante o Play desativa o jogo. Pare e aperte Play de novo.

## Estrutura

```
Retro Runner/Assets/RetroRunner/
  Scripts/Typing        captura de teclas e medidor de ritmo
  Scripts/Driving       atributos, turbo e modelo de velocidade (C# puro, testável)
  Scripts/Progression   catálogos de carros, cores e itens, horário, carteira e compras, save
  Scripts/Localization  tabela de textos e idioma atual
  Scripts/World         estrada, cenários, carro e peças, câmera, céu e dia/noite
  Scripts/UI            interface em UI Toolkit montada por código (HUD, menu e abas, ícones, tutorial)
  Scripts/Game          orquestração e configurações de execução
  Resources/UI          estilo (GameUI.uss) e tema da interface
  Resources/Localization  textos (strings.csv)
  Resources/Shaders     céu (RetroSky.shader)
  Editor                menus de configuração do projeto e do save
  Tests/EditMode        testes
```

## Próximas fases

4. Opções e janela: idioma, escala, sempre no topo, sem borda, volume; áudio e estatísticas.
5. Lançamento no itch.io: build Windows, página com aviso de privacidade, envio pelo butler.

Depois da primeira versão: arte no Blender e a aba Sala.
