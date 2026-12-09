# Opening Sequence

## Arquitetura

`OpeningSequenceDefinition` é um ScriptableObject com a ordem das etapas. Cada
`OpeningStage` possui um ID estável, tutorial, crédito, tempo mínimo opcional e
uma condição de progressão. `OpeningSequenceController` é um componente da
cena: ele observa o `GameStateService`, os eventos reais dos robôs, magnetismo,
alavancas, botões e portas, e não bloqueia a movimentação.

As referências de cena ficam em `OpeningStagePresentation` e
`OpeningStageTrigger`, não no ScriptableObject.

## Configuração de uma cena

1. Crie um GameObject `OpeningSequence` e adicione
   `OpeningSequenceController`.
2. Aponte `Definition` para `Assets/ScriptableObjects/OpeningSequence/OpeningSequenceDefinition.asset`.
3. Adicione `OpeningStagePresentation` para cada etapa e use os IDs da
   definição.
   É permitido usar mais de uma apresentação com o mesmo ID para exibir
   instruções ambientais independentes na mesma etapa.
4. Posicione `EnvironmentalCredit` e `EnvironmentalTutorial` diretamente
   sobre paredes, chão ou outras superfícies. Não use Billboard; a rotação do
   prefab deve acompanhar a superfície.
5. Para regiões, adicione um collider `isTrigger` com
   `OpeningStageTrigger`, configure `Region Id` e o requisito de robôs.

O `EnvironmentalCredit` usa TextMeshPro 3D e a fonte Barlow Semi Condensed já
presente no projeto. O `EnvironmentalTextAnimator` usa DOTween, anima os
componentes `TMP_Text` individualmente e não altera materiais compartilhados.
A linha decorativa é um `LineRenderer` separado e não participa da animação de
opacidade dos textos.

Para recriar os assets e a demonstração configurada no cenário, execute o menu
`Senac Jam/Opening Sequence/Gerar demonstração`. O utilitário usa
`PrefabUtility`, configura referências serializadas explicitamente, cria os
Font Assets SDF e salva a demonstração em `SampleScene`.

## Condições disponíveis

- `MoveA`, `MoveV` e `MoveBoth`: distância efetiva aplicada pelo Rigidbody,
  portanto drift não conclui a etapa.
- `MagneticA`, `MagneticV` e `MagneticAV`: somente uma interação válida.
- `LeverActivated`, `PressureButtonPressed` e `DoorOpened`: eventos dos
  componentes de puzzle, com `targetId` opcional de `SaveableEntity`.
- `CombineAV`: evento real de combinação.
- `EnterRegion`: `OpeningStageTrigger`, com A, V, qualquer, ambos ou AV.
- `None`: etapa automática.

O tempo mínimo de apresentação é medido somente enquanto o `GameState` está em
`Playing`. A condição de gameplay e a permanência visual são independentes:
uma ação realizada cedo fica registrada, mas a etapa ainda pode aguardar o
tempo mínimo configurado sem bloquear os robôs.

## Persistência

`SaveData.openingSequence` faz parte do snapshot capturado pelo
`WorldPersistenceCoordinator`. São armazenados apenas `sequenceId`, índice da
etapa atual, IDs concluídos e estado final; nenhuma referência a GameObject é
salva. Estados permanentes de alavancas, botões e portas são semeados após a
restauração, permitindo continuar sem repetir uma interação impossível.

`NOVO JOGO` continua usando `SaveService.DeleteProgress`, que também remove o
progresso da abertura. Os créditos acessados no menu de pausa não usam esse
estado.

## Bindings verificados

| Ação | Teclado | Gamepad |
| --- | --- | --- |
| `MoveA` | WASD | stick esquerdo |
| `MoveV` | setas | stick direito |
| `MagneticA` | Q | LT |
| `MagneticV` | Ctrl | RT |
| `MagneticAV` | Q + Ctrl | LT + RT |
| `Combine` | F | botão South |

## Créditos e tutorial

O prefab `EnvironmentalCredit` possui função e nome. O
prefab `EnvironmentalTutorial` possui comando e instrução. Ambos podem ficar
ativos na mesma etapa, em posições independentes; os créditos devem ser
posicionados em áreas livres do enquadramento. Em split-screen eles são
renderizados naturalmente pelas câmeras existentes, sem duplicação de overlay.

O crédito não utiliza mais linha decorativa. A posição e a rotação de cada
crédito e tutorial são independentes no cenário. O builder usa posições
distintas dentro da zona `Entrance`, mas o level designer pode reposicioná-los
diretamente na Scene View.

Cada `OpeningStagePresentation` possui uma região de ativação opcional. Quando
configurada, o texto só aparece enquanto o robô estiver nessa região; o tempo
mínimo começa a contar somente depois da entrada. Para o título, a região
`opening-title` exige A e V juntos e a etapa aguarda os três segundos da
apresentação antes de concluir a abertura.

As cores padrão da demonstração são azul para A, vermelho para V e roxo para
AV. Os comandos da demonstração usam os bindings reais do projeto:
`[L]`, `[R]`, `[LT]`, `[RT]`, `[F]` e `[LT + RT]`.

Os arquivos `BarlowSemiCondensed-Light.ttf`,
`BarlowSemiCondensed-Regular.ttf`, `BarlowSemiCondensed-Medium.ttf` e
`BarlowSemiCondensed-SemiBold.ttf` vêm da distribuição oficial do Google Fonts.
`OFL.txt` acompanha os arquivos e os Font Assets são dinâmicos para suportar
acentos do português brasileiro.

## Validação

- Os testes de regressão cobrem etapas sem apresentação, IDs inválidos e
  múltiplas restaurações do progresso.
- A cena de demonstração usa a região `opening-title` sem alterar a geometria
  dos puzzles existentes.
- A compilação batch do Unity 6000.3.19f1 foi concluída sem erros.
- O filtro `SenacJam.Tests.OpeningSequenceTests` foi executado em EditMode:
  3 testes aprovados e 0 reprovados.
- A captura automatizada foi preparada em
  `Assets/Editor/OpeningSequenceScreenshotRunner.cs`, mas não gerou PNG nesta
  sessão: o Unity foi executado em modo batch sem dispositivo gráfico e a
  captura ficou bloqueada no Play Mode. Não há screenshots reais entregues em
  `Screenshots/OpeningSequence/`; a validação visual deve ser executada no
  Editor com Game View ou em uma máquina com renderização disponível.

## Limitações conhecidas

- O percurso definitivo e os pontos exatos de enquadramento ainda precisam ser
  escolhidos no cenário pelo level designer.
- A primeira versão não cria UI alternativa automática para split-screen; a
  posição ambiental continua configurável.
- A legibilidade final deve ser conferida em cada câmera fixa e no split-screen,
  pois a composição depende do enquadramento real.
