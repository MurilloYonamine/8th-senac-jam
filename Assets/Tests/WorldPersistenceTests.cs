/*
 * Autor: Murillo Gomes Yonamine
 * Data: 10/12/2026
 * Descrição: Testes determinísticos da infraestrutura de persistência.
 */
using System;
using System.IO;
using NUnit.Framework;
using SenacJam.Core.Events;
using SenacJam.Core.Services.GameState;
using SenacJam.Core.Services.Save;
using UnityEngine;

namespace SenacJam.Tests
{
    public sealed class WorldPersistenceTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Application.temporaryCachePath,
                "world-persistence-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        [Test]
        public void Serializer_RoundTripsSnapshot()
        {
            SaveData source = SaveData.CreateInitial("SampleScene");
            source.robotA.valid = true;
            source.robotA.position = new Vector3Data(new Vector3(1f, 2f, 3f));
            source.robotA.rotation = new QuaternionData(Quaternion.identity);
            source.robotV.valid = true;
            source.robotV.position = new Vector3Data(new Vector3(4f, 5f, 6f));
            source.robotV.rotation = new QuaternionData(Quaternion.identity);
            source.collectedPartIds.Add("part-1");

            string json = SaveSerializer.Serialize(source);
            Assert.That(SaveSerializer.TryDeserialize(json, out SaveData result, out string error),
                Is.True, error);
            Assert.That(result.sceneId, Is.EqualTo("SampleScene"));
            Assert.That(result.collectedPartIds, Contains.Item("part-1"));
            Assert.That(result.robotV.position.ToVector3(), Is.EqualTo(new Vector3(4f, 5f, 6f)));
        }

        [Test]
        public void Storage_WritesAndReads()
        {
            var storage = new SaveFileStorage(_root);
            Assert.That(storage.TryWrite("{\"value\":1}", out string error), Is.True, error);
            Assert.That(storage.TryRead(out string json, out error), Is.True, error);
            Assert.That(json, Is.EqualTo("{\"value\":1}"));
        }

        [Test]
        public void LoadLatest_RecoversFromBackupWhenMainIsCorrupt()
        {
            var storage = new SaveFileStorage(_root);
            SaveData valid = SaveData.CreateInitial("SampleScene");
            string validJson = SaveSerializer.Serialize(valid);
            Assert.That(storage.TryWrite(validJson, out _), Is.True);
            Assert.That(storage.TryWrite(validJson, out _), Is.True);
            File.WriteAllText(Path.Combine(_root, "savegame.json"), "{not-json");

            var service = new SaveService(new EventBus(), storage);
            service.Initialize("SampleScene");
            Assert.That(service.LoadLatest(), Is.True);
            Assert.That(service.HasValidSave, Is.True);
        }

        [Test]
        public void CorruptFileWithoutBackupStartsClean()
        {
            var storage = new SaveFileStorage(_root);
            File.WriteAllText(Path.Combine(_root, "savegame.json"), "{not-json");
            var service = new SaveService(new EventBus(), storage);
            service.Initialize("SampleScene");
            Assert.That(service.LoadLatest(), Is.False);
            Assert.That(service.HasValidSave, Is.False);
        }

        [Test]
        public void PendingAutosaveIsFlushedAfterRestore()
        {
            var storage = new SaveFileStorage(_root);
            var service = new SaveService(new EventBus(), storage);
            service.Initialize("SampleScene");
            service.SetSnapshotProvider(() => SaveData.CreateInitial("SampleScene"));

            service.BeginRestore();
            service.RequestSave("combination");
            Assert.That(storage.Exists, Is.False);
            service.EndRestore();
            Assert.That(storage.Exists, Is.True);
        }

        [Test]
        public void NewGameDeletesMainBackupAndTempFiles()
        {
            var storage = new SaveFileStorage(_root);
            Assert.That(storage.TryWrite(SaveSerializer.Serialize(
                SaveData.CreateInitial("SampleScene")), out _), Is.True);
            Assert.That(storage.TryWrite(SaveSerializer.Serialize(
                SaveData.CreateInitial("SampleScene")), out _), Is.True);
            File.WriteAllText(Path.Combine(_root, "savegame.tmp"), "temp");
            var service = new SaveService(new EventBus(), storage);
            service.Initialize("SampleScene");

            Assert.That(service.DeleteProgress(), Is.True);
            Assert.That(storage.Exists, Is.False);
            Assert.That(storage.BackupExists, Is.False);
        }

        [Test]
        public void SnapshotCloneIsSafeFromSourceMutation()
        {
            SaveData source = SaveData.CreateInitial("SampleScene");
            source.collectedPartIds.Add("before");
            SaveData clone = SaveSerializer.Clone(source);
            source.collectedPartIds[0] = "after";
            Assert.That(clone.collectedPartIds, Contains.Item("before"));
            Assert.That(clone.collectedPartIds, Does.Not.Contain("after"));
        }

        [Test]
        public void GameStateSupportsStandbyWakeAndPlaying()
        {
            var service = new GameStateService(new EventBus());
            Assert.That(service.RequestStateChange(GameState.Loading), Is.True);
            Assert.That(service.RequestStateChange(GameState.Standby), Is.True);
            Assert.That(service.RequestStateChange(GameState.WakingUp), Is.True);
            Assert.That(service.RequestStateChange(GameState.Playing), Is.True);
            Assert.That(service.CurrentState, Is.EqualTo(GameState.Playing));
        }

        [Test]
        public void DuplicateIdsAreDetectedByValidator()
        {
            Assert.That(PersistentIdValidator.AreUnique(
                new[] { "robot-a", "robot-v", "robot-a" }, out string invalid), Is.False);
            Assert.That(invalid, Is.EqualTo("robot-a"));
        }

        [Test]
        public void NullSnapshotDoesNotReplaceLastSafeSnapshot()
        {
            var storage = new SaveFileStorage(_root);
            var service = new SaveService(new EventBus(), storage);
            service.Initialize("SampleScene");
            SaveData safe = SaveData.CreateInitial("SampleScene");
            safe.collectedPartIds.Add("safe");
            service.SetSnapshotProvider(() => safe);
            Assert.That(service.SaveNow("safe"), Is.True);
            service.SetSnapshotProvider(() => null);
            service.MarkWorldDirty();
            Assert.That(service.SaveNow("unsafe"), Is.False);
            Assert.That(storage.TryRead(out string json, out _), Is.True);
            Assert.That(SaveSerializer.TryDeserialize(json, out SaveData loaded, out _), Is.True);
            Assert.That(loaded.collectedPartIds, Contains.Item("safe"));
        }

        [Test]
        public void WrongSceneMainFallsBackToCompatibleBackup()
        {
            var storage = new SaveFileStorage(_root);
            SaveData first = SaveData.CreateInitial("SampleScene");
            first.collectedPartIds.Add("backup");
            SaveData second = SaveData.CreateInitial("OtherScene");
            Assert.That(storage.TryWrite(SaveSerializer.Serialize(first), out _), Is.True);
            Assert.That(storage.TryWrite(SaveSerializer.Serialize(second), out _), Is.True);

            var service = new SaveService(new EventBus(), storage);
            service.Initialize("SampleScene");
            Assert.That(service.LoadLatest(), Is.True);
            Assert.That(service.HasValidSave, Is.True);
        }

        [Test]
        public void SerializerRejectsDuplicatePersistentIds()
        {
            SaveData data = SaveData.CreateInitial("SampleScene");
            data.collectedPartIds.Add("same");
            data.collectedPartIds.Add("same");
            string json = JsonUtility.ToJson(data);
            Assert.That(SaveSerializer.TryDeserialize(json, out _, out _), Is.False);
        }

        [Test]
        public void SerializerRejectsAcceptedCargoWithoutSocket()
        {
            SaveData data = SaveData.CreateInitial("SampleScene");
            data.magneticCargo.Add(new CargoSaveState
            {
                identity = "cargo-1",
                accepted = true,
                valid = true,
                position = new Vector3Data(Vector3.zero),
                rotation = new QuaternionData(Quaternion.identity)
            });
            Assert.That(SaveSerializer.TryDeserialize(JsonUtility.ToJson(data),
                out _, out _), Is.False);
        }

        [Test]
        public void UnsafeSaveKeepsPendingRequestForLaterSafeState()
        {
            var service = new SaveService(new EventBus(), new SaveFileStorage(_root));
            service.Initialize("SampleScene");
            service.SetSnapshotProvider(() => null);
            service.MarkWorldDirty();
            Assert.That(service.SaveNow("unsafe"), Is.False);
            Assert.That(service.IsDirty, Is.True);
        }
    }
}
