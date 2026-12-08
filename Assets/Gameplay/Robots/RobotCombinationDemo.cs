/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Cria uma demonstração isolada da movimentação e união dos robôs.
 */
using UnityEngine;
using UnityEngine.InputSystem;

namespace SenacJam.Gameplay.Robots
{
    public sealed class RobotCombinationDemo : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Texture2D robotReferenceTexture;

        private void Start()
        {
            CreateFloor();
            GameObject robotA = CreateRobot("Robo A", new Vector3(-2f, 1f, 0f), new Color(0.235f, 0.616f, 1f, 1f));
            GameObject robotV = CreateRobot("Robo V", new Vector3(2f, 1f, 0f), new Color(1f, 0.255f, 0.294f, 1f));
            var controller = gameObject.AddComponent<RobotCombinationController>();
            controller.Configure(inputActions, robotA.transform, robotV.transform);
        }

        private GameObject CreateRobot(string robotName, Vector3 position, Color color)
        {
            GameObject robot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            robot.name = robotName;
            robot.transform.position = position;
            robot.transform.localScale = Vector3.one * 1.5f;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            if (robotReferenceTexture != null)
            {
                material.mainTexture = robotReferenceTexture;
                material.SetTexture("_BaseMap", robotReferenceTexture);
            }
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 0.25f);
            robot.GetComponent<Renderer>().sharedMaterial = material;
            return robot;
        }

        private void CreateFloor()
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "RobotCombination_BlockoutFloor";
            floor.transform.localScale = new Vector3(2.5f, 1f, 2.5f);
        }
    }
}
