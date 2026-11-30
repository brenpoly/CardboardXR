# iOS cloud build and sideloading

This repository can export the Unity project on a Linux GitHub-hosted runner, compile the generated
Xcode project on a macOS runner, and upload an **unsigned IPA**. No local Unity installation is
needed. The workflow does not claim that an IPA exists until both Unity and Xcode jobs succeed.

## Compatibility checked from the project

- Unity Editor: `6000.6.8f1`
- iOS build: IL2CPP, ARM64 device SDK, ARKit 6.7.1, AR Foundation 6.7.1
- Current serialized minimum iOS version: 15.0
- Camera permission text and the ARKit loader are present
- iPhone 17 Pro has iOS 26, ProMotion, and LiDAR, so it meets the declared hardware/OS direction

That is a build-configuration check, not a device test. The upstream project reports testing on an
iPhone 15 Pro; this fork has not yet been compiled or run on an iPhone 17 Pro.

## Unity license gate

Unity must activate before the first job can open this project. Add these under **Repository
Settings → Secrets and variables → Actions**:

- `UNITY_EMAIL`
- `UNITY_PASSWORD`
- one of:
  - `UNITY_SERIAL` for a paid Unity license/seat that supports command-line activation; or
  - `UNITY_LICENSE` containing a license file that this Unity version and GameCI can activate

Do not put any license, password, certificate, or Apple Account credential in a committed file,
workflow input, issue, or pull request.

Important: Unity 6000.6 documentation says current Unity Personal licenses are activated by signing
in through Unity Hub and are not supported by the manual license-file or command-line activation
flow. Therefore a new free Personal account alone is **not enough for an ephemeral GitHub-hosted
runner**. An old Personal `.ulf` may also be rejected. The workflow fails immediately with a clear
message when the required secrets are absent; it does not pretend that a cloud build ran.

Practical choices if only Unity Personal is available:

1. Use a Mac runner you control, with Unity Hub already signed in and the iOS module installed.
2. Use Unity Build Automation after connecting the project and assigning a compatible Unity plan.
3. Obtain a paid Unity seat/serial suitable for unattended CI.

The first option still avoids installing Unity on the Windows PC used for sideloading, but it does
require a Mac somewhere to host Unity. Unity Build Automation may have its own usage charges and
project setup.

## Run the workflow

1. Merge the workflow branch.
2. If GitHub disabled Actions on the new fork, open the repository's **Actions** tab and enable them.
3. Add the Unity secrets described above.
4. Open **Actions → iOS unsigned IPA → Run workflow**.
5. Keep the default version and bundle ID, or choose a unique bundle ID owned by your Apple team.
6. Only after both jobs are green, download the `CardboardXR-unsigned-ipa` artifact.

Pushing a tag such as `v0.1.0` runs the same build and attaches the unsigned IPA to that tag's
GitHub release. Manual runs only create a workflow artifact.

## Why the IPA is unsigned

Every iPhone app must be signed with a certificate and provisioning profile valid for that device
and bundle ID. A GitHub-hosted macOS runner does not have those credentials or the iPhone's UDID.
Committing them would be unsafe.

The supported handoff is:

1. Download the unsigned IPA on Windows or macOS.
2. Use AltStore or Sideloadly to sign it with your Apple Account and install it on the iPhone.
3. Turn on Developer Mode and trust the developer profile if iOS asks.

This requires a small sideloading utility, but not Unity or Xcode. With a free Apple Personal Team,
device provisioning is temporary (currently seven days), so the app must be refreshed periodically.
A paid Apple Developer Program membership allows longer-lived registered-device provisioning, but a
fully signed cloud artifact would still require certificate/profile secrets and device registration.

## What the workflow verifies

- the requested version and bundle ID are valid before starting Unity;
- Unity produced a non-empty Xcode project;
- the Xcode project contains `libUnityARKit` references, preventing a silent no-AR build;
- Xcode completed a Release archive with signing disabled;
- the IPA contains exactly one `.app` and a readable `Info.plist` path;
- the resulting zip passes an integrity test before upload.

The checks do not replace a real-device test of camera access, 6DoF, passthrough, hand tracking,
thermal behavior, or the viewer fit on iPhone 17 Pro.

