using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MatchaBakery.Backend
{
    /// Antrean aksi yang disimpan ke disk, satu file per akun (pending_<uid>.json).
    public class ActionQueue
    {
        public const string DeviceOwner = "device";   // dipakai saat belum punya uid
        const int MaxItems = 1000;

        readonly string _path;
        readonly string _ownerUid;
        PendingActionFile _file = new PendingActionFile();
        bool _blocked;

        public string OwnerUid { get { return _file.ownerUid; } }
        public int Count { get { return _file.items != null ? _file.items.Count : 0; } }
        public bool IsUsable { get { return !_blocked && _file.ownerUid == _ownerUid; } }

        public ActionQueue(string ownerUid)
        {
            _ownerUid = ownerUid;
            _path = PathFor(ownerUid);
            Load();
            if (string.IsNullOrEmpty(_file.ownerUid)) _file.ownerUid = ownerUid;
        }

        public static string PathFor(string uid)
        {
            if (string.IsNullOrEmpty(uid)) uid = DeviceOwner;
            foreach (char c in Path.GetInvalidFileNameChars()) uid = uid.Replace(c, '_');
            return Path.Combine(Application.persistentDataPath, "pending_" + uid + ".json");
        }

        void Load()
        {
            try
            {
                if (!File.Exists(_path) && !File.Exists(_path + ".bak")) return;
                if (TryRead(_path, out var f) || TryRead(_path + ".bak", out f))
                {
                    if (f.ownerUid != _ownerUid) { _blocked = true; Debug.LogError("[ActionQueue] UID file tidak cocok; antrean dipertahankan dan diblokir."); return; }
                    _file = f;
                    return;
                }
                _blocked = true;
                Debug.LogWarning("[ActionQueue] Antrean utama dan backup rusak; file dipertahankan, tidak di-reset.");
            }
            catch (Exception e)
            {
                _blocked = true;
                Debug.LogWarning("[ActionQueue] Gagal membaca antrean; file dipertahankan dan pengiriman diblokir: " + e.Message);
            }
        }

        bool TryRead(string path, out PendingActionFile file)
        {
            file = null;
            try
            {
                if (!File.Exists(path)) return false;
                var info = new FileInfo(path);
                if (info.Length <= 0 || info.Length > 2 * 1024 * 1024) return false;
                var parsed = JsonUtility.FromJson<PendingActionFile>(File.ReadAllText(path));
                if (parsed == null || parsed.version != 1 || parsed.items == null || parsed.items.Count > MaxItems || string.IsNullOrEmpty(parsed.ownerUid)) return false;
                foreach (var action in parsed.items)
                    if (action == null || string.IsNullOrEmpty(action.actionId) || string.IsNullOrEmpty(action.type) || action.payloadJson == null || action.actionId.Length > 64 || action.payloadJson.Length > 2000) return false;
                file = parsed;
                return true;
            }
            catch { return false; }
        }

        bool Save()
        {
            if (!IsUsable) return false;
            string tmp = _path + ".tmp";
            string backupTmp = _path + ".bak.tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                byte[] bytes = new System.Text.UTF8Encoding(false).GetBytes(JsonUtility.ToJson(_file));
                using (var stream = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (File.Exists(_path) && TryRead(_path, out var current) && current.ownerUid == _ownerUid)
                {
                    File.Copy(_path, backupTmp, true);
                    Promote(backupTmp, _path + ".bak");
                }
                Promote(tmp, _path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ActionQueue] Gagal menyimpan antrean: " + e.Message);
                TryDelete(tmp); TryDelete(backupTmp);
                return false;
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
            catch { if (!File.Exists(target) && File.Exists(rollback)) File.Move(rollback, target); throw; }
        }

        static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }

        /// Mengembalikan actionId, atau null bila ditolak. Aman dipanggil dua kali dengan id yang sama.
        public string Enqueue(string type, string payloadJson, string actionId = null)
        {
            if (!IsUsable || string.IsNullOrEmpty(type) || string.IsNullOrEmpty(payloadJson)) return null;
            if (string.IsNullOrEmpty(actionId)) actionId = Guid.NewGuid().ToString("N");
            if (actionId.Length < 8 || actionId.Length > 64 || payloadJson.Length > 2000) return null;
            if (_file.items.Exists(i => i.actionId == actionId)) return actionId;
            if (_file.items.Count >= MaxItems) { Debug.LogWarning("[ActionQueue] Antrean penuh"); return null; }

            _file.items.Add(new PendingAction
            {
                actionId = actionId, type = type, payloadJson = payloadJson,
                createdAtUtcMs = ServerClock.NowUtcMs, attempts = 0, nextTryUtcMs = 0
            });
            if (Save()) return actionId;
            _file.items.RemoveAll(i => i.actionId == actionId);
            return null;
        }

        public List<PendingAction> Due(long nowMs, int max)
        {
            var list = new List<PendingAction>();
            foreach (var a in _file.items)
            {
                if (a.nextTryUtcMs <= nowMs) list.Add(a);
                if (list.Count >= max) break;
            }
            return list;
        }

        public void Remove(ICollection<string> ids)
        {
            if (ids.Count == 0) return;
            if (!IsUsable) return;
            var old = new List<PendingAction>(_file.items);
            _file.items.RemoveAll(i => ids.Contains(i.actionId));
            if (!Save()) _file.items = old;
        }

        public void RecordFailure(IEnumerable<PendingAction> batch, long nowMs)
        {
            if (!IsUsable) return;
            foreach (var a in batch)
            {
                a.attempts++;
                double delay = Math.Min(Math.Pow(2, Math.Min(a.attempts, 8)) * 2000.0, 300000.0);
                a.nextTryUtcMs = nowMs + (long)delay + UnityEngine.Random.Range(0, 1000);
            }
            Save();
        }

        public void MoveAllTo(ActionQueue target)
        {
            if (!IsUsable || target == null || !target.IsUsable) return;
            foreach (var a in _file.items) if (target.Enqueue(a.type, a.payloadJson, a.actionId) == null) return;
            var old = new List<PendingAction>(_file.items);
            _file.items.Clear();
            if (!Save()) _file.items = old;
        }
    }
}
