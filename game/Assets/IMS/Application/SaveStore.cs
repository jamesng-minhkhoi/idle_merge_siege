using System;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace IMS.App
{
    public enum SaveLoadStatus
    {
        Ok = 0,
        RecoveredFromBackup,
        NotFound,
        Corrupted,
        UnsupportedNewerSchema
    }

    public sealed class SaveLoadResult
    {
        public SaveLoadStatus Status { get; }
        public SaveData Data { get; }
        public string Error { get; }

        public SaveLoadResult(SaveLoadStatus status, SaveData data = null, string error = null)
        {
            Status = status;
            Data = data;
            Error = error;
        }
    }

    public sealed class SaveEnvelope
    {
        [JsonProperty("schemaVersion")]
        public int SchemaVersion { get; set; }

        [JsonProperty("checksum")]
        public string Checksum { get; set; }

        [JsonProperty("payload")]
        public string Payload { get; set; }
    }

    public sealed class SaveStore
    {
        private readonly IFileSystem _fs;
        private readonly string _primaryPath;
        private readonly string _backupPath;
        private readonly string _tempPath;

        public string PrimaryPath { get { return _primaryPath; } }
        public string BackupPath { get { return _backupPath; } }
        public string TempPath { get { return _tempPath; } }

        public SaveStore(IFileSystem fileSystem, string primaryPath)
        {
            if (fileSystem == null)
            {
                throw new ArgumentNullException(nameof(fileSystem));
            }
            if (string.IsNullOrEmpty(primaryPath))
            {
                throw new ArgumentException("Primary path must be non-empty.", nameof(primaryPath));
            }
            _fs = fileSystem;
            _primaryPath = primaryPath;
            _backupPath = primaryPath + ".bak";
            _tempPath = primaryPath + ".tmp";
        }

        public SaveLoadResult Load()
        {
            bool primaryExists = _fs.Exists(_primaryPath);
            bool backupExists = _fs.Exists(_backupPath);

            SaveLoadResult primaryResult = null;
            if (primaryExists)
            {
                primaryResult = InspectFile(_primaryPath);
                if (primaryResult.Status == SaveLoadStatus.Ok)
                {
                    return primaryResult;
                }
                if (primaryResult.Status == SaveLoadStatus.UnsupportedNewerSchema)
                {
                    return primaryResult;
                }
            }

            if (backupExists)
            {
                SaveLoadResult backupResult = InspectFile(_backupPath);
                if (backupResult.Status == SaveLoadStatus.Ok)
                {
                    return new SaveLoadResult(SaveLoadStatus.RecoveredFromBackup, backupResult.Data, primaryResult != null ? primaryResult.Error : "Primary missing.");
                }
                if (backupResult.Status == SaveLoadStatus.UnsupportedNewerSchema)
                {
                    return backupResult;
                }
                return new SaveLoadResult(SaveLoadStatus.Corrupted, null, "Both primary and backup saves are corrupted.");
            }

            if (!primaryExists)
            {
                return new SaveLoadResult(SaveLoadStatus.NotFound, null, "No save file found.");
            }

            return new SaveLoadResult(SaveLoadStatus.Corrupted, null, primaryResult != null ? primaryResult.Error : "Primary save corrupted.");
        }

        public void Save(SaveData data)
        {
            string error;
            if (!TrySave(data, out error))
            {
                throw new InvalidOperationException(error);
            }
        }

        public bool TrySave(SaveData data, out string error)
        {
            error = null;
            if (data == null)
            {
                error = "SaveData is null.";
                return false;
            }

            try
            {
                // Never clobber a valid newer-schema save, and never overwrite a good backup with a damaged primary.
                if (_fs.Exists(_primaryPath))
                {
                    SaveLoadResult existing = InspectFile(_primaryPath);
                    if (existing.Status == SaveLoadStatus.UnsupportedNewerSchema)
                    {
                        error = existing.Error;
                        return false;
                    }
                    if (existing.Status == SaveLoadStatus.Ok)
                    {
                        _fs.CopyOverwrite(_primaryPath, _backupPath);
                    }
                }

                data.SchemaVersion = SaveData.CurrentSchemaVersion;
                string payload = JsonConvert.SerializeObject(data, Formatting.None);
                string checksum = ComputeSha256Hex(payload);

                var envelope = new SaveEnvelope
                {
                    SchemaVersion = data.SchemaVersion,
                    Checksum = checksum,
                    Payload = payload
                };

                byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(envelope, Formatting.None));
                _fs.EnsureDirectoryForFile(_tempPath);
                _fs.WriteAllBytes(_tempPath, bytes);
                _fs.MoveOverwrite(_tempPath, _primaryPath);
                return true;
            }
            catch (Exception ex)
            {
                try
                {
                    _fs.Delete(_tempPath);
                }
                catch
                {
                }
                error = ex.Message;
                return false;
            }
        }

        private SaveLoadResult InspectFile(string path)
        {
            try
            {
                byte[] raw = _fs.ReadAllBytes(path);
                if (raw == null || raw.Length == 0)
                {
                    return new SaveLoadResult(SaveLoadStatus.Corrupted, null, "Empty save file.");
                }

                string text = Encoding.UTF8.GetString(raw);
                SaveEnvelope envelope = JsonConvert.DeserializeObject<SaveEnvelope>(text);
                if (envelope == null || string.IsNullOrEmpty(envelope.Checksum) || envelope.Payload == null)
                {
                    return new SaveLoadResult(SaveLoadStatus.Corrupted, null, "Missing envelope fields.");
                }

                string expected = ComputeSha256Hex(envelope.Payload);
                if (!string.Equals(expected, envelope.Checksum, StringComparison.OrdinalIgnoreCase))
                {
                    return new SaveLoadResult(SaveLoadStatus.Corrupted, null, "Checksum mismatch.");
                }

                if (envelope.SchemaVersion > SaveData.CurrentSchemaVersion)
                {
                    return new SaveLoadResult(
                        SaveLoadStatus.UnsupportedNewerSchema,
                        null,
                        "Unsupported newer schema version: " + envelope.SchemaVersion);
                }

                if (envelope.SchemaVersion <= 0)
                {
                    return new SaveLoadResult(SaveLoadStatus.Corrupted, null, "Invalid schema version: " + envelope.SchemaVersion);
                }

                SaveData data = JsonConvert.DeserializeObject<SaveData>(envelope.Payload);
                if (data == null)
                {
                    return new SaveLoadResult(SaveLoadStatus.Corrupted, null, "Failed to deserialize SaveData payload.");
                }

                data.SchemaVersion = envelope.SchemaVersion;
                return new SaveLoadResult(SaveLoadStatus.Ok, data);
            }
            catch (Exception ex)
            {
                return new SaveLoadResult(SaveLoadStatus.Corrupted, null, ex.Message);
            }
        }

        public static string ComputeSha256Hex(string utf8Text)
        {
            byte[] input = Encoding.UTF8.GetBytes(utf8Text ?? string.Empty);
            byte[] hash;
            using (SHA256 sha = SHA256.Create())
            {
                hash = sha.ComputeHash(input);
            }
            var sb = new StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++)
            {
                sb.Append(hash[i].ToString("x2"));
            }
            return sb.ToString();
        }
    }
}
