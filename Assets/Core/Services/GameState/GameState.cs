/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Declara os estados globais disponíveis.
 */
namespace SenacJam.Core.Services.GameState
{
    public enum GameState
    {
        None = 0,
        Loading,
        Standby,
        WakingUp,
        Playing,
        Paused,
        GameOver
    }
}
