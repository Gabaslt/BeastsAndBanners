# Unity build documentation
- Unity 6000.0.40f1 changeset 157d81624ddf: https://unity.com/releases/editor/whats-new/6000.0.40f1
- Unity 6.0 scripting backend uses NamedBuildTarget: https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings.SetScriptingBackend.html
- APK versus AAB build flag: https://docs.unity3d.com/6000.0/Documentation/ScriptReference/EditorUserBuildSettings-buildAppBundle.html
- Unity 6 built-in package list, including audio and JSON serialization: https://docs.unity.com/en-us/engine/6000.0/manual/packages-list/packages-all/pack-build

Documentation was consulted to correct the placeholder revision, deprecated target-group API, and omitted runtime modules. This does not establish that the project compiles.

- Unity 6 ModelImporter hierarchy support: https://docs.unity3d.com/6000.0/Documentation/ScriptReference/ModelImporter-preserveHierarchy.html
- Unity 6 Mesh index count for imported geometry validation: https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Mesh.GetIndexCount.html

- Unity 6 Internet permission: https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings.Android-forceInternetPermission.html
- UnityWebRequest redirect limit: https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Networking.UnityWebRequest-redirectLimit.html
- UnityWebRequest result codes: https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Networking.UnityWebRequest.Result.html

- GameCI custom build method and explicit failure exit: https://game.ci/docs/github/builder/
- GameCI license configuration for the repository owner: https://game.ci/docs/github/activation/
The workflow is prepared but has not run; an authorized, licensed Unity build environment is required. Never put credentials in project source or conversation.

Unity Build Automation cloud mode:
- https://docs.unity.com/en-us/build-automation/get-started-with-build-automation/connect-your-version-control-system
- https://docs.unity.com/en-us/build-automation/advanced-build-configuration/run-custom-scripts-during-the-build-process
- https://docs.unity.com/en-us/build-automation/advanced-build-configuration/specify-the-scene-to-be-built
- https://docs.unity.com/en-us/build-automation/sign-build-artifacts/sign-an-android-application
- https://docs.unity.com/en-us/build-automation/reference/available-android-sdk-versions
- https://docs.unity.com/en-us/devops/pricing/free-plan
These instructions are based on the official docs, not an executed cloud build.
