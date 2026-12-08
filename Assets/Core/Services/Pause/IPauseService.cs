/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Define operações e inscrições de pausa.
 */
namespace SenacJam.Core.Services.Pause
{
    public interface IPauseService
    {
        bool IsPaused { get; }

        void Pause();
        void Resume();
        void TogglePause();

        void Register(IPausable pausable);
        void Unregister(IPausable pausable);
    }
}
