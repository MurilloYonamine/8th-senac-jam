/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Expõe entradas de gameplay e ações de interface.
 */
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SenacJam.Core.Services.Input
{
    public interface IInputService
    {
        Vector2 Movement { get; }
        Vector2 Look { get; }
        bool IsGameplayEnabled { get; }
        bool IsUiEnabled { get; }
        bool IsGlobalEnabled { get; }

        InputActionReference Navigate { get; }
        InputActionReference Submit { get; }
        InputActionReference Cancel { get; }
        InputActionReference Point { get; }
        InputActionReference Click { get; }
        InputActionReference ScrollWheel { get; }

        event Action JumpPressed;
        event Action InteractPressed;
        event Action AttackPressed;
    }
}
