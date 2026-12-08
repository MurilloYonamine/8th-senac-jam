/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Define operações de carregamento de cenas.
 */
using System.Threading.Tasks;
using UnityEngine.SceneManagement;
using UnityScene = UnityEngine.SceneManagement.Scene;

namespace SenacJam.Core.Services.Scene
{
    public interface ISceneService
    {
        UnityScene ActiveScene { get; }
        bool IsLoading { get; }
        bool IsUnloading { get; }

        Task<UnityScene> LoadAsync(string sceneName, LoadSceneMode mode = LoadSceneMode.Single);
        Task UnloadAsync(string sceneName);
    }
}
