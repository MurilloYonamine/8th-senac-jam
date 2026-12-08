/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Define o contrato do estado global do jogo.
 */
namespace SenacJam.Core.Services.GameState
{
    public interface IGameStateService
    {
        GameState CurrentState { get; }
        GameState PreviousState { get; }
        bool RequestStateChange(GameState newState);
    }
}
