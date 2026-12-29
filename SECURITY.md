# Security

## Supported versions

Only the latest release gets fixes. Check **Settings › About › Check for updates**, or the
[releases page](https://github.com/swissolly/SwissOlly/releases/latest).

## Reporting a problem

Please report security problems privately, not in a public issue: on the repository's
**Security** tab, choose **Report a vulnerability**. Say what you found, how to reproduce it,
and which version you used. You'll get a reply within a week; SwissOlly is maintained by one
person, so a fix can take longer.

## What counts

- The installer: what it installs, the "Allow exact FPS" group membership it adds and removes,
  and the startup entry.
- The app: the update check (one request to GitHub's releases API, only when you click it),
  the local history database and settings in `%LocalAppData%\SwissOlly`, and the in-game
  overlay.
- The release workflow and the installers it publishes.

## What SwissOlly does and doesn't do

- It runs as a normal user. Setup needs administrator rights to install to Program Files and,
  if you tick "Allow exact FPS", to add you to the Performance Log Users group.
- Readings and history stay on the PC. There is no telemetry and no account. It goes online
  only when you click Check for updates.
- `crash.log` and `startup-trace.log` in `%LocalAppData%\SwissOlly` can contain folder paths
  with your Windows user name. Look before pasting them into an issue.

## Checking a download

Each release lists SHA-256 checksums in `SHA256SUMS.txt`. From 1.2.2, each installer also has
a build provenance attestation, which shows it was built by this repository's release workflow:

```
gh attestation verify SwissOllySetup-x64.exe --repo swissolly/SwissOlly
```
