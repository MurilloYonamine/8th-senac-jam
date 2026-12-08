/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Testes de zona e composição da câmera fixa.
 */
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace SenacJam.CameraSystem.Tests
{
    public sealed class CameraZoneTests
    {
        [Test]
        public void ZoneContainsUsesTriggerVolume()
        {
            GameObject zoneObject = new GameObject("Zone_Test");
            BoxCollider volume = zoneObject.AddComponent<BoxCollider>();
            volume.size = new Vector3(4f, 2f, 4f);
            CameraZone zone = zoneObject.AddComponent<CameraZone>();

            Assert.IsTrue(zone.Contains(Vector3.zero));
            Assert.IsFalse(zone.Contains(new Vector3(3f, 0f, 0f)));

            Object.DestroyImmediate(zoneObject);
        }

        [Test]
        public void CombinedModeCanBeToggledRepeatedly()
        {
            GameObject serviceObject = new GameObject("CameraService_Test");
            CameraService service = serviceObject.AddComponent<CameraService>();

            service.SetCombined(true);
            Assert.AreEqual(CameraViewMode.Combined, service.CurrentMode);

            service.SetCombined(false);
            service.SetCombined(true);
            service.SetCombined(false);

            Assert.AreNotEqual(CameraViewMode.Combined, service.CurrentMode);
            Object.DestroyImmediate(serviceObject);
        }

        [Test]
        public void DistinctZonesSelectSplitMode()
        {
            GameObject serviceObject = new GameObject("CameraService_SplitTest");
            CameraService service = serviceObject.AddComponent<CameraService>();

            CameraZone zoneA = CreateZone("Zone_A", new Vector3(-5f, 0f, 0f));
            CameraZone zoneV = CreateZone("Zone_V", new Vector3(5f, 0f, 0f));
            CameraSubject subjectA = CreateSubject("Subject_A_Test", CameraRobotSlot.A, new Vector3(-5f, 0f, 0f));
            CameraSubject subjectV = CreateSubject("Subject_V_Test", CameraRobotSlot.V, new Vector3(5f, 0f, 0f));
            service.UnregisterSubject(subjectV);
            subjectV.SetSlot(CameraRobotSlot.V);
            service.RegisterSubject(subjectA);
            service.RegisterSubject(subjectV);

            FieldInfo zonesField = typeof(CameraService).GetField("zones", BindingFlags.Instance | BindingFlags.NonPublic);
            zonesField.SetValue(service, new[] { zoneA, zoneV });
            MethodInfo evaluate = typeof(CameraService).GetMethod("EvaluateZones", BindingFlags.Instance | BindingFlags.NonPublic);
            evaluate.Invoke(service, new object[] { true });

            Assert.AreEqual(CameraViewMode.Split, service.CurrentMode);

            Object.DestroyImmediate(subjectA.gameObject);
            Object.DestroyImmediate(subjectV.gameObject);
            Object.DestroyImmediate(zoneA.gameObject);
            Object.DestroyImmediate(zoneV.gameObject);
            Object.DestroyImmediate(serviceObject);
        }

        [Test]
        public void PauseCallbacksDoNotChangeCompositionState()
        {
            GameObject serviceObject = new GameObject("CameraService_PauseTest");
            CameraService service = serviceObject.AddComponent<CameraService>();
            service.SetCombined(true);

            service.OnPause();
            Assert.AreEqual(CameraViewMode.Combined, service.CurrentMode);
            service.OnResume();
            Assert.AreEqual(CameraViewMode.Combined, service.CurrentMode);

            Object.DestroyImmediate(serviceObject);
        }

        [Test]
        public void RapidModeChangesRemainDeterministic()
        {
            GameObject serviceObject = new GameObject("CameraService_RapidTest");
            CameraService service = serviceObject.AddComponent<CameraService>();

            for (int i = 0; i < 20; i++)
                service.SetCombined((i & 1) == 0);

            Assert.AreEqual(CameraViewMode.Shared, service.CurrentMode);
            Object.DestroyImmediate(serviceObject);
        }

        private static CameraZone CreateZone(string name, Vector3 position)
        {
            GameObject zoneObject = new GameObject(name);
            zoneObject.transform.position = position;
            BoxCollider volume = zoneObject.AddComponent<BoxCollider>();
            volume.size = new Vector3(4f, 4f, 4f);
            CameraZone zone = zoneObject.AddComponent<CameraZone>();
            return zone;
        }

        private static CameraSubject CreateSubject(string name, CameraRobotSlot slot, Vector3 position)
        {
            GameObject subjectObject = new GameObject(name);
            subjectObject.transform.position = position;
            CameraSubject subject = subjectObject.AddComponent<CameraSubject>();
            subject.SetSlot(slot);
            return subject;
        }
    }
}
