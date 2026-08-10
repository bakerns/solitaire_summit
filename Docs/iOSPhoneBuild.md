# iOS Phone Build Loop

Use this script to export the Unity project, build it with Xcode, install it on the connected iPhone, and launch it:

```bash
<project-root>/Scripts/build-ios-phone.sh
```

Defaults:

- Unity project: derived from the script location
- iOS export folder: `/Users/nicholasbaker/Unity-SolitaireSummit-Builds`
- Bundle identifier: `com.nicholasbaker.solitaire_summit`
- Apple team id: `AT55TS42Y8`

Unity must not already have the SolitaireSummit project open, because batch mode cannot open the same Unity project twice.

Optional overrides:

```bash
SOLITAIRE_SUMMIT_IOS_DEVICE_ID=00000000-0000000000000000 <project-root>/Scripts/build-ios-phone.sh
SOLITAIRE_SUMMIT_IOS_BUNDLE_ID=com.example.solitaire_summit <project-root>/Scripts/build-ios-phone.sh
SOLITAIRE_SUMMIT_IOS_TEAM_ID=TEAMID1234 <project-root>/Scripts/build-ios-phone.sh
```
