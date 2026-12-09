/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Executa leitura e escrita segura do único arquivo de progresso.
 */
using System;
using System.IO;
using UnityEngine;

namespace SenacJam.Core.Services.Save
{
    public sealed class SaveFileStorage
    {
        private const string SaveFileName = "savegame.json";
        private const string BackupFileName = "savegame.backup.json";
        private const string TempFileName = "savegame.tmp";

        private readonly string _rootPath;

        public SaveFileStorage(string rootPath = null)
        {
            _rootPath = string.IsNullOrWhiteSpace(rootPath)
                ? Application.persistentDataPath
                : rootPath;
        }

        public string RootPath => _rootPath;
        private string SavePath => Path.Combine(RootPath, SaveFileName);
        private string BackupPath => Path.Combine(RootPath, BackupFileName);
        private string TempPath => Path.Combine(RootPath, TempFileName);

        public bool Exists => File.Exists(SavePath);
        public bool BackupExists => File.Exists(BackupPath);

        public bool TryRead(out string json, out string error)
        {
            json = null;
            error = null;
            if (!File.Exists(SavePath))
            {
                error = "Save principal inexistente.";
                return false;
            }

            try
            {
                json = File.ReadAllText(SavePath);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        public bool TryReadBackup(out string json, out string error)
        {
            json = null;
            error = null;
            if (!File.Exists(BackupPath))
            {
                error = "Backup inexistente.";
                return false;
            }

            try
            {
                json = File.ReadAllText(BackupPath);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        public bool TryWrite(string json, out string error)
        {
            error = null;
            try
            {
                Directory.CreateDirectory(RootPath);
                File.WriteAllText(TempPath, json);
                if (File.Exists(SavePath))
                    File.Copy(SavePath, BackupPath, true);
                File.Copy(TempPath, SavePath, true);
                File.Delete(TempPath);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        public bool DeleteProgress(out string error)
        {
            error = null;
            try
            {
                DeleteIfExists(SavePath);
                DeleteIfExists(BackupPath);
                DeleteIfExists(TempPath);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
