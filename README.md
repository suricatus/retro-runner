# Retro Runner

Jogo idle para PC: um carro anda sozinho por uma estrada infinita e acelera conforme você digita no computador, em qualquer programa.

**Estado atual:** protótipo do núcleo (fases 0 e 1). Arte provisória feita de cubos.

## Como rodar

1. Abra a pasta `Retro Runner/` no Unity **6000.3.5f2**.
2. Abra qualquer cena (ex.: `Assets/Scenes/SampleScene`) e aperte **Play**. O jogo se monta sozinho (`GameBootstrap`).
3. Digite em qualquer janela e veja o carro acelerar.

Teclas de teste, com a janela do jogo em foco:

| Tecla | Ação |
|---|---|
| F1 / F2 / F3 | Esportivo / Potente / Grande porte |
| F4 | Mostra ou esconde o painel de depuração |

As configurações de Player (rodar em segundo plano, janela 640×400 redimensionável, instância única) ficam em **Retro Runner > Aplicar configurações do projeto**.

## Como funciona

```
teclas (hook global do Windows) → ritmo em teclas/s → velocidade-alvo → velocidade → distância → pontos
```

- **Captura** (`Scripts/Typing`): um hook de teclado de baixo nível, numa thread própria, só **conta** teclas. Não guarda nem envia quais teclas foram pressionadas. Ignora tecla segurada, modificadores (Shift, Ctrl, Alt, Win) e teclas injetadas por software (macros). O hook é renovado a cada 60 s, porque o Windows pode removê-lo sem avisar. Fora do Windows, ou se o hook falhar, o jogo conta só com a janela em foco.
- **Ritmo** (`TypingRateMeter`): média móvel exponencial (τ = 1,5 s), com teto de 15 teclas/s.
- **Velocidade** (`SpeedModel`): `cruzeiro + (máxima − cruzeiro) × (ritmo / ritmoMáximo)^expoente`. O carro nunca fica abaixo do cruzeiro. Digitar acima de 4 teclas/s por 10 s ativa o **turbo** (+20% da máxima por 6 s).
- **Pontos** = km percorridos × pontos por km.
- **Estrada** (`EndlessRoad`): o carro fica parado na origem e os trechos da estrada são reciclados, para as coordenadas não crescerem em sessões longas.

### Carros iniciais

Cada um rende mais num estilo de digitação. Na média dos estilos, os três ficam a menos de 10% um do outro (garantido em `StarterBalanceTests`).

| km/h médio | Rajadas | Contínuo | Esporádico | Parado |
|---|---|---|---|---|
| Esportivo | **139** | 215 | 89 | 50 |
| Potente | 110 | **258** | 69 | 40 |
| Grande porte | 130 | 185 | **110** | **80** |

## Testes

**Window > General > Test Runner > EditMode**: 19 testes de ritmo, velocidade, turbo e equilíbrio dos carros.

## Limitações conhecidas

- Teclas digitadas em programas rodando **como administrador** não são contadas (proteção do Windows).
- Só Windows por enquanto. No macOS seria preciso outro código e a permissão de Monitoramento de Entrada.
- No Editor, com "Recompile And Continue Playing", recompilar durante o Play desativa o jogo. Pare e aperte Play de novo.

## Estrutura

```
Retro Runner/Assets/RetroRunner/
  Scripts/Typing    captura de teclas e medidor de ritmo
  Scripts/Driving   carros, turbo e modelo de velocidade (C# puro, testável)
  Scripts/World     estrada, carro, câmera e efeitos provisórios
  Scripts/UI        HUD provisório
  Scripts/Game      orquestração e configurações de execução
  Editor            menu de configurações do projeto
  Tests/EditMode    testes
```

## Próximas fases

2. Progressão: save local, economia de pontos, tutorial dos 3 carros, menu com abas.
3. Personalização e mundo: luzes, acessórios, dia/noite, cenários.
4. Polimento: opções (idioma, escala, janela), áudio, estatísticas, build assinado.
5. Sala/multiplayer.
