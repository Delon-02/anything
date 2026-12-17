# Authentication Setup — The Little Matcha Bakery

## Status

Firebase Authentication logic is implemented in the existing `MatchaBakery.Backend.AccountService`; no duplicate auth manager, new UI, scene, or gameplay hook was added. The Unity C# project compiled with `FIREBASE_ENABLED` active (0 warnings, 0 errors).

**Live Auth tests are pending and Authentication is not yet verified as functioning.** The local Firebase setup report found mixed Unity SDK module versions (App/Firestore 14.1.0 vs Auth/Database 14.2.0), and the Console project/provider state is not verified. No account was created and no live request was sent. Stop before using this in a release build until the manual checks below are complete.

## Implemented API

Source: `Assets/Scripts/Backend/AccountService.cs`.

- `RegisterAsync(email, password)`: creates an email/password account if signed out; if the current Firebase session is anonymous, links the credential so the Firebase UID is retained. Firebase's unique email constraint rejects duplicate email. Existing registered sessions cannot create another account through this call.
- `SignInAsync(email, password)`: signs in with Firebase Auth; requesting the same already-active account is idempotent at the UI level; a different active account must first sign out.
- `SignOutAsync()`: local Firebase sign-out, works without network once Firebase is initialized. It does not save player/game data; that responsibility belongs to a separate player-data/session coordinator.
- `IsReady`, `IsAuthenticated`, `IsAnonymous`, `IsRegisteredAccount`, `CurrentUid`, `CurrentEmail`, `TryGetCurrentUid(out uid)`, and `AuthStateChanged` expose session state and stable Firebase UID.
- Firebase SDK persists the session. The code does not write passwords to JSON, PlayerPrefs, or Firestore.
- `SendPasswordResetAsync` remains available. `RegisterAndLinkAsync` is kept as a compatibility alias for the existing debug panel.
- Username/display-name persistence is intentionally outside the authentication service. The legacy compatibility method returns a clear `NotAllowed` result instead of writing to RTDB.
- Errors map to user-facing outcomes for invalid input, duplicate email, invalid credentials, offline/network failure, too many requests, disabled provider, disabled account, timeout, and general failure.

Source: `Assets/Scripts/Save/FirebaseBootstrap.cs`.

- Calls `AccountService.InitializeAuthStateListener()` after Firebase dependency initialization.
- Keeps existing anonymous guest bootstrap behavior unless the user explicitly signs out.
- Persists an explicit sign-out marker in PlayerPrefs (no credential) so the retry loop does not immediately create another guest session. Successful register/login clears that marker.

## Firebase Console steps

1. Open Firebase Console and select the existing project **MiniProject**. Confirm Project ID equals `miniproject-64696` before proceeding. This exact mapping could not be verified from local files.
2. In **Project settings → General → Your apps**, confirm Android app package name is `com.thelittlematchabakery.game` and its App ID matches the local `Assets/google-services.json`. Do not create a new Firebase project or register a second app if the existing one matches.
3. In **Authentication → Sign-in method**, enable **Email/Password**. Enable **Anonymous** only if guest play/linking is intended. The Console state is unknown from this workspace.
4. Verify the project's approved Firebase Unity SDK package release as a complete matching set. Current local artifacts mix App/Firestore 14.1.0 and Auth/Database 14.2.0. Do not replace individual DLLs or choose versions by guess; select/restore the complete official package version intended for this project, then resolve Android dependencies and build.
5. Confirm no authentication provider or project setting change is needed before applying any change. This report does not authorize a Console modification.

## Safe test procedure

The existing `FirebaseRegisterTest` source contains an automatic account-creation call in `Start()`, and `SampleScene` is currently the only enabled build scene. Do not run that scene as an authentication smoke test. No Auth debug panel is confirmed attached to a scene, and this task made no scene/UI changes.

After Console/project/version checks are complete, run tests in a dedicated test build/project or an approved isolated harness, using a disposable test email and a password entered only into the UI/runtime (never commit or save it). Do not paste the password into a report or source file.

| Test | Procedure | Expected result |
|---|---|---|
| Register | With no user session, register a new test email/password. Repeat with an anonymous session if guest linking is enabled. | New email account is created; linked guest keeps the same UID. Returned UID is non-empty. |
| Duplicate registration | Register again with the same email. | `EmailInUse`; no second account is created. |
| Login | Sign out, then sign in with the test credentials. | `Ok`; UID matches the registered account; `IsRegisteredAccount` true. |
| Logout | Call sign-out while online and while offline after Firebase initialization. | `Ok`; `IsAuthenticated` false, `CurrentUid` null; no anonymous session is immediately created. |
| Login ulang/session persistence | Sign in, close/restart app without signing out. | Firebase restores the same user and UID. After explicit logout, restart should stay signed out until login or intentional guest flow. |
| Invalid credentials/errors | Try malformed email, too-short password, wrong password, duplicate email, offline network, and provider disabled in an isolated project. | Local validation or mapped `AccountResult` shown; no password logged or persisted. |

## Test results recorded for this change

- `dotnet build Assembly-CSharp.csproj`: **passed**, 0 warnings, 0 errors. The generated project includes `FIREBASE_ENABLED`, so Firebase-guarded source compiled against the current managed SDK assembly.
- Register against Firebase: **not run**; project/provider and SDK compatibility are not cleared and no disposable test identity was supplied.
- Login/logout/login ulang against Firebase: **not run**; same blockers. Session behavior is implemented using Firebase Auth current-user persistence but has not been verified in a running Unity app.
- Firebase error responses: **not runtime-tested**; mappings compile but need the isolated tests above.
- Android build/device test: **not run**; the Unity Auth module versions are mixed and no Firebase Console state was available.

## Separation and remaining integration boundary

`AccountService` now handles Auth identity/session only. It does not read/write money, inventory, username, Firestore, or Local JSON. Existing `SaveManager` and `ServerActionService` own player/game data separately. This change does not implement the event-driven data handoff needed to checkpoint/switch player saves on auth transitions; that integration requires a separate approved Player Data Management task and original gameplay source. Until then, avoid using account switching with unsaved gameplay data.

No gameplay scripts, scenes, prefabs, Firebase config, or SDK files were changed. No Firebase project was created and no account/deploy/production data operation occurred.
