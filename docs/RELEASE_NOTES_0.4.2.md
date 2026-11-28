# DewVPS Studio 0.4.2

## Added

- Added Preferences to customize the application appearance: Dark or Light theme.
- Added four accent colors: Blue, Purple, Teal and Green.
- Added English and Russian interface languages, with preferences persisted across launches.
- Open editor tabs now switch between TextMate Dark+ and Light+ when the application theme changes.
- Added runtime theme-aware dialogs and updated localization for status messages, tooltips and common prompts.

## Improved

- Update checks now run once per application launch.
- Before checking the Velopack feed, the app queries the public GitHub latest stable release endpoint with a configurable 12-second metadata timeout.
- If no release exists, the release tag is invalid, or the latest tag is not newer than the installed app, the check ends immediately. No feed request, polling loop or automatic retry is started for the up-to-date case.
- If GitHub is unavailable or the metadata check times out, the app continues running normally.
- Corrected release documentation and retained existing server profiles and DPAPI-protected credentials; preferences are stored separately.

## Upgrade

Install using the Velopack `Setup.exe` from the GitHub Release. Installed copies of 0.4.1 can receive this version through the existing update channel after the 0.4.2 release is published.
