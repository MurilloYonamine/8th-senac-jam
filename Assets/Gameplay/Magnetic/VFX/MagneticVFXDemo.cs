/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Monta uma demonstração visual isolada dos três magnetismos.
 */
using UnityEngine;

namespace SenacJam.Gameplay.Magnetic
{
    public sealed class MagneticVFXDemo : MonoBehaviour
    {
        private readonly MagneticColor[] _colors =
        {
            MagneticColor.Blue,
            MagneticColor.Red,
            MagneticColor.Purple
        };

        private readonly Transform[] _targets = new Transform[3];
        private readonly Vector3[] _targetOrigins = new Vector3[3];

        [SerializeField, Min(0f)] private float targetMotionAmplitude = 0.45f;
        [SerializeField, Min(0f)] private float targetMotionSpeed = 0.8f;

        private void Start()
        {
            CreateFloor();

            for (int i = 0; i < _colors.Length; i++)
            {
                float x = (i - 1) * 4f;
                var source = CreatePrimitive($"MagnetSource_{_colors[i]}", PrimitiveType.Capsule, new Vector3(x, 1f, 0f));
                var target = CreatePrimitive($"MagnetTarget_{_colors[i]}", PrimitiveType.Cube, new Vector3(x, 1f, 4f));
                ApplyColor(source, GetColor(_colors[i]) * 0.65f);
                ApplyColor(target, GetColor(_colors[i]) * 0.45f);

                var vfx = source.AddComponent<MagneticVFX>();
                vfx.Begin(source.transform, target.transform, _colors[i]);
                _targets[i] = target.transform;
                _targetOrigins[i] = target.transform.position;
            }
        }

        private void Update()
        {
            for (int i = 0; i < _targets.Length; i++)
            {
                if (_targets[i] == null) continue;

                Vector3 position = _targetOrigins[i];
                position.x += Mathf.Sin(Time.time * targetMotionSpeed + i) * targetMotionAmplitude;
                _targets[i].position = position;
            }
        }

        private static GameObject CreatePrimitive(string objectName, PrimitiveType primitiveType, Vector3 position)
        {
            GameObject primitive = GameObject.CreatePrimitive(primitiveType);
            primitive.name = objectName;
            primitive.transform.position = position;
            primitive.transform.localScale = Vector3.one * 0.9f;
            return primitive;
        }

        private static void CreateFloor()
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "MagneticVFX_BlockoutFloor";
            floor.transform.localScale = new Vector3(2.5f, 1f, 2.5f);
            ApplyColor(floor, new Color(0.06f, 0.07f, 0.1f, 1f));
        }

        private static void ApplyColor(GameObject target, Color color)
        {
            var renderer = target.GetComponent<Renderer>();
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.5f);
            renderer.sharedMaterial = material;
        }

        private static Color GetColor(MagneticColor magneticColor)
        {
            switch (magneticColor)
            {
                case MagneticColor.Blue:
                    return new Color(0.235f, 0.616f, 1f, 1f);
                case MagneticColor.Red:
                    return new Color(1f, 0.255f, 0.294f, 1f);
                case MagneticColor.Purple:
                    return new Color(0.714f, 0.416f, 1f, 1f);
                default:
                    return Color.white;
            }
        }
    }
}
