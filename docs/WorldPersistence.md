# World Persistence

A sessão usa um único save JSON em `Application.persistentDataPath`:

- `savegame.json`: snapshot atual;
- `savegame.backup.json`: último snapshot anterior;
- `savegame.tmp`: arquivo temporário de escrita.

O formato inicial é a versão 1 e contém a cena, data UTC, posições/rotações dos
robôs, peças, alavancas, portas permanentes, cargas, sockets, botões de pressão,
progresso do objetivo, vitória e créditos vistos. O serviço valida JSON,
compatibilidade de cena, IDs e referências antes de restaurar. Se o arquivo
principal for inválido ou incompatível, o backup é tentado.

`SaveService` é registrado pelo `GameBootstrapper` e recebe o snapshot do
`WorldPersistenceCoordinator`. A captura ocorre na thread principal. Snapshots só
são aceitos em estados estáveis (Playing/Paused), fora de combinação AV,
interação magnética, porta temporária ou janela de fuga, e com posições válidas.
O autosave periódico compara o mundo inteiro e só atualiza o último snapshot após
uma gravação bem-sucedida. Solicitações inseguras ficam pendentes até um estado
estável. O save antes da combinação AV e o save após separação preservam o mundo
anterior à combinação; cronômetros e demais estados temporários não são
persistidos.

`SaveableEntity` fornece um GUID serializado e estável. Em desenvolvimento,
execute `Tools/Senac Jam/Save/Validate Persistent IDs` para localizar IDs vazios
ou duplicados antes de criar entidades persistentes adicionais.

O Standby é iniciado diretamente na cena, após o carregamento: o cenário é
mantido visível, os inputs de gameplay são bloqueados e
`APERTE QUALQUER BOTÃO` inicia a transição curta para `Playing`. As preferências
de áudio continuam em `PlayerPrefs` e não são apagadas por Novo Jogo. Botões
mantidos durante o carregamento são ignorados. A restauração reconstrói ocupantes
de pressure buttons por consulta física e solicita uma reconstrução explícita das
câmeras após posicionar o mundo.

`Novo Jogo` remove save e backup, preserva preferências de áudio, reinicia as
flags de bootstrap e retorna ao Standby. O fechamento da aplicação tenta uma
última gravação sem sobrescrever um save equivalente. A ferramenta de setup
serializa IDs estáveis na `SampleScene` e configura o prefab de pausa; execute
`Tools/Senac Jam/Save/Validate Persistent IDs` para validar alterações futuras.

Limitações conhecidas: o projeto atual não possui `RobotEscapeExit` configurado
na `SampleScene`, portanto a conclusão real da fase só será persistida quando
essa fonte de verdade estiver presente. O Unity Test Runner em batchmode não
produziu XML neste ambiente; a implementação de testes existe, mas a execução
não deve ser considerada validada sem um resultado XML.
