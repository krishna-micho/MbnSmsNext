Third-party notices and attribution
===================================

MbnSms Next is an independent reimplementation. It was inspired by the feature
set of "Mobile Broadband SMS Toolkit" (MbnSms) by awx.black-it.eu:

    https://awx.black-it.eu/en/software/mobile%20broadband%20sms%20toolkit/index.htm

No source code, resources, icons, or binaries from that project are used,
copied, or redistributed here. All code in this repository was written for
MbnSms Next. See LICENSE for the project license (MIT).

Runtime dependencies
--------------------

* .NET Framework 4.8 (Microsoft) — framework assemblies, not shipped with this
  repository's source.
* Windows Runtime projections: Windows.Devices.Sms, Windows.Foundation,
  Windows.Devices.Enumeration (Microsoft, Windows SDK license). Referenced as
  Windows metadata at build time; the resulting EXE uses the operating system's
  own copies.

Build-time only
---------------

* Microsoft.Windows.SDK.Contracts NuGet package — used to obtain the .winmd
  reference assemblies that are vendored under lib/winmd/. Not redistributed as
  a NuGet package; no Microsoft binaries are modified.

* Git for Windows (MinGit) and GitHub CLI are downloaded by the maintainer into
  tools/ for local builds and are excluded from version control.

Icons
-----

All icons are drawn programmatically at build time and at runtime by
src/AppIcon.cs (rounded square, speech bubble, unread badge). No third-party
icon set is redistributed.

Fonts
-----

The UI requests "Segoe UI Variable Text", "Segoe UI" and "Microsoft YaHei UI"
from the operating system and falls back to system defaults when absent. No
font files are redistributed.
