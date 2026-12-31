# Release verification

The initial Windows x64 release was checked with hardware H.264 recording, a synthetic Direct3D 11 scene, software x264 encoding, image compositing, frame numbering, MP4 and MKV output, replay-buffer wrapping, and installer creation/removal.

A 45-second synthetic Direct3D recording produced 2,703 video frames at 60 fps, with no repeated timestamp values in 2,678 checked samples. Video duration was 45.050 seconds and audio duration was 45.056 seconds. These measurements describe that fixture only. They do not establish performance in a particular game or an advantage over other recorders.

The replay test ran for longer than the buffer capacity and decoded the saved final minute successfully. Keyframes remained spaced two seconds apart after segment joining.

Real NVIDIA and Intel hardware, external streaming services, live cameras, microphone fidelity and heavy game workloads have not been verified. The application is an initial release.

To run the fixture, build with `Build.ps1 -Tests`, then run `tests/Measure.ps1 -Seconds 45`. It opens and records a changing window belonging to the test. The install test needs a clean profile without an existing Snake installation or preferences.
