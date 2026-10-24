# AAOH findings

| ID | Finding | Resolution / verification |
| --- | --- | --- |
| SETUP-001 | Android XR manager had automatic loading/running disabled and both ARCore/OpenXR loaders | Camera gate preparation enables automatic startup and uses ARCore only. Device confirmation pending. |
| SETUP-002 | New build script referred to CameraFacingDirection in ARSubsystems | Corrected to the installed AR Foundation namespace after Unity compiler diagnostics. |
| SETUP-003 | PowerShell Start-Process -Wait can wait indefinitely for Unity's persistent child helpers | Use Process.WaitForExit on the editor itself; verify build exit and output APK. |
| DEVICE-001 | ADB reports no attached Android phone | Gate 0 pending USB connection and debugging authorization. |

No gameplay/device reliability claims have been made from editor or mock tests.
