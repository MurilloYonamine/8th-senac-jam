# World Persistence

A sessão usa um único save JSON em `Application.persistentDataPath`:

- `savegame.json`: snapshot atual;
- `savegame.backup.json`: último snapshot anterior;
- `savegame.tmp`: arquivo temporário de escrita.

O formato inicial é a versão 1 e contém a cena, data UTC, posições dos robôs,
peças, alavancas, portas, cargas e objetivo. O serviço tenta o arquivo principal
e depois o backup; se ambos forem inválidos, a cena começa no estado original.

`SaveService` é registrado pelo `GameBootstrapper` e recebe o snapshot do
`WorldPersistenceCoordinator`. A captura ocorre na thread principal. O
coordenador grava um snapshot inicial e verifica posições dos robôs a cada 30
segundos. Estados temporários não são serializados.

`SaveableEntity` fornece um GUID serializado e estável. Em desenvolvimento,
execute `Tools/Senac Jam/Save/Validate Persistent IDs` para localizar IDs vazios
ou duplicados antes de criar entidades persistentes adicionais.

O Standby é iniciado diretamente na cena, após o carregamento: o cenário é
mantido visível, os inputs de gameplay são bloqueados e
`APERTE QUALQUER BOTÃO` inicia a transição curta para `Playing`. As preferências
de áudio continuam em `PlayerPrefs` e não são apagadas por Novo Jogo.

Limitação da primeira entrega: a integração espacial atualmente cobre posições
dos robôs; peças, alavancas, portas, cargas e reconstrução explícita de triggers
devem ser conectadas aos componentes de gameplay da cena antes da validação
final de todos os puzzles.
