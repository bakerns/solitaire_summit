# iOS Phone Build Loop

Use this script to export the Unity project, build it with Xcode, install it on the connected iPhone, and launch it:

```bash
/Users/nicholasbaker/Solivere/Scripts/build-ios-phone.sh
```

Defaults:

- Unity project: `/Users/nicholasbaker/Solivere`
- iOS export folder: `/Users/nicholasbaker/Unity-Solivere-Builds`
- Bundle identifier: `com.nicholasbaker.solivere`
- Apple team id: `AT55TS42Y8`

Unity must not already have the Solivere project open, because batch mode cannot open the same Unity project twice.

Optional overrides:

```bash
SOLIVERE_IOS_DEVICE_ID=00000000-0000000000000000 /Users/nicholasbaker/Solivere/Scripts/build-ios-phone.sh
SOLIVERE_IOS_BUNDLE_ID=com.example.solivere /Users/nicholasbaker/Solivere/Scripts/build-ios-phone.sh
SOLIVERE_IOS_TEAM_ID=TEAMID1234 /Users/nicholasbaker/Solivere/Scripts/build-ios-phone.sh
```
