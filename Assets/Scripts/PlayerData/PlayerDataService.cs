using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase;
using Firebase.Functions;
using UnityEngine;
using MatchaBakery.Backend;

namespace MatchaBakery.PlayerData
{
    public enum PlayerDataStatus { Ok, AuthRequired, Offline, Unavailable, InvalidData, Conflict, Timeout, Failed }

    public sealed class PlayerDataResult
    {
        public PlayerDataStatus Status;
        public string Message;
        public PlayerData Data;
        public PlayerEconomyActionResult[] ActionResults;
        public string SnapshotId;
        public bool Created;
        internal string Json;
        public bool Ok { get { return Status == PlayerDataStatus.Ok; } }
    }

    [Serializable]
    public sealed class PlayerEconomyActionResult
    {
        public string actionId;
        public bool ok;
        public bool duplicate;
        public string code;
        public string message;
    }

    /// <summary>
    /// Secure client gateway for player data. Reads/updates use authenticated callable
    /// Functions; this client never writes authoritative economy fields directly to Firestore.
    /// </summary>
    public static class PlayerDataService
    {
        const int TimeoutMs = 20000;
        const int CurrentSchemaVersion = 1;
        static bool _busy;

        public static async Task<PlayerDataResult> LoadPlayerDataAsync()
        {
            return await LoadOrCreateAsync("dbLoadPlayerData", null);
        }

        /// Creates initial player documents only if they do not exist. Existing cloud state is returned unchanged.
        public static async Task<PlayerDataResult> CreateNewPlayerDataAsync(string username = null)
        {
            var args = string.IsNullOrWhiteSpace(username) ? null : new Dictionary<string, object> { { "username", username.Trim() } };
            return await LoadOrCreateAsync("dbCreateNewPlayerData", args);
        }

        public static async Task<PlayerDataResult> UpdateProfileAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return Failed(PlayerDataStatus.InvalidData, "Username tidak boleh kosong.");
            var loaded = await LoadPlayerDataAsync();
            if (!loaded.Ok) return loaded;
            return await UpdateProfileAsync(username, loaded.Data.profile.profileRevision);
        }

        static async Task<PlayerDataResult> UpdateProfileAsync(string username, int expectedRevision)
        {
            var response = await CallJsonAsync("dbUpdateProfile", new Dictionary<string, object>
            {
                { "username", username.Trim() }, { "expectedProfileRevision", expectedRevision }
            });
            return response.Ok ? ParsePlayer(response.Json, false) : response;
        }

        /// Saves profile and resumable game progress only. Wallet, ingredients, products,
        /// recipes and upgrades can only change through validated server economy actions.
        public static async Task<PlayerDataResult> SavePlayerDataAsync(PlayerData data)
        {
            var valid = ValidateOwner(data);
            if (valid != null) return valid;
            if (data.profile != null && !string.IsNullOrWhiteSpace(data.profile.username))
            {
                var profile = await UpdateProfileAsync(data.profile.username, data.profile.profileRevision);
                if (!profile.Ok) return profile;
            }
            if (data.gameProgress != null)
            {
                var game = data.gameProgress;
                var args = new Dictionary<string, object>
                {
                    { "lastScene", game.lastScene ?? string.Empty },
                    { "position", game.hasPosition ? (object)new Dictionary<string, object> { { "x", game.positionX }, { "y", game.positionY } } : null },
                    { "playTimeSeconds", game.playTimeSeconds }, { "expectedRevision", game.revision }
                };
                var response = await CallJsonAsync("dbSavePlayerProgress", args);
                return response.Ok ? ParsePlayer(response.Json, false) : response;
            }
            return await LoadPlayerDataAsync();
        }

        public static Task<PlayerDataResult> UpdatePlayerDataAsync(PlayerData data)
        {
            return SavePlayerDataAsync(data);
        }

        /// Applies money/stock/upgrade changes through the server transaction API;
        /// callers must retry an uncertain request with the same action IDs.
        public static async Task<PlayerDataResult> SubmitEconomyActionsAsync(IList<PendingAction> actions)
        {
            if (actions == null || actions.Count == 0 || actions.Count > 25)
                return Failed(PlayerDataStatus.InvalidData, "Jumlah aksi harus 1 sampai 25.");
            var payload = new List<object>();
            foreach (var action in actions)
            {
                if (action == null || string.IsNullOrEmpty(action.actionId) || string.IsNullOrEmpty(action.type) || action.payloadJson == null)
                    return Failed(PlayerDataStatus.InvalidData, "Aksi pemain tidak lengkap.");
                payload.Add(new Dictionary<string, object>
                {
                    { "actionId", action.actionId }, { "type", action.type }, { "payloadJson", action.payloadJson }
                });
            }
            var response = await CallJsonAsync("dbSubmitActions", new Dictionary<string, object> { { "actions", payload } });
            if (!response.Ok) return response;
            try
            {
                var envelope = JsonUtility.FromJson<EconomyBatchEnvelope>(response.Json);
                if (envelope == null || envelope.playerData == null || envelope.playerData.profile == null ||
                    envelope.playerData.profile.uid != AccountService.CurrentUid)
                    return Failed(PlayerDataStatus.InvalidData, "Respons aksi tidak cocok dengan akun aktif.");
                envelope.playerData.profile.email = AccountService.CurrentEmail;
                return new PlayerDataResult
                {
                    Status = PlayerDataStatus.Ok,
                    Message = "Aksi diproses oleh server.",
                    Data = envelope.playerData,
                    ActionResults = envelope.results
                };
            }
            catch (Exception e) { return Failed(PlayerDataStatus.InvalidData, "Respons aksi tidak valid: " + e.GetType().Name); }
        }

        public static async Task<PlayerDataResult> CreateRecoverySnapshotAsync()
        {
            var response = await CallJsonAsync("dbCreatePlayerSnapshot", null);
            if (!response.Ok) return response;
            return new PlayerDataResult { Status = PlayerDataStatus.Ok, Message = "Snapshot pemulihan dibuat.", SnapshotId = response.SnapshotId };
        }

        public static async Task<PlayerDataResult> RecoverPlayerDataAsync()
        {
            var response = await CallJsonAsync("dbRecoverPlayerData", null);
            return response.Ok ? ParsePlayer(response.Json, false) : response;
        }

        /// Saves only resumable, non-economic scene/position/playtime state using the cloud revision.
        public static async Task<PlayerDataResult> SaveGameProgressAsync(GameProgress game)
        {
            if (string.IsNullOrEmpty(AccountService.CurrentUid)) return Failed(PlayerDataStatus.AuthRequired, "Login diperlukan untuk sinkronisasi progress.");
            if (game == null) return Failed(PlayerDataStatus.InvalidData, "Game progress tidak tersedia.");
            var args = new Dictionary<string, object>
            {
                { "lastScene", game.lastScene ?? string.Empty },
                { "position", game.hasPosition ? (object)new Dictionary<string, object> { { "x", game.positionX }, { "y", game.positionY } } : null },
                { "playTimeSeconds", game.playTimeSeconds }, { "expectedRevision", game.revision }
            };
            var response = await CallJsonAsync("dbSavePlayerProgress", args);
            return response.Ok ? ParsePlayer(response.Json, false) : response;
        }

        static async Task<PlayerDataResult> LoadOrCreateAsync(string functionName, IDictionary<string, object> args)
        {
            var response = await CallJsonAsync(functionName, args);
            return response.Ok ? ParsePlayer(response.Json, ExtractBool(response.Json)) : response;
        }

        static PlayerDataResult ValidateOwner(PlayerData data)
        {
            string uid = AccountService.CurrentUid;
            if (string.IsNullOrEmpty(uid)) return Failed(PlayerDataStatus.AuthRequired, "Login diperlukan sebelum mengakses data pemain.");
            if (data == null || data.profile == null || !string.Equals(data.profile.uid, uid, StringComparison.Ordinal))
                return Failed(PlayerDataStatus.InvalidData, "UID data pemain tidak cocok dengan akun yang aktif.");
            if (data.profile.schemaVersion > CurrentSchemaVersion)
                return Failed(PlayerDataStatus.InvalidData, "Data pemain memakai versi schema yang lebih baru.");
            return null;
        }

        static async Task<PlayerDataResult> CallJsonAsync(string functionName, IDictionary<string, object> args)
        {
            string uid = AccountService.CurrentUid;
            if (string.IsNullOrEmpty(uid)) return Failed(PlayerDataStatus.AuthRequired, "Login Firebase diperlukan.");
            if (Application.internetReachability == NetworkReachability.NotReachable)
                return Failed(PlayerDataStatus.Offline, "Data cloud membutuhkan koneksi internet.");
            if (!AccountService.IsReady) return Failed(PlayerDataStatus.Unavailable, "Firebase belum siap.");
            if (_busy) return Failed(PlayerDataStatus.Unavailable, "Permintaan data pemain lain sedang diproses.");
            _busy = true;
            try
            {
                var callable = FirebaseFunctions.GetInstance(FirebaseApp.DefaultInstance, CloudFunctionsClient.Region).GetHttpsCallable(functionName);
                var call = callable.CallAsync(args == null ? new Dictionary<string, object>() : new Dictionary<string, object>(args));
                if (await Task.WhenAny(call, Task.Delay(TimeoutMs)) != call)
                    return Failed(PlayerDataStatus.Timeout, "Server belum merespons. Data lokal/cloud tidak dihapus; coba muat ulang.");
                var result = await call;
                string json = ExtractJson(result.Data);
                if (!string.IsNullOrEmpty(json)) return new PlayerDataResult { Status = PlayerDataStatus.Ok, Message = "Data pemain diterima.", Json = json };
                string snapshotId = ExtractString(result.Data, "snapshotId");
                if (!string.IsNullOrEmpty(snapshotId)) return new PlayerDataResult { Status = PlayerDataStatus.Ok, Message = "Snapshot pemulihan dibuat.", SnapshotId = snapshotId };
                return Failed(PlayerDataStatus.InvalidData, "Respons data pemain kosong atau tidak valid.");
            }
            catch (Exception e)
            {
                string code = e.GetBaseException().GetType().Name;
                var functionError = e.GetBaseException() as FunctionsException;
                if (functionError != null) code = functionError.ErrorCode.ToString();
                switch (code)
                {
                    case "Unauthenticated": return Failed(PlayerDataStatus.AuthRequired, "Sesi login berakhir. Silakan masuk kembali.");
                    case "Unavailable":
                    case "DeadlineExceeded": return Failed(PlayerDataStatus.Offline, "Layanan data tidak tersedia. Periksa koneksi.");
                    case "InvalidArgument":
                    case "FailedPrecondition": return Failed(PlayerDataStatus.InvalidData, "Data belum dapat diproses: " + code);
                    case "Aborted": return Failed(PlayerDataStatus.Conflict, "Data berubah pada perangkat lain. Muat ulang sebelum menyimpan.");
                    default: return Failed(PlayerDataStatus.Failed, "Permintaan data gagal (" + code + ").");
                }
            }
            finally { _busy = false; }
        }

        static PlayerDataResult ParsePlayer(string json, bool wasCreated)
        {
            try
            {
                var data = JsonUtility.FromJson<PlayerData>(json);
                string uid = AccountService.CurrentUid;
                if (data == null || data.profile == null || data.wallet == null || string.IsNullOrEmpty(data.profile.uid) ||
                    !string.Equals(data.profile.uid, uid, StringComparison.Ordinal))
                    return Failed(PlayerDataStatus.InvalidData, "UID pada respons server tidak cocok dengan sesi login.");
                if (data.profile.schemaVersion > CurrentSchemaVersion)
                    return Failed(PlayerDataStatus.InvalidData, "Data pemain memakai versi schema yang lebih baru.");
                data.profile.email = AccountService.CurrentEmail;
                return new PlayerDataResult { Status = PlayerDataStatus.Ok, Message = wasCreated ? "Data pemain baru dibuat." : "Data pemain berhasil dimuat.", Data = data, Created = wasCreated };
            }
            catch (Exception e) { return Failed(PlayerDataStatus.InvalidData, "Format data pemain tidak valid: " + e.GetType().Name); }
        }

        static string ExtractJson(object data)
        {
            var dictionary = data as IDictionary<object, object>;
            if (dictionary != null && dictionary.TryGetValue("json", out var value)) return value as string;
            var stringDictionary = data as IDictionary<string, object>;
            if (stringDictionary != null && stringDictionary.TryGetValue("json", out value)) return value as string;
            return null;
        }

        static string ExtractString(object data, string field)
        {
            var dictionary = data as IDictionary<object, object>;
            if (dictionary != null && dictionary.TryGetValue(field, out var value)) return value as string;
            var stringDictionary = data as IDictionary<string, object>;
            if (stringDictionary != null && stringDictionary.TryGetValue(field, out value)) return value as string;
            return null;
        }

        static bool ExtractBool(string json)
        {
            var wrapper = JsonUtility.FromJson<CreatedResponse>(json);
            return wrapper != null && wrapper.wasCreated;
        }

        [Serializable] sealed class CreatedResponse { public bool wasCreated = false; }
        [Serializable] sealed class EconomyBatchEnvelope
        {
            public PlayerEconomyActionResult[] results = new PlayerEconomyActionResult[0];
            public PlayerData playerData = new PlayerData();
        }

        static PlayerDataResult Failed(PlayerDataStatus status, string message)
        {
            return new PlayerDataResult { Status = status, Message = message };
        }
    }
}
