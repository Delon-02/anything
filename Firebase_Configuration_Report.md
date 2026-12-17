# Firebase Configuration Report

**Project:** The Little Matcha Bakery (`anything`)  
**Unity:** 2022.3.62f3  
**Branch at inspection:** `GaGa`  
**Firebase project name supplied:** MiniProject  
**Android package:** `com.thelittlematchabakery.game`  
**Inspection:** static, read-only review on 17 December 2026. No Firebase Console session, deploy, package install, or config change was performed.

## Result

Firebase configuration files and Android app identifiers are present and internally match. They point to Firebase project ID `miniproject-64696` and Android package `com.thelittlematchabakery.game`.

**Configuration is not cleared for connection/build validation yet.** Firebase Unity module versions are mixed: Auth/Realtime Database are 14.2.0 while App/Firestore are 14.1.0. The local workspace and available CLI cannot verify whether Firebase Console project “MiniProject” is exactly project ID `miniproject-64696`, or whether the mixed SDK artifacts build and initialize on Android. I stopped without changing dependencies or running a test scene.

## Checks performed

| Area | Observed result | Assessment |
|---|---|---|
| Unity/project identity | `ProjectVersion.txt` is 2022.3.62f3; branch is `GaGa`. | Matches supplied project details. |
| Firebase App SDK | Firebase App DLL/native artifacts and `AppDependencies.xml` exist. Android dependency includes `firebase-app-unity:14.1.0`. | Present; version differs from Auth/Database modules. |
| Firebase Authentication | Auth DLL/native artifacts and `AuthDependencies.xml` exist. Android dependencies include Firebase Auth Android 25.0.0 and Unity binding 14.2.0. | Present; matching registered Android package is in config. Runtime/provider state not verified. |
| Cloud Firestore | Firestore DLL/native artifacts and `FirestoreDependencies.xml` exist. Android dependencies include Firestore Android 26.6.0 and Unity binding 14.1.0. | Present; no Android build/runtime validation. |
| Android Resolver | EDM dependency XML and `Assets/Plugins/Android/mainTemplate.gradle` are present. Gradle entries match the dependency XML versions checked. | Resolved list is internally consistent with the checked XML, but that list itself contains mixed Firebase Unity versions. |
| `google-services.json` | `Assets/google-services.json` exists. Project ID: `miniproject-64696`; project number: `744709260105`; Android package: `com.thelittlematchabakery.game`; App ID present. | Package/project identifiers align with the generated Android resource file. Credential values are intentionally omitted here. |
| Desktop Firebase config | `Assets/StreamingAssets/google-services-desktop.json` exists and has the same project ID, project number, package and App ID. | Consistent with Android JSON. |
| Generated Android Firebase resources | `Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml` contains the same project ID, project number, App ID, database URL and storage bucket as the JSON. | Internally consistent. No values were rewritten. |
| Android package name | `ProjectSettings/ProjectSettings.asset` declares `com.thelittlematchabakery.game`. | Exact match to `google-services.json`. |
| Firebase project name | Firebase app config contains project ID, not the Console display name. Firebase CLI was not available in PATH. | “MiniProject” ↔ `miniproject-64696` could not be confirmed against Console. |
| Firebase initialization test | `FirebaseConnectionTest` only calls `CheckAndFixDependenciesAsync` and accesses the default app; it does not prove Auth/Firestore access or backend authorization. | Not executed. `SampleScene` has this test plus an automatic registration test; it is also the only enabled build scene, so running it could create an Auth account. |

## Critical findings and blockers

1. **Firebase Unity SDK modules are mixed-version.** The checked artifacts are App 14.1.0, Auth 14.2.0, Realtime Database 14.2.0, and Firestore 14.1.0. Firebase Unity modules are normally kept on a compatible, consistent SDK release. This inspection cannot establish compatibility. Do not resolve this by guessing versions or replacing individual files; verify the official SDK package set already selected for this project, then validate as a complete set.
2. **Console project identity is unverified.** Local configuration points to `miniproject-64696`, but “MiniProject” is only the provided display name. Confirm that the Console project with that name has this exact project ID before any live connection or configuration change.
3. **Authentication provider configuration is not visible locally.** `AuthDependencies.xml` proves SDK dependency presence, not whether Email/Password or Anonymous sign-in is enabled in the target Firebase Console or whether the app is authorized there.
4. **Firestore service/security state is not visible locally.** The SDK and local rules source exist, but this does not prove Firestore is initialized in the specified project, that deployed rules match the source, or that the caller is authorized.
5. **Connection test was not safely executable in the current setup.** Firebase CLI is unavailable, and the only enabled build scene includes `FirebaseRegisterTest`, which automatically attempts account creation on `Start()`. Running the scene would risk touching the configured Authentication project. No test-only runtime path was executed.

## Firebase Console verification steps

Perform these read-only checks before approving a connection test:

1. Open Firebase Console and select the existing project named **MiniProject**. Do not create a project.
2. Open **Project settings → General** and confirm **Project ID** is exactly `miniproject-64696`. If it differs, stop; do not replace `google-services.json` until the intended existing project/app is identified.
3. Under **Your apps**, open the Android app and confirm package name `com.thelittlematchabakery.game` and the registered app ID corresponds to the local configuration. If the app is absent, stop and confirm before registering anything.
4. Open **Authentication → Sign-in method** and confirm the providers the game intends to use (the inspected client includes anonymous sign-in and email/password linking/sign-in). Enabling/disabling providers is a Console change and should be approved separately.
5. Open **Firestore Database** and confirm the intended database exists and its deployed Rules are reviewed. Do not publish local rules or switch a live project as part of this check.
6. Confirm the chosen Firebase Unity SDK distribution/version as one complete module set. Resolve any mismatch only after confirming the intended version from the project’s official package source; then a controlled Android build and runtime test is needed.

## Safe validation plan after blockers are cleared

- First confirm project ID and provider/database state in Console.
- Resolve the Unity SDK set as a complete compatible release; do not mix copied DLL/native artifacts from separate releases.
- Build Android in a test build configuration that does not execute `FirebaseRegisterTest` or any automatic account-creation flow. Use a designated test account/project only.
- Verify dependency check, Firebase app ID, authenticated UID, an allowed Auth operation, and a minimally scoped Firestore read under current Rules. Do not write/delete production player records for a connectivity probe.
- Record Unity/Gradle logs and device result before approving gameplay integration.

No script, scene, package, Firebase config, or gameplay system was changed. No Firebase request, account creation, or production data operation was performed. Further connection validation is paused pending the project-ID/Console confirmation and SDK-version compatibility resolution.
