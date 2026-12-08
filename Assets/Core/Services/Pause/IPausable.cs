/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Define callbacks para objetos que respondem à pausa.
 */
namespace SenacJam.Core.Services.Pause
{
    public interface IPausable
    {
        void OnPause();
        void OnResume();
    }
}
