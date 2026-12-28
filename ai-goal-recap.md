# AI goal recap: custom v2rayN and VPN Config Hub

This handoff summarizes the user's goals, published work, and the next
cross-repository task. Read this before making related changes.

## Product goal

The companion app, `mosiam3/vpn-config-hub`, collects VPN configs, tests them in
the cloud, and provides operator-aware views and subscriptions. Local v2rayN
Real ping measures latency from the user's own network and must remain distinct
from cloud tests.

The desired operators are Global, ADSL, Irancell, and HamrahAval. Global means
cloud/foreign-IP measurements; the other operators need measurements from
inside those networks. The chosen operator should apply consistently to the
dashboard's categories, subscriptions, copy, downloads, and Hiddify actions.

## Work already published

- This standalone public repository, `mosiam3/v2rayN-custom`, is based on
  upstream v2rayN 7.25.6; it is not an upstream fork.
- Real ping has a configurable batch size (default 1). Automatic Real ping can
  scan all groups on a configurable interval while the app is open, and profile
  lists default to sorting by Delay.
- Settings are implemented for both WPF and Avalonia desktop UIs.
- Release `custom-v7.25.6.2` completed successfully and contains the Windows
  x64 ZIP. The companion dashboard footer points to the latest release.
- Earlier local validation reported 134 tests passing and successful WPF
  Windows-target and Avalonia builds.

## Agreed next feature: send local measurements to the hub

The user wants three explicit send buttons in v2rayN, one each for **ADSL**,
**Irancell**, and **HamrahAval**, with a send icon. Begin with a deliberate
button press after Real ping; do not silently upload.

Show one compact group-level preview/confirmation before sending, not a
per-config review. It should show a short title identifying the source group,
the number of successful/positive and failed/negative pings, the chosen
operator, and a clear confirm action.

The user would like the selected operator verified if practical, but this is
optional and must not block sending. Never represent a user selection as
independently verified; if verification is unavailable, mark the operator as
user-selected.

Only send measurements that can be matched safely to hub configs. Never send
raw share links, credentials, or full configuration data. Include a
privacy-safe stable config ID, operator, measured latency/result, timestamp,
and minimal source metadata. Keep failures explicit.

## API and coordination constraints

- The dashboard is served from static GitHub Pages, so it cannot receive POST
  uploads. The companion repository needs an authenticated, validated ingestion
  API and a reviewed publication path before these buttons can work.
- Coordinate the payload and config identity with
  `mosiam3/vpn-config-hub` before implementation. Do not conflate reports with
  cloud test results or let a single report become unqualified operator-wide
  truth.
- Start with manual, opt-in uploads. Automatic uploads are a later feature and
  require an explicit setting.
- Use existing settings, localization, UI, and release-workflow patterns in
  this repository.

## Next steps

1. Agree on a privacy-safe payload and config matching strategy with the hub.
2. Wait for or help implement the hub's authenticated ingestion API.
3. Add the three send buttons and a single group-level preview in v2rayN.
4. Test counts, confirmation, unavailable operator verification, and exclusion
   of raw config data.
5. Publish a new Windows release and verify the companion dashboard link.
