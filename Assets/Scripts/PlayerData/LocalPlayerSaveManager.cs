using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using MatchaBakery.Backend;
using UnityEngine;

namespace MatchaBakery.PlayerData
{
    public enum LocalSaveStatus { Ok, AuthRequired, InvalidData, NotFound, RecoveredBackup, Failed }

    public sealed class LocalSaveResult
    {
        public LocalSaveStatus Status;
        public string Message;
        public PlayerData Data;
        public bool ProgressPendingSync;
        public bool Ok { get { return Status == LocalSaveStatus.Ok || Status == LocalSaveStatus.RecoveredBackup; } }
    }

    /// <summary>
    /// UID-scoped, versioned local checkpoint storage. A valid checksum detects accidental
    /// corruption; local files remain untrusted and never authorize cloud economy writes.
    /// </summary>
    public static class LocalPlayerSaveManager
    {
        public static event Action<string, bool> SaveWritten;
        public const int CurrentFileVersion = 1;
        const int CurrentDataSchemaVersion = 1;
        const int MaxSaveBytes = 2 * 1024 * 1024;
        const string SaveDirectoryName = "player_saves";

        [Serializable]
        sealed class SaveEnvelope
        {
            public int fileVersion;
            public string uid;
            public long savedAtUtcMs;
            public int dataSchemaVersion;
            public bool progressPendingSync;
            public string payloadJson;
            public string checksum;
        }

        public static LocalSaveResult Save(PlayerData data)
        {
            return SaveInternal(data, true);
        }

        /// Stores a server checkpoint without scheduling it for upload again.
        public static LocalSaveResult SaveCloudCheckpoint(PlayerData data)
        {
            return SaveInternal(data, false);
        }

        static LocalSaveResult SaveInternal(PlayerData data, bool progressPendingSync)
        {
            string activeUid = AccountService.CurrentUid;
            if (string.IsNullOrEmpty(activeUid)) return Result(LocalSaveStatus.AuthRequired, "Login diperlukan untuk menentukan file save pemain.");
            string validation = ValidateData(data, activeUid);
            if (validation != null) return Result(LocalSaveStatus.InvalidData, validation);

            string payload;
            try { payload = JsonUtility.ToJson(data); }
            catch (Exception e) { return Result(LocalSaveStatus.Failed, "Data tidak dapat diubah menjadi JSON (" + e.GetType().Name + ")."); }
            var envelope = new SaveEnvelope
            {
                fileVersion = CurrentFileVersion,
                uid = activeUid,
                savedAtUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                dataSchemaVersion = data.profile.schemaVersion,
                progressPendingSync = progressPendingSync,
                payloadJson = payload
            };
            envelope.checksum = ComputeChecksum(envelope);
            string json = JsonUtility.ToJson(envelope);
            if (Encoding.UTF8.GetByteCount(json) > MaxSaveBytes) return Result(LocalSaveStatus.InvalidData, "Ukuran save melebihi batas 2 MB.");

            string primary = GetPath(activeUid, ".json");
            string backup = GetPath(activeUid, ".bak");
            string temp = primary + ".tmp";
            string backupTemp = backup + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(primary));
                WriteDurably(temp, json);

                // Keep only a previously validated save as the recovery copy.
                if (File.Exists(primary) && TryRead(primary, activeUid, out _, out _, out _))
                {
                    File.Copy(primary, backupTemp, true);
                    Promote(backupTemp, backup);
                }
                Promote(temp, primary);
                var saved = Result(LocalSaveStatus.Ok, "Save lokal berhasil ditulis.", data);
                saved.ProgressPendingSync = progressPendingSync;
                try { var handler = SaveWritten; if (handler != null) handler(activeUid, progressPendingSync); } catch (Exception e) { Debug.LogWarning("[LocalPlayerSaveManager] Save event handler: " + e.GetType().Name); }
                return saved;
            }
            catch (Exception e)
            {
                TryDelete(temp);
                TryDelete(backupTemp);
                return Result(LocalSaveStatus.Failed, "Save lokal gagal; file utama/backup yang ada dipertahankan (" + e.GetType().Name + ").");
            }
        }

        public static LocalSaveResult Load()
        {
            string activeUid = AccountService.CurrentUid;
            if (string.IsNullOrEmpty(activeUid)) return Result(LocalSaveStatus.AuthRequired, "Login diperlukan untuk membuka save milik pemain.");
            string primary = GetPath(activeUid, ".json");
            string backup = GetPath(activeUid, ".bak");

            if (TryRead(primary, activeUid, out var data, out var primaryPending, out var primaryError))
                return new LocalSaveResult { Status = LocalSaveStatus.Ok, Message = "Save lokal berhasil dimuat.", Data = data, ProgressPendingSync = primaryPending };

            if (TryRead(backup, activeUid, out data, out var backupPending, out var backupError))
            {
                PreserveCorrupt(primary);
                try
                {
                    string restoreTemp = primary + ".restore.tmp";
                    File.Copy(backup, restoreTemp, true);
                    Promote(restoreTemp, primary);
                }
                catch { /* In-memory recovery remains usable; retain the backup for another attempt. */ }
                return new LocalSaveResult { Status = LocalSaveStatus.RecoveredBackup, Message = "File utama tidak valid; data dipulihkan dari backup lokal.", Data = data, ProgressPendingSync = backupPending };
            }

            if (!File.Exists(primary) && !File.Exists(backup)) return Result(LocalSaveStatus.NotFound, "Belum ada save lokal untuk UID ini.");
            PreserveCorrupt(primary);
            return Result(LocalSaveStatus.InvalidData, "Save utama dan backup tidak dapat divalidasi. Data rusak dipertahankan untuk pemeriksaan. Detail: " + primaryError + "; " + backupError);
        }

        /// <summary>Validates a local candidate before the caller may present it for explicit recovery.</summary>
        public static bool ValidateCandidate(PlayerData data, string expectedUid, out string reason)
        {
            reason = ValidateData(data, expectedUid);
            return reason == null;
        }

        public static LocalSaveResult MergeAuthoritativeProgress(PlayerData local, PlayerData cloud)
        {
            if (local == null || cloud == null || local.profile == null || cloud.profile == null ||
                local.profile.uid != AccountService.CurrentUid || cloud.profile.uid != AccountService.CurrentUid || cloud.gameProgress == null)
                return Result(LocalSaveStatus.InvalidData, "UID atau progress cloud tidak valid untuk penggabungan lokal.");
            local.gameProgress = cloud.gameProgress;
            return SaveInternal(local, false);
        }

        static bool TryRead(string path, string expectedUid, out PlayerData data, out bool progressPendingSync, out string error)
        {
            data = null;
            progressPendingSync = false;
            error = "missing";
            try
            {
                if (!File.Exists(path)) return false;
                var info = new FileInfo(path);
                if (info.Length <= 0 || info.Length > MaxSaveBytes) { error = "invalid file size"; return false; }
                var envelope = JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(path, Encoding.UTF8));
                if (envelope == null || envelope.fileVersion != CurrentFileVersion) { error = "unsupported file version"; return false; }
                if (!string.Equals(envelope.uid, expectedUid, StringComparison.Ordinal)) { error = "UID mismatch"; return false; }
                if (envelope.dataSchemaVersion > CurrentDataSchemaVersion) { error = "newer data schema"; return false; }
                if (string.IsNullOrEmpty(envelope.payloadJson) || !FixedTimeEquals(envelope.checksum, ComputeChecksum(envelope))) { error = "checksum mismatch"; return false; }
                data = JsonUtility.FromJson<PlayerData>(envelope.payloadJson);
                error = ValidateData(data, expectedUid);
                if (error != null) { data = null; return false; }
                progressPendingSync = envelope.progressPendingSync;
                return true;
            }
            catch (Exception e) { error = e.GetType().Name; data = null; return false; }
        }

        static string ValidateData(PlayerData data, string expectedUid)
        {
            if (data == null || data.profile == null || data.wallet == null || data.ingredientStorage == null ||
                data.productStock == null || data.recipeProgress == null || data.shopUpgrades == null || data.gameProgress == null)
                return "Struktur data pemain tidak lengkap.";
            if (string.IsNullOrEmpty(expectedUid) || !string.Equals(data.profile.uid, expectedUid, StringComparison.Ordinal))
                return "UID save tidak cocok dengan akun aktif.";
            if (data.profile.schemaVersion < 0 || data.profile.schemaVersion > CurrentDataSchemaVersion) return "Versi schema data tidak didukung.";
            if (data.wallet.balance < 0 || data.wallet.totalEarned < 0 || data.wallet.xp < 0) return "Nilai wallet negatif tidak valid.";
            if (data.ingredientStorage.counts == null || data.productStock.counts == null || data.recipeProgress.unlockedRecipeIds == null ||
                data.recipeProgress.progress == null || data.shopUpgrades.levels == null || data.gameProgress.flags == null)
                return "Daftar data pemain tidak boleh null.";
            foreach (var item in data.ingredientStorage.counts) if (item == null || string.IsNullOrWhiteSpace(item.id) || item.count < 0) return "Ingredient storage tidak valid.";
            foreach (var item in data.productStock.counts) if (item == null || string.IsNullOrWhiteSpace(item.id) || item.count < 0) return "Product stock tidak valid.";
            foreach (var item in data.shopUpgrades.levels) if (item == null || string.IsNullOrWhiteSpace(item.id) || item.level < 0) return "Shop upgrade tidak valid.";
            foreach (var item in data.recipeProgress.progress) if (item == null || string.IsNullOrWhiteSpace(item.recipeId) || item.milestones == null) return "Recipe progress tidak valid.";
            foreach (var item in data.gameProgress.flags) if (item == null || string.IsNullOrWhiteSpace(item.key)) return "Game progress tidak valid.";
            if (double.IsNaN(data.gameProgress.playTimeSeconds) || double.IsInfinity(data.gameProgress.playTimeSeconds) || data.gameProgress.playTimeSeconds < 0)
                return "Waktu permainan tidak valid.";
            return null;
        }

        static string GetPath(string uid, string suffix)
        {
            byte[] bytes;
            using (var sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(uid));
            var name = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes) name.Append(b.ToString("x2"));
            return Path.Combine(Application.persistentDataPath, SaveDirectoryName, name + suffix);
        }

        static string ComputeChecksum(SaveEnvelope envelope)
        {
            string signed = envelope.fileVersion + "\n" + envelope.uid + "\n" + envelope.savedAtUtcMs + "\n" + envelope.dataSchemaVersion + "\n" + envelope.payloadJson;
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(signed));
                var output = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) output.Append(b.ToString("x2"));
                return output.ToString();
            }
        }

        static bool FixedTimeEquals(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a.Length != b.Length) return false;
            int difference = 0;
            for (int i = 0; i < a.Length; i++) difference |= a[i] ^ b[i];
            return difference == 0;
        }

        static void WriteDurably(string path, string contents)
        {
            byte[] bytes = new UTF8Encoding(false).GetBytes(contents);
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        static void Promote(string source, string target)
        {
            if (!File.Exists(target)) { File.Move(source, target); return; }
            try { File.Replace(source, target, null); }
            catch (PlatformNotSupportedException) { PromoteWithRollback(source, target); }
            catch (NotSupportedException) { PromoteWithRollback(source, target); }
            catch (IOException) { PromoteWithRollback(source, target); }
        }

        static void PromoteWithRollback(string source, string target)
        {
            string rollback = target + ".rollback.tmp";
            TryDelete(rollback);
            File.Move(target, rollback);
            try { File.Move(source, target); TryDelete(rollback); }
            catch
            {
                if (!File.Exists(target) && File.Exists(rollback)) File.Move(rollback, target);
                throw;
            }
        }

        static void PreserveCorrupt(string path)
        {
            try
            {
                if (!File.Exists(path)) return;
                string preserved = path + ".corrupt." + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
                File.Copy(path, preserved, false);
            }
            catch { /* Preserve best effort; never delete the original file. */ }
        }

        static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }
        static LocalSaveResult Result(LocalSaveStatus status, string message, PlayerData data = null)
        {
            return new LocalSaveResult { Status = status, Message = message, Data = data };
        }
    }
}
