using System;
using System.Threading.Tasks;
using UnityEngine;
#if FIREBASE_ENABLED
using Firebase;
using Firebase.Auth;
#endif

namespace MatchaBakery.Backend
{
    public enum AccountResult
    {
        Ok, Offline, Unavailable, InvalidInput, EmailInUse,
        WrongCredentials, NotAllowed, Timeout, Failed
    }

    public sealed class AccountOutcome
    {
        public AccountResult Result;
        public string Message;
        public bool Ok { get { return Result == AccountResult.Ok; } }

        public static AccountOutcome Make(AccountResult result, string message)
        {
            return new AccountOutcome { Result = result, Message = message };
        }
    }

    /// <summary>
    /// Firebase Authentication boundary. This service owns identity/session only;
    /// player saves, profiles, inventory, and cloud synchronization belong elsewhere.
    /// </summary>
    public static class AccountService
    {
        const int TimeoutMs = 15000;
        static bool _busy;
#if FIREBASE_ENABLED
        static FirebaseAuth _observedAuth;
#endif

        public static event Action AuthStateChanged;

        public static bool IsReady
        {
            get
            {
#if FIREBASE_ENABLED
                return FirebaseBootstrap.Instance != null && FirebaseBootstrap.Instance.Ready;
#else
                return false;
#endif
            }
        }

        /// True for any Firebase session, including an anonymous guest session.
        public static bool IsAuthenticated
        {
            get
            {
#if FIREBASE_ENABLED
                return IsReady && FirebaseAuth.DefaultInstance.CurrentUser != null;
#else
                return false;
#endif
            }
        }

        public static bool IsAnonymous
        {
            get
            {
#if FIREBASE_ENABLED
                var user = CurrentUser;
                return user != null && user.IsAnonymous;
#else
                return false;
#endif
            }
        }

        public static bool IsRegisteredAccount { get { return IsAuthenticated && !IsAnonymous; } }

        /// Firebase UID for the current session; null until Firebase Auth is ready or after sign-out.
        public static string CurrentUid
        {
            get
            {
#if FIREBASE_ENABLED
                var user = CurrentUser;
                return user != null ? user.UserId : null;
#else
                return null;
#endif
            }
        }

        public static string CurrentEmail
        {
            get
            {
#if FIREBASE_ENABLED
                var user = CurrentUser;
                return user != null ? user.Email : null;
#else
                return null;
#endif
            }
        }

        public static string Label
        {
            get
            {
                if (!IsAuthenticated) return "(belum login)";
                return IsAnonymous ? "Tamu (belum punya akun)" : (CurrentEmail ?? "akun");
            }
        }

#if FIREBASE_ENABLED
        static FirebaseUser CurrentUser
        {
            get { return IsReady ? FirebaseAuth.DefaultInstance.CurrentUser : null; }
        }

        /// Called by FirebaseBootstrap after Firebase dependencies are available.
        public static void InitializeAuthStateListener()
        {
            if (!IsReady) return;
            var auth = FirebaseAuth.DefaultInstance;
            if (_observedAuth == auth) return;
            if (_observedAuth != null) _observedAuth.StateChanged -= OnFirebaseStateChanged;
            _observedAuth = auth;
            _observedAuth.StateChanged += OnFirebaseStateChanged;
            RaiseAuthStateChanged();
        }

        static void OnFirebaseStateChanged(object sender, EventArgs args)
        {
            RaiseAuthStateChanged();
        }

        static void RaiseAuthStateChanged()
        {
            var handler = AuthStateChanged;
            if (handler != null) handler();
        }

        static AccountOutcome Map(Exception exception)
        {
            var firebaseException = exception.GetBaseException() as FirebaseException;
            string code = firebaseException != null
                ? ((AuthError)firebaseException.ErrorCode).ToString()
                : exception.GetBaseException().GetType().Name;

            switch (code)
            {
                case "InvalidEmail":
                case "MissingEmail":
                case "MissingPassword":
                case "WeakPassword":
                    return Fail(AccountResult.InvalidInput, "Email atau password tidak memenuhi ketentuan.");
                case "EmailAlreadyInUse":
                case "CredentialAlreadyInUse":
                    return Fail(AccountResult.EmailInUse, "Email sudah terdaftar. Silakan masuk ke akun tersebut.");
                case "WrongPassword":
                case "UserNotFound":
                case "InvalidCredential":
                case "InvalidLoginCredentials":
                    return Fail(AccountResult.WrongCredentials, "Email atau password salah.");
                case "NetworkRequestFailed":
                case "NetworkError":
                    return Fail(AccountResult.Offline, "Tidak dapat terhubung. Periksa koneksi internet lalu coba lagi.");
                case "TooManyRequests":
                    return Fail(AccountResult.Failed, "Terlalu banyak percobaan. Tunggu beberapa saat lalu coba lagi.");
                case "OperationNotAllowed":
                    return Fail(AccountResult.Unavailable, "Metode email/password belum diaktifkan di Firebase Authentication.");
                case "UserDisabled":
                    return Fail(AccountResult.NotAllowed, "Akun ini dinonaktifkan. Hubungi dukungan.");
                default:
                    return Fail(AccountResult.Failed, "Autentikasi gagal (" + code + "). Coba lagi.");
            }
        }
#endif

        static AccountOutcome Fail(AccountResult result, string message)
        {
            return AccountOutcome.Make(result, message);
        }

        static AccountOutcome Success(string message)
        {
            return AccountOutcome.Make(AccountResult.Ok, message);
        }

        static AccountOutcome CheckReady(bool requireNetwork)
        {
#if FIREBASE_ENABLED
            if (!IsReady) return Fail(AccountResult.Unavailable, "Firebase belum siap. Tunggu inisialisasi selesai.");
            if (requireNetwork && Application.internetReachability == NetworkReachability.NotReachable)
                return Fail(AccountResult.Offline, "Fitur ini membutuhkan koneksi internet.");
            return null;
#else
            return Fail(AccountResult.Unavailable, "Firebase Authentication tidak aktif pada build ini.");
#endif
        }

        static AccountOutcome ValidateCredentials(string email, string password)
        {
            email = (email ?? string.Empty).Trim();
            int at = email.IndexOf('@');
            if (email.Length < 5 || at < 1 || at != email.LastIndexOf('@') ||
                email.LastIndexOf('.') <= at + 1 || email.EndsWith(".", StringComparison.Ordinal))
                return Fail(AccountResult.InvalidInput, "Masukkan alamat email yang valid.");
            if (string.IsNullOrEmpty(password) || password.Length < 6)
                return Fail(AccountResult.InvalidInput, "Password minimal 6 karakter.");
            return null;
        }

        /// Creates a new email account. If a guest session exists, link the credential
        /// so its UID remains stable. Firebase rejects an email already used by another account.
        public static async Task<AccountOutcome> RegisterAsync(string email, string password)
        {
            var ready = CheckReady(true);
            if (ready != null) return ready;
            email = (email ?? string.Empty).Trim();
            var invalid = ValidateCredentials(email, password);
            if (invalid != null) return invalid;
            if (_busy) return Fail(AccountResult.NotAllowed, "Permintaan autentikasi lain sedang diproses.");
            _busy = true;
            try
            {
#if FIREBASE_ENABLED
                var auth = FirebaseAuth.DefaultInstance;
                var current = auth.CurrentUser;
                if (current != null && !current.IsAnonymous)
                    return Fail(AccountResult.NotAllowed, "Akun sudah masuk. Keluar sebelum mendaftarkan akun lain.");

                Task<AuthResult> operation;
                if (current != null)
                {
                    var credential = EmailAuthProvider.GetCredential(email, password);
                    operation = current.LinkWithCredentialAsync(credential);
                }
                else
                {
                    operation = auth.CreateUserWithEmailAndPasswordAsync(email, password);
                }

                var completed = await Task.WhenAny(operation, Task.Delay(TimeoutMs));
                if (completed != operation)
                    return Fail(AccountResult.Timeout, "Respons pendaftaran belum diterima. Coba masuk dengan email ini sebelum mengulang pendaftaran.");
                await operation;
                if (FirebaseBootstrap.Instance != null)
                {
                    FirebaseBootstrap.Instance.ClearExplicitSignOut();
                    FirebaseBootstrap.Instance.Kick();
                }
                RaiseAuthStateChanged();
                return Success("Akun berhasil dibuat.");
#else
                await Task.Yield();
                return Fail(AccountResult.Unavailable, "Firebase Authentication tidak aktif.");
#endif
            }
            catch (Exception e)
            {
#if FIREBASE_ENABLED
                return Map(e);
#else
                return Fail(AccountResult.Failed, e.GetType().Name);
#endif
            }
            finally { _busy = false; }
        }

        /// Backwards-compatible entry point for the existing account debug panel.
        public static Task<AccountOutcome> RegisterAndLinkAsync(string email, string password)
        {
            return RegisterAsync(email, password);
        }

        public static async Task<AccountOutcome> SignInAsync(string email, string password)
        {
            var ready = CheckReady(true);
            if (ready != null) return ready;
            email = (email ?? string.Empty).Trim();
            var invalid = ValidateCredentials(email, password);
            if (invalid != null) return invalid;
            if (_busy) return Fail(AccountResult.NotAllowed, "Permintaan autentikasi lain sedang diproses.");
            _busy = true;
            try
            {
#if FIREBASE_ENABLED
                var auth = FirebaseAuth.DefaultInstance;
                var current = auth.CurrentUser;
                if (current != null && !current.IsAnonymous)
                {
                    if (string.Equals(current.Email, email, StringComparison.OrdinalIgnoreCase))
                        return Success("Akun ini sudah masuk.");
                    return Fail(AccountResult.NotAllowed, "Akun lain sedang masuk. Keluar terlebih dahulu.");
                }

                var operation = auth.SignInWithEmailAndPasswordAsync(email, password);
                var completed = await Task.WhenAny(operation, Task.Delay(TimeoutMs));
                if (completed != operation)
                    return Fail(AccountResult.Timeout, "Server belum merespons. Periksa status akun sebelum mencoba lagi.");
                await operation;
                if (FirebaseBootstrap.Instance != null)
                {
                    FirebaseBootstrap.Instance.ClearExplicitSignOut();
                    FirebaseBootstrap.Instance.Kick();
                }
                RaiseAuthStateChanged();
                return Success("Berhasil masuk.");
#else
                await Task.Yield();
                return Fail(AccountResult.Unavailable, "Firebase Authentication tidak aktif.");
#endif
            }
            catch (Exception e)
            {
#if FIREBASE_ENABLED
                return Map(e);
#else
                return Fail(AccountResult.Failed, e.GetType().Name);
#endif
            }
            finally { _busy = false; }
        }

        /// Signs out locally and persists the explicit sign-out choice so the bootstrap
        /// does not immediately create another anonymous session.
        public static Task<AccountOutcome> SignOutAsync()
        {
            var ready = CheckReady(false);
            if (ready != null) return Task.FromResult(ready);
            if (_busy) return Task.FromResult(Fail(AccountResult.NotAllowed, "Permintaan autentikasi lain sedang diproses."));
            _busy = true;
            try
            {
#if FIREBASE_ENABLED
                var auth = FirebaseAuth.DefaultInstance;
                if (auth.CurrentUser == null) return Task.FromResult(Success("Tidak ada akun yang sedang masuk."));
                auth.SignOut();
                if (FirebaseBootstrap.Instance != null) FirebaseBootstrap.Instance.MarkExplicitSignOut();
                RaiseAuthStateChanged();
                return Task.FromResult(Success("Berhasil keluar."));
#else
                return Task.FromResult(Fail(AccountResult.Unavailable, "Firebase Authentication tidak aktif."));
#endif
            }
#if FIREBASE_ENABLED
            catch (Exception e) { return Task.FromResult(Map(e)); }
#endif
            finally { _busy = false; }
        }

        /// Firebase Auth persists the current user session. Call this to inspect it after bootstrap.
        public static bool TryGetCurrentUid(out string uid)
        {
            uid = CurrentUid;
            return !string.IsNullOrEmpty(uid);
        }

        public static async Task<AccountOutcome> SendPasswordResetAsync(string email)
        {
            var ready = CheckReady(true);
            if (ready != null) return ready;
            email = (email ?? string.Empty).Trim();
            if (email.Length < 5 || email.IndexOf('@') < 1 || email.LastIndexOf('.') <= email.IndexOf('@') + 1)
                return Fail(AccountResult.InvalidInput, "Masukkan alamat email yang valid.");
            if (_busy) return Fail(AccountResult.NotAllowed, "Permintaan autentikasi lain sedang diproses.");
            _busy = true;
            try
            {
#if FIREBASE_ENABLED
                var operation = FirebaseAuth.DefaultInstance.SendPasswordResetEmailAsync(email);
                if (await Task.WhenAny(operation, Task.Delay(TimeoutMs)) != operation)
                    return Fail(AccountResult.Timeout, "Server belum merespons. Coba lagi.");
                await operation;
                return Success("Instruksi reset password telah dikirim jika email terdaftar.");
#else
                await Task.Yield();
                return Fail(AccountResult.Unavailable, "Firebase Authentication tidak aktif.");
#endif
            }
            catch (Exception e)
            {
#if FIREBASE_ENABLED
                return Map(e);
#else
                return Fail(AccountResult.Failed, e.GetType().Name);
#endif
            }
            finally { _busy = false; }
        }

        /// Kept for old panel compatibility. Profile/username persistence belongs to a
        /// separate player-data service and is intentionally not performed here.
        public static Task<AccountOutcome> SetDisplayNameAsync(string name)
        {
            return Task.FromResult(Fail(AccountResult.NotAllowed,
                "Username dikelola oleh sistem profile pemain, terpisah dari Authentication."));
        }
    }
}
