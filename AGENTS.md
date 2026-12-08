# regras do projeto

- as mensagens de commit devem ser escritas em português e somente com letras minúsculas.
- ifs curtos devem permanecer em uma única linha:

  ```csharp
  if (distance >= closestDistance) continue;
  ```

- para condições longas, criar um booleano nomeado antes do `if`, representando a ação do `if` e preservando a lógica original:

  ```csharp
  bool shouldSkipTarget = target == null
      || !visitedTargets.Add(target)
      || !target.IsAvailable;

  if (shouldSkipTarget) continue;
  ```
- atribuições simples devem permanecer em uma única linha:

  ```csharp
  MagneticInteractionTarget target = colliders[i].GetComponentInParent<MagneticInteractionTarget>();
  ```
