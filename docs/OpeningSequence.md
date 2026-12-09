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
4. Posicione `EnvironmentalCredit` e `EnvironmentalTutorial` diretamente
   sobre paredes, chão ou outras superfícies. Não use Billboard; a rotação do
   prefab deve acompanhar a superfície.
5. Para regiões, adicione um collider `isTrigger` com
   `OpeningStageTrigger`, configure `Region Id` e o requisito de robôs.

O `EnvironmentalCredit` usa TextMeshPro 3D e a fonte Barlow Semi Condensed já
presente no projeto. O `EnvironmentalTextAnimator` usa DOTween, anima os
componentes `TMP_Text` individualmente e não altera materiais compartilhados.

## Condições disponíveis

- `MoveA`, `MoveV` e `MoveBoth`: distância efetiva aplicada pelo Rigidbody,
  portanto drift não conclui a etapa.
- `MagneticA`, `MagneticV` e `MagneticAV`: somente uma interação válida.
- `LeverActivated`, `PressureButtonPressed` e `DoorOpened`: eventos dos
  componentes de puzzle, com `targetId` opcional de `SaveableEntity`.
- `CombineAV`: evento real de combinação.
- `EnterRegion`: `OpeningStageTrigger`, com A, V, qualquer, ambos ou AV.
- `None`: etapa automática.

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

O prefab `EnvironmentalCredit` possui função, linha decorativa e nome. O
prefab `EnvironmentalTutorial` possui comando e instrução. Ambos podem ficar
ativos na mesma etapa, em posições independentes; os créditos devem ser
posicionados em áreas livres do enquadramento. Em split-screen eles são
renderizados naturalmente pelas câmeras existentes, sem duplicação de overlay.

## Limitações desta primeira versão

- O percurso definitivo e os pontos exatos de enquadramento ainda precisam ser
  escolhidos no cenário pelo level designer.
- A primeira versão não cria UI alternativa automática para split-screen; a
  posição ambiental continua configurável.
- A validação visual e screenshots dependem de abrir o projeto em uma instância
  Unity Editor com os assets importados. A máquina desta execução disponibilizou
  o Unity CLI, mas não um binário de Editor utilizável em modo batch.
