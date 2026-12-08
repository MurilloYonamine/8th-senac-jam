# regras do projeto

- as mensagens de commit devem ser escritas em português e somente com letras minúsculas.
- ifs curtos devem permanecer em uma única linha:

  ```csharp
  if (distance >= closestDistance) continue;
  ```

- para condições longas, criar um booleano nomeado antes do `if`, em vez de deixar a expressão inteira dentro da condição.
- atribuições simples devem permanecer em uma única linha:

  ```csharp
  MagneticInteractionTarget target = colliders[i].GetComponentInParent<MagneticInteractionTarget>();
  ```
